// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class LegacyTokensTest
	{
		[Fact]
		public void Mindgames_SummonsShadowOfNothingWhenOpponentHasNoMinionsInDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			var deck = CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_023");

			CardPlayTestHelper.PlayFromHand(game, "EX1_345");

			Minion shadow = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("EX1_345t", shadow.Card.Id);
			Assert.Equal(0, shadow.AttackDamage);
			Assert.Equal(1, shadow.Health);
			Assert.Equal(deck.Count, game.Player2.DeckZone.Count);
		}

		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		public void SenseDemons_FillsMissingDrawsWithWorthlessImps(int demonCount)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			var deck = demonCount == 0
				? CardPlayTestHelper.Deck(game.Player1, "CS2_029")
				: CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_065");

			CardPlayTestHelper.PlayFromHand(game, "EX1_317");

			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(demonCount, game.Player1.HandZone.Count(card => card.Card.Id == "CS2_065"));
			Assert.Equal(2 - demonCount, game.Player1.HandZone.Count(card => card.Card.Id == "EX1_317t"));
			Assert.Same(deck[0], Assert.Single(game.Player1.DeckZone));
		}

		[Fact]
		public void SenseDemons_GeneratesOnlyAsManyImpsAsFitInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029");
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(game, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "EX1_317");

			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "EX1_317t");
			Assert.DoesNotContain(game.Player1.GraveyardZone, card => card.Card.Id == "EX1_317t");
		}
	}
}
