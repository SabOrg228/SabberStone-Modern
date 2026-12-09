// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	internal static class DeathKnightTestHelper
	{
		internal static Game CreateGame(CardClass firstClass = CardClass.DEATHKNIGHT, CardClass secondClass = CardClass.MAGE, int seed = 251952)
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				RandomSeed = seed,
				Player1HeroClass = firstClass,
				Player2HeroClass = secondClass,
				Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_231"), 30).ToList(),
				Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_231"), 30).ToList(),
				Shuffle = false,
				Logging = false,
				History = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			return game;
		}

		internal static IPlayable Play(Game game, string id, ICharacter target = null)
		{
			Card card = Cards.FromId(id);
			Assert.NotNull(card);
			IPlayable source = Generic.DrawCard(game.CurrentPlayer, card);
			Assert.NotNull(source);
			PlayerTask option = game.CurrentPlayer.Options().FirstOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD && task.Source?.Id == source.Id &&
				(target == null || task.Target?.Id == target.Id));
			Assert.NotNull(option);
			Assert.True(game.Process(option));
			return source;
		}

		internal static Minion AddMinion(Controller player, string id = "CS2_231")
		{
			var minion = (Minion)Entity.FromCard(player, Cards.FromId(id));
			player.BoardZone.Add(minion);
			return minion;
		}
	}
}
