// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class ConductivityTest
	{
		[Fact]
		public void ConductivityAppliesTheNextSpellOnlyToLegalAdjacentTargets()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion legalNeighbor = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion center = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Minion elusiveNeighbor = CardPlayTestHelper.Board(game.Player2, "NEW1_023");
			CardPlayTestHelper.PlayFromHand(game, "YOG_522");
			IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_024");
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, spell, legalNeighbor));
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, elusiveNeighbor));

			CardPlayTestHelper.Play(game, spell, center);
			Assert.Equal(3, center.Damage);
			Assert.Equal(3, legalNeighbor.Damage);
			Assert.Equal(0, elusiveNeighbor.Damage);
			Assert.True(center.IsFrozen);
			Assert.True(legalNeighbor.IsFrozen);
			Assert.False(elusiveNeighbor.IsFrozen);

			CardPlayTestHelper.PlayFromHand(game, "CS2_024", center);
			Assert.Equal(6, center.Damage);
			Assert.Equal(3, legalNeighbor.Damage);
			Assert.Equal(0, elusiveNeighbor.Damage);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void ConductivityExpiresAfterTheNextSpellOrTheEndOfTheTurn(bool castUntargeted)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion center = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "YOG_522");
			if (castUntargeted)
				CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			else
				CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.PlayFromHand(game, "CS2_024", center);
			Assert.Equal(3, center.Damage);
			Assert.Equal(0, left.Damage);
			Assert.Equal(0, right.Damage);
		}
	}
}
