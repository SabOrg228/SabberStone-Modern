// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class RipperTest
    {
        [Fact]
        public void Ripper_CountsBothHealthIncreasesFromVampiricBlood()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.DEATHKNIGHT);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029");
            for (int i = 0; i < 3; i++) CardPlayTestHelper.Board(game.Player1, "CS2_231");
            CardPlayTestHelper.PlayFromHand(game, "CS2_062");
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "ETC_423");
            CardPlayTestHelper.PlayFromHand(game, "RLK_051");
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            Assert.Equal(3, Assert.Single(game.Player1.BoardZone, p => p.Card.Id == "ETC_423t").AttackDamage);
        }

        [Fact]
        public void Ripper_IncreasesWhenMaximumHealthGainRaisesCurrentHealth()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.DEATHKNIGHT);
            CardPlayTestHelper.PlayFromHand(game, "ETC_423");
            CardPlayTestHelper.PlayFromHand(game, "RLK_051");
            Assert.Equal(35, game.Player1.Hero.Health);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            Assert.Equal(2, Assert.Single(game.Player1.BoardZone, p => p.Card.Id == "ETC_423t").AttackDamage);
        }

        [Fact]
        public void Ripper_ArmorDamageAndHealingAtFullHealthDoNotIncreaseStats()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "EX1_606");
            CardPlayTestHelper.PlayFromHand(game, "ETC_423");
            CardPlayTestHelper.PlayFromHand(game, "CS2_062");
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.UseHeroPower(game, game.Player1.Hero);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            var token = Assert.Single(game.Player1.BoardZone, p => p.Card.Id == "ETC_423t");
            Assert.Equal(1, token.AttackDamage);
            Assert.Equal(1, token.Health);
        }

        [Fact]
        public void Ripper_CloneKeepsAndSeparatesWeaponProgress()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "ETC_423");
            CardPlayTestHelper.PlayFromHand(game, "CS2_062");
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.UseHeroPower(clone, clone.Player1.Hero);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            CardPlayTestHelper.Attack(clone, clone.Player1.Hero, clone.Player2.Hero);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PassRound(clone);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            CardPlayTestHelper.Attack(clone, clone.Player1.Hero, clone.Player2.Hero);
            Assert.Equal(2, Assert.Single(game.Player1.BoardZone, p => p.Card.Id == "ETC_423t").AttackDamage);
            Assert.Equal(3, Assert.Single(clone.Player1.BoardZone, p => p.Card.Id == "ETC_423t").AttackDamage);
        }

        [Fact]
        public void Ripper_CountsHealthChangesOnlyWhileEquippedOnOwnerTurn()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "CS2_062");
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "ETC_423");
            CardPlayTestHelper.PlayFromHand(game, "CS2_062");
            CardPlayTestHelper.UseHeroPower(game, game.Player1.Hero);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            var token = Assert.Single(game.Player1.BoardZone, p => p.Card.Id == "ETC_423t");
            Assert.Equal(3, token.AttackDamage);
            Assert.Equal(3, token.Health);
            Assert.True(token.HasLifeSteal);
        }
    }
}
