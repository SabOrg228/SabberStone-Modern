// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Xunit;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCoreTest.Basic
{
	public class HeadlessMatchTest
	{
		public static List<Card> CreateBasicPaladinDeck()
		{
			return new List<Card>
			{
				Cards.FromName("Blessing of Might"),
				Cards.FromName("Blessing of Might"),
				Cards.FromName("Gnomish Inventor"),
				Cards.FromName("Gnomish Inventor"),
				Cards.FromName("Goldshire Footman"),
				Cards.FromName("Goldshire Footman"),
				Cards.FromName("Hammer of Wrath"),
				Cards.FromName("Hammer of Wrath"),
				Cards.FromName("Hand of Protection"),
				Cards.FromName("Hand of Protection"),
				Cards.FromName("Holy Light"),
				Cards.FromName("Holy Light"),
				Cards.FromName("Ironforge Rifleman"),
				Cards.FromName("Ironforge Rifleman"),
				Cards.FromName("Light's Justice"),
				Cards.FromName("Light's Justice"),
				Cards.FromName("Lord of the Arena"),
				Cards.FromName("Lord of the Arena"),
				Cards.FromName("Nightblade"),
				Cards.FromName("Nightblade"),
				Cards.FromName("Raid Leader"),
				Cards.FromName("Raid Leader"),
				Cards.FromName("Stonetusk Boar"),
				Cards.FromName("Stonetusk Boar"),
				Cards.FromName("Stormpike Commando"),
				Cards.FromName("Stormpike Commando"),
				Cards.FromName("Stormwind Champion"),
				Cards.FromName("Stormwind Champion"),
				Cards.FromName("Stormwind Knight"),
				Cards.FromName("Stormwind Knight")
			};
		}

		public static (Game game, int actions, long elapsedMs) SimulateMatch(long seed, int maxActions = 2000)
		{
			var sw = Stopwatch.StartNew();
			var config = new GameConfig
			{
				StartPlayer = 1,
				Player1Name = "PlayerA",
				Player1HeroClass = CardClass.PALADIN,
				Player1Deck = CreateBasicPaladinDeck(),
				Player2Name = "PlayerB",
				Player2HeroClass = CardClass.PALADIN,
				Player2Deck = CreateBasicPaladinDeck(),
				FillDecks = false,
				Shuffle = true,
				SkipMulligan = false,
				Logging = false,
				History = false,
				RandomSeed = seed
			};

			var game = new Game(config);
			game.StartGame();

			game.Process(ChooseTask.Mulligan(game.Player1, new List<int>()));
			game.Process(ChooseTask.Mulligan(game.Player2, new List<int>()));
			game.MainReady();

			int actions = 0;
			var actionRnd = new Random((int)seed);
			while (game.State != State.COMPLETE && actions < maxActions)
			{
				var options = game.CurrentPlayer.Options();
				Assert.NotEmpty(options);
				var chosen = options[actionRnd.Next(options.Count)];
				game.Process(chosen);
				actions++;
			}
			sw.Stop();

			return (game, actions, sw.ElapsedMilliseconds);
		}

		[Fact]
		public void SingleHeadlessMatchCompletesSuccessfully()
		{
			var (game, actions, elapsedMs) = SimulateMatch(seed: 42);

			Assert.Equal(State.COMPLETE, game.State);
			Assert.True(game.Turn > 0, "Game should have advanced past turn 0");
			Assert.True(actions > 0, "Game should have executed actions");
			Assert.True(
				game.Player1.PlayState == PlayState.WON || game.Player2.PlayState == PlayState.WON,
				"One player must win the match"
			);
		}

		[Fact]
		public void HeadlessMatchIsDeterministicWithFixedSeed()
		{
			const long testSeed = 100;
			var (game1, actions1, _) = SimulateMatch(testSeed);
			var (game2, actions2, _) = SimulateMatch(testSeed);

			Assert.Equal(game1.State, game2.State);
			Assert.Equal(game1.Turn, game2.Turn);
			Assert.Equal(actions1, actions2);
			Assert.Equal(game1.Player1.PlayState, game2.Player1.PlayState);
			Assert.Equal(game1.Player2.PlayState, game2.Player2.PlayState);
			Assert.Equal(game1.Player1.Hero.Health, game2.Player1.Hero.Health);
			Assert.Equal(game1.Player2.Hero.Health, game2.Player2.Hero.Health);
		}

		[Fact]
		public void HeadlessMatchBatchWithoutErrors()
		{
			for (long seed = 1; seed <= 10; seed++)
			{
				var (game, actions, _) = SimulateMatch(seed);
				Assert.Equal(State.COMPLETE, game.State);
				Assert.True(actions > 0);
				Assert.True(
					game.Player1.PlayState == PlayState.WON || game.Player2.PlayState == PlayState.WON,
					$"Seed {seed} must produce a decisive outcome"
				);
			}
		}
	}
}
