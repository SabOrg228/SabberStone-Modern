// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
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
    public static class SpellburstGroupBCardsGen
    {
        private static Trigger Spellburst(ISimpleTask effect)
        {
            return new Trigger(TriggerType.AFTER_CAST)
            {
                TriggerSource = TriggerSource.FRIENDLY,
                RemoveAfterTriggered = true,
                SingleTask = ComplexTask.Create(
                    effect,
                    new SetGameTagTask(GameTag.SPELLBURST, 0, EntityType.SOURCE))
            };
        }

        public static void AddAll(IDictionary<string, CardDef> cards)
        {
            // GDB_226 Hostile Invader
            // Battlecry, Spellburst, and Deathrattle: Deal 2 damage to all other minions.
            cards.Add("GDB_226", new CardDef(new Power
            {
                PowerTask = new DamageTask(2, EntityType.ALLMINIONS_NOSOURCE),
                Trigger = Spellburst(new DamageTask(2, EntityType.ALLMINIONS_NOSOURCE)),
                DeathrattleTask = new DamageTask(2, EntityType.ALLMINIONS_NOSOURCE)
            }));

            // GDB_860 Starscale Constellar
            // Spellburst: Double this minion's Attack.
            cards.Add("GDB_860", new CardDef(new Power
            {
                Trigger = Spellburst(new CustomTask((g, c, s, t, stack) =>
                {
                    var m = (Minion)s;
                    m.AttackDamage *= 2;
                }))
            }));

            // GDB_134 Arkwing Pilot
            // At the end of your turn, deal 3 damage to a random enemy.
            // Spellburst: Summon an Arkwing Pilot ("GDB_134").
            cards.Add("GDB_134", new CardDef(new Power
            {
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.TURN_END)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 3)
                    },
                    Spellburst(new SummonTask("GDB_134"))
                )
            }));

            // GDB_322 Lightfused Manasaber
            // Spellburst: Gain Divine Shield.
            cards.Add("GDB_322", new CardDef(new Power
            {
                Trigger = Spellburst(new CustomTask((g, c, s, t, stack) =>
                {
                    ((Minion)s).HasDivineShield = true;
                }))
            }));

            // GDB_855 Star Grazer
            // Spellburst: Give your hero +8 Attack this turn and gain 8 Armor.
            cards.Add("GDB_855", new CardDef(new Power
            {
                Trigger = Spellburst(new CustomTask((g, c, s, t, stack) =>
                {
                    c.Hero.Armor += 8;
                    Effects.Attack_N(8).ApplyTo(c.Hero, true);
                }))
            }));
        }
    }
}
