// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Actions;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.PlayerTasks
{
    public sealed class OldGodAbilityTask : PlayerTask
    {
        public static OldGodAbilityTask Any(Controller controller, Minion source, int ability,
            ICharacter target = null) => new OldGodAbilityTask(controller, source, ability, target);

        private OldGodAbilityTask(Controller controller, Minion source, int ability, ICharacter target)
        {
            Controller = controller;
            Game = controller.Game;
            Source = source;
            Target = target;
            ChooseOne = ability;
            PlayerTaskType = PlayerTaskType.OLD_GOD_ABILITY;
        }

        public override bool Process() =>
            OldGodMechanics.Use(Controller, Source as Minion, ChooseOne, Target);

        public override string FullPrint() =>
            $"OldGodAbilityTask => [{Controller.Name}] {Source} ability {ChooseOne} target {Target}";
    }
}
