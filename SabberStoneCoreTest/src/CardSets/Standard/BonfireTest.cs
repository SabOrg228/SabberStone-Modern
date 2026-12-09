// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using System.Linq;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class BonfireTest
    {
        [Fact]
        public void Bonfire_DiscountsOnlyNextDeathrattleWhenTargetDies()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
            var dead = CardPlayTestHelper.Board(game.Player2, "CS2_231");
            var first = CardPlayTestHelper.Hand(game, "EX1_096");
            var second = CardPlayTestHelper.Hand(game, "EX1_096");
            CardPlayTestHelper.PlayFromHand(game, "VAC_952", dead);
            Assert.Equal(0, first.Cost);
            Assert.Equal(0, second.Cost);
            CardPlayTestHelper.Play(game, first);
            Assert.Equal(2, second.Cost);
        }

        [Fact]
        public void Bonfire_DoesNotDiscountWhenTargetSurvives()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
            var target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            var card = CardPlayTestHelper.Hand(game, "EX1_096");
            CardPlayTestHelper.PlayFromHand(game, "VAC_952", target);
            Assert.Equal(2, card.Cost);
        }

        [Fact]
        public void Bonfire_DivineShieldPreventsDiscountAndNonDeathrattleDoesNotConsumeIt()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
            var shielded = CardPlayTestHelper.Board(game.Player2, "CS2_231");
            shielded.HasDivineShield = true;
            var card = CardPlayTestHelper.Hand(game, "EX1_096");
            CardPlayTestHelper.PlayFromHand(game, "VAC_952", shielded);
            Assert.Equal(2, card.Cost);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "VAC_952", shielded);
            Assert.Equal(0, card.Cost);
            CardPlayTestHelper.PlayFromHand(game, "CS2_231");
            Assert.Equal(0, card.Cost);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(0, card.Cost);
        }

        [Fact]
        public void Bonfire_MultipleBonfiresDiscountTheSameNextDeathrattle()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Deck(game.Player1, "EX1_110", "EX1_110", "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "VAC_952", CardPlayTestHelper.Board(game.Player2, "CS2_231"));
            CardPlayTestHelper.PlayFromHand(game, "VAC_952", CardPlayTestHelper.Board(game.Player2, "CS2_231"));
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            var cards = game.Player1.HandZone.Where(p => p.Card.Id == "EX1_110").ToArray();
            Assert.Equal(2, cards.Length);
            var first = cards[0];
            var second = cards[1];
            Assert.Equal(6, first.Card.Cost);
            Assert.Equal(0, first.Cost);
            CardPlayTestHelper.Play(game, first);
            Assert.Equal(6, second.Cost);
        }
    }
}
