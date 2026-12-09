// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Actions;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.PlayerTasks
{
    public sealed class ForgeTask : PlayerTask
    {
        public static ForgeTask Any(Controller controller, IPlayable source) => new ForgeTask(controller, source);

        private ForgeTask(Controller controller, IPlayable source)
        {
            PlayerTaskType = PlayerTaskType.FORGE;
            Controller = controller; Game = controller.Game; Source = source;
        }

        public override bool Process() => Generic.ForgeCard(Controller, Source);
        public override string FullPrint() => $"ForgeTask => [{Controller.Name}] forge {Source}";
    }
}
