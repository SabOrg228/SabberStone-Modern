// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class ReplayFuzzTest
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CopiedMyraDeathrattle_RetainsTheDiscoveredEffectWithoutRecursing(bool deathGrowl)
        {
            Game g = null;
            Minion myra = null;
            for (int seed = 1; seed <= 500 && g == null; seed++)
            {
                Game candidate = FixtureGameBuilder.NewGame(seed: seed);
                Minion source = (Minion)CardPlayTestHelper.PlayFromHand(candidate, "BOT_243");
                int pick = Array.FindIndex(CardPlayTestHelper.ChoiceCards(candidate), c => c.Id == "EX1_016");
                if (pick < 0) continue;
                CardPlayTestHelper.Pick(candidate, pick);
                g = candidate;
                myra = source;
            }
            Assert.NotNull(g);
            Minion recipient;
            if (deathGrowl)
            {
                recipient = CardPlayTestHelper.Board(g.Player1, "CS2_231");
                CardPlayTestHelper.PlayFromHand(g, "ETC_424", myra);
            }
            else recipient = (Minion)CardPlayTestHelper.PlayFromHand(g, "LOE_019", myra);
            Enchantment copied = Assert.Single(recipient.AppliedEnchantments);
            Assert.Equal("EX1_016", copied.CapturedDeathrattleCard.Id);
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "EX1_161", recipient);
            Assert.IsType<GraveyardZone>(recipient.Zone);
            Assert.Same(g.Player1, enemy.Controller);
            Assert.Contains(enemy, g.Player1.BoardZone);
        }

        [Fact]
        public void ComposedBoardAndHandAuras_DoNotRemoveAnUnrelatedHandCostEffect()
        {
            Game g = null;
            for (int seed = 1; seed <= 500 && g == null; seed++)
            {
                Game candidate = FixtureGameBuilder.NewGame(seed: seed);
                CardPlayTestHelper.PlayFromHand(candidate, "CATA_470");
                int dragon = Array.FindIndex(CardPlayTestHelper.ChoiceCards(candidate), c => c.Id == "END_022");
                if (dragon < 0) continue;
                CardPlayTestHelper.Pick(candidate, dragon);
                int undead = Array.FindIndex(CardPlayTestHelper.ChoiceCards(candidate), c => c.Id == "ICC_700");
                if (undead < 0) continue;
                CardPlayTestHelper.Pick(candidate, undead);
                g = candidate;
            }
            Assert.NotNull(g);
            IPlayable creation = Assert.Single(g.Player1.HandZone);
            IPlayable drifter = CardPlayTestHelper.Hand(g, "WW_387");
            Assert.Contains(drifter.OngoingEffect, g.Auras);
            CardPlayTestHelper.Play(g, creation);
            Assert.Contains(drifter.OngoingEffect, g.Auras);
            Game clone = g.Clone(resetRandomSeed: false, history: g.History);
            Assert.Equal(drifter.Cost, clone.Player1.HandZone.Single(p => p.Id == drifter.Id).Cost);
            Assert.Equal(g.Hash(), clone.Hash());
        }

        [Fact]
        public void BloodDraw_HealthPaymentAuraDoesNotSurviveCastingOrChangeTheClone()
        {
            Game g = FixtureGameBuilder.NewGame();
            IPlayable spell = CardPlayTestHelper.Hand(g, "TIME_612");
            Assert.True(((Playable)spell).CostsHealth);
            CardPlayTestHelper.Play(g, spell);
            CardPlayTestHelper.Pick(g, 0);
            Assert.Equal(27, g.Player1.Hero.Health);
            Assert.Equal(0, g.Player1.UsedMana);
            Assert.Null(spell.OngoingEffect);
            Game clone = g.Clone(resetRandomSeed: false, history: g.History);
            Assert.Equal(g.Hash(), clone.Hash());
        }
    }
}
