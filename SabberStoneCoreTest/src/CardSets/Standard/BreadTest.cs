// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class BreadTest
    {
        private static Game Pack()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.PlayFromHand(game, "VAC_525");
            Minion yeti = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
            yeti.AttackDamage = 6;
            CardPlayTestHelper.Hand(game, "CS2_024");
            CardPlayTestHelper.Hand(game, "CS2_172");
            game.Player1.Hero.Weapon.Durability = 1;
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            return game;
        }

        [Fact]
        public void VAC_525_TwoSlicesPackOnlyTheMinionsBetweenThemAndSummonThemForTwoMana()
        {
            Game game = Pack();
            Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "VAC_525t1");
            IPlayable sandwich = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "VAC_525t2");
            Assert.Equal(2, sandwich.Cost);
            Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_024");
            Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CS2_182" || p.Card.Id == "CS2_172");

            int manaBefore = game.Player1.UsedMana;
            CardPlayTestHelper.Play(game, sandwich);

            Assert.Equal(manaBefore + 2, game.Player1.UsedMana);
            Assert.Equal(2, game.Player1.BoardZone.Count);
            Minion yeti = Assert.Single(game.Player1.BoardZone, p => p.Card.Id == "CS2_182");
            Assert.Equal(6, yeti.AttackDamage);
            Assert.Equal(5, yeti.Health);
            Minion raptor = Assert.Single(game.Player1.BoardZone, p => p.Card.Id == "CS2_172");
            Assert.Equal(3, raptor.AttackDamage);
            Assert.Equal(2, raptor.Health);
        }

        [Fact]
        public void VAC_525_PackedPayloadIsIndependentWhenTheGameIsCloned()
        {
            Game game = Pack();
            IPlayable original = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "VAC_525t2");
            Game clone = game.Clone(resetRandomSeed: false);
            IPlayable copy = clone.Player1.HandZone.Single(p => p.Id == original.Id);
            CardPlayTestHelper.Play(clone, copy);
            Assert.Equal(2, clone.Player1.BoardZone.Count);
            Assert.Empty(game.Player1.BoardZone);
            Assert.Contains(original, game.Player1.HandZone);
            CardPlayTestHelper.Play(game, original);
            Assert.Equal(2, game.Player1.BoardZone.Count);
        }

        [Fact]
        public void VAC_525_DuplicatedSandwichRetainsBothPackedMinions()
        {
            Game game = Pack();
            game.Player1.BaseMana = 20;
            CardPlayTestHelper.PlayFromHand(game, "TTN_940", chooseOne: 2);
            IPlayable[] sandwiches = game.Player1.HandZone.Where(p => p.Card.Id == "VAC_525t2").ToArray();
            Assert.Equal(2, sandwiches.Length);
            CardPlayTestHelper.Play(game, sandwiches[0]);
            CardPlayTestHelper.Play(game, sandwiches[1]);
            Assert.Equal(2, game.Player1.BoardZone.Count(p => p.Card.Id == "CS2_182"));
            Assert.Equal(2, game.Player1.BoardZone.Count(p => p.Card.Id == "CS2_172"));
        }
    }
}
