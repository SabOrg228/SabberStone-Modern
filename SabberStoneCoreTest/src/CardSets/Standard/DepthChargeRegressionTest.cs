// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class DepthChargeRegressionTest
    {
        [Fact]
        public void DepthCharge_DoesNotDamageDormantMinionsOnEitherBoard()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
            var thori = CardPlayTestHelper.Board(game.Player1, "RLK_604");
            CardPlayTestHelper.PlayFromHand(game, "EX1_161", thori);
            Assert.True(thori.Untouchable);
            var other = CardPlayTestHelper.Board(game.Player1, "CS2_231");
            CardPlayTestHelper.Board(game.Player2, "DRG_078");
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(0, thori.Damage);
            Assert.False(thori.ToBeDestroyed);
            Assert.True(thori.Untouchable);
            Assert.DoesNotContain(other, game.Player1.BoardZone);
        }
    }
}
