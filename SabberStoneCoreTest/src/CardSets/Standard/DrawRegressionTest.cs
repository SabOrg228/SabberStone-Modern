// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class DrawRegressionTest
    {
        [Fact]
        public void Colifero_WhenShenanigansTurnsTheDrawIntoASpell_LeavesTheOtherMinionsIntact()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.ROGUE);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "YOP_017");
            CardPlayTestHelper.Deck(game.Player1, "CS2_008");
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(1, game.Player1.NumCardsDrawnThisTurn);
            Minion original = CardPlayTestHelper.Board(game.Player1, "CS2_168");
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "TOY_703");
            Assert.Contains(original, game.Player1.BoardZone);
            Assert.Equal("CS2_168", original.Card.Id);
            Assert.Contains(game.Player1.HandZone, card => card.Card.Type == CardType.SPELL && card.Card.Id == "EX1_014t");
            Assert.Empty(game.Player2.SecretZone);
        }
    }
}
