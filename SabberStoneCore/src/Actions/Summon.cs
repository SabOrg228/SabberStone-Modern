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
using SabberStoneCore.Model;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
	public static partial class Generic
#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
	{
		public static Action<Game, Minion, int, IEntity> SummonBlock
			=> delegate (Game g, Minion minion, int zonePosition, IEntity summoner)
			{
				// on a full board nothing is summoned, so no after-summon triggers
				// (they ran on a minion outside any zone: NullReferenceException in Trigger.Validate, Regression: ).
				if (minion.Controller.BoardZone.IsFull)
					return;

				SummonPhase.Invoke(g, minion, zonePosition);

				AfterSummonTrigger.Invoke(g, minion, summoner);
			};

		private static Action<Game, Minion, int> SummonPhase
			=> delegate (Game g, Minion minion, int zonePosition)
			{
				if (minion.Controller.BoardZone.IsFull)
					return;

				g.Log(LogLevel.INFO, BlockType.PLAY, "SummonPhase", !g.Logging? "":$"Summon Minion {minion} to Board of {minion.Controller.Name}.");
				minion.Controller.BoardZone.Add(minion, zonePosition);
				minion.Controller.BoardZone.SpawnColossalAppendages(minion);

				g.AuraUpdate();

				g.SummonedMinions.Add(minion);

				// add summon block show entity 
				if (g.History)
					g.PowerHistory.Add(PowerHistoryBuilder.ShowEntity(minion));
			};

		private static Action<Game, Minion, IEntity> AfterSummonTrigger
			=> delegate (Game g, Minion minion, IEntity summoner)
			{
				//minion.IsSummoned = true;
				if (minion.Card.Id == "BAR_074" || minion.Card.Id == "BAR_075" || minion.Card.Id == "BAR_076")
					minion.Controller[CardSets.Standard.BarrensCardsGen.WatchPostsSummoned]++;
				OldGodMechanics.OnSummoned(minion);
				CardSets.Standard.AstralAutomatonCardsGen.OnSummoned(g, minion);
				CardSets.Standard.ServiceAceCardsGen.OnEarthenSummoned(minion);
				if (minion.Card.Id == "WW_333")
					CardSets.Standard.CardWC034tCardsGen.OnHandChanged(minion.Controller);

				g.TaskQueue.StartEvent();
				EventMetaData temp = g.CurrentEventData;
				if (summoner != null)
					g.CurrentEventData = new EventMetaData(summoner as IPlayable, minion);
				g.TriggerManager.OnAfterSummonTrigger(minion);
				g.ProcessTasks();
				g.CurrentEventData = temp;
				g.TaskQueue.EndEvent();

				if (minion.IsRace(Race.TOTEM))
					minion.Controller.NumTotemSummonedThisGame++;
				if (minion.IsRace(Race.BEAST))
					minion.Controller.NumBeastSummonedThisGame++;
				if (minion.IsRace(Race.PIRATE))
					minion.Controller.NumPiratesSummonedThisGame++;
				CardSets.Standard.CardEventCounters.OnSummoned(minion);
			};
	}
#pragma warning restore CS1591 // Missing XML comment for publicly visible type or member
}
