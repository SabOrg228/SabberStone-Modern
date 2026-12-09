// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class GrowingTest
	{
		[Theory]
		[InlineData(0)] [InlineData(1)] [InlineData(2)]
		public void RafaamsLastStand_DamagesTwoDifferentEnemiesAndGrowsEachTurn(int turns)
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			var spell = CardPlayTestHelper.Hand(game, "CATA_498");
			for (int i = 0; i < turns; i++) CardPlayTestHelper.PassRound(game);
			var one = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			var two = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			var friendly = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(2 + turns, one.Damage);
			Assert.Equal(2 + turns, two.Damage);
			Assert.Equal(0, friendly.Damage);
		}
	}
}
