// SPDX-License-Identifier: AGPL-3.0-or-later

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
using M = SabberStoneCore.CardSets.Standard.CounterAndCopyMechanics;
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Counter of a played minion, cards copied from the opponent, cards acting from the hand and deck
	/// (see <see cref="CounterAndCopyMechanics"/> and the server replays). PlayReqs are not
	/// in the snapshot: they follow the card text.
	/// </summary>
	internal static class CounterCopiesCardsGen
	{
		/// <summary>Engine-only tag on Blademaster Okani: 1 = counters the next minion, 2 = the next spell.</summary>
		private const GameTag OkaniMode = (GameTag)90145;
		internal const GameTag CounteredByOkani = (GameTag)90147;

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static ISimpleTask CopyToHand(System.Func<Game, Controller, IPlayable> pick) =>
			new CustomTask((g, c, s, t, st) =>
			{
				IPlayable original = pick(g, c);
				if (original != null && !c.HandZone.IsFull)
					Generic.Copy(c, s, original, Zone.HAND);
			});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			Counter(cards);
			Copies(cards);
			HandAndDeck(cards);
		}

		private static void Counter(IDictionary<string, CardDef> cards)
		{
			// [MAW_006] Objection! - Secret: When your opponent plays a minion, Counter it.
			// Replays: the secret resolves first in the minion's PLAY block (CANT_PLAY); the minion goes to SETASIDE.
			cards["MAW_006"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PLAY_MINION)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = ComplexTask.Secret(
						new SetGameTagTask(GameTag.CANT_PLAY, 1, EntityType.TARGET),
						new FuncNumberTask((IPlayable p) =>
						{
							Trigger.InvalidateAll(p.Game);
							return 0;
						})),
					FastExecution = true
				}
			});

			// [TSC_032] Blademaster Okani - Battlecry: Secretly choose to Counter the next minion or spell your opponent
			// plays while this is alive. Replays: TSC_032t / TSC_032t2 is the choice, TSC_032e3 on Okani with COUNTER=1.
			cards["TSC_032"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK,
						new[] { Cards.FromId("TSC_032t"), Cards.FromId("TSC_032t2") },
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (!(s2 is Minion okani) || !(t2 is IPlayable picked))
								return;
							okani[OkaniMode] = picked.Card.Id == "TSC_032t" ? 1 : 2;
							okani[GameTag.COUNTER] = 1;
							Generic.AddEnchantmentBlock(g2, Cards.FromId("TSC_032e3"), okani, okani);
						})))
			});
			cards["TSC_032e3"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PLAY_CARD)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment e) || !(e.Target is IPlayable okani) || t == null)
							return;
						if (okani[OkaniMode] == 1 ? !(t is Minion) : !(t is Spell))
							return;
						if (t is Spell)
							t[CounteredByOkani] = 1;
						t[GameTag.CANT_PLAY] = 1;
						okani[GameTag.COUNTER] = 0;
						e.Remove();
						Trigger.InvalidateAll(g);
					}),
					FastExecution = true
				}
			});

			// [MAW_032] Tight-Lipped Witness - Secrets can't be revealed. (CounterAndCopyMechanics.SecretsSealed)
			cards["MAW_032"] = new CardDef();  // a null Power counts as implemented; an empty one does not
		}

		private static void Copies(IDictionary<string, CardDef> cards)
		{
			// [REV_246] Mysterious Visitor - Battlecry: Reduce the Cost of cards copied from your opponent by (3).
			cards["REV_246"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					// Replays show the same discount on Azalina's starting-deck copies.
					foreach (IPlayable p in c.HandZone.Where(card => M.IsCopiedFromOpponent(card) ||
						(g.IdEntityDic.TryGetValue(card[GameTag.DISPLAYED_CREATOR], out IPlayable creator) &&
						 creator?.Card.Id == DeckRules.Azalina)).ToList())
						Generic.AddEnchantmentBlock(g, Cards.FromId("REV_246e2"), (IPlayable)s, p);
				})
			});
			cards["REV_246e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(3)) });

			// [REV_011] The Harvester of Envy - After you play a card copied from the opponent, steal the original.
			// Replays: the original moves from the opponent's hand or deck to this player's hand; nothing if it is gone.
			cards["REV_011"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable original = M.Original(g, t);
						if (original != null && original.Controller == c.Opponent)
							M.Steal(c, original);
					})
				}
			});

			// [REV_253] Identity Theft - Discover a copy of a card from your opponent's hand and deck.
			// Replays: two Discovers of three, the hand first.
			cards["REV_253"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M.DiscoverCopy(g, c, s, c.Opponent.HandZone);
					M.DiscoverCopy(g, c, s, c.Opponent.DeckZone);
				})
			});

			// [TIME_432] Intertwined Fate - Discover a copy of a card from your deck and one from your opponent's.
			cards["TIME_432"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M.DiscoverCopy(g, c, s, c.DeckZone);
					M.DiscoverCopy(g, c, s, c.Opponent.DeckZone);
				})
			});

			// [TIME_039] Deja Vu - Discover a copy of a card in your opponent's hand.
			cards["TIME_039"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M.DiscoverCopy(g, c, s, c.Opponent.HandZone))
			});

			// [CORE_EX1_193] Psychic Conjurer - Battlecry: Copy a card in your opponent's deck and add it to your hand.
			cards["CORE_EX1_193"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.RandomCardCopyToHandFrom(EntityType.OP_DECK)
			});

			// [JAM_023] Plagiarizarrr - Battlecry: Get a copy of the top card of your opponent's deck.
			cards["JAM_023"] = new CardDef(new Power
			{
				PowerTask = CopyToHand((g, c) => c.Opponent.DeckZone.Count > 0 ? c.Opponent.DeckZone.TopCard : null)
			});

			// [EDR_521] Tricky Satyr - Battlecry: Get a copy of the lowest Cost card in your opponent's hand.
			cards["EDR_521"] = new CardDef(new Power
			{
				PowerTask = CopyToHand((g, c) =>
				{
					if (c.Opponent.HandZone.Count == 0)
						return null;
					int lowest = c.Opponent.HandZone.Min(p => p.Cost);
					IPlayable[] candidates = c.Opponent.HandZone.Where(p => p.Cost == lowest).ToArray();
					g.OnRandomHappened(candidates.Length > 1);
					return candidates[g.Random.Next(candidates.Length)];
				})
			});

			// [RLK_845] Mind Eater - Deathrattle: Add a copy of a card in your opponent's deck to your hand.
			cards["RLK_845"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.RandomCardCopyToHandFrom(EntityType.OP_DECK)
			});

			// [JAIL_432] Mind Sweeper - Battlecry: If you played a copy of an opponent's card while holding this,
			// deal 2 damage to all enemy minions. "While holding" as (PlayHistory since the card entered the hand).
			M69.HoldingCards.Add("JAIL_432");
			cards["JAIL_432"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool copyPlayed = M69.PlayedWhileHeld((IPlayable)s)
						.Any(e => g.IdEntityDic.TryGetValue(e.SourceId, out IPlayable p) && M.IsCopiedFromOpponent(p));
					if (copyPlayed)
						new DamageTask(2, EntityType.OP_MINIONS).Process(g, c, s, t, st);
				})
			});

			// [MAW_023] Theft Accusation - Choose a minion. Destroy it after you play a card copied from the opponent.
			// Replays: MAW_023e2 on the accused (a marker, not modelled), MAW_023e (the trigger) on the caster's hero;
			// the accused's id is the enchantment's TAG_SCRIPT_DATA_NUM_1.
			cards["MAW_023"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t == null)
						return;
					Generic.AddEnchantmentBlock(g, Cards.FromId("MAW_023e"), (IPlayable)s, c.Hero, t.Id);
				})
			});
			cards["MAW_023e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment e) || !M.IsCopiedFromOpponent(t))
							return;
						if (g.IdEntityDic.TryGetValue(e[GameTag.TAG_SCRIPT_DATA_NUM_1], out IPlayable accused) &&
						    accused is Minion minion && minion.Zone is Model.Zones.BoardZone)
							minion.Destroy();
						e.Remove();
					})
				}
			});
		}

		private static void HandAndDeck(IDictionary<string, CardDef> cards)
		{
			// [JAIL_421] Warptooth - Charge. If four friendly characters take damage on one of your turns, summon this
			// from hand or deck. (CounterAndCopyMechanics.OnCharacterDamaged)
			cards["JAIL_421"] = new CardDef();

			// [JAIL_398] IMPFERNAL! - Deathrattle: Deal 3 damage to all other characters. (Also triggers in hand or deck.)
			// Replays: it fires when the card is discarded from the hand or destroyed in the deck (CounterAndCopyMechanics.OnGraveyard).
			M.DeathrattleInHandOrDeck.Add("JAIL_398");
			cards["JAIL_398"] = new CardDef(new Power
			{
				DeathrattleTask = new DamageTask(3, EntityType.ALL)  // the card is never on the board when it resolves
			});
		}
	}
}
