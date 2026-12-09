// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class RamTamerCardsGen
    {
        private static bool HasOtherMinion(Controller controller, IEntity source)
            => controller.BoardZone.GetAll().Any(minion => minion != source && minion.Card.Type == CardType.MINION);

        private static ISimpleTask If(SelfCondition condition, ISimpleTask effect)
            => ComplexTask.Create(new ConditionTask(EntityType.SOURCE, condition), new FlagTask(true, effect));

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            var hasSecret = new SelfCondition(owner => owner.Controller.SecretZone.SecretCount > 0);
            var summonCopy = new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT);
            var alone = new SelfCondition(owner => !HasOtherMinion(owner.Controller, owner));

            cards["AV_335"] = new CardDef(new Power
            {
                PowerTask = If(hasSecret, new AddEnchantmentTask("AV_335e", EntityType.SOURCE))
            });
            cards["AV_335e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1), Effects.StealthEff)
            });

            cards["BAR_062"] = new CardDef(new Power
            {
                PowerTask = If(new SelfCondition(owner => owner.Controller.BoardZone.GetAll()
                    .Any(minion => minion != owner && minion.IsRace(Race.MURLOC))),
                    new AddEnchantmentTask("BAR_062e", EntityType.SOURCE))
            });
            cards["BAR_062e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

            cards["BT_488"] = new CardDef(new Dictionary<PlayReq, int>
            {
                [PlayReq.REQ_TARGET_TO_PLAY] = 0,
                [PlayReq.REQ_FRIENDLY_TARGET] = 0,
                [PlayReq.REQ_MINION_TARGET] = 0,
                [PlayReq.REQ_TARGET_WITH_RACE] = (int)Race.DEMON
            }, new Power { PowerTask = new SummonCopyTask(EntityType.TARGET) });

            cards["BT_720"] = new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BT_720e", EntityType.SOURCE)
            });
            cards["BT_720e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(4)) { IsOneTurnEffect = true }
            });

            cards["CATA_613"] = new CardDef(new Power { Aura = new AdaptiveEffect(alone, GameTag.IMMUNE) });

            cards["DMF_116"] = new CardDef(new Dictionary<PlayReq, int>
            {
                [PlayReq.REQ_TARGET_IF_AVAILABLE] = 0,
                [PlayReq.REQ_MINION_TARGET] = 0
            }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new TransformCopyTask(addToStack: true),
                    new AddEnchantmentTask("DMF_116e", EntityType.STACK),
                    new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (stack.Playables.FirstOrDefault() is Minion copy)
                            copy.Damage = 0;
                    }),
                    new SilenceTask(EntityType.TARGET))
            });
            cards["DMF_116e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(4)) });

            cards["ETC_101"] = new CardDef(new Dictionary<PlayReq, int>
            {
                [PlayReq.REQ_TARGET_IF_AVAILABLE] = 0
            }, new Power { PowerTask = If(alone, new DamageTask(2, EntityType.TARGET)) })
            {
                TargetingAvailability = (controller, card) => !HasOtherMinion(controller, null)
            };

            cards["REV_900"] = new CardDef(new Power { PowerTask = If(hasSecret, summonCopy) });

            cards["RLK_122"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    Card[] pool = Pools.FormatPool(game)
                        .Where(card => card.Type == CardType.MINION && card.IsRace(Race.UNDEAD)).ToArray();
                    if (pool.Length == 0)
                        return;
                    int slots = Game.MAX_MINIONS_ON_BOARD - controller.BoardZone.Count;
                    game.OnRandomHappened(pool.Length > 1 && slots > 0);
                    for (int i = 0; i < slots && !controller.BoardZone.IsFull; i++)
                        Pools.Summon(game, controller, source, pool[game.Random.Next(pool.Length)]);
                })
            });

            cards["SCH_530"] = new CardDef(new Power
            {
                PowerTask = If(new SelfCondition(owner => owner.Controller.CurrentSpellPower > 0), summonCopy)
            });

            cards["TSC_067"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    Card[] colossals = EmeraldDreamMechanics.DiscoverChoices(game, controller,
                        card => card.Type == CardType.MINION && card.ColossalAppendages.Count != 0, anyClass: true);
                    foreach (Card colossal in colossals)
                    {
                        if (controller.DeckZone.IsFull)
                            break;
                        Entity.FromCard(controller, colossal, null, controller.DeckZone, -1, 0, source);
                    }
                })
            });

            cards["WC_015"] = new CardDef(new Power { Aura = new AdaptiveEffect(alone, GameTag.POISONOUS) });
            cards["WON_052"] = new CardDef(new Power
            {
                PowerTask = If(new SelfCondition(owner => owner is Minion minion && minion.AttackDamage >= 5), summonCopy)
            });
        }
    }
}
