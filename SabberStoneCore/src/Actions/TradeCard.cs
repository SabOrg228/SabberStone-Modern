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
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;

namespace SabberStoneCore.Actions
{
	public static partial class Generic
	{
		public static bool TradeCard(Controller c, IPlayable source, bool skipPrePhase = false)
		{
			if (c == null || source == null)
				return false;

			Game game = c.Game;

			// Fail-closed validation
			if (game.Step != Step.MAIN_ACTION || game.CurrentPlayer != c)
				return false;

			if (c.RemainingMana < 1 || c.DeckZone.Count < 1)
				return false;

			if (!c.HandZone.Contains(source))
				return false;

			if (!source.Card.Tradeable && !source.Card.Tags.ContainsKey(GameTag.TRADEABLE))
				return false;

			// Deduct trade cost (1 mana)
			int cost = 1;
			int tempUsed = Math.Min(c.TemporaryMana, cost);
			if (tempUsed > 0)
				c.TemporaryMana -= tempUsed;
			c.UsedMana += cost - tempUsed;
			c.TotalManaSpentThisGame += cost;
			NotifyManaSpent(c, source, cost);

			game.Log(LogLevel.INFO, BlockType.ACTION, "TradeCard",
				!game.Logging ? "" : $"{c.Name} trades {source}. Remaining mana: {c.RemainingMana}.");

			// Capture hand-activated trade triggers before the source leaves the hand.
			// Resolve them after the replacement draw (DED_004 replay).
			game.TaskQueue.StartEvent();
			game.TriggerManager.OnTradeTrigger(source);

			// Hearthstone rule: Tradeable preserves enchantments and cost modifications
			int? savedCost = (source as Playable)?._modifiedCost;

			// Step 2: Remove traded card from hand (so hand count drops by 1, full hand does not burn drawn card)
			c.HandZone.Remove(source);

			if (savedCost.HasValue && source is Playable p)
				p._modifiedCost = savedCost;

			// Preserve the pending trade triggers across the replacement draw or Discover.
			ISimpleTask afterDraw = game.TaskQueue.DetachCurrentEvent();
			if (CardSets.Standard.VikingCardsGen.ReplaceTradeDraw(game, c, source, afterDraw))
			{
				game.TaskQueue.EndEvent();
				game.DeathProcessingAndAuraUpdate();
				return true;
			}
			afterDraw.Process(game, c, source, null);

			// Select from the pre-trade deck so the traded card cannot be drawn itself.
			int deckCount = c.DeckZone.Count;
			IPlayable replacement = c.DeckZone.DrawWithRandom
				? c.DeckZone[game.Random.Next(deckCount)]
				: c.DeckZone.TopCard;

			// Step 4: Draw the preselected replacement through the shared draw flow.
			// The shared draw path removes the replacement first, then inserts the source while
			// the deck has capacity, before AddHandPhase and draw triggers run.
			game.TaskQueue.StartEvent();
			IPlayable drawn = Generic.Draw(c, replacement, source);
			game.TaskQueue.EndEvent();
			game.ProcessTasks();
			game.TaskQueue.EndEvent();

			// Deaths after the DECK_ACTION block, as after any player action: a card cast when drawn
			// (Flame Leviathan) can kill.
			game.DeathProcessingAndAuraUpdate();

			return true;
		}
	}
}
