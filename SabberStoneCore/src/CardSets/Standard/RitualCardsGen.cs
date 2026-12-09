// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M79 = SabberStoneCore.CardSets.Standard.HandAndPlayMechanics;
using M81 = SabberStoneCore.CardSets.Standard.DurationCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Rituals (BE_085, BE_005, the three Sinister Rituals of Kith'ix) and Setesh. A ritual counts
	/// the owner's turn starts like BE_726 of (replays 1010f39a, 6f387ec0: cast on turn 7, progress on 9, the effect on 11)
	/// and fires on the second one. The counter lives on an enchantment of the controller (a clone restores its trigger).
	/// A ritual that reached its effect counts for Kith'ix.
	/// </summary>
	internal static class RitualCardsGen
	{
		/// <summary>Controller tag: rituals that reached their effect this game.</summary>
		internal const GameTag RitualsCompleted = (GameTag)90701;

		private static readonly string[] RitualObjectives =
		{
			"BE_085_objective", "BE_005_objective", "BE_090t1_objective", "BE_090t2_objective", "BE_090t3_objective"
		};

		/// <summary>The counters of the rituals: enchantments on the controller, loaded with the metadata.</summary>
		internal static Card[] ObjectiveCards()
		{
			var cards = new Card[RitualObjectives.Length];
			for (int i = 0; i < cards.Length; i++)
				cards[i] = new Card(RitualObjectives[i], -(90710 + 1 + i), new[]
				{
					new Tag(GameTag.CARDNAME, RitualObjectives[i]), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
				}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]);
			return cards;
		}

		/// <summary>A ritual reached its effect (BE_726 of calls this too).</summary>
		internal static void Completed(Controller c) => c[RitualsCompleted]++;

		/// <summary>Begins a ritual: the counter goes on the controller with two turns to go.</summary>
		private static void Begin(Game g, Controller c, IPlayable source, string enchantment) =>
			Generic.AddEnchantmentBlock(g, Cards.FromId(enchantment), source, c, 2);

		private static CardDef Ritual(string objective, Action<Game, Controller, Enchantment> effect, out CardDef counter)
		{
			counter = new CardDef(M81.Objective(TriggerType.TURN_START, (g, c, e) =>
			{
				// the first own turn start only moves the counter, the second one fires the effect
				if (e[GameTag.TAG_SCRIPT_DATA_NUM_1] > 1)
					return;
				Completed(c);
				effect(g, c, e);
			}));
			return new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Begin(g, c, (IPlayable)s, objective))
			});
		}

		private static IEntity Source(Enchantment e) => e.Creator ?? (IEntity)e;

		/// <summary>The minions of the controller wherever they are: the board, the hand, the deck.</summary>
		private static List<IPlayable> MinionsAnywhere(Controller c) =>
			c.BoardZone.OfType<Minion>().Where(m => m.Card.Type == CardType.MINION).Cast<IPlayable>()
				.Concat(c.HandZone.OfType<Minion>().Where(m => m.Card.Type == CardType.MINION))
				.Concat(c.DeckZone.OfType<Minion>().Where(m => m.Card.Type == CardType.MINION)).ToList();

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			CardDef counter;

			// [BE_085] Ritual of Summoning - In 2 turns, summon two 3/5 C'thraxxi with Taunt.
			cards["BE_085"] = Ritual("BE_085_objective", (g, c, e) =>
			{
				for (int i = 0; i < 2; i++)
					M63.Summon(g, c, Source(e), Cards.FromId("BE_085t"));
			}, out counter);
			cards["BE_085_objective"] = counter;
			cards["BE_085t"] = new CardDef();

			// [BE_005] Ritual of Excess - In 2 turns, draw 2 cards. Reduce their Costs by (2).
			cards["BE_005"] = Ritual("BE_005_objective", (g, c, e) =>
			{
				for (int i = 0; i < 2; i++)
				{
					IPlayable drawn = Generic.Draw(c);
					if (drawn != null && drawn.Zone is HandZone)
						Effects.ReduceCost(2).ApplyTo(drawn);
				}
			}, out counter);
			cards["BE_005_objective"] = counter;

			// [BE_090t1] Ritual of Famine - In 2 turns, draw 5 cards from your opponent's deck.
			cards["BE_090t1"] = Ritual("BE_090t1_objective", (g, c, e) =>
			{
				for (int i = 0; i < 5 && c.Opponent.DeckZone.Count > 0; i++)
					M79.GiveToHand(c, c.Opponent.DeckZone.TopCard);
			}, out counter);
			cards["BE_090t1_objective"] = counter;

			// [BE_090t2] Ritual of Subjugation - In 2 turns, summon three random Legendary minions. Get a 1-Cost copy of each.
			// Replay 1eb8e94d: each minion is followed by its copy in the hand with Cost of War (BE_090e2).
			cards["BE_090t2"] = Ritual("BE_090t2_objective", (g, c, e) =>
			{
				for (int i = 0; i < 3; i++)
				{
					Card card = M63.RandomCard(g, p => p.Type == CardType.MINION && p.Rarity == Rarity.LEGENDARY);
					if (card == null || c.BoardZone.IsFull)
						continue;
					M63.Summon(g, c, Source(e), card);
					if (c.HandZone.IsFull)
						continue;
					IPlayable copy = Entity.FromCard(c, card);
					copy[GameTag.DISPLAYED_CREATOR] = Source(e).Id;
					Generic.AddHandPhase.Invoke(c, copy);
					M74.Enchant(g, e, copy, "BE_090e2");
				}
			}, out counter);
			cards["BE_090t2_objective"] = counter;
			cards["BE_090e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) });

			// [BE_090t3] Ritual of Conquest - In 2 turns, give your minions +6/+6 (wherever they are).
			cards["BE_090t3"] = Ritual("BE_090t3_objective", (g, c, e) =>
			{
				foreach (IPlayable minion in MinionsAnywhere(c))
					M74.Enchant(g, Source(e), minion, "BE_090e1");
			}, out counter);
			cards["BE_090t3_objective"] = counter;
			cards["BE_090e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(6)) });

			// [BE_090] Kith'ix - Battlecry: If you've completed a Ritual this game, choose a Sinister Ritual to begin.
			cards["BE_090"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c[RitualsCompleted] == 0)
						return;
					Card[] rituals = { Cards.FromId("BE_090t1"), Cards.FromId("BE_090t2"), Cards.FromId("BE_090t3") };
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, rituals,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is IPlayable picked)
								Begin(g2, c2, (IPlayable)s2, picked.Card.Id + "_objective");
						}));
				})
			});

			// [BE_557] Setesh - Battlecry: Gain 20 Armor. In 2 turns, convert your Armor into a Golem with that many stats and Taunt.
			// Replays ec4429fe, f2f2df71: the Setesh Tracker (BE_557e2) counts the owner's turn starts and fires on the second,
			// the Steel Golem (BE_561t) takes the Armor of that moment; the count goes on after Setesh is gone.
			cards["BE_557"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					c.Hero.GainArmor((IPlayable)s, 20);
					Begin(g, c, (IPlayable)s, "BE_557e2");
				})
			});
			cards["BE_557e2"] = new CardDef(M81.Objective(TriggerType.TURN_START, (g, c, e) =>
			{
				if (e[GameTag.TAG_SCRIPT_DATA_NUM_1] > 1)
					return;
				int armor = c.Hero.Armor;
				c.Hero.Armor = 0;
				if (c.BoardZone.IsFull)
					return;
				var golem = (Minion)Entity.FromCard(c, Cards.FromId("BE_561t"), new EntityData
				{
					{ GameTag.ZONE, (int)Zone.PLAY },
					{ GameTag.DISPLAYED_CREATOR, Source(e).Id }
				});
				Generic.SummonBlock.Invoke(g, golem, -1, Source(e));
				if (golem.Zone?.Type != Zone.PLAY)
					return;
				golem.AttackDamage = armor;
				golem.Health = armor;
			}));
			cards["BE_561t"] = new CardDef();
		}
	}
}
