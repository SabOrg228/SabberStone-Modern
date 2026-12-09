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
using System;
using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	public class DrawMinionTask : SimpleTask
	{
		private readonly Race _race;
		private readonly int _amount;
		private readonly bool _addToStack;
		private readonly bool _lowestCost;

		public DrawMinionTask(Race race, int amount, bool addToStack)
		{
			_race = race;
			_amount = amount;
			_addToStack = addToStack;
		}

		public DrawMinionTask(bool lowestCost, int amount, bool addToStack)
		{
			_lowestCost = lowestCost;
			_amount = amount;
			_addToStack = addToStack;
		}

		public override TaskState Process(in Game game, in Controller controller, in IEntity source, in IPlayable target,
			in TaskStack stack = null)
		{
			if (controller.DeckZone.IsEmpty)
				return TaskState.STOP;

			bool addToStack = _addToStack;
			if (addToStack)
				stack.Playables = new List<IPlayable>(_amount);

			// Re-scan the deck for every draw: draw triggers (e.g. Package Dealer)
			// can change the deck between draws, so precomputed indices go stale.
			int drawn = 0;
			while (drawn < _amount)
			{
				ReadOnlySpan<IPlayable> current = controller.DeckZone.GetSpan();
				var candidates = new List<int>();
				int minCost = int.MaxValue;
				for (int i = 0; i < current.Length; i++)
				{
					IPlayable card = current[i];
					if (_lowestCost)
					{
						if (card.Card.Type != CardType.MINION)
							continue;
						int cost = card.Cost;
						if (cost < minCost)
						{
							minCost = cost;
							candidates.Clear();
							candidates.Add(i);
						}
						else if (cost == minCost)
						{
							candidates.Add(i);
						}
					}
					else if (_race != Race.INVALID)
					{
						if (card.Card.IsRace(_race))
							candidates.Add(i);
					}
					else if (card.Card.Type == CardType.MINION)
					{
						candidates.Add(i);
					}
				}

				if (candidates.Count == 0)
					break;
				int pick = candidates[game.Random.Next(candidates.Count)];
				if (addToStack)
					stack.Playables.Add(current[pick]);
				Generic.Draw(controller, pick);
				drawn++;
			}

			return TaskState.COMPLETE;
		}

	}
}

