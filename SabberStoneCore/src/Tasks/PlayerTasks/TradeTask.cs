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
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.PlayerTasks
{
	public class TradeTask : PlayerTask
	{
		public static TradeTask Any(Controller controller, IPlayable source, bool skipPrePhase = false)
		{
			return new TradeTask(controller, source, skipPrePhase);
		}

		public TradeTask(Controller controller, IPlayable source, bool skipPrePhase = false)
		{
			PlayerTaskType = PlayerTaskType.TRADE;
			Game = controller.Game;
			Controller = controller;
			Source = source;
			SkipPrePhase = skipPrePhase;
		}

		public override bool Process()
		{
			return Generic.TradeCard(Controller, Source, SkipPrePhase);
		}

		public override string FullPrint()
		{
			return $"TradeTask => [{Controller.Name}] trade {Source}({Source?.Card?.Type})";
		}
	}
}
