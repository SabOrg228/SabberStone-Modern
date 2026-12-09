// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class RobocallerTest
    {
        [Fact]
        public void Robocaller_StartsAtEightAndDrawsEachDialledCost()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_008", "CS2_168", "CS2_029", "CS2_200");
            var robo = CardPlayTestHelper.Hand(game, "WORK_006");
            Assert.Equal(8, robo[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Equal(8, robo[GameTag.TAG_SCRIPT_DATA_NUM_2]);
            Assert.Equal(8, robo[(GameTag)2889]);
            robo[GameTag.TAG_SCRIPT_DATA_NUM_1] = 0;
            robo[GameTag.TAG_SCRIPT_DATA_NUM_2] = 1;
            robo[(GameTag)2889] = 4;
            CardPlayTestHelper.Play(game, robo);
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_008");
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_168");
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_029");
            Assert.Single(game.Player1.DeckZone);
        }

        [Fact]
        public void Robocaller_RepeatedNumberDrawsUpToThreeWithoutFatigue()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_168", "EX1_277");
            var robo = CardPlayTestHelper.Hand(game, "WORK_006");
            robo[GameTag.TAG_SCRIPT_DATA_NUM_1] = 1;
            robo[GameTag.TAG_SCRIPT_DATA_NUM_2] = 1;
            robo[(GameTag)2889] = 1;
            CardPlayTestHelper.Play(game, robo);
            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.Equal(30, game.Player1.Hero.Health);
        }

        [Fact]
        public void Robocaller_RedialsOnlyAtStartOfOwnersTurn()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029");
            CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_029", "CS2_029");
            var robo = CardPlayTestHelper.Hand(game, "WORK_006");
            // Sentinel values make the trigger observable even when the RNG legitimately rolls 8-8-8.
            robo[GameTag.TAG_SCRIPT_DATA_NUM_1] = 99;
            robo[GameTag.TAG_SCRIPT_DATA_NUM_2] = 99;
            robo[(GameTag)2889] = 99;
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(99, robo[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Equal(99, robo[GameTag.TAG_SCRIPT_DATA_NUM_2]);
            Assert.Equal(99, robo[(GameTag)2889]);
            CardPlayTestHelper.EndTurn(game);
            Assert.InRange(robo[GameTag.TAG_SCRIPT_DATA_NUM_1], 0, 9);
            Assert.InRange(robo[GameTag.TAG_SCRIPT_DATA_NUM_2], 0, 9);
            Assert.InRange(robo[(GameTag)2889], 0, 9);
        }
    }
}
