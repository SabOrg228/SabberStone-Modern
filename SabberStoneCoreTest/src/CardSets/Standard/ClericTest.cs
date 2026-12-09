// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class ClericTest
    {
        [Fact]
        public void SpiritLash_EmitsOneHealEventForAllDamage()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            game.Player1.Hero.Damage = 20;
            CardPlayTestHelper.PlayFromHand(game, "EX1_001");
            var lightwarden = Assert.Single(game.Player1.BoardZone, p => p.Card.Id == "EX1_001");
            for (int i = 0; i < 3; i++) CardPlayTestHelper.Board(game.Player2, "CS2_231");
            CardPlayTestHelper.PlayFromHand(game, "ICC_802");
            Assert.Equal(14, game.Player1.Hero.Health);
            Assert.Equal(3, lightwarden.AttackDamage);
        }

        [Fact]
        public void Cleric_DevouringPlagueIncreasesEachSeparateLifestealHit()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            game.Player1.Hero.Damage = 20;
            CardPlayTestHelper.PlayFromHand(game, "CATA_216");
            CardPlayTestHelper.Board(game.Player2, "CS2_200");
            CardPlayTestHelper.PlayFromHand(game, "BAR_311");
            Assert.Equal(22, game.Player1.Hero.Health);
        }

        [Fact]
        public void Cleric_SpiritLashAppliesBonusOnceToCombinedLifesteal()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            game.Player1.Hero.Damage = 20;
            CardPlayTestHelper.PlayFromHand(game, "CATA_216");
            CardPlayTestHelper.Board(game.Player2, "CS2_231");
            CardPlayTestHelper.Board(game.Player2, "CS2_231");
            CardPlayTestHelper.Board(game.Player2, "CS2_231");
            CardPlayTestHelper.PlayFromHand(game, "ICC_802");
            Assert.Equal(16, game.Player1.Hero.Health);
        }

        [Fact]
        public void Cleric_BonusesStackAndApplyToHealingConvertedToDamage()
        {
            Game stack = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            stack.Player1.Hero.Damage = 20;
            CardPlayTestHelper.PlayFromHand(stack, "CATA_216");
            CardPlayTestHelper.PlayFromHand(stack, "CATA_216");
            CardPlayTestHelper.PlayFromHand(stack, "AT_055", stack.Player1.Hero);
            Assert.Equal(19, stack.Player1.Hero.Health);

            Game converted = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(converted, "CATA_216");
            CardPlayTestHelper.PlayFromHand(converted, "EX1_591");
            CardPlayTestHelper.PlayFromHand(converted, "AT_055", converted.Player2.Hero);
            Assert.Equal(23, converted.Player2.Hero.Health);
        }

        [Fact]
        public void Cleric_IncreasesSpellAndHeroPowerHealingForOwnerOnly()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST, CardClass.PRIEST);
            game.Player1.Hero.Damage = 20;
            game.Player2.Hero.Damage = 10;
            CardPlayTestHelper.PlayFromHand(game, "CATA_216");
            CardPlayTestHelper.PlayFromHand(game, "AT_055", game.Player1.Hero);
            Assert.Equal(17, game.Player1.Hero.Health);
            CardPlayTestHelper.UseHeroPower(game, game.Player1.Hero);
            Assert.Equal(21, game.Player1.Hero.Health);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
            Assert.Equal(22, game.Player2.Hero.Health);
        }

        [Fact]
        public void Cleric_IncreasesLifestealAndCloneKeepsIndependentBonus()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            game.Player1.Hero.Damage = 20;
            CardPlayTestHelper.PlayFromHand(game, "CATA_216");
            Game clone = game.Clone(resetRandomSeed: false);
            var target = CardPlayTestHelper.Board(clone.Player2, "CS2_200");
            CardPlayTestHelper.PlayFromHand(clone, "EDR_460t", target);
            Assert.Equal(18, clone.Player1.Hero.Health);
            Assert.Equal(10, game.Player1.Hero.Health);
        }

        [Fact]
        public void Cleric_BonusIsAppliedBeforeDoublingSpellHealing()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            game.Player1.Hero.Damage = 20;
            CardPlayTestHelper.PlayFromHand(game, "CATA_216");
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "EX1_350");
            CardPlayTestHelper.PlayFromHand(game, "AT_055", game.Player1.Hero);
            Assert.Equal(24, game.Player1.Hero.Health);
        }
    }
}
