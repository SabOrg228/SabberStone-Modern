// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class OverloadTest
    {
        [Fact]
        public void Hornswog_CountsOverloadedCrystalsBeforeAndAfterDrawingAndCopiesHistory()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(game, "EX1_238", game.Player2.Hero);
            var hornswog = CardPlayTestHelper.Hand(game, "END_030");
            Assert.Equal(5, hornswog.Cost);
            CardPlayTestHelper.PlayFromHand(game, "EX1_241", game.Player2.Hero);
            Assert.Equal(3, hornswog.Cost);
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PlayFromHand(clone, "EX1_238", clone.Player2.Hero);
            Assert.Equal(2, clone.Player1.HandZone.Single(p => p.Card.Id == "END_030").Cost);
            Assert.Equal(3, hornswog.Cost);
            CardPlayTestHelper.Play(game, hornswog);
            var played = Assert.Single(game.Player1.BoardZone, p => p.Card.Id == "END_030");
            Assert.True(played.HasTaunt);
            CardPlayTestHelper.EndTurn(game);
            var fireball = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
            Assert.Null(CardPlayTestHelper.PlayOption(game, fireball, played));
            Assert.NotNull(CardPlayTestHelper.PlayOption(game, fireball, game.Player1.Hero));
        }
    }
}
