// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCoreConsole.Lab;
using SabberStoneCoreConsole.Trajectory;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class LabTest
	{
		private const string Pirate = "AAEBAQcIgrACkbwCvuIE69YHstgHp+AHq+AH8OAHC/sP6bADpLYDlaoFtNEF/KgGrcUGpuAHqOAHqeAH++AHAAA=";
		private const string Boar = "AAEBAf0GBNftA+WwBN+CB4XrBw38D43HAufLAvjQArW5A9P5A7i4BdP6BYSeBvejBoSZB9a+B9LgBwAA";
		private const string XL = "AAEBAQcQ6awCjs4C9s8Cj84D9tYD5bAEl+8E/cQFpfYFofsF0Z4G7KkGusEGquoGw4MH7o8HDM/nAvmMBIy3BO/OBI7UBMSSBYuUBp+eBo6/BuqnB/yvB5TZBwABA47OAv3EBfT1Av3EBaPvBP3EBQAA";

		private static LabOptions Pair() => new(new Side(Pirate, Policy: "basic-aggro", Seed: 17),
			new Side(Boar, Seed: 29), Games: 2, Seed: 42, Swap: true, SearchWidth: 8, SearchNodes: 128);

		[Fact]
		public void SideboardSurvivesRoundTripAndBothSeats()
		{
			var deck = DeckSerializer.Deserialize(XL);
			Assert.Equal(new[] { 42766, 47860, 79779 }, deck.Band);
			Assert.Equal(XL, DeckSerializer.Serialize(deck, false));
			var config = GameConfigBuilder.Create().SetPlayer1("A", XL).SetPlayer2("B", XL).RandomSeed(42).Build();
			var game = new Game(config);
			foreach (var p in new[] { game.Player1, game.Player2 })
			{
				Assert.Equal(40, p.DeckZone.Count);
				Assert.Equal(deck.Band, p.SetasideZone.Where(e => e[GameTag.TAG_SCRIPT_DATA_NUM_2] == 90749)
					.Select(e => e.Card.AssetId).Order());
			}
			var saved = new Side(Hero: 7, Format: "Wild", Band: deck.Band.ToArray(),
				Main: deck.CardDbfIds.SelectMany(k => Enumerable.Repeat(k.Key, k.Value)).ToArray());
			var result = LabRunner.Run(new LabOptions(saved, new Side(XL)), true).Single();
			Assert.Equal("checked", result.Status);
			Assert.Equal(result.Player1.Main, result.Player2.Main);
			Assert.Equal(result.Player1.Band, result.Player2.Band);
			Assert.Empty(result.Actions);
		}

		[Theory]
		[InlineData("version")]
		[InlineData("format")]
		[InlineData("heroes")]
		[InlineData("owner")]
		[InlineData("truncated")]
		[InlineData("trailing")]
		[InlineData("missing")]
		[InlineData("duplicate")]
		[InlineData("overflow")]
		public void CorruptCodesFailBeforeSetup(string defect)
		{
			var bytes = Convert.FromBase64String(XL);
			switch (defect)
			{
				case "version": bytes[1] = 2; break;
				case "format": bytes[2] = 5; break;
				case "heroes": bytes[3] = 2; break;
				case "owner": bytes[^3] = 6; break;
				case "truncated": bytes = bytes[..^1]; break;
				case "trailing": bytes = bytes.Append((byte)0).ToArray(); break;
				case "missing": bytes = bytes[..^22]; break;
				case "duplicate": bytes = new byte[] { 0, 1, 1, 1, 7, 2, 1, 1, 0, 0 }; break;
				case "overflow": bytes = new byte[] { 0, 1, 1, 1, 255, 255, 255, 255, 8 }; break;
			}
			string code = Convert.ToBase64String(bytes);
			Assert.Throws<ArgumentException>(() => DeckSerializer.Deserialize(code));
		}

		[Theory]
		[InlineData("hero", "hero")]
		[InlineData("format", "Wild")]
		[InlineData("unknown", "Unknown")]
		[InlineData("size", "Expected 40")]
		[InlineData("copies", "copy count")]
		[InlineData("missing", "sideboard")]
		[InlineData("foreign", "member")]
		[InlineData("sideUnknown", "Unknown")]
		[InlineData("combined", "Copy limit")]
		public void InvalidWildListsAreRejected(string defect, string reason)
		{
			var deck = DeckSerializer.Deserialize(XL);
			switch (defect)
			{
				case "hero": deck.HeroDbfId = 90749; break;
				case "format": deck.Format = FormatType.FT_STANDARD; break;
				case "unknown": deck.CardDbfIds.Add(int.MaxValue, 1); break;
				case "size": deck.CardDbfIds.Remove(deck.CardDbfIds.First(p => p.Value == 2).Key); break;
				case "copies": deck.CardDbfIds[90749] = 2; break;
				case "missing": deck.Band.Clear(); break;
				case "foreign": deck.Band[0] = Cards.FromId("CS2_029").AssetId; break;
				case "sideUnknown": deck.Band[0] = int.MaxValue; break;
				case "combined": deck.Band[0] = deck.CardDbfIds.First(p => p.Value == 2).Key; break;
			}
			var error = Assert.Throws<ArgumentException>(() => DeckRules.Import(deck, out _, true));
			Assert.Contains(reason, error.Message);
		}

		[Fact]
		public void DuplicateSideboardCardsRespectTheDeckCopyLimit()
		{
			var deck = DeckSerializer.Deserialize(XL);
			deck.Band[0] = deck.Band[1];
			List<Card> cards = DeckRules.Import(deck, out var choices, true);
			Assert.Equal(40, cards.Count);
			Assert.Equal(new[] { 47860, 47860, 79779 },
				choices[DeckRules.Etc].Select(c => c.AssetId));

			deck.Band[2] = deck.Band[1];
			var error = Assert.Throws<ArgumentException>(() => DeckRules.Import(deck, out _, true));
			Assert.Contains("Copy limit", error.Message);
		}

		[Fact]
		public void RepeatedMatchesAndReversedSeatsKeepTheirSeeds()
		{
			var games = LabRunner.Run(Pair()).ToArray();
			var repeat = LabRunner.Run(Pair()).ToArray();
			Assert.Equal(2, games.Length);
			Assert.Equal(2, repeat.Length);
			for (int i = 0; i < 2; i++)
			{
				Assert.Equal("completed", games[i].Status);
				Assert.Equal("completed", repeat[i].Status);
				Assert.NotEmpty(games[i].Actions);
				Assert.Equal(games[i].Actions.ToArray(), repeat[i].Actions.ToArray());
				Assert.Equal(games[i].Outcome.PerspectiveResult, repeat[i].Outcome.PerspectiveResult);
				Assert.Equal(42, games[i].Seed);
			}
			Assert.Equal("A", games[0].Player1.Side);
			Assert.Equal("B", games[1].Player1.Side);
			Assert.Equal(17, games[1].Player2.Seed);
			Assert.Equal(29, games[1].Player1.Seed);
		}

		[Fact]
		public void CancellationLimitsAndErrorsAreDistinct()
		{
			var options = Pair() with { Games = 1 };
			var cancelled = LabRunner.Run(options, token: new CancellationToken(true)).Single();
			Assert.Equal("cancelled", cancelled.Status);
			Assert.Empty(cancelled.Actions);
			var limited = LabRunner.Run(options with { MaxActions = 1 }).Single();
			Assert.Single(limited.Actions);
			Assert.Equal("action_limit", limited.Status);
			Assert.Equal("incomplete", limited.Outcome.PerspectiveResult);
			Assert.Equal("turn_limit", LabRunner.Run(options with { MaxTurns = 1 }).Single().Status);
			Assert.Throws<ArgumentException>(() => LabRunner.Run(options with { Games = 0 }).Single());
			Assert.Throws<ArgumentException>(() => LabRunner.Run(options with { A = new Side("not a deck") }).Single());
		}

		[Fact]
		public void GeneratedSeedsReplayAndExplicitZeroSurvives()
		{
			var options = new LabOptions(new Side(Pirate), new Side(Boar, Seed: 0), MaxActions: 5);
			var sample = LabRunner.Run(options).Single();
			Assert.Equal("action_limit", sample.Status);
			Assert.Equal(0, sample.Player2.Seed);
			var replay = LabRunner.Run(options with
			{
				Seed = sample.Seed, A = options.A with { Seed = sample.Player1.Seed }
			}).Single();
			Assert.Equal(sample.Actions.ToArray(), replay.Actions.ToArray());
			Assert.Equal("action_limit", replay.Status);
		}

		[Fact]
		public void SavedListCannotOverrideCodeOrOmitFormat()
		{
			Assert.Throws<ArgumentException>(() => LabRunner.Run(Pair() with
				{ A = new Side(Pirate, Hero: 7) }, true).Single());
			Assert.Throws<ArgumentException>(() => LabRunner.Run(Pair() with
				{ A = new Side(Hero: 7, Main: Array.Empty<int>()) }, true).Single());
		}

		[Fact]
		public void TurnNinetyIsReportedAsDraw()
		{
			var game = FixtureGameBuilder.NewGame();
			game.Turn = 89;
			Assert.True(game.Process(game.CurrentPlayer.Options().Single(t => t.PlayerTaskType == PlayerTaskType.END_TURN)));
			Assert.Equal(90, game.Turn);
			var result = TrajectoryRunner.CreateOutcome(game, "completed", game.Player1.Id);
			Assert.True(result.Completed);
			Assert.Null(result.WinnerPlayerId);
			Assert.Equal("draw", result.PerspectiveResult);
		}
	}
}
