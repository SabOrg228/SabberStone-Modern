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
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;
using M70 = SabberStoneCore.CardSets.Standard.CounterAndCopyMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>counters and triggers of Escape from Violet Hold.</summary>
	internal static class EscapefromVioletHoldCountersCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [JAIL_029] Rioter - After a friendly minion survives damage, give it +1 Attack.
			cards["JAIL_029"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion damaged && damaged.Controller == c && M85.Alive(damaged))
							M74.Enchant(g, s, damaged, "JAIL_029e");
					})
				}
			});
			cards["JAIL_029e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [JAIL_974] Captured Archmage - Deathrattle: If you had 4 other Captured Archmages die this game, cast Fireball at a random enemy.
			cards["JAIL_974"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					int previous = c[M85.ArchmageDeaths];
					c[M85.ArchmageDeaths] = previous + 1;
					if (previous >= 4)
						M69.Recast(g, c, s, Cards.FromId("CS2_029"), true);
				})
			});

			// [JAIL_880] Black Market Overseer - Whenever you play a Deathrattle minion, give it Rush.
			cards["JAIL_880"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new Conditions.SelfCondition(p => p.Card.Deathrattle),
					SingleTask = new AddEnchantmentTask("JAIL_880e", EntityType.TARGET)
				}
			});
			cards["JAIL_880e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Rush) });

			// [JAIL_445] Bone Flurry - Deal 3 damage randomly split among enemies. If a friendly minion died this turn, deal 3 more.
			cards["JAIL_445"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int sets = c.NumFriendlyMinionsThatDiedThisTurn > 0 ? 2 : 1;
					for (int i = 0; i < sets; i++)
						new EnqueueTask(Generic.SpellDamageAmount((Spell)s, 3), ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1))
							.Process(g, c, s, t, st);
				})
			});

			// [JAIL_434] Enthralled Shade - Deathrattle: Reduce the Cost of cards in your hand that were copied from your opponent by (1).
			cards["JAIL_434"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.HandZone.Where(p => M70.IsCopiedFromOpponent(p)).ToList())
						M85.ReduceCost(g, s, p, 1);
				})
			});
		}
	}
}
