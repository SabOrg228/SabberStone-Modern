// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using C83 = SabberStoneCore.CardSets.Standard.LightOfTheNewMoonCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Effects that use the current game format to select random and Discover cards:
	/// the four Studies, Discovery of Magic, Shadowed Informant, Jailhouse Manastorm, Gorgonzormu,
	/// Cultivating Sprite and Ritual of the New Moon.
	/// </summary>
	internal static class NatureStudiesPoolsCardsGen
	{
		// CastRandomSpellTask caches its pool by delegate, so each level needs one stable delegate.
		private static readonly Func<Card, bool>[] SpellOfCost =
			Enumerable.Range(0, 31).Select(cost => (Func<Card, bool>)(card => card.Cost == cost && !card.IsQuest)).ToArray();

		private static void Studies(IDictionary<string, CardDef> cards, string id, Func<Card, bool> kind,
			TriggerType spent, SelfCondition spentBy)
		{
			cards[id] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(M63.Discover(kind), new AddEnchantmentTask(id + "e", EntityType.CONTROLLER))
			});
			cards[id + "e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = new SelfCondition(p => kind(p.Card)),
					RemoveTrigger = (spent, spentBy)
				}
			});
		}

		// Replays ,  (MEND_100t, VAC_955t) and  (CATA_614): the card changes
		// in MAIN_END of its owner's turns while it is in hand, including the turn it was created.
		private static Trigger AtOwnTurnEnd(Action<Game, IPlayable> change) => new Trigger(TriggerType.TURN_END)
		{
			TriggerActivation = TriggerActivation.HAND,
			SingleTask = new CustomTask((g, c, s, t, st) =>
			{
				if (!(s is IPlayable card) || card.Zone != c.HandZone || g.CurrentPlayer != c || card[C83.LastEndTurnTick] == g.Turn + 1) return;
				card[C83.LastEndTurnTick] = g.Turn + 1;
				change(g, card);
			})
		};

		private static ISimpleTask SummonRandom(int amount, Func<IEntity, int> cost) => new CustomTask((g, c, s, t, st) =>
		{
			int value = cost(s);
			for (int i = 0; i < amount; i++)
				M63.Summon(g, c, s, M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == value));
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// SCH_333 Nature Studies, SCH_233 Draconic Studies, SCH_158 Demonic Studies, SCH_270 Primordial Studies:
			// Discover a card of the kind. Your next one costs (1) less.
			Studies(cards, "SCH_333", card => card.Type == CardType.SPELL, TriggerType.CAST_SPELL, null);
			Studies(cards, "SCH_233", card => card.Type == CardType.MINION && card.IsRace(Race.DRAGON),
				TriggerType.PLAY_MINION, SelfCondition.IsRace(Race.DRAGON));
			Studies(cards, "SCH_158", card => card.Type == CardType.MINION && card.IsRace(Race.DEMON),
				TriggerType.PLAY_MINION, SelfCondition.IsRace(Race.DEMON));
			Studies(cards, "SCH_270", card => card.Type == CardType.MINION && card.SpellPower > 0,
				TriggerType.PLAY_MINION, new SelfCondition(p => p.Card.SpellPower > 0));

			// TTN_476 Discovery of Magic: Discover a spell from a spell school you haven't cast this game (from any class).
			cards["TTN_476"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int cast = c[C83.SpellSchoolsCast];
					M63.Discover(card =>
					{
						int school = card[GameTag.SPELL_SCHOOL];
						return card.Type == CardType.SPELL && school >= 1 && school <= 7 && (cast & (1 << school)) == 0;
					}, anyClass: true).Process(g, c, s, t, st);
				})
			});

			// CATA_614 Shadowed Informant: Battlecry: Discover a spell from your class. (Swaps class each turn!)
			// TAG_SCRIPT_DATA_NUM_1 is the shown class, 0 = the owner's class. The swap goes to another class.
			cards["CATA_614"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					CardClass shown = s[GameTag.TAG_SCRIPT_DATA_NUM_1] == 0 ? c.HeroClass : (CardClass)s[GameTag.TAG_SCRIPT_DATA_NUM_1];
					M63.Discover(card => card.Type == CardType.SPELL, only: shown).Process(g, c, s, t, st);
				}),
				Trigger = AtOwnTurnEnd((g, card) =>
				{
					CardClass shown = card[GameTag.TAG_SCRIPT_DATA_NUM_1] == 0 ? card.Controller.HeroClass : (CardClass)card[GameTag.TAG_SCRIPT_DATA_NUM_1];
					CardClass[] others = Cards.HeroClasses.Where(cls => cls != shown).ToArray();
					card[GameTag.TAG_SCRIPT_DATA_NUM_1] = (int)others[g.Random.Next(others.Length)];
					g.OnRandomHappened(true);
				})
			});

			// JAIL_122 Jailhouse Manastorm: Battlecry: After you cast a spell this game, summon a random minion of the same Cost.
			// replay: spells of cost 4, 3 and 1 summon minions of cost 4, 3 and 1.
			cards["JAIL_122"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("JAIL_122e5", EntityType.CONTROLLER) });
			cards["JAIL_122e5"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.SPELL_CAST_RESOLVED)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(g.CurrentEventData?.EventSource is Spell spell)) return;
						int cost = spell[C83.ManualSpellInProgress] != 0 ? spell.PlayedCost : spell.Cost;
						M63.Summon(g, c, s, M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == cost));
					})
				}
			});

			// VAC_955 Gorgonzormu: Battlecry: Get a 2-Cost Cheese that summons three 1-Cost minions. It upgrades each turn.
			cards["VAC_955"] = new CardDef(new Power { PowerTask = new AddCardTo("VAC_955t", EntityType.HAND) });
			cards["VAC_955t"] = new CardDef(new Power
			{
				PowerTask = SummonRandom(3, s => s[GameTag.TAG_SCRIPT_DATA_NUM_1]),
				Trigger = AtOwnTurnEnd((g, card) => card[GameTag.TAG_SCRIPT_DATA_NUM_1]++)
			});

			// MEND_100 Cultivating Sprite: Battlecry: Get a 3-Cost Bulb that casts three random 1-Cost spells. It upgrades each turn.
			cards["MEND_100"] = new CardDef(new Power { PowerTask = new AddCardTo("MEND_100t", EntityType.HAND) });
			cards["MEND_100t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int level = s[GameTag.TAG_SCRIPT_DATA_NUM_1];
					if (level < 0 || level >= SpellOfCost.Length) return;
					Func<Card, bool> pool = SpellOfCost[level];
					// CastRandomSpellTask rerolls until an implemented card: an empty level must not reach it.
					if (!Cards.FormatTypeCards(g.FormatType).Any(card => card.Type == CardType.SPELL && pool(card) && card.Implemented && !card.HideStat))
						return;
					for (int i = 0; i < 3; i++)
						new CastRandomSpellTask(pool).Process(g, c, s, null, st);
				}),
				Trigger = AtOwnTurnEnd((g, card) => card[GameTag.TAG_SCRIPT_DATA_NUM_1]++)
			});

			// EDR_461 Ritual of the New Moon: Summon two random 3-Cost minions. (Cast 3 spells to summon 6-Cost minions instead.)
			cards["EDR_461"] = new CardDef(new Power
			{
				PowerTask = SummonRandom(2, s => 3),
				Trigger = C83.UpgradeAfterSpells("EDR_461t")
			});
			cards["EDR_461t"] = new CardDef(new Power { PowerTask = SummonRandom(2, s => 6) });
		}
	}
}
