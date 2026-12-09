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
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	public class QuestProgressTask : SimpleTask
	{
		//private readonly string _questRewardId;
		private readonly Card _card;
		private readonly ISimpleTask _reward;
		private readonly bool _eventCost;
		private readonly System.Func<Spell, IPlayable, int> _amount;

		public QuestProgressTask(string questRewardId)
		{
			_card = Cards.FromId(questRewardId);
		}

		public QuestProgressTask(ISimpleTask reward, bool eventCost = false)
		{
			_reward = reward;
			_eventCost = eventCost;
		}

		/// <summary>
		/// Progress by a computed amount: <paramref name="amount"/> gets the quest and the
		/// trigger's event source (the trigger target) and returns the steps to add (0 = none).
		/// </summary>
		public QuestProgressTask(ISimpleTask reward, System.Func<Spell, IPlayable, int> amount)
		{
			_reward = reward;
			_amount = amount;
		}

		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			var spell = source as Spell;
			if (spell == null || spell.Zone != controller.SecretZone)
				return TaskState.STOP;

			int amount = _amount != null
				? _amount(spell, target)
				: _eventCost
					? (game.CurrentEventData?.EventSource is Playable played ? played.PlayedManaCost : 0)
					: 1;
			if (amount <= 0) return TaskState.COMPLETE;
			spell.QuestProgress = System.Math.Min(spell.QuestTotalProgress, spell.QuestProgress + amount);
			game.Log(LogLevel.INFO, BlockType.PLAY, "QuestProgressTask",
				!game.Logging
					? ""
					: $"{controller} {spell}'s Quest {spell.QuestProgress} / {spell.QuestTotalProgress} progress!");

			if (spell.QuestProgress >= spell.QuestTotalProgress)
			{
				// Remove the completed quest before its reward creates new events.
				spell.ActivatedTrigger?.Remove();
				spell.ActivatedTrigger = null;
				controller.SecretZone.Remove(spell);
				spell[GameTag.REVEALED] = 1;
				controller.GraveyardZone.Add(spell);
				if (_reward != null)
				{
					game.TaskQueue.Enqueue(_reward, controller, spell, null);
					return TaskState.COMPLETE;
				}
				// creating reward card ...
				IPlayable reward = Entity.FromCard(controller, _card);
				reward[GameTag.DISPLAYED_CREATOR] = spell.Id;

				game.Log(LogLevel.INFO, BlockType.PLAY, "QuestProgressTask",
					!game.Logging ? "" : $"{controller} Quest finished, reward {reward}!");

				// adding reward to hand
				Generic.AddHandPhase.Invoke(controller, reward);
				//Controller.GraveyardZone.Add(source.Zone.Remove(source));

				return TaskState.COMPLETE;
			}

			return TaskState.COMPLETE;
		}
	}
}
