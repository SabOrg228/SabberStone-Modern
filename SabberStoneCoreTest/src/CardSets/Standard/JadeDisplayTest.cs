// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class JadeDisplayTest
    {
        [Fact]
        public void JadeDisplay_StacksDeathrattlesAndCloneIsIndependent()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(game.Player1);
            CardPlayTestHelper.PlayFromHand(game, "TOY_803");
            CardPlayTestHelper.PlayFromHand(game, "TOY_803");
            var jade = game.Player1.BoardZone.Where(m => m.Card.Id == "TOY_803").ToArray();
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", jade[0]);
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PlayFromHand(clone, "CS2_029", clone.Player1.BoardZone.Single(m => m.Card.Id == "TOY_803"));
            CardPlayTestHelper.PlayFromHand(clone, "CS2_023");
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            var upgraded = clone.Player1.HandZone.Where(p => p.Card.Id == "TOY_803").Cast<SabberStoneCore.Model.Entities.Minion>().ToArray();
            var original = game.Player1.HandZone.Where(p => p.Card.Id == "TOY_803").Cast<SabberStoneCore.Model.Entities.Minion>().ToArray();
            Assert.Equal(2, upgraded.Length);
            Assert.Equal(2, original.Length);
            Assert.All(upgraded, m => Assert.Equal(3, m.AttackDamage));
            Assert.All(original, m => Assert.Equal(2, m.AttackDamage));
        }

        [Fact]
        public void JadeDisplay_DeathBuffsFriendlyCopiesAndShufflesTwo()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(game.Player1);
            CardPlayTestHelper.PlayFromHand(game, "TOY_803");
            CardPlayTestHelper.PlayFromHand(game, "TOY_803");
            var jade = game.Player1.BoardZone.Where(m => m.Card.Id == "TOY_803").ToArray();
            var enemy = CardPlayTestHelper.Board(game.Player2, "TOY_803");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", jade[0]);
            Assert.Equal(2, jade[1].AttackDamage);
            Assert.Equal(2, jade[1].Health);
            Assert.Equal(1, enemy.AttackDamage);
            Assert.Equal(2, game.Player1.DeckZone.Count(p => p.Card.Id == "TOY_803"));
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            var copies = game.Player1.HandZone.Where(p => p.Card.Id == "TOY_803").ToArray();
            Assert.Equal(2, copies.Length);
            Assert.All(copies, p => { Assert.Equal(2, ((SabberStoneCore.Model.Entities.Minion)p).AttackDamage); Assert.Equal(2, ((SabberStoneCore.Model.Entities.Minion)p).Health); });
        }
    }
}
