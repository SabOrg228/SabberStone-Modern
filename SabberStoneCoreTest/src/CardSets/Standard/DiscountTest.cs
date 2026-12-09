// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class DiscountTest
	{
		[Fact]
		public void HotStreak_ReducesOnlyNextFireSpell()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			var first = CardPlayTestHelper.Hand(game, "CS2_029");
			var second = CardPlayTestHelper.Hand(game, "CS2_029");
			var frost = CardPlayTestHelper.Hand(game, "CS2_024");
			CardPlayTestHelper.PlayFromHand(game, "SW_462");
			Assert.Equal(2, first.Cost);
			Assert.Equal(2, frost.Cost);
			CardPlayTestHelper.Play(game, frost, game.Player2.Hero);
			Assert.Equal(2, first.Cost);
			CardPlayTestHelper.Play(game, first, game.Player2.Hero);
			Assert.Equal(4, second.Cost);
		}

		[Fact]
		public void HotStreak_ExpiresAtEndOfTurn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			var fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "SW_462");
			Assert.Equal(2, fireball.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, fireball.Cost);
		}

		[Fact]
		public void FoxyFraud_OriginalReducesNextComboCard()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			var agent = CardPlayTestHelper.Hand(game, DiscountFixture.Agent);
			CardPlayTestHelper.PlayFromHand(game, "DMF_511");
			Assert.Equal(1, agent.Cost);
			CardPlayTestHelper.Play(game, agent, game.Player2.Hero);
			var second = CardPlayTestHelper.Hand(game, DiscountFixture.Agent);
			Assert.Equal(3, second.Cost);
		}
	}
}
