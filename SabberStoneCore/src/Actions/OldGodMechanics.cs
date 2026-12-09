// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.CardSets.Standard;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCore.Actions
{
    /// <summary>Shared public action seam for Old Gods.</summary>
    public static class OldGodMechanics
    {
        // Card set-local counters; parent integration updates these at summon/payment time.
        public const GameTag NzothDeathrattleSummons = (GameTag)90540;
        public const GameTag YshaarjManaOnMinions = (GameTag)90541;
        // Per-instance markers used by the parent attack/cleanup integration.
        public const GameTag EnteredPlayTurn = (GameTag)90542;
        public const GameTag UsedAbilityTurn = (GameTag)90543;
        public const GameTag OldGodAbilityTurn = UsedAbilityTurn;
        public const GameTag YoggBattlecryUsed = (GameTag)90544;
        public const GameTag YoggAutoplayPending = (GameTag)90545;
        public const GameTag YoggAutoplayRunning = (GameTag)90546;
        public const GameTag CthunAbility1Used = (GameTag)4527;
        public const GameTag CthunAbility2Used = (GameTag)4760;
        public const GameTag CthunAbility3Used = (GameTag)4769;
        public const GameTag CthunAbility4Used = (GameTag)4770;

        public static bool IsOldGod(Minion minion) =>
            minion != null && !minion.IsSilenced && minion.Card[GameTag.OLD_GOD] > 0;

        public static bool HasAbilities(Minion minion) => IsOldGod(minion) &&
            Enumerable.Range(1, 4).Any(ability => minion[UsedTag(ability)] == 0) &&
            OldGodCardsGen.AbilityIds(minion.Card.Id) != null;

        /// <summary>Extra action exposed to TitanMechanics' shared attack gate.</summary>
        public static int BonusActions(ICharacter character)
        {
            if (!(character is Minion minion) || !IsOldGod(minion)) return 0;
            return HasAbilities(minion) || minion[OldGodAbilityTurn] == minion.Game.Turn ? 1 : 0;
        }

        /// <summary>Effective allowance after the shared Titan/attack calculation.</summary>
        public static int ActionAllowance(ICharacter character) =>
            character == null ? 0 : TitanMechanics.AttackAllowance(character);

        public static void OnBoardAdded(Minion minion)
        {
            if (!IsOldGod(minion)) return;
            // The parent BoardZone hook calls this after native summon exhaustion.
            minion[EnteredPlayTurn] = minion.Game.Turn;
            // This marker is turn-local action state. Fresh copies must not
            // inherit the source's extra-action allowance; native used-ability
            // tags intentionally remain copied as the per-instance once-each
            // state.
            minion[OldGodAbilityTurn] = 0;
            minion.IsExhausted = false;
            minion.NumAttacksThisTurn = 0;
        }

        public static bool CanUse(Controller controller, Minion source, int ability,
            ICharacter target = null)
        {
            if (!Ready(controller, source) || ability < 1 || ability > 4 ||
                source[UsedTag(ability)] != 0) return false;
            return ValidTarget(controller, source, ability, target);
        }

        public static void AddOptions(Controller controller, List<PlayerTask> options)
        {
            if (controller == null || options == null) return;
            foreach (Minion source in controller.BoardZone.GetAll())
            {
                if (!Ready(controller, source)) continue;
                for (int ability = 1; ability <= 4; ability++)
                {
                    if (!RequiresTarget(source, ability))
                    {
                        if (CanUse(controller, source, ability))
                            options.Add(OldGodAbilityTask.Any(controller, source, ability));
                        continue;
                    }

                    IEnumerable<ICharacter> targets = controller.BoardZone.GetAll()
                        .Concat(controller.Opponent.BoardZone.GetAll()).Cast<ICharacter>()
                        .Concat(new[] { controller.Hero, controller.Opponent.Hero });
                    foreach (ICharacter target in targets)
                        if (CanUse(controller, source, ability, target))
                            options.Add(OldGodAbilityTask.Any(controller, source, ability, target));
                }
            }
        }

        public static bool Use(Controller controller, Minion source, int ability,
            ICharacter target = null)
        {
            if (!CanUse(controller, source, ability, target)) return false;

            source[UsedTag(ability)] = 1;
            if (source.Card.Id == "BE_013")
                source.Controller[CthunUsedTag(ability)] = 1;
            source[OldGodAbilityTurn] = source.Game.Turn;
            source.NumAttacksThisTurn++;
            source.IsExhausted = source.NumAttacksThisTurn >= ActionAllowance(source);
            controller.NumOptionsPlayedThisTurn++;

            Game game = controller.Game;
            EventMetaData saved = game.CurrentEventData;
            game.CurrentEventData = new EventMetaData(source, target);
            game.TaskQueue.StartEvent();
            try
            {
                OldGodCardsGen.UseAbility(source, ability, target);
                game.ProcessTasks();
                game.DeathProcessingAndAuraUpdate();
            }
            finally
            {
                game.TaskQueue.EndEvent();
                game.CurrentEventData = saved;
            }
            return true;
        }

        /// <summary>Called after a minion is actually on board.</summary>
        public static void OnSummoned(Minion minion)
        {
            if (minion == null || minion.Card.Type != CardType.MINION || !minion.HasDeathrattle)
                return;
            minion.Controller[NzothDeathrattleSummons]++;
        }

        /// <summary>Called with actual mana paid for a card.</summary>
        public static void OnManaPaid(Controller controller, IPlayable source, int actualManaPaid)
        {
            if (controller == null || source == null || actualManaPaid <= 0 ||
                source.Card.Type != CardType.MINION) return;
            controller[YshaarjManaOnMinions] += actualManaPaid;
        }

        private static bool Ready(Controller controller, Minion source) =>
            controller != null && source != null && controller.Game.CurrentPlayer == controller &&
            controller.Game.Step == Step.MAIN_ACTION && controller.Game.State == State.RUNNING &&
            controller.Choice == null && source.Controller == controller &&
            source.Zone == controller.BoardZone && source.Card.Implemented && HasAbilities(source) &&
            !source.IsDead && !source.ToBeDestroyed && !source.Untouchable && !source.IsFrozen &&
            !source.CantAttack && !source.IsExhausted && source.NumAttacksThisTurn < ActionAllowance(source);

        private static bool RequiresTarget(Minion source, int ability) =>
            source.Card.Id == "BE_009" && ability == 2 ||
            source.Card.Id == "BE_013" && ability == 3 ||
            source.Card.Id == "BE_017" && (ability == 2 || ability == 4);

        private static bool ValidTarget(Controller controller, Minion source, int ability,
            ICharacter target)
        {
            if (!RequiresTarget(source, ability)) return target == null;

            if (target == null || target.Game != controller.Game || target.IsDead ||
                target.ToBeDestroyed || target.Card.Untouchable ||
                target.IsImmune && target.Controller != controller) return false;

            if (target is Hero)
                return source.Card.Id == "BE_009" && ability == 2;
            if (!(target is Minion minion) || minion.Zone != minion.Controller.BoardZone ||
                minion.Untouchable)
                return false;
            if (source.Card.Id == "BE_009" && ability == 2)
                return minion.Controller == controller || !minion.HasStealth;

            if (source.Card.Id == "BE_013" && ability == 3)
                return minion.Controller == controller.Opponent && !minion.HasStealth && !minion.IsImmune;
            if (source.Card.Id == "BE_017" && ability == 2)
                return minion.Controller == controller && minion != source &&
                    minion.HasDeathrattle;
            return minion.Controller == controller && minion != source;
        }

        private static GameTag UsedTag(int ability) => ability switch
        {
            1 => GameTag.ACTIVATABLE_MINION_ABILITY_USED_1,
            2 => GameTag.ACTIVATABLE_MINION_ABILITY_USED_2,
            3 => GameTag.ACTIVATABLE_MINION_ABILITY_USED_3,
            4 => GameTag.ACTIVATABLE_MINION_ABILITY_USED_4,
            _ => GameTag.ACTIVATABLE_MINION_ABILITY_USED_1
        };

        private static GameTag CthunUsedTag(int ability) => ability switch
        {
            1 => CthunAbility1Used,
            2 => CthunAbility2Used,
            3 => CthunAbility3Used,
            4 => CthunAbility4Used,
            _ => CthunAbility1Used
        };

        /// <summary>
        /// Post-action seam used by the parent Game.Process integration. The
        /// battlecry only arms the extra turn; this method is called after the
        /// outer play action has left its task queue.
        /// </summary>
        public static void AfterProcess(Game game, PlayerTask gameTask, bool result) =>
            YoggAutoplay.AfterProcess(game, gameTask, result);
    }
}
