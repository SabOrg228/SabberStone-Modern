// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Actions;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.PlayerTasks
{
    public sealed class LaunchStarshipTask : PlayerTask
    {
        public static LaunchStarshipTask Any(Controller controller, Minion source) => new LaunchStarshipTask
        {
            Controller = controller, Game = controller.Game, Source = source,
            PlayerTaskType = PlayerTaskType.LAUNCH_STARSHIP
        };
        public override bool Process() => StarshipMechanics.Launch(Controller, Source as Minion);
        public override string FullPrint() => $"LaunchStarshipTask => [{Controller.Name}] {Source}";
    }
}
