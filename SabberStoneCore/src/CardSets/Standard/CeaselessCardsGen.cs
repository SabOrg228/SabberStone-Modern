// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Auras;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class CeaselessCardsGen
	{
		internal const GameTag EventCount = (GameTag)90558;

		internal static int Count(Game game) => game[EventCount];

		internal static void RecordDraw(Game game)
		{
			if (game == null || game.Step == Step.BEGIN_DRAW)
				return;
			RecordEvent(game);
		}

		internal static void RecordEvent(Game game)
		{
			if (game != null)
				game[EventCount] = game[EventCount] + 1;
		}

		internal static IPlayable RecordDestroyedCard(Game game, IPlayable card)
		{
			if (card != null)
				RecordEvent(game);
			return card;
		}

		internal static void AddAll(Dictionary<string, CardDef> cards)
		{
			cards["GDB_142"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new IncludeTask(EntityType.ALLMINIONS_NOSOURCE),
					new DestroyTask(EntityType.STACK)),
				Aura = new AdaptiveCostEffect(p => Count(p.Game))
			});
		}
	}
}
