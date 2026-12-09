// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// draw / shuffle / self-damage family (Mass Production, Backfire, Elementium Geode, Garrote,
	/// the Shreds of Time, Patches the Pilot, Rotten Apple, Gear Shift). Casts When Drawn tokens use TopdeckTask.
	/// </summary>
	internal static class DrawCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [MIS_707] Mass Production - Draw 2 cards. Deal $3 damage to your hero. Shuffle 2 copies of this into your deck.
			cards["MIS_707"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DrawTask(2),
					new DamageTask(3, EntityType.HERO, true),
					new AddCardTo("MIS_707", EntityType.DECK, 2))
			});

			// [YOP_033] Backfire - Draw 3 cards. Deal $3 damage to your hero.
			cards["YOP_033"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new DrawTask(3), new DamageTask(3, EntityType.HERO, true))
			});

			// [DEEP_030] Elementium Geode - Battlecry and Deathrattle: Draw a card. Deal 2 damage to your hero.
			cards["DEEP_030"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new DrawTask(1), new DamageTask(2, EntityType.HERO)),
				DeathrattleTask = ComplexTask.Create(new DrawTask(1), new DamageTask(2, EntityType.HERO))
			});

			// [SW_311] Garrote - Deal $2 damage to the enemy hero. Shuffle 3 Bleeds into your deck that deal $2 more when drawn.
			cards["SW_311"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.OP_HERO, true),
					new AddCardTo("SW_311t", EntityType.DECK, 3))
			});
			// [SW_311t] Bleed - Casts When Drawn: Deal $2 damage to the enemy hero.
			cards["SW_311t"] = new CardDef(new Power
			{
				TopdeckTask = new DamageTask(2, EntityType.OP_HERO, true),
				PowerTask = new DamageTask(2, EntityType.OP_HERO, true)
			});

			// [TIME_026] Entropic Continuity - Give your minions +1/+1. Shuffle 2 Shreds of Time into your deck.
			cards["TIME_026"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("TIME_026e", EntityType.MINIONS),
					new AddCardTo("TIME_025t", EntityType.DECK, 2))
			});
			cards["TIME_026e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
			// [TIME_025t] Shred of Time - Casts When Drawn: Deal $3 damage to your hero.
			cards["TIME_025t"] = new CardDef(new Power
			{
				TopdeckTask = new DamageTask(3, EntityType.HERO, true),
				PowerTask = new DamageTask(3, EntityType.HERO, true)
			});

			// [TIME_027] Tachyon Barrage - Deal $6 damage split among all enemies (Spell Damage does not apply).
			// Shuffle 2 Shreds of Time into your deck.
			cards["TIME_027"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new EnqueueTask(6, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)),
					new AddCardTo("TIME_025t", EntityType.DECK, 2))
			});

			// [VAC_940] Party Fiend - Battlecry: Summon two 1/1 Felbeasts. Deal 3 damage to your hero.
			cards["VAC_940"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new SummonTask("VAC_940t", 2, SummonSide.RIGHT),
					new DamageTask(3, EntityType.HERO))
			});
			cards["VAC_940t"] = new CardDef();

			// [VAC_933] Patches the Pilot - Battlecry: Shuffle six Parachutes into your deck.
			cards["VAC_933"] = new CardDef(new Power { PowerTask = new AddCardTo("VAC_933t", EntityType.DECK, 6) });
			// [VAC_933t] Parachute - Casts When Drawn: Summon a 1/1 Pirate with Charge.
			cards["VAC_926t"] = new CardDef();
			cards["VAC_933t"] = new CardDef(new Power
			{
				TopdeckTask = new SummonTask("VAC_926t"),
				PowerTask = new SummonTask("VAC_926t")
			});

			// [EDR_482] Rotten Apple - Restore 12 Health to your hero. For the next 2 turns, deal $3 damage to your hero.
			// "The next 2 turns" starts with the end of the current turn (replays: damage at the end of the turn the
			// card was played and at the end of the next own turn). A counter on the enchantment ends it.
			cards["EDR_482"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new HealTask(12, EntityType.HERO),
					new AddEnchantmentTask("EDR_482e", EntityType.HERO))
			});
			cards["EDR_482e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					RemoveAfterTriggered = false,
					SingleTask = ComplexTask.Create(
						new DamageTask(3, EntityType.HERO),
						new CustomTask((g, c, s, t, st) =>
						{
							if (!(s is Enchantment fracture)) return;
							fracture[GameTag.TAG_SCRIPT_DATA_NUM_1]++;
							if (fracture[GameTag.TAG_SCRIPT_DATA_NUM_1] >= 2)
								fracture.Remove();
						}))
				}
			});

			// [TTN_922] Gear Shift - Shuffle the two left-most cards in your hand into your deck. Draw 3 cards.
			cards["TTN_922"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new IncludeTask(EntityType.HAND),
					new FuncPlayablesTask(list => list.Take(2).ToList()),
					new MoveToDeck(EntityType.STACK),
					new DrawTask(3))
			});
		}
	}
}
