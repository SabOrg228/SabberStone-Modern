// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class ReforestationTest
    {
        [Theory]
        [InlineData(1, "CS2_029", "CS2_231")]
        [InlineData(2, "CS2_231", "CS2_029")]
        public void Reforestation_DrawsChosenType(int choice, string drawn, string left)
        {
            var game = CardPlayTestHelper.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_231");
            CardPlayTestHelper.PlayFromHand(game, "EDR_843", chooseOne: choice);
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == drawn);
            Assert.Contains(game.Player1.DeckZone, p => p.Card.Id == left);
        }

        [Fact]
        public void Reforestation_AfterThreeTurnsDrawsBoth()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Hand(game, "EDR_843");
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_231");
            var card = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "EDR_843t1");
            CardPlayTestHelper.Play(game, card);
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_029");
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_231");
        }

        [Fact]
        public void Reforestation_CountsOnlyOwnerTurnsAndCloneAdvancesIndependently()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029", "CS2_029");
            CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_029", "CS2_029", "CS2_029");
            var card = CardPlayTestHelper.Hand(game, "EDR_843");
            Assert.Equal(3, card[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(2, card[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(2, card[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PassRound(clone);
            Assert.Equal(1, Assert.Single(clone.Player1.HandZone, p => p.Card.Id == "EDR_843")[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Equal(2, card[GameTag.TAG_SCRIPT_DATA_NUM_1]);
        }
    }
}
