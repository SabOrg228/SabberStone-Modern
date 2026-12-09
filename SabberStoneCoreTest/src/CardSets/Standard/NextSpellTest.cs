// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class NextSpellTest
	{
		[Fact]
		public void SolarEclipse_RepeatsOnlyTheNextSpellOnItsTarget()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "DMF_058");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Assert.Equal(18, game.Player2.Hero.Health);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(17, game.Player2.Hero.Health);
		}

		[Fact]
		public void SolarEclipse_UnusedEffectExpiresAtEndOfTurn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "DMF_058");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Assert.Equal(24, game.Player2.Hero.Health);
		}
	}
}
