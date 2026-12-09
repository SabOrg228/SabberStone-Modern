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

using SabberStoneCore.Actions;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	public class DrawStackTask : SimpleTask
	{
		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			if (stack?.Playables.Count == 0) return TaskState.STOP;

			//var list = new List<IPlayable>();
			//foreach (IPlayable p in stack?.Playables) list.Add(Generic.DrawBlock(controller, p));

			//stack.Playables = list;

			// a picked card can leave the deck before its turn (Darkness Candle draws when drawn).
			for (int i = 0; i < stack.Playables.Count; i++)
				if (stack.Playables[i].Zone == controller.DeckZone)
					Generic.DrawBlock(controller, stack.Playables[i]);

			return TaskState.COMPLETE;
		}
	}
}
