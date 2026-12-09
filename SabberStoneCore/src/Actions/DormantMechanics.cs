// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Enchants;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.Actions
{
    public static class DormantMechanics
    {
        private const GameTag TurnsRemainingTag = GameTag.CUSTOMTEXT1;
        private const GameTag ProgressTag = GameTag.CUSTOMTEXT2;
        private const GameTag CapturedEntityTag = GameTag.CUSTOMTEXT3;

        private static readonly HashSet<string> StartingDormant = new HashSet<string>
        {
            "SW_077", "EDR_469", "MEND_040", "TOY_866", "TTN_840", "TSC_657",
            "BT_850", "TLC_253"
        };

        private static readonly HashSet<string> DormantTriggerCards = new HashSet<string>
        {
            "SW_077", "EDR_469", "MEND_040", "TOY_866", "TTN_840", "TSC_657",
            "EDR_979", "VAC_511", "GDB_842", "BT_850", "TLC_253", "RLK_604", "SW_323", "TIME_063", "GVG_035", "WON_011"
        };

        private static readonly HashSet<string> WildseedCards = new HashSet<string>
        {
            "REV_360t", "REV_360t1", "REV_360t2"
        };

        public static int StartingTurns(string cardId)
        {
            switch (cardId)
            {
                case "BT_004":
                case "BT_009":
                case "BT_121":
                case "BT_127":
                case "BT_156":
                case "BT_211":
                case "BT_258":
                case "BT_305":
                case "BT_934":
                case "TOY_400t4":
                case "CORE_BT_156":
                case "YOP_010":
                case "YOP_021":
                case "WON_146":
                case "WC_035":
                case "TOY_647":
                case "SCH_199t22":
                    return 2;
                case "TSC_007":
                case "TSC_013":
                case "TSC_647":
                    return 1;
                case "TIME_046":
                    return 3;
                case "WW_375":
                    return 6;
                case "EDR_979":
                case "VAC_511":
                    return 2;
                case "GDB_842":
                case "TIME_063":
                    return 5;
                case "REV_360t":
                    return 1;
                case "REV_360t1":
                    return 2;
                case "REV_360t2":
                    return 3;
                case "EDR_840t":
                    return 2;
                case "EDR_840t1":
                    return 1;
                case "EDR_840t2":
                    return 3;
                case "EDR_416t":
                    return 2;
                default:
                    return 0;
            }
        }

        internal static bool StartsDormant(string cardId)
        {
            return StartingDormant.Contains(cardId) || StartingTurns(cardId) > 0;
        }

        internal static bool HasDormantOnlyTrigger(string cardId)
        {
            return DormantTriggerCards.Contains(cardId) ||
                   cardId == "WC_035" || cardId == "TOY_647";
        }

        internal static void OnBoardAdded(Minion minion)
        {
            if (minion[GameTag.DORMANT] > 0)
                return;

            int turns = StartingTurns(minion.Card.Id);
            if (!StartsDormant(minion.Card.Id) || minion.Untouchable)
                return;

            minion[GameTag.DORMANT] = 1;
            minion[TurnsRemainingTag] = turns;
            minion[ProgressTag] = 0;
        }

        internal static void ActivateDormantTrigger(Minion minion)
        {
            if (!minion.Untouchable || minion.IsSilenced ||
                (!DormantTriggerCards.Contains(minion.Card.Id) &&
                 minion.Card.Id != "WC_035" && minion.Card.Id != "TOY_647"))
                return;

            if (minion.ActivatedTrigger == null)
                minion.Power?.Trigger?.Activate(minion);
        }

        internal static void OnAwakened(Minion minion)
        {
            if (minion.Card.Id == "WC_035" || minion.Card.Id == "TOY_647" ||
                DormantTriggerCards.Contains(minion.Card.Id))
                minion.ActivatedTrigger?.Remove();

            if (minion.IsSilenced)
                return;

            // These awaken effects are tied to the dormant token itself.  They
            // must resolve after the board's dormant flag is cleared, before the
            // next turn-start trigger can observe the awakened minion.
            if (minion.Card.Id == "REV_360t2")
                new WeaponTask("REV_360t4").Process(minion.Game, minion.Controller, minion, null);
            else if (minion.Card.Id == "EDR_840t")
                Effects.Attack_N(3).ApplyTo(minion.Controller.Hero, true);
            else if (minion.Card.Id == "SCH_199t22")
                CardSets.Standard.TransferStudentCardsGen.Awaken(minion);
            else if (minion.Card.Id == "SW_079")
                CardSets.Standard.StormwindSpecialCardsGen.DungarAwakened(minion);
        }

        public static void PutToSleep(Minion minion, int turns)
        {
            if (minion == null)
                return;
            if (turns <= 0)
                throw new ArgumentOutOfRangeException(nameof(turns));
            if (minion[GameTag.DORMANT] > 0 || minion.Card.Untouchable)
                return;

            minion[GameTag.DORMANT] = 1;
            minion[TurnsRemainingTag] = turns;
            minion[ProgressTag] = 0;
            if (minion.Zone is BoardZone board)
                board.OnDormantChanged(minion, true);
        }

        internal static void Awaken(Minion minion)
        {
            if (minion == null || minion[GameTag.DORMANT] <= 0)
                return;

            minion[GameTag.DORMANT] = 0;
            minion[TurnsRemainingTag] = 0;
            minion[ProgressTag] = 0;
            if (minion.Zone is BoardZone board)
                board.OnDormantChanged(minion, false);
        }

        internal static bool TryConvertDeathToDormant(Minion minion)
        {
            if (minion == null || minion.Zone == null ||
                !(minion.Zone is BoardZone) || minion.IsSilenced ||
                (minion.Card.Id != "RLK_604" && minion.Card.Id != "SW_323" &&
                 minion.Card.Id != "GVG_035" && minion.Card.Id != "WON_011"))
                return false;

            // A duplicated death entry can reach this hook twice.  The first
            // pass already kept the body on board and made it dormant; do not
            // apply the board transition a second time, but a splash hit that
            // marked the dormant body dead must not leave a dead minion on
            // The board (Regression: ).
            if (minion[GameTag.DORMANT] > 0)
            {
                minion.ToBeDestroyed = false;
                return true;
            }

            // Game.GraveYard invokes this after the death trigger has been
            // created.  The body remains in the board zone, but its death has
            // already contributed to the ordinary death/corpse counters.
            // Death removes enchantments before the dormant body can revive.
            // A lethal Health reduction must not enqueue a second death.
            minion.Reset();
            minion.ToBeDestroyed = false;
            minion.Damage = 0;
            minion[GameTag.DORMANT] = 1;
            minion[TurnsRemainingTag] = -1;
            minion[ProgressTag] = 0;
            ((BoardZone)minion.Zone).OnDormantChanged(minion, true);
            return true;
        }

        internal static void AdvanceCounter(Minion minion, int threshold, int amount = 1)
        {
            if (minion == null || !minion.Untouchable || threshold <= 0)
                return;

            int progress = Math.Max(0, minion[ProgressTag]) + amount;
            minion[ProgressTag] = progress;
            if (progress >= threshold)
                Awaken(minion);
        }

        internal static void HastenWildseeds(Controller owner)
        {
            foreach (Minion seed in owner.BoardZone.GetAllIncludingDormant().ToArray())
            {
                if (!seed.Untouchable || !WildseedCards.Contains(seed.Card.Id))
                    continue;

                int turns = seed[TurnsRemainingTag];
                if (turns <= 1)
                    Awaken(seed);
                else
                    seed[TurnsRemainingTag] = turns - 1;
            }
        }

        internal static void Hasten(Minion minion)
        {
            if (minion == null || !minion.Untouchable || minion[TurnsRemainingTag] <= 0)
                return;
            if (--minion[TurnsRemainingTag] == 0)
                Awaken(minion);
        }

        internal static void SetCapturedEntity(Minion minion, IPlayable target)
        {
            if (minion != null)
                minion[CapturedEntityTag] = target?.Id ?? 0;
        }

        internal static IPlayable GetCapturedEntity(Minion minion)
        {
            if (minion == null || minion[CapturedEntityTag] <= 0)
                return null;
            return minion.Game.IdEntityDic.TryGetValue(minion[CapturedEntityTag], out IPlayable entity)
                ? entity
                : null;
        }

        internal static void OnTurnStart(Game game, Controller owner)
        {
            foreach (Minion minion in owner.BoardZone.GetAllIncludingDormant().ToArray())
            {
                if (!minion.Untouchable)
                    continue;

                int turns = minion[TurnsRemainingTag];
                if (turns <= 0)
                    continue;

                turns--;
                minion[TurnsRemainingTag] = turns;
                if (turns == 0)
                {
                    Awaken(minion);
                }
            }
        }

        internal static void OnBoardRemoved(Minion minion)
        {
            minion[GameTag.DORMANT] = 0;
            minion[TurnsRemainingTag] = 0;
            minion[ProgressTag] = 0;
        }

        internal static void Suspend(Minion minion)
        {
            minion.OngoingEffect?.Remove();
            minion.ActivatedTrigger?.Remove();
        }
    }
}
