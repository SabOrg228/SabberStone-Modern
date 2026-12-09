// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class ThirstyDrifterTest
    {
        [Fact]
        public void ThirstyDrifter_CountsBaseCostRatherThanManaPaid()
        {
            Game game = CardPlayTestHelper.NewGame();
            var drifter = CardPlayTestHelper.Hand(game, "WW_387");
            Assert.Equal(6, drifter.Cost);
            var discountedOne = CardPlayTestHelper.Hand(game, "CS2_168");
            var discountedFour = CardPlayTestHelper.Hand(game, "CS2_029");
            var firstOctobot = CardPlayTestHelper.PlayFromHand(game, "BAR_320");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", (SabberStoneCore.Model.Entities.ICharacter)firstOctobot);
            Assert.Equal(0, discountedOne.Cost);
            CardPlayTestHelper.Play(game, discountedOne);
            Assert.Equal(4, drifter.Cost); // One Octo-bot discount and one 1-Cost card.
            var secondOctobot = CardPlayTestHelper.PlayFromHand(game, "BAR_320");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", (SabberStoneCore.Model.Entities.ICharacter)secondOctobot);
            var thirdOctobot = CardPlayTestHelper.PlayFromHand(game, "BAR_320");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", (SabberStoneCore.Model.Entities.ICharacter)thirdOctobot);
            Assert.Equal(1, discountedFour.Cost);
            Assert.Equal(2, drifter.Cost);
            CardPlayTestHelper.Play(game, discountedFour, game.Player2.Hero);
            Assert.Equal(2, drifter.Cost);
        }

        [Fact]
        public void ThirstyDrifter_UsesOwnerHistoryAndCloneHistoryIsIndependent()
        {
            Game game = CardPlayTestHelper.NewGame();
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029");
            CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_029", "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "CS2_168");
            var drifter = CardPlayTestHelper.Hand(game, "WW_387");
            Assert.Equal(5, drifter.Cost);
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PlayFromHand(clone, "CS2_168");
            Assert.Equal(4, clone.Player1.HandZone.First(p => p.Card.Id == "WW_387").Cost);
            Assert.Equal(5, drifter.Cost);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_168");
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(5, drifter.Cost);
        }

        [Fact]
        public void ThirstyDrifter_AutomaticallyCastOneCostSpellDoesNotCount()
        {
            Game game = CardPlayTestHelper.NewGame();
            CardPlayTestHelper.Deck(game.Player1, "EX1_277");
            var drifter = CardPlayTestHelper.Hand(game, "WW_387");
            CardPlayTestHelper.PlayFromHand(game, "TLC_438");
            Assert.Equal(6, drifter.Cost);
        }
    }
}
