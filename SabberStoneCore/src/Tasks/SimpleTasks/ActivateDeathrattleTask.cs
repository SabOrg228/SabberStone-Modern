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
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	public class ActivateDeathrattleTask : SimpleTask
	{
		private readonly EntityType _type;

		public ActivateDeathrattleTask(EntityType type)
		{
			_type = type;
		}

		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			if (CardSets.Standard.DeathwardenCardsGen.DeathrattlesBlocked(game))
				return TaskState.COMPLETE;

			foreach (IPlayable p in IncludeTask.GetEntities(_type, controller, source, target, stack?.Playables))
			{
				p.ActivateTask(PowerActivation.DEATHRATTLE);
				EnqueueAttachedDeathrattles(game, p);

				bool repeatBase = p.Controller.ExtraDeathrattle(p is Minion);
				if (repeatBase)
					p.ActivateTask(PowerActivation.DEATHRATTLE);
				if (repeatBase || Enchantment.RepeatsAttachedDeathrattles(p))
					EnqueueAttachedDeathrattles(game, p);
			}

			return TaskState.COMPLETE;
		}

		private static void EnqueueAttachedDeathrattles(Game game, IPlayable target)
		{
			if (target.AppliedEnchantments == null)
				return;

			foreach (Enchantment enchantment in target.AppliedEnchantments)
			{
				ISimpleTask task = enchantment.Power?.DeathrattleTask;
				if (task != null)
					game.TaskQueue.Enqueue(in task, enchantment.Target.Controller, enchantment.Target, enchantment);
			}
		}
	}
}
