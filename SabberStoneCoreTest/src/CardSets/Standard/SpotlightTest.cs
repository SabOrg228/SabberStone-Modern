// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using System.Linq;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class SpotlightTest
    {
        [Fact]
        public void Spotlight_CanBeTradedWithoutShield()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029");
            var spell = CardPlayTestHelper.Hand(game, "ETC_320");
            var trade = game.Player1.Options().Single(p => p.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(p.Source, spell));
            Assert.True(game.Process(trade));
            Assert.Contains(spell, game.Player1.DeckZone);
            Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_029");
        }

        [Fact]
        public void Spotlight_OnlyTargetsFriendlyShieldAndCreatesElemental()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
            var shielded = CardPlayTestHelper.Board(game.Player1, "EX1_008");
            var unshielded = CardPlayTestHelper.Board(game.Player1, "CS2_231");
            var enemy = CardPlayTestHelper.Board(game.Player2, "EX1_008");
            var spell = CardPlayTestHelper.Hand(game, "ETC_320");
            Assert.NotNull(CardPlayTestHelper.PlayOption(game, spell, shielded));
            Assert.Null(CardPlayTestHelper.PlayOption(game, spell, unshielded));
            Assert.Null(CardPlayTestHelper.PlayOption(game, spell, enemy));
            CardPlayTestHelper.Play(game, spell, shielded);
            Assert.False(shielded.HasDivineShield);
            var elemental = Assert.Single(game.Player1.BoardZone, p => p.Card.Id == "ETC_320t");
            Assert.Equal(5, elemental.AttackDamage);
            Assert.Equal(5, elemental.Health);
        }

        [Fact]
        public void Spotlight_CanUseHeroShield()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.PlayFromHand(game, "EDR_942");
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(1, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
            CardPlayTestHelper.PlayFromHand(game, "ETC_320", game.Player1.Hero);
            Assert.Equal(0, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
            Assert.Single(game.Player1.BoardZone, p => p.Card.Id == "ETC_320t");
        }

        [Fact]
        public void Spotlight_FullBoardStillRemovesShield()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
            var shielded = CardPlayTestHelper.Board(game.Player1, "EX1_008");
            for (int i = 0; i < 6; i++) CardPlayTestHelper.Board(game.Player1, "CS2_231");
            CardPlayTestHelper.PlayFromHand(game, "ETC_320", shielded);
            Assert.False(shielded.HasDivineShield);
            Assert.Equal(7, game.Player1.BoardZone.Count);
            Assert.DoesNotContain(game.Player1.BoardZone, p => p.Card.Id == "ETC_320t");
        }
    }
}
