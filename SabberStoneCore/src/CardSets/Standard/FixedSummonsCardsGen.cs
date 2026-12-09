// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class FixedSummonsCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            cards["BAR_060"] = new CardDef(new Power { PowerTask = new SummonTask("BAR_060t", SummonSide.RIGHT) });
            cards["BAR_327"] = new CardDef(new Power { PowerTask = new SummonTask("BAR_327t", 2, SummonSide.SPELL) });
            cards["BAR_533"] = new CardDef(new Power { PowerTask = new SummonTask("BAR_533t", 2, SummonSide.SPELL) });
            cards["BT_024"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new HealTask(8, EntityType.HERO),
                    new SummonTask("BT_024t", SummonSide.SPELL))
            });
            cards["BT_036"] = new CardDef(new Power { PowerTask = new SummonTask("BT_036t", 3, SummonSide.SPELL) });
            cards["BT_159"] = new CardDef(new Power { PowerTask = new SummonOpTask("BT_159t", 3) });
            cards["BT_173"] = new CardDef(new Power { PowerTask = new SummonTask("BT_036t", 6, SummonSide.SPELL) });
            cards["DRG_312"] = new CardDef(new Power { PowerTask = new SummonTask("EX1_tk9", SummonSide.RIGHT) });
            cards["BT_922"] = new CardDef(new Power
            {
                PowerTask = new SummonTask("BT_922t", 2, SummonSide.SPELL)
            });
            cards["DMF_238"] = new CardDef(new Power
            {
                PowerTask = new SummonTask("DMF_238t", SummonSide.SPELL)
            });
            cards["EDR_492"] = new CardDef(new Power { PowerTask = new SummonTask("EDR_492t", 3, SummonSide.RIGHT) });
            cards["REV_307"] = Targeted(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(2, EntityType.TARGET, true),
                    new SummonTask("EX1_tk9", SummonSide.SPELL))
            });
            cards["REV_505"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new SummonTask("REV_845", 2, SummonSide.SPELL),
                    new ArmorTask(4))
            });
            cards["REV_845"] = new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new RandomTask(1, EntityType.ENEMIES),
                    new DamageTask(2, EntityType.STACK))
            });
            cards["REV_936"] = new CardDef(new Power { PowerTask = new SummonTask("REV_936t", SummonSide.RIGHT) });
            cards["SW_076"] = new CardDef(new Power { PowerTask = new SummonTask("SW_076t", 2, SummonSide.RIGHT) });
            cards["SW_088"] = Targeted(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new SummonTask("CS2_065", 2, SummonSide.SPELL))
            });
            cards["CORE_SW_088"] = Targeted(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new SummonTask("CS2_065", 2, SummonSide.SPELL))
            });
            cards["TSC_076"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new SummonTask("TSC_076t3", SummonSide.SPELL),
                    new SummonTask("TSC_076t2", SummonSide.SPELL),
                    new SummonTask("TSC_076t", SummonSide.SPELL))
            });
            cards["CORE_TSC_076"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new SummonTask("TSC_076t3", SummonSide.SPELL),
                    new SummonTask("TSC_076t2", SummonSide.SPELL),
                    new SummonTask("TSC_076t", SummonSide.SPELL))
            });
            cards["TSC_932"] = Targeted(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new SummonTask("TSC_932t", SummonSide.SPELL))
            });
            cards["TSC_941"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ArmorTask(3),
                    new SummonTask("TSC_941t", SummonSide.SPELL))
            });
            cards["VAC_305"] = new CardDef(new Power { PowerTask = new SummonTask("VAC_305t", 2, SummonSide.SPELL) });
            cards["VAC_305t"] = new CardDef(new Power { DeathrattleTask = new ArmorTask(4) });
            cards["WW_806"] = new CardDef(new Power { PowerTask = new SummonTask("WW_806t", 2, SummonSide.SPELL) });
            cards["WW_090"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(6, EntityType.ALLMINIONS, true),
                    new SummonTask("WW_090t", SummonSide.SPELL))
            });
            cards["YOD_029"] = new CardDef(new Power { PowerTask = new SummonTask("YOD_029t", 2, SummonSide.RIGHT) });
            cards["YOP_026"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new SummonTask("EX1_tk9", 2, SummonSide.SPELL),
                    new AddEnchantmentTask("YOP_026e", EntityType.MINIONS))
            });
            cards["YOP_026e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1))
            });
        }

        private static CardDef Targeted(Power power)
        {
            return new CardDef(
                new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } },
                power);
        }
    }
}
