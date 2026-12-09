// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using System.Linq;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class WarlocTest
    {
        [Fact]
        public void Warloc_NextEligibleMurlocCostsHealthAndEffectIsConsumed()
        {
            var game = CardPlayTestHelper.NewGame();
            var eligible = CardPlayTestHelper.Hand(game, "EX1_506");
            var next = CardPlayTestHelper.Hand(game, "CS2_168");
            CardPlayTestHelper.PlayFromHand(game, "CATA_180");
            int mana = game.Player1.RemainingMana;
            int health = game.Player1.Hero.Health;
            Assert.True(eligible.CostsHealth);
            CardPlayTestHelper.Play(game, eligible);
            Assert.Equal(mana, game.Player1.RemainingMana);
            Assert.Equal(health - 2, game.Player1.Hero.Health);
            Assert.False(next.CostsHealth);
        }

        [Fact]
        public void Warloc_ExpensiveMurlocDoesNotConsumeEffect()
        {
            var game = CardPlayTestHelper.NewGame();
            var expensive = CardPlayTestHelper.Hand(game, "EX1_062");
            var eligible = CardPlayTestHelper.Hand(game, "CS2_168");
            CardPlayTestHelper.PlayFromHand(game, "CATA_180");
            Assert.False(expensive.CostsHealth);
            CardPlayTestHelper.Play(game, expensive);
            Assert.True(eligible.CostsHealth);
        }

        [Fact]
        public void Warloc_UsesCurrentCostAndCloneConsumesIndependently()
        {
            Game game = CardPlayTestHelper.NewGame();
            var discounted = CardPlayTestHelper.Hand(game, "EX1_062");
            var next = CardPlayTestHelper.Hand(game, "CS2_168");
            CardPlayTestHelper.PlayFromHand(game, "CATA_180");
            var octobot = CardPlayTestHelper.PlayFromHand(game, "BAR_320");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", (SabberStoneCore.Model.Entities.ICharacter)octobot);
            Assert.Equal(3, discounted.Cost);
            Assert.True(discounted.CostsHealth);
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.Play(clone, clone.Player1.HandZone.First(p => p.Card.Id == "EX1_062"));
            Assert.False(clone.Player1.HandZone.First(p => p.Card.Id == "CS2_168").CostsHealth);
            Assert.True(next.CostsHealth);
        }

        [Fact]
        public void Warloc_ReevaluatesMurlocWhenItsCostChangesInHand()
        {
            var game = CardPlayTestHelper.NewGame();
            var murloc = CardPlayTestHelper.Hand(game, "EX1_062");
            CardPlayTestHelper.PlayFromHand(game, "CATA_180");
            Assert.False(murloc.CostsHealth);
            var octobot = CardPlayTestHelper.PlayFromHand(game, "BAR_320");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", (SabberStoneCore.Model.Entities.ICharacter)octobot);
            Assert.Equal(3, murloc.Cost);
            Assert.True(murloc.CostsHealth);
        }
    }
}
