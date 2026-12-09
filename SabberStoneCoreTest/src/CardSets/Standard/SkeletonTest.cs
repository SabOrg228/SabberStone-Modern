// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class SkeletonTest
	{
		[Theory]
		[InlineData(0, 0)]
		[InlineData(2, 4)]
		public void KelThuzadExplodesEachSkeletonThatDoesNotFit(int deadSkeletons, int damage)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			for (int i = 0; i < deadSkeletons; i++)
				FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "REV_845"));
			for (int i = 0; i < 6; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_231");
			int startingHealth = game.Player2.Hero.Health;

			CardPlayTestHelper.PlayFromHand(game, "REV_514");

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, "REV_845"));
			Assert.Equal(deadSkeletons, CardPlayTestHelper.Count(game.Player1.GraveyardZone, "REV_845"));
			Assert.Equal(startingHealth - damage, game.Player2.Hero.Health);
		}
	}
}
