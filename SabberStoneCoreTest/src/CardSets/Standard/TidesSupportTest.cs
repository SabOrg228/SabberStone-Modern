// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TidesSupportTest
	{
		[Theory]
		[InlineData(false, 3, 4)]
		[InlineData(true, 2, 2)]
		public void SpiritOfTheTides_NeedsUnspentManaAtItsOwnersTurnEnd(bool spendAll, int attack, int health)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion spirit = FixtureGameBuilder.PlayMinion(game, "TID_000");
			if (spendAll)
			{
				CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
				CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
				Assert.Equal(0, game.Player1.RemainingMana);
			}
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(attack, spirit.AttackDamage);
			Assert.Equal(health, spirit.Health);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(attack, spirit.AttackDamage);
			Assert.Equal(health, spirit.Health);
		}
	}
}
