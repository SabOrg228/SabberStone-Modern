// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class ShattershamblerTest
    {
        [Fact]
        public void Shattershambler_StacksAndCloneConsumesIndependently()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "TID_078");
            CardPlayTestHelper.PlayFromHand(game, "TID_078");
            var card = CardPlayTestHelper.Hand(game, "EX1_096");
            CardPlayTestHelper.PlayFromHand(game, "CS2_231");
            Assert.Equal(0, card.Cost);
            Game clone = game.Clone(resetRandomSeed: false);
            var copied = clone.Player1.HandZone.Single(p => p.Card.Id == "EX1_096");
            CardPlayTestHelper.Play(clone, copied);
            Assert.Contains(copied, clone.Player1.GraveyardZone);
            Assert.Equal(0, card.Cost);
            var next = CardPlayTestHelper.Hand(clone, "EX1_096");
            CardPlayTestHelper.PlayFromHand(clone, "CS2_231");
            Assert.Equal(2, next.Cost);
        }

        [Fact]
        public void Shattershambler_DiscountsAndKillsNextDeathrattleOnly()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029");
            var first = CardPlayTestHelper.Hand(game, "EX1_096");
            var second = CardPlayTestHelper.Hand(game, "EX1_096");
            CardPlayTestHelper.PlayFromHand(game, "TID_078");
            Assert.Equal(1, first.Cost);
            CardPlayTestHelper.PlayFromHand(game, "CS2_231");
            Assert.Equal(1, first.Cost);
            CardPlayTestHelper.Play(game, first);
            Assert.Contains(first, game.Player1.GraveyardZone);
            Assert.Equal(2, second.Cost);
            Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_029");
        }

        [Fact]
        public void Shattershambler_AllowsBattlecryBeforeDeathrattle()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
            var libram = CardPlayTestHelper.Hand(game, "GDB_137");
            CardPlayTestHelper.PlayFromHand(game, "TID_078");
            CardPlayTestHelper.PlayFromHand(game, "GDB_721");
            Assert.DoesNotContain(game.Player1.BoardZone, p => p.Card.Id == "GDB_721");
            Assert.Equal(1, libram.Cost);
        }
    }
}
