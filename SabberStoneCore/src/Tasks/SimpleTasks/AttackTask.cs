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
	public class AttackTask : SimpleTask
	{
		private readonly EntityType _aType;
		private readonly EntityType _dType;

		public AttackTask(EntityType attacker, EntityType defender)
		{
			_aType = attacker;
			_dType = defender;
		}

		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			// A forced attack with no attacker or defender (a missing target, an empty random
			// list) does nothing; the entity lists used to be indexed unconditionally.
			var attackers = IncludeTask.GetEntities(_aType, in controller, source, target, stack?.Playables);
			var defenders = IncludeTask.GetEntities(_dType, in controller, source, target, stack?.Playables);
			if (attackers == null || defenders == null || attackers.Count == 0 || defenders.Count == 0)
				return TaskState.STOP;

			var attacker = (ICharacter) attackers[0];
			var defender = (ICharacter) defenders[0];

			if (defender.Card.Untouchable) return TaskState.STOP;

			EventMetaData temp = game.CurrentEventData;
			Generic.AttackBlock.Invoke(attacker.Controller, attacker, defender, true, false);
			attacker.Controller.NumOptionsPlayedThisTurn--;
			game.CurrentEventData = temp;

			return TaskState.COMPLETE;
		}
	}
}
