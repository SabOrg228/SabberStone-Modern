// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using System.Linq;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class LoveTest
    {
        [Fact]
        public void Love_MultipleCopiesStackAndCloneExpiresIndependently()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029", "CS2_029");
            CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_029", "CS2_029", "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "ETC_335");
            CardPlayTestHelper.PlayFromHand(game, "ETC_335");
            var spell = CardPlayTestHelper.Hand(game, "CS2_029");
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(0, spell.Cost);
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PassRound(clone);
            Assert.Equal(4, clone.Player1.HandZone.First(p => p.Card.Id == "CS2_029").Cost);
            Assert.Equal(0, spell.Cost);
        }

        [Fact]
        public void Love_DiscountsFirstPlayedSpellOnLaterTurnsAndExpiresAfterSkipping()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029", "CS2_029");
            CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_029", "CS2_029", "CS2_029");
            var first = CardPlayTestHelper.Hand(game, "CS2_029");
            var second = CardPlayTestHelper.Hand(game, "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "ETC_335");
            Assert.Equal(4, first.Cost);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(2, first.Cost);
            CardPlayTestHelper.Play(game, first, game.Player2.Hero);
            Assert.Equal(4, second.Cost);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(2, second.Cost);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(4, second.Cost);
        }

        [Fact]
        public void Love_AutomaticallyCastSpellDoesNotCountAsPlayed()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "ETC_335");
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.Deck(game.Player1, "CS2_008");
            var fireball = CardPlayTestHelper.Hand(game, "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "TLC_438");
            Assert.Equal(2, fireball.Cost);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(4, fireball.Cost);
        }
    }
}
