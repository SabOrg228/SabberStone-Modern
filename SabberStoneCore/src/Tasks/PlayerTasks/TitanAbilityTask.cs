// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Actions;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.PlayerTasks
{
    public sealed class TitanAbilityTask : PlayerTask
    {
        public static TitanAbilityTask Any(Controller controller, Minion source, int ability, ICharacter target = null) =>
            new TitanAbilityTask(controller, source, ability, target);

        private TitanAbilityTask(Controller controller, Minion source, int ability, ICharacter target)
        {
            Controller = controller; Game = controller.Game; Source = source; Target = target;
            ChooseOne = ability; PlayerTaskType = PlayerTaskType.TITAN_ABILITY;
        }

        public override bool Process() => TitanMechanics.Use(Controller, Source as Minion, ChooseOne, Target);
        public override string FullPrint() => $"TitanAbilityTask => [{Controller.Name}] {Source} ability {ChooseOne} target {Target}";
    }
}
