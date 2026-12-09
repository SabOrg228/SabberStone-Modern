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
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	public class AddAuraEffect : SimpleTask
	{
		private readonly IEffect _effect;
		private readonly EntityType _type;

		public AddAuraEffect(IEffect effect, EntityType entityType)
		{
			_effect = effect;
			_type = entityType;
		}

		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			foreach (IPlayable p in IncludeTask.GetEntities(_type, in controller, source, target, stack?.Playables))
			{
				// A task's cost change belongs to the card, unlike a removable
				// board aura. Keep it in the cost state that hand copies retain.
				if (_effect.Tag == GameTag.COST) _effect.ApplyTo(p);
				else _effect.ApplyAuraTo(p);
			}

			return TaskState.COMPLETE;
		}
	}
}
