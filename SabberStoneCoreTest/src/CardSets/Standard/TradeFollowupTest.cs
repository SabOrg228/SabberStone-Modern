// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Trade follow-up: the traded card must be in the deck before the replacement
	/// draw is processed.  The fixture uses the public Options -> Process path.
	/// </summary>
	public class TradeFollowupTest
	{
		[Theory]
		[InlineData("EX1_002")]
		[InlineData("EX1_005")]
		public void Trade_PutsCurrentSnapshotTradeableCardInDeckBeforeReplacementDraw(string cardId)
		{
			Game game = FixtureGameBuilder.NewGame();
			Controller player = game.Player1;
			IPlayable traded = CardPlayTestHelper.Hand(game, cardId);

			// Leave enough room for the traded card and enough cards that the
			// deterministic insertion cannot normally put it on top of the deck.
			CardPlayTestHelper.Deck(player, Enumerable.Repeat("CS2_172", 59).ToArray());

			Assert.Equal(1, Cards.FromId(cardId)[GameTag.TRADEABLE]);
			bool drawObserved = false;
			bool tradedCardWasInDeckAtDraw = false;
			game.TriggerManager.DrawTrigger += sender =>
			{
				if (sender.Controller != player)
					return;

				drawObserved = true;
				tradedCardWasInDeckAtDraw = game.PowerHistory.Last
					.OfType<PowerHistoryTagChange>()
					.Any(change => change.EntityId == traded.Id &&
						change.Tag == GameTag.ZONE && change.Value == (int)Zone.DECK);
			};

			PlayerTask trade = player.Options().SingleOrDefault(option =>
				option.PlayerTaskType == PlayerTaskType.TRADE &&
				ReferenceEquals(option.Source, traded));
			Assert.NotNull(trade);
			Assert.True(game.Process(trade));

			Assert.True(drawObserved);
			Assert.True(tradedCardWasInDeckAtDraw,
				"The traded card must enter the deck before the replacement draw.");
			Assert.Equal(59, player.DeckZone.Count);
			Assert.Single(player.HandZone);
		}

		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void Trade_OneCardDeckDrawsTheOldTopAndKeepsTheTradedCard(int seed)
		{
			Game game = FixtureGameBuilder.NewGame();
			Controller player = game.Player1;
			IPlayable traded = CardPlayTestHelper.Hand(game, "EX1_002");
			IPlayable replacement = CardPlayTestHelper.Deck(player, "CS2_172").Single();
			game.SetRandomSeed(seed);

			PlayerTask trade = player.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.TRADE &&
				ReferenceEquals(option.Source, traded));
			Assert.True(game.Process(trade));

			Assert.Same(replacement, player.HandZone.Single());
			Assert.Same(traded, player.DeckZone.Single());
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void Trade_FullDeckKeepsCapacityAndDoesNotDrawTheTradedCard(bool drawWithRandom)
		{
			Game game = FixtureGameBuilder.NewGame();
			Controller player = game.Player1;
			IPlayable traded = CardPlayTestHelper.Hand(game, "EX1_002");
			CardPlayTestHelper.Deck(player, Enumerable.Repeat("CS2_172", 60).ToArray());
			player.DeckZone.DrawWithRandom = drawWithRandom;
			game.SetRandomSeed(73);
			bool tradedCardWasInDeckAtDraw = false;
			game.TriggerManager.DrawTrigger += sender =>
			{
				if (sender.Controller == player)
					tradedCardWasInDeckAtDraw = ReferenceEquals(traded.Zone, player.DeckZone);
			};

			PlayerTask trade = player.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.TRADE &&
				ReferenceEquals(option.Source, traded));
			Assert.True(game.Process(trade));

			Assert.Equal(60, player.DeckZone.Count);
			Assert.True(tradedCardWasInDeckAtDraw,
				"The traded card must enter a full deck before the replacement draw.");
			Assert.Contains(traded, player.DeckZone);
			Assert.Single(player.HandZone);
			Assert.NotSame(traded, player.HandZone.Single());
		}
	}
}
