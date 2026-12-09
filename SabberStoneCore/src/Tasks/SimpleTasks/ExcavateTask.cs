// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Actions;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
    public sealed class ExcavateTask : SimpleTask
    {
        public override TaskState Process(in Game game, in Controller controller,
            in IEntity source, in IPlayable target, in TaskStack stack = null)
        {
            if (!(source is IPlayable playable)) return TaskState.STOP;
            ExcavateMechanics.Excavate(controller, playable);
            return TaskState.COMPLETE;
        }
    }
}
