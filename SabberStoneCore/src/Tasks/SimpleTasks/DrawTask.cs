#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
// SabberStone is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
#endregion
using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	public class DrawTask : SimpleTask
	{
		private readonly int _count;
		private readonly bool _toStack;

		public DrawTask(bool toStack = false, int count = 1)
		{
			_toStack = toStack;
			_count = count;
		}

		public DrawTask(int count) : this(false, count)
		{
		}


		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			List<IPlayable> cards = _toStack ? new List<IPlayable>(_count) : null;
			for (int i = 0; i < _count; i++)
			{
				IPlayable draw = Generic.Draw(controller);
				if (draw != null)
					cards?.Add(draw);
				// Fatigue returns no card but still consumes just one draw attempt.
				else if (controller.Hero.ToBeDestroyed || controller.Opponent.Hero.ToBeDestroyed ||
					game.DrawsThisAction >= Generic.MaxDrawsPerAction)
					break;
			}

			if (cards != null)
			{
				if (cards.Count == 0)
					return TaskState.STOP;

				stack.Playables = cards;
			}

			return TaskState.COMPLETE;
		}
	}
}
