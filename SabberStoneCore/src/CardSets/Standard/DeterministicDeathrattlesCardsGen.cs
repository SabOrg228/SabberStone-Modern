// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class DeterministicDeathrattlesCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            cards["AV_211"] = new CardDef(new Power { DeathrattleTask = new SummonTask("AV_211t", SummonSide.DEATHRATTLE) });
            cards["AV_309"] = new CardDef(new Power { DeathrattleTask = new SummonTask("AV_309t", SummonSide.DEATHRATTLE) });
            cards["AV_337"] = new CardDef(new Power { DeathrattleTask = new SummonTask("AV_337t", 2, SummonSide.DEATHRATTLE) });
            cards["CORE_AV_337"] = new CardDef(new Power { DeathrattleTask = new SummonTask("AV_337t", 2, SummonSide.DEATHRATTLE) });
            cards["BAR_072"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BAR_072t", SummonSide.DEATHRATTLE) });
            cards["BAR_751"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BAR_751t", SummonSide.DEATHRATTLE) });
            cards["BT_008"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BT_008t", SummonSide.DEATHRATTLE) });
            cards["BT_155"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BT_155t", SummonSide.DEATHRATTLE) });
            cards["BT_304"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BT_304t", SummonSide.DEATHRATTLE) });
            cards["BT_703"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BT_703t", SummonSide.DEATHRATTLE) });
            cards["BT_726"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BT_726t", SummonSide.DEATHRATTLE) });
            cards["BT_728"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BT_728t", SummonSide.DEATHRATTLE) });
            cards["BT_761"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BT_761t", SummonSide.DEATHRATTLE) });
            cards["DMF_223"] = new CardDef(new Power { DeathrattleTask = new SummonTask("DMF_223t", 2, SummonSide.DEATHRATTLE) });
            cards["DMF_533"] = new CardDef(new Power { DeathrattleTask = new SummonTask("DMF_533t", 2, SummonSide.DEATHRATTLE) });
            cards["ETC_321"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BOT_270t", 3, SummonSide.DEATHRATTLE) });
            cards["ETC_526"] = new CardDef(new Power { DeathrattleTask = new SummonTask("ETC_526t", SummonSide.DEATHRATTLE) });
            cards["REV_012"] = new CardDef(new Power { DeathrattleTask = new SummonTask("REV_012t", SummonSide.DEATHRATTLE) });
            cards["REV_356"] = new CardDef(new Power { DeathrattleTask = new SummonTask("REV_350t", SummonSide.DEATHRATTLE) });
            cards["REV_375"] = new CardDef(new Power { DeathrattleTask = new SummonTask("REV_375t", SummonSide.DEATHRATTLE) });
            cards["RLK_070"] = new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_070t", SummonSide.DEATHRATTLE) });
            cards["RLK_833"] = new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_833t", SummonSide.DEATHRATTLE) });
            cards["SCH_147"] = new CardDef(new Power
            {
                DeathrattleTask = new SummonTask("SCH_147t", 2, SummonSide.DEATHRATTLE),
                Trigger = new Trigger(TriggerType.DISCARD)
                {
                    TriggerSource = TriggerSource.SELF,
                    TriggerActivation = TriggerActivation.HAND,
                    SingleTask = new SummonTask("SCH_147t", 2, SummonSide.DEATHRATTLE)
                }
            });
            cards["SCH_340"] = new CardDef(new Power { DeathrattleTask = new SummonTask("SCH_340t", SummonSide.DEATHRATTLE) });
            cards["SW_455"] = new CardDef(new Power { DeathrattleTask = new SummonTask("SW_455t", 5, SummonSide.DEATHRATTLE) });
            cards["TLC_237"] = new CardDef(new Power { DeathrattleTask = new SummonTask("TLC_237t", 4, SummonSide.DEATHRATTLE) });
            cards["TOY_670"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BOT_270t", 2, SummonSide.DEATHRATTLE) });
            cards["TOY_908"] = new CardDef(new Power { DeathrattleTask = new SummonTask("GVG_110t", 2, SummonSide.DEATHRATTLE) });
            cards["TOY_914"] = new CardDef(new Power { DeathrattleTask = new SummonTask("TOY_914t", 2, SummonSide.DEATHRATTLE) });
            cards["VAC_514"] = new CardDef(new Power { DeathrattleTask = new SummonTask("VAC_514t", SummonSide.DEATHRATTLE) });
            cards["VAN_EX1_110"] = new CardDef(new Power { DeathrattleTask = new SummonTask("VAN_EX1_110t", SummonSide.DEATHRATTLE) });
            cards["WORK_018"] = new CardDef(new Power { DeathrattleTask = new SummonTask("WORK_018t", 2, SummonSide.DEATHRATTLE) });
            cards["YOG_403"] = new CardDef(new Power
            {
                PowerTask = new SummonTask("EX1_tk9", SummonSide.RIGHT),
                DeathrattleTask = new SummonTask("EX1_tk9", SummonSide.DEATHRATTLE)
            });
            cards["TSC_640"] = new CardDef(new Power
            {
                PowerTask = new SummonTask("TSC_638t", SummonSide.RIGHT),
                DeathrattleTask = new SummonTask("TSC_638t", SummonSide.DEATHRATTLE)
            });
            cards["TSC_638t"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.FRIENDLY_EVENT_SOURCE,
                    Condition = SelfCondition.IsCardId("TSC_638t"),
                    SingleTask = new AddEnchantmentTask("TSC_638e", EntityType.SOURCE)
                }
            });
            cards["TSC_638e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1))
            });
            cards["DINO_130"] = new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new SummonTask("DINO_130t", SummonSide.DEATHRATTLE),
                    new AddEnchantmentTask("DINO_130e", EntityType.MINIONS))
            });
            cards["DINO_130e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1))
            });

            cards["BAR_026"] = new CardDef(new Power { DeathrattleTask = new HealTask(4, EntityType.HERO) });
            cards["BAR_027"] = new CardDef(new Power { DeathrattleTask = new DamageTask(5, EntityType.HERO) });
            cards["BAR_310"] = new CardDef(new Power { DeathrattleTask = new HealTask(8, EntityType.FRIENDS) });
            cards["BAR_535"] = new CardDef(new Power { DeathrattleTask = new ArmorTask(5) });
            cards["CORE_BAR_310"] = new CardDef(new Power { DeathrattleTask = new HealTask(8, EntityType.FRIENDS) });
            cards["CORE_SW_068"] = new CardDef(new Power { DeathrattleTask = new ArmorTask(8) });
            cards["SW_068"] = new CardDef(new Power { DeathrattleTask = new ArmorTask(8) });
            cards["CORE_WC_701"] = new CardDef(new Power { DeathrattleTask = new DamageTask(1, EntityType.OP_MINIONS) });
            cards["WC_701"] = new CardDef(new Power { DeathrattleTask = new DamageTask(1, EntityType.OP_MINIONS) });
            cards["ETC_086"] = new CardDef(new Power { DeathrattleTask = new DamageTask(3, EntityType.OP_MINIONS) });
            cards["FIR_778"] = new CardDef(new Power { DeathrattleTask = new DamageTask(9, EntityType.OP_MINIONS) });
            cards["JAIL_007"] = new CardDef(new Power { DeathrattleTask = new DamageTask(2, EntityType.ENEMIES) });
            cards["LEG_CS3_013"] = new CardDef(new Power { DeathrattleTask = new DamageTask(3, EntityType.OP_HERO) });
            cards["NX2_024"] = new CardDef(new Power { DeathrattleTask = new DamageTask(4, EntityType.HERO) });
            cards["TOY_646"] = new CardDef(new Power { DeathrattleTask = new DamageTask(1, EntityType.ENEMIES) });
            cards["TSC_001"] = new CardDef(new Power { DeathrattleTask = new DamageTask(4, EntityType.OP_HERO) });
            cards["EDR_459"] = new CardDef(new Power
            {
                PowerTask = new DamageTask(3, EntityType.MINIONS_NOSOURCE),
                DeathrattleTask = new DamageTask(3, EntityType.OP_MINIONS)
            });

            cards["BT_407"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("BT_407t", EntityType.HAND) });
            cards["CORE_DRG_107"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("EX1_277", EntityType.HAND) });
            cards["CORE_DMF_067"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new DrawTask(), new DrawOpTask()),
                DeathrattleTask = ComplexTask.Create(new DrawTask(), new DrawOpTask())
            });
            cards["DMF_523"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("DMF_523t", EntityType.HAND, 2) });
            cards["JAIL_720"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("GAME_005", EntityType.HAND) });
            cards["REV_952"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("CS2_101t", EntityType.HAND, 2) });
            cards["RLK_542"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("RLK_843", EntityType.HAND, 2) });
            cards["SCH_707"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("SCH_707t", EntityType.HAND) });
            cards["SCH_708"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("SCH_708t", EntityType.HAND) });
            cards["SCH_709"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("SCH_709t", EntityType.HAND) });
            cards["SW_070"] = new CardDef(new Power
            {
                PowerTask = new AddCardTo("GAME_005", EntityType.HAND),
                DeathrattleTask = new AddCardTo("GAME_005", EntityType.OP_HAND)
            });
            cards["TSC_935"] = new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(new DrawOpTask(), new DrawOpTask())
            });
            cards["TSC_938"] = new CardDef(new Power { DeathrattleTask = new DrawTask() });
            cards["WON_013"] = new CardDef(new Power
            {
                PowerTask = new AddCardTo("WON_013t", EntityType.HAND, 2),
                DeathrattleTask = new AddCardTo("WON_013t", EntityType.HAND, 2)
            });
            cards["YOD_016"] = new CardDef(new Power { DeathrattleTask = new DrawTask() });
        }
    }
}
