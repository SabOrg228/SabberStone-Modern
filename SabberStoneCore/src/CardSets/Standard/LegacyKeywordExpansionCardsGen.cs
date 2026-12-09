// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    public static class LegacyKeywordExpansionCardsGen
    {
        public static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards.Add("CORE_ULD_723", new CardDef());
            cards.Add("DEEP_015", new CardDef(new Power
            {
                PowerTask = new MagneticTask()
            }));
            cards.Add("END_002", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Conditional(
                    new SelfCondition(p => p.Controller.Hero.Weapon == null),
                    new WeaponTask("CS2_082"),
                    new AddEnchantmentTask("END_002e", EntityType.WEAPON))
            }));
            // Give a minion +1/+2 and Rush (a hero target put Rush on the hero, Regression:, ).
            cards.Add("GDB_457", Targeted(new Power
            {
                PowerTask = new AddEnchantmentTask("GDB_457e1", EntityType.TARGET)
            }, minion: true));
            cards.Add("JAM_007", new CardDef());
            cards.Add("REV_930", new CardDef(new Power
            {
                Aura = new EnrageEffect(AuraType.SELF, "REV_930e")
            }));
            cards.Add("RLK_551", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new RandomTask(1, EntityType.ENEMIES),
                    new DamageTask(3, EntityType.STACK))
            }));
            cards.Add("RLK_554", new CardDef(new Power
            {
                DeathrattleTask = new SummonTask("RLK_554t", SummonSide.DEATHRATTLE)
            }));
            cards.Add("RLK_900", new CardDef(new Power
            {
                PowerTask = new DestroyTask(EntityType.SOURCE)
            }));
            cards.Add("TLC_101", new CardDef(new Power
            {
                Aura = new EnrageEffect(AuraType.SELF, "TLC_101e")
            }));
            cards.Add("TLC_443", new CardDef(new Power
            {
                DeathrattleTask = new SummonTask("TLC_443t", SummonSide.DEATHRATTLE)
            }));
            cards.Add("TTN_077", new CardDef(new Power
            {
                PowerTask = new MagneticTask(),
                Trigger = TriggerBuilder.Type(TriggerType.DEAL_DAMAGE)
                    .SetTask(ComplexTask.Freeze(EntityType.EVENT_TARGET))
                    .SetSource(TriggerSource.SELF)
            }));
            cards.Add("TTN_087", new CardDef(new Power
            {
                PowerTask = new MagneticTask()
            }));
            cards.Add("TTN_471", new CardDef(new Power
            {
                PowerTask = new MagneticTask(),
                Trigger = TriggerBuilder.Type(TriggerType.AFTER_ATTACK)
                    .SetTask(ComplexTask.Create(
                        new IncludeAdjacentTask(EntityType.EVENT_TARGET),
                        new GetGameTagTask(GameTag.ATK, EntityType.SOURCE),
                        new DamageNumberTask(EntityType.STACK)))
                    .SetCondition(SelfCondition.IsEventTargetIs(CardType.MINION))
                    .SetSource(TriggerSource.SELF)
            }));
            cards.Add("TTN_852", new CardDef(new Power
            {
                PowerTask = new MagneticTask(),
                Trigger = TriggerBuilder.Type(TriggerType.AFTER_ATTACK)
                    .SetTask(ComplexTask.BuffRandomMinion(EntityType.HAND, "TTN_852e2"))
                    .SetSource(TriggerSource.SELF)
            }));
            cards.Add("TTN_921", new CardDef(new Power
            {
                PowerTask = new MagneticTask(),
                Trigger = TriggerBuilder.Type(TriggerType.AFTER_ATTACK)
                    .SetTask(new AddCardTo("GAME_005", EntityType.HAND))
                    .SetSource(TriggerSource.SELF)
            }));
            cards.Add("TTN_923", new CardDef(new Power
            {
                PowerTask = new MagneticTask()
            }));
            cards.Add("WON_027", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS),
                    new FilterStackTask(SelfCondition.IsCardId("WON_027")),
                    new AdaptTask(EntityType.STACK))
            }));

            cards.Add("YOD_001", new CardDef(new[] { "YOD_001b", "YOD_001c" }, new Power()));
            cards["YOD_001ts"] = new CardDef(new[] { "YOD_001b", "YOD_001c" }, new Power());
            cards["YOD_001b"] = new CardDef(new Power { PowerTask = new DrawTask() });
            cards["YOD_001c"] = new CardDef(new Power { PowerTask = new SummonTask("YOD_001t") });
            cards["YOD_001t"] = new CardDef();

            cards.Add("YOD_005", Targeted(new Power
            {
                PowerTask = new AddEnchantmentTask("YOD_005e", EntityType.TARGET)
            }, minion: true, friendly: true, targetRace: Race.BEAST));
            cards["YOD_005e"] = new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("YOD_005e")
            });
            cards["YOD_005ts"] = new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("YOD_005e", EntityType.TARGET)
            });

            cards.Add("YOD_012", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new SummonTask(SummonSide.DEFAULT, Cards.FromId("CS2_101t"), addToStack: true, amount: 2),
                    new SetGameTagTask(GameTag.TAUNT, 1, EntityType.STACK))
            }));
            cards["YOD_012ts"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new SummonTask(SummonSide.DEFAULT, Cards.FromId("CS2_101t"), addToStack: true, amount: 2),
                    new SetGameTagTask(GameTag.TAUNT, 1, EntityType.STACK))
            });

            cards["GDB_457e1"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2), Effects.Rush)
            });
            cards["DEEP_015e"] = new CardDef(new Power
            {
                Enchant = MagneticEnchant(new Effect(GameTag.REBORN, EffectOperator.SET, 1))
            });
            cards["TTN_077e"] = new CardDef(new Power { Enchant = MagneticEnchant() });
            cards["TTN_087e"] = new CardDef(new Power
            {
                Enchant = MagneticEnchant(Effects.Rush)
            });
            cards["TTN_471e"] = new CardDef(new Power { Enchant = MagneticEnchant() });
            cards["TTN_852e"] = new CardDef(new Power { Enchant = MagneticEnchant() });
            cards["TTN_852e2"] = new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("TTN_852e2")
            });
            cards["TTN_921e"] = new CardDef(new Power { Enchant = MagneticEnchant() });
            cards["TTN_923e"] = new CardDef(new Power { Enchant = MagneticEnchant() });
            cards["END_002e"] = new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("END_002e")
            });
            cards["REV_930e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Charge)
            });
            cards["TLC_101e"] = new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("TLC_101e")
            });

        }

        private static Enchant MagneticEnchant(params IEffect[] additionalEffects)
        {
            var effects = new IEffect[additionalEffects.Length + 2];
            effects[0] = Effects.Attack_N(0);
            effects[1] = Effects.Health_N(0);
            for (int i = 0; i < additionalEffects.Length; i++)
                effects[i + 2] = additionalEffects[i];

            return new Enchant(effects) { UseScriptTag = true };
        }

        private static CardDef Targeted(Power power, bool minion = false, bool friendly = false, Race? targetRace = null)
        {
            var playReqs = new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 }
            };
            if (minion) playReqs.Add(PlayReq.REQ_MINION_TARGET, 0);
            if (friendly) playReqs.Add(PlayReq.REQ_FRIENDLY_TARGET, 0);
            if (targetRace.HasValue) playReqs.Add(PlayReq.REQ_TARGET_WITH_RACE, (int)targetRace.Value);
            return new CardDef(playReqs, power);
        }
    }
}
