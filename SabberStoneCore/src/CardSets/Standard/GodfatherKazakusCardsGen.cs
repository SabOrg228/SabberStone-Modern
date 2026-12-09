// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M81 = SabberStoneCore.CardSets.Standard.DurationCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Godfather Kazakus (CAP_405) - "Battlecry: Plot a custom sham trial! Then choose the trial's
	/// length." In 228 recorded plays, the first choice offered three of nine effects and the second
	/// offered three of the remaining eight. The Trial stores both effect dbfIds in MODULAR_ENTITY_PART_1/2
	/// and resolves them in selection order. Choice.EntityStack and the player enchantment preserve
	/// pending choices and Trials across game clones.
	/// </summary>
	internal static class GodfatherKazakusCardsGen
	{
		private const string Objective = "CAP_405_objective";
		private const string Voidlord = "CORE_LOOT_368";

		private static readonly string[] EffectIds =
		{
			"CAP_405t1", "CAP_405t2", "CAP_405t3", "CAP_405t4", "CAP_405t5", "CAP_405t6", "CAP_405t7", "CAP_405t8",
			"CAP_405t9"
		};

		/// <summary>The length options in the order the server offers them (156 of 156 visible choices).</summary>
		private static readonly string[] LengthIds = { "CAP_405tb3b", "CAP_405tb2b", "CAP_405tb1b" };

		private static readonly Action<Game, Controller, IPlayable>[] Effects =
		{
			Detained, Conspiracy, Smuggling, Crate, Shiv, Contract, Perjury, Swill, Tonic
		};

		/// <summary>The counter of a Grueling or Unending Trial: an enchantment on the controller.</summary>
		internal static Card[] ObjectiveCards() => new[]
		{
			new Card(Objective, -99100, new[]
			{
				new Tag(GameTag.CARDNAME, Objective), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
			}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0])
		};

		// ------------------------------------------------------------------
		// The chain of choices
		// ------------------------------------------------------------------

		private static Card[] Three(Game g, IEnumerable<string> pool)
		{
			List<string> left = pool.ToList();
			var picked = new Card[3];
			for (int i = 0; i < picked.Length; i++)
			{
				int k = g.Random.Next(left.Count);
				picked[i] = Cards.FromId(left[k]);
				left.RemoveAt(k);
			}
			g.OnRandomHappened(true);
			return picked;
		}

		/// <summary>
		/// A step of the chain. The entities picked so far travel in the choice's own stack (never the shared one of
		/// Choice.TryPopNextChoice). The first step queues behind the pending choices; a later step goes right after the
		/// step being resolved, so a second Battlecry (Brann) starts its chain after the first one is finished.
		/// </summary>
		private static void Offer(Controller c, IEntity source, IEnumerable<IPlayable> picked, Card[] options, ISimpleTask next)
		{
			var choice = new Choice(c)
			{
				ChoiceType = ChoiceType.GENERAL,
				ChoiceAction = ChoiceAction.STACK,
				Choices = options.Select(card => Entity.FromCard(c, card, new EntityData
				{
					{ GameTag.CREATOR, source.Id },
					{ GameTag.DISPLAYED_CREATOR, source.Id }
				}, c.SetasideZone).Id).ToList(),
				SourceId = source.Id,
				AfterChooseTask = next,
				EntityStack = picked.Select(p => p.Id).ToList()
			};
			if (c.Choice == null || choice.EntityStack.Count == 0)
				Generic.QueueChoice(c, choice);
			else
			{
				choice.NextChoice = c.Choice.NextChoice;
				c.Choice.NextChoice = choice;
			}
		}

		private static readonly ISimpleTask GiveTrial = new CustomTask((g, c, s, t, st) =>
		{
			if (t == null || st?.Playables == null || st.Playables.Count < 3)
				return;
			// CAP_405tb1b -> CAP_405tb1: the option is the label of the Trial with the same number
			IPlayable trial = Entity.FromCard(c, Cards.FromId(t.Card.Id.Substring(0, t.Card.Id.Length - 1)));
			trial[GameTag.MODULAR_ENTITY_PART_1] = st.Playables[0].Card.AssetId;
			trial[GameTag.MODULAR_ENTITY_PART_2] = st.Playables[1].Card.AssetId;
			trial[GameTag.CREATOR] = s.Id;
			trial[GameTag.DISPLAYED_CREATOR] = s.Id;
			Generic.AddHandPhase.Invoke(c, trial);
		});

		private static readonly ISimpleTask OfferLength = new CustomTask((g, c, s, t, st) =>
			Offer(c, s, st.Playables, LengthIds.Select(Cards.FromId).ToArray(), GiveTrial));

		private static readonly ISimpleTask OfferSecond = new CustomTask((g, c, s, t, st) =>
			Offer(c, s, new[] { t }, Three(g, EffectIds.Where(id => id != t.Card.Id)), OfferLength));

		// ------------------------------------------------------------------
		// The Trial
		// ------------------------------------------------------------------

		/// <summary>1..9 for the dbfId of an effect token, 0 for anything else.</summary>
		private static int EffectIndex(int assetId) =>
			assetId <= 0 ? 0 : Array.IndexOf(EffectIds, Cards.FromAssetId(assetId)?.Id) + 1;

		private static void Run(Game g, Controller c, IPlayable source, int effectIndex)
		{
			if (effectIndex >= 1 && effectIndex <= Effects.Length)
				Effects[effectIndex - 1](g, c, source);
		}

		/// <summary>Grueling / Unending Trial: the counter goes on the player, NUM_1 = own turn starts to wait,
		/// NUM_2 = both effects (first * 10 + second).</summary>
		private static CardDef Delayed(int turns) => new CardDef(new Power
		{
			PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				var trial = (IPlayable)s;
				Generic.AddEnchantmentBlock(g, Cards.FromId(Objective), trial, c, turns,
					EffectIndex(trial[GameTag.MODULAR_ENTITY_PART_1]) * 10 + EffectIndex(trial[GameTag.MODULAR_ENTITY_PART_2]));
			})
		});

		// ------------------------------------------------------------------
		// The nine effects
		// ------------------------------------------------------------------

		private static List<Minion> Fighters(Controller c) =>
			c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll()).Where(m => !m.Untouchable).ToList();

		private static bool Alive(Minion m) => m.Zone?.Type == Zone.PLAY && !m.IsDead;

		/// <summary>
		/// [CAP_405t1] Detained for Destruction - Force each minion to attack another minion. Replays (21 blocks, 74
		/// attacks): the minions of both sides go in a random order, each at most once; the defender is a random other
		/// minion of either side; a mortally wounded minion neither attacks nor is picked; deaths resolve after the last
		/// attack; a 0-Attack minion attacks; the forced attack does not use up the minion's own attack
		/// (EXTRA_ATTACKS_THIS_TURN on the server).
		/// </summary>
		private static void Detained(Game g, Controller c, IPlayable source)
		{
			List<Minion> order = Fighters(c);
			for (int i = order.Count - 1; i > 0; i--)
			{
				int k = g.Random.Next(i + 1);
				Minion swap = order[i];
				order[i] = order[k];
				order[k] = swap;
			}
			if (order.Count > 1)
				g.OnRandomHappened(true);
			foreach (Minion attacker in order)
			{
				if (!Alive(attacker))
					continue;
				Minion defender = M74.RandomOf(g, Fighters(c).Where(m => m != attacker && Alive(m)).ToList());
				if (defender != null)
					Generic.AttackBlock.Invoke(attacker.Controller, attacker, defender, true, true);
			}
		}

		/// <summary>[CAP_405t2] Convicted for Conspiracy - Take control of a random enemy minion (a full board
		/// destroys it, replay ec7463a4).</summary>
		private static void Conspiracy(Game g, Controller c, IPlayable source)
		{
			Minion taken = M74.RandomOf(g, c.Opponent.BoardZone.GetAll().Where(m => !m.Untouchable && Alive(m)).ToList());
			if (taken != null)
				new ControlTask(EntityType.TARGET).Process(g, c, source, taken, null);
		}

		/// <summary>[CAP_405t3] Sentenced for Smuggling - Steal 2 cards from your opponent's hand. One at a time; with
		/// a full hand the card goes to its owner's graveyard (replay 1681bf90).</summary>
		private static void Smuggling(Game g, Controller c, IPlayable source)
		{
			for (int i = 0; i < 2; i++)
			{
				IPlayable card = M74.RandomOf(g, c.Opponent.HandZone.ToList());
				if (card == null)
					return;
				c.Opponent.HandZone.Remove(card);
				if (c.HandZone.IsFull)
				{
					c.Opponent.GraveyardZone.Add(card);
					continue;
				}
				card.Controller = c;
				card[GameTag.CONTROLLER] = c.PlayerId;
				Generic.AddHandPhase.Invoke(c, card);
			}
		}

		/// <summary>[CAP_405t4] Crate of Contraband - Draw 3 cards.</summary>
		private static void Crate(Game g, Controller c, IPlayable source)
		{
			for (int i = 0; i < 3; i++)
				Generic.Draw(c);
		}

		/// <summary>[CAP_405t5] Spurious Shiv - Give minions in your hand and battlefield +3/+3.</summary>
		private static void Shiv(Game g, Controller c, IPlayable source)
		{
			foreach (IPlayable minion in c.HandZone.Where(p => p is Minion).Concat(M74.Row(c)).ToList())
				M74.Enchant(g, source, minion, "CAP_405t5e");
		}

		/// <summary>[CAP_405t6] Criminal Contract - Summon three random 3-Cost minions. The pool is the game's format
		/// (replays). Some 255790 games summon 2-Cost minions: a server change after snapshot 255130.</summary>
		private static void Contract(Game g, Controller c, IPlayable source)
		{
			for (int i = 0; i < 3; i++)
				M63.Summon(g, c, source, M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 3));
		}

		/// <summary>[CAP_405t7] Potion of Perjury - Reduce the Cost of minions in your hand by (2).</summary>
		private static void Perjury(Game g, Controller c, IPlayable source)
		{
			foreach (IPlayable minion in c.HandZone.Where(p => p is Minion).ToList())
				M74.Enchant(g, source, minion, "CAP_405t7e");
		}

		/// <summary>[CAP_405t8] Swill of Suggestibility - Restore #12 Health to your hero.</summary>
		private static void Swill(Game g, Controller c, IPlayable source) =>
			new HealTask(12, EntityType.HERO).Process(g, c, source, null, null);

		/// <summary>[CAP_405t9] Tonic of Tyranny - Summon a Voidlord (CORE_LOOT_368 in 72 of 72 replay blocks).</summary>
		private static void Tonic(Game g, Controller c, IPlayable source) =>
			M63.Summon(g, c, source, Cards.FromId(Voidlord));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [CAP_405] Godfather Kazakus - Battlecry: Plot a custom sham trial! Then choose the trial's length.
			cards["CAP_405"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Offer(c, s, Enumerable.Empty<IPlayable>(), Three(g, EffectIds), OfferSecond))
			});

			// The effect tokens: each one cast on its own does what the Trial does with it.
			for (int i = 0; i < EffectIds.Length; i++)
			{
				Action<Game, Controller, IPlayable> effect = Effects[i];
				cards[EffectIds[i]] = new CardDef(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) => effect(g, c, (IPlayable)s))
				});
			}
			// [CAP_405t5e] Dubious Daggers - +3/+3.
			cards["CAP_405t5e"] = new CardDef(new Power { Enchant = Enchants.Enchants.GetAutoEnchantFromText("CAP_405t5e") });
			// [CAP_405t7e] Perjurer - Costs (2) less.
			cards["CAP_405t7e"] = new CardDef(new Power { Enchant = new Enchant(Enchants.Effects.ReduceCost(2)) });

			// [CAP_405tb1b/tb2b/tb3b] the labels of the length choice (EngineHookCards).
			foreach (string label in LengthIds)
				cards[label] = new CardDef();

			// [CAP_405tb1] Rushed Trial (7) - {0} {1}: both effects at once, in pick order. Their blocks on the server
			// are POWER blocks of freshly created tokens, so only the Trial itself counts as a spell cast.
			cards["CAP_405tb1"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var trial = (IPlayable)s;
					Run(g, c, trial, EffectIndex(trial[GameTag.MODULAR_ENTITY_PART_1]));
					Run(g, c, trial, EffectIndex(trial[GameTag.MODULAR_ENTITY_PART_2]));
				})
			});
			// [CAP_405tb2] Grueling Trial (4) - In 1 turn, {0} {1}. OBJECTIVE, QUEST_PROGRESS_TOTAL 1.
			cards["CAP_405tb2"] = Delayed(1);
			// [CAP_405tb3] Unending Trial (0) - In 4 turns, {0} {1}. OBJECTIVE, QUEST_PROGRESS_TOTAL 4
			// (replay 1010f39a: played on turn 9, progress on 11, 13, 15, the effects on 17).
			cards["CAP_405tb3"] = Delayed(4);

			cards[Objective] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var counter = (Enchantment)s;
						if (counter[M81.LastTick] == g.Turn)
							return;
						counter[M81.LastTick] = g.Turn;
						if (--counter[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0)
							return;
						int effects = counter[GameTag.TAG_SCRIPT_DATA_NUM_2];
						IPlayable source = counter.Creator ?? counter;
						counter.Remove();
						Run(g, c, source, effects / 10);
						Run(g, c, source, effects % 10);
					})
				}
			});
		}
	}
}
