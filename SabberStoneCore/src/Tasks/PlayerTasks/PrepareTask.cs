// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.CardSets.Standard;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.PlayerTasks
{
    /// <summary>Prepare, the second action over a card in hand (BlockType DECK_ACTION in the replays).</summary>
    public sealed class PrepareTask : PlayerTask
    {
        public static PrepareTask Any(Controller controller, IPlayable source) => new PrepareTask(controller, source);

        private PrepareTask(Controller controller, IPlayable source)
        {
            PlayerTaskType = PlayerTaskType.PREPARE;
            Controller = controller; Game = controller.Game; Source = source;
        }

        public override bool Process() => PrepareMechanics.PrepareCard(Controller, Source);
        public override string FullPrint() => $"PrepareTask => [{Controller.Name}] prepare {Source}";
    }
}
