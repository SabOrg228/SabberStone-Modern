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
    /// <summary>
    /// effects for the deterministic simple-effect family:
    /// fixed single-target battlecries and plain minion stat modification.
    ///
    /// Every task below is a deterministic composition of existing engine tasks.
    /// No RandomTask / Discover / pool iteration / trigger-history dependency is
    /// used, and no new engine primitive is introduced. Legality of a chosen target
    /// is expressed with PlayReq entries (the same mechanism as the existing
    /// CombatKeywordContinuationCardsGen), so an illegal target is never offered.
    ///
    /// This file references only enchantment/token IDs that exist in the frozen
    /// HearthstoneJSON build-251952 snapshot. "this turn"/"at end of turn" roots
    /// (BT_142, SW_093, BT_720) have no confirmed native enchantment in that snapshot.
    /// </summary>
    internal static class SimpleEffectsCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ------------------------------------------------------------------
            // fixed-single-target-battlecry
            // ------------------------------------------------------------------

            // AV_138 Grimtotem Bounty Hunter:
            //   Battlecry: Destroy an enemy Legendary minion.
            cards["AV_138"] = Targeted(new Power
            {
                PowerTask = new DestroyTask(EntityType.TARGET)
            }, enemy: true, legendary: true);

            // EX1_198 / CORE_EX1_198 Natalie Seline:
            //   Battlecry: Destroy a minion and gain its Health.
            // The target's Health is read BEFORE destruction, so the heal amount is
            // the target's BaseHealth rather than any post-destruction state.
            Power stealHealth = new Power
            {
                PowerTask = ComplexTask.Create(
                    new GetGameTagTask(GameTag.HEALTH, EntityType.TARGET, 0, 0),
                    new DestroyTask(EntityType.TARGET),
                    new HealNumberTask(EntityType.HERO))
            };
            cards["EX1_198"] = Targeted(stealHealth);
            cards["CORE_EX1_198"] = Targeted(stealHealth);

            // BT_714 Frozen Shadoweaver:
            //   Battlecry: Freeze an enemy.
            cards["BT_714"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
            }, new Power
            {
                PowerTask = ComplexTask.Freeze(EntityType.TARGET)
            });

            // CATA_612 Frostbitten Imp:
            //   Battlecry: Freeze this.
            cards["CATA_612"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Freeze(EntityType.SOURCE)
            });

            // ------------------------------------------------------------------
            // minion-stat-modification
            // ------------------------------------------------------------------

            // DMF_091 Wriggling Horror / SW_054 Stormwind Guard:
            //   Battlecry: Give adjacent minions +1/+1.
            Power adjacentBuff = new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeAdjacentTask(EntityType.SOURCE),
                    new ApplyEffectTask(EntityType.STACK, Effects.AttackHealth_N(1)))
            };
            cards["DMF_091"] = new CardDef(adjacentBuff);
            cards["SW_054"] = new CardDef(adjacentBuff);

            // BAR_534 Pride's Fury: Give your minions +1/+3.
            cards["BAR_534"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS),
                    new ApplyEffectTask(EntityType.STACK, Effects.Attack_N(1), Effects.Health_N(3)))
            });

            // EX1_194 Power Infusion: Give a minion +2/+6.
            cards["EX1_194"] = Targeted(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.TARGET),
                    new ApplyEffectTask(EntityType.STACK, Effects.Attack_N(2), Effects.Health_N(6)))
            });
        }

        /// <summary>
        /// Target requirements for battlecries/spells that consume a chosen minion.
        /// REQ_TARGET_TO_PLAY keeps the card unplayable when no legal target exists,
        /// so the effect can never resolve against an empty board.
        /// </summary>
        private static CardDef Targeted(Power power, bool enemy = false, bool legendary = false)
        {
            var req = new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            };
            if (enemy) req[PlayReq.REQ_ENEMY_TARGET] = 0;
            if (legendary) req[PlayReq.REQ_LEGENDARY_TARGET] = 0;
            return new CardDef(req, power);
        }
    }
}