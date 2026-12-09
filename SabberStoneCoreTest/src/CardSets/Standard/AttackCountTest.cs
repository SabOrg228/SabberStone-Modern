// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class AttackCountTest
    {
        [Fact]
        public void Muradin_CountsFriendlyHeroAttacks()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
            var spell = CardPlayTestHelper.Hand(game, "CATA_568");
            CardPlayTestHelper.PlayFromHand(game, "CS2_106");
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            Assert.Equal(8, spell.Cost);
        }

        [Fact]
        public void Muradin_CountsFriendlyAttacksBeforeAndAfterDrawAndCloneIsIndependent()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
            var attacker = CardPlayTestHelper.Board(game.Player1, "CS2_231");
            CardPlayTestHelper.Attack(game, attacker, game.Player2.Hero);
            var spell = CardPlayTestHelper.Hand(game, "CATA_568");
            Assert.Equal(8, spell.Cost);
            CardPlayTestHelper.EndTurn(game);
            var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");
            CardPlayTestHelper.Attack(game, enemy, game.Player1.Hero);
            Assert.Equal(8, spell.Cost);
            CardPlayTestHelper.EndTurn(game);
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.Attack(clone, clone.Player1.BoardZone[0], clone.Player2.Hero);
            Assert.Equal(7, clone.Player1.HandZone.Single(p => p.Card.Id == "CATA_568").Cost);
            Assert.Equal(8, spell.Cost);
            CardPlayTestHelper.Deck(clone.Player1, "CS2_029", "CS2_029");
            CardPlayTestHelper.Play(clone, clone.Player1.HandZone.Single(p => p.Card.Id == "CATA_568"));
            Assert.Equal(2, clone.Player1.HandZone.Count(p => p.Card.Id == "CS2_029"));
        }
    }
}
