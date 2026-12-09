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
    public static class TitanMechanics
    {
        public static bool IsTitan(Minion minion) => minion != null && !minion.IsSilenced && minion.Card[GameTag.TITAN] > 0;
        public static bool HasAbilities(Minion minion) => IsTitan(minion) && minion.TitanUsedAbilities != 7;

		public static int AttackAllowance(ICharacter character) =>
			(character[GameTag.MEGA_WINDFURY] > 0 ||
			character is Hero hero && hero.Weapon?[GameTag.MEGA_WINDFURY] > 0 ||
			character is Minion { HasWindfury: true } m && CardSets.Standard.LegacyStubsCardsGen.HasWhirlwindTempest(m.Controller)
				? 4 : character.HasWindfury ? 2 : 1) + OldGodMechanics.BonusActions(character) +
				(character is Minion ? character[GameTag.EXTRA_ATTACKS_THIS_TURN] : 0);

        internal static void OnBoardAdded(Minion minion)
        {
            minion.TitanEnteredPlayTurn = minion.Game.Turn;
            if (minion[GameTag.EXTRA_ATTACKS_THIS_TURN] != 0)
                minion[GameTag.EXTRA_ATTACKS_THIS_TURN] = 0;
            if (minion.Card.Id == "DAL_742" && !minion.IsSilenced)
                foreach (Minion friendly in minion.Controller.BoardZone.GetAll())
                    if (friendly.HasWindfury && friendly.NumAttacksThisTurn > 0 &&
                        friendly.NumAttacksThisTurn < AttackAllowance(friendly))
                        friendly.IsExhausted = false;
            if (IsTitan(minion))
            {
                minion.IsExhausted = false;
                minion.NumAttacksThisTurn = 0;
            }
        }

        internal static void OnWhirlwindRemoved(Minion source)
        {
            if (source.Card.Id != "DAL_742") return;
            RefreshWhirlwindExhaustion(source.Controller);
        }

        internal static void RefreshWhirlwindExhaustion(Controller controller)
        {
            foreach (Minion minion in controller.BoardZone.GetAll())
                if (minion.HasWindfury && minion.NumAttacksThisTurn >= AttackAllowance(minion))
                    minion.IsExhausted = true;
        }

        private static bool Ready(Controller controller, Minion source) => controller != null && source != null &&
            controller.Game.CurrentPlayer == controller && controller.Game.Step == Step.MAIN_ACTION &&
            controller.Game.State == State.RUNNING && controller.Choice == null && source.Controller == controller &&
            source.Zone == controller.BoardZone && source.Card.Implemented && HasAbilities(source) &&
            !source.IsDead && !source.Untouchable && !source.IsFrozen && !source.CantAttack && !source.IsExhausted &&
            source.NumAttacksThisTurn < AttackAllowance(source) && TitanCardsGen.AbilityIds(source.Card.Id) != null;

        private static bool ValidTarget(Controller controller, Minion source, int ability, ICharacter target)
        {
            if (TitansTitanCardsGen.AbilityIds(source.Card.Id) != null)
                return TitansTitanCardsGen.ValidTarget(source, ability, target);
            bool targeted = source.Card.Id == "TTN_800" && ability == 2;
            if (!targeted) return target == null;
            return target is Minion m && m != source && m.Game == controller.Game &&
                m.Zone == m.Controller.BoardZone && !m.IsDead && !m.Untouchable &&
                (m.Controller == controller || (!m.HasStealth && !m.IsImmune));
        }

        public static bool CanUse(Controller controller, Minion source, int ability, ICharacter target = null) =>
            ability >= 1 && ability <= 3 && Ready(controller, source) &&
            (source.TitanUsedAbilities & (1 << (ability - 1))) == 0 && ValidTarget(controller, source, ability, target);

        internal static void AddOptions(Controller controller, List<PlayerTask> options)
        {
            foreach (Minion source in controller.BoardZone.GetAll())
            {
                if (!Ready(controller, source)) continue;
                for (int ability = 1; ability <= 3; ability++)
                {
                    if (source.Card.Id == "TTN_800" && ability == 2 || TitansTitanCardsGen.IsTargeted(source.Card.Id, ability))
                    {
                        foreach (ICharacter target in controller.BoardZone.GetAll().Concat(controller.Opponent.BoardZone.GetAll())
                            .Cast<ICharacter>().Concat(new[] { controller.Hero, controller.Opponent.Hero }))
                            if (CanUse(controller, source, ability, target)) options.Add(TitanAbilityTask.Any(controller, source, ability, target));
                    }
                    else if (CanUse(controller, source, ability)) options.Add(TitanAbilityTask.Any(controller, source, ability));
                }
            }
        }

        public static bool Use(Controller controller, Minion source, int ability, ICharacter target = null)
        {
            if (!CanUse(controller, source, ability, target)) return false;
            source.TitanUsedAbilities |= 1 << (ability - 1);
            source.NumAttacksThisTurn++;
            source.IsExhausted = source.NumAttacksThisTurn >= AttackAllowance(source);
            controller.NumOptionsPlayedThisTurn++;
            // Abilities are neither spell casts nor attacks: no spell counters,
            // spellpower, Counterspell, Spellburst or combat triggers here.
            Game game = controller.Game;
            EventMetaData saved = game.CurrentEventData;
            game.CurrentEventData = new EventMetaData(source, target);
            game.TaskQueue.StartEvent();
            try
            {
                TitanCardsGen.UseAbility(source, ability, target);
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

        internal static bool WeaponImmune(Hero hero) => hero.IsAttacking && hero.Weapon != null &&
            (hero.Weapon.Card[GameTag.IMMUNE_WHILE_ATTACKING] > 0 || hero.Weapon[GameTag.IMMUNE_WHILE_ATTACKING] > 0);

        internal static int DamageLimit(Minion target, int damage) => target != null &&
            target.Controller.BoardZone.GetAll().Any(m => m.Card.Id == "TTN_858" && !m.IsSilenced && !m.IsDead)
            ? Math.Min(2, damage) : damage;
    }
}

