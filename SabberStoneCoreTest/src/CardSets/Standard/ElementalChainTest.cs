// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class ElementalChainTest
    {
        [Fact]
        public void ElementalHints_UpdateOnPlayAndGapAndCloneIndependently()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029");
            CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_029", "CS2_029");
            var surger = CardPlayTestHelper.Hand(game, "WW_424");
            var lamp = CardPlayTestHelper.Hand(game, "VAC_442");
            Assert.Equal(0, surger[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Equal(1, lamp[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            CardPlayTestHelper.PlayFromHand(game, "UNG_809");
            Assert.Equal(1, surger[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Equal(2, lamp[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PassRound(clone);
            CardPlayTestHelper.PlayFromHand(clone, "UNG_809");
            Assert.Equal(2, clone.Player1.HandZone.Single(p => p.Card.Id == "WW_424")[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Equal(1, surger[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(0, surger[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Equal(1, lamp[GameTag.TAG_SCRIPT_DATA_NUM_1]);
        }

        [Fact]
        public void Lamplighter_CountsElementalTurnsAndResetsAfterGap()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029", "CS2_029");
            CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_029", "CS2_029", "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "UNG_809");
            CardPlayTestHelper.PlayFromHand(game, "VAC_442", game.Player2.Hero);
            Assert.Equal(28, game.Player2.Hero.Health);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "VAC_442", game.Player2.Hero);
            Assert.Equal(26, game.Player2.Hero.Health);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "VAC_442", game.Player2.Hero);
            Assert.Equal(25, game.Player2.Hero.Health);
        }

        [Fact]
        public void OverflowSurger_DoesNotCountItselfUntilBattlecryHasResolved()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "WW_424");
            Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "WW_424");
            CardPlayTestHelper.PlayFromHand(game, "UNG_809");
            CardPlayTestHelper.PlayFromHand(game, "WW_424");
            Assert.Equal(3, game.Player1.BoardZone.Count(m => m.Card.Id == "WW_424"));
        }

        [Fact]
        public void OverflowSurger_CopiesHandBuffedStats()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "UNG_809");
            var surger = CardPlayTestHelper.Hand(game, "WW_424");
            CardPlayTestHelper.PlayFromHand(game, "BAR_842");
            CardPlayTestHelper.Play(game, surger);
            var copies = game.Player1.BoardZone.Where(m => m.Card.Id == "WW_424").ToArray();
            Assert.Equal(2, copies.Length);
            Assert.All(copies, m => { Assert.Equal(6, m.AttackDamage); Assert.Equal(5, m.Health); });
        }
    }
}
