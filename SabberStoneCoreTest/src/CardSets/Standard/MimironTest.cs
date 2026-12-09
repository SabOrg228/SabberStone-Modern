// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class MimironTest
    {
        [Fact]
        public void CoreFlamestrike_UsesItsPrintedFiveDamage()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_200");
            CardPlayTestHelper.PlayFromHand(g, "CORE_CS2_032");
            Assert.Equal(5, target.Damage);
            Assert.Equal(2, target.Health);
        }

        [Fact]
        public void LegacyFlamestrike_RetainsItsFourDamageContract()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_200");
            CardPlayTestHelper.PlayFromHand(g, "VAN_CS2_032");
            Assert.Equal(4, target.Damage);
            Assert.Equal(3, target.Health);
        }

        private static readonly string[] ExpectedPool = ("EX1_544 NEW1_017 DRG_401 EX1_066 FP1_017 LOOT_111 SCH_713 TRL_514 UNG_807 " +
            "AV_126 AV_138 CS2_203 DED_523 DRG_068 DRG_071 EX1_590 LOOT_132 REV_023 REV_378 " +
            "TSC_926 AV_135 EX1_002 EX1_005 OG_254 BOT_540 BT_729 CFM_652 DRG_069 EX1_085 " +
            "GIL_623 REV_946 GIL_124 ICC_701 GVG_121").Split(' ');

        [Fact]
        public void Mimiron_DormantFriendlyMechDoesNotEnableDiscover()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion mech = CardPlayTestHelper.Board(g.Player1, "GVG_058");
            CardPlayTestHelper.PlayFromHand(g, "BT_737", mech);
            Assert.True(mech.Untouchable);
            CardPlayTestHelper.PlayFromHand(g, "BE_588");
            Assert.Null(g.Player1.Choice);
        }

        [Fact]
        public void Mimiron_WithoutAnotherFriendlyMechDoesNotDiscover()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Board(g.Player2, "GVG_058");
            Minion mimiron = (Minion)CardPlayTestHelper.PlayFromHand(g, "BE_588");
            Assert.False(mimiron.IsRace(Race.MECHANICAL));
            Assert.Null(g.Player1.Choice);
            Assert.Empty(g.Player1.HandZone);
        }

        [Fact]
        public void Mimiron_WithFriendlyMechOffersThreeDistinctCardsAndGivesThePick()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Board(g.Player1, "GVG_058");
            CardPlayTestHelper.PlayFromHand(g, "BE_588");
            Card[] offers = CardPlayTestHelper.ChoiceCards(g);
            Assert.Equal(3, offers.Length);
            Assert.Equal(3, offers.Select(c => c.Id).Distinct().Count());
            Assert.All(offers, c => Assert.Contains(c.Id, ExpectedPool));
            IPlayable pick = CardPlayTestHelper.Pick(g, 1);
            Assert.Same(pick, Assert.Single(g.Player1.HandZone));
            Assert.Equal(offers[1].Id, pick.Card.Id);
        }

        [Fact]
        public void Mimiron_ApproximateSelectorRespondsToWeaponAndRetainsRandomAlternatives()
        {
            int withWeapon = 0, withoutWeapon = 0;
            for (int seed = 1; seed <= 80; seed++)
            {
                foreach (bool armed in new[] { false, true })
                {
                    Game g = FixtureGameBuilder.NewGame(seed: seed);
                    if (armed)
                    {
                        CardPlayTestHelper.EndTurn(g);
                        CardPlayTestHelper.PlayFromHand(g, "CS2_106");
                        CardPlayTestHelper.EndTurn(g);
                    }
                    CardPlayTestHelper.Board(g.Player1, "GVG_058");
                    CardPlayTestHelper.PlayFromHand(g, "BE_588");
                    Assert.All(CardPlayTestHelper.ChoiceCards(g), c => Assert.Contains(c.Id, ExpectedPool));
                    if (!CardPlayTestHelper.ChoiceCards(g).Any(c => c.Id == "EX1_066")) continue;
                    if (armed) withWeapon++; else withoutWeapon++;
                }
            }
            Assert.True(withWeapon > withoutWeapon);
            Assert.InRange(withWeapon, 1, 79);
        }

        [Fact]
        public void Mimiron_PendingChoiceClonesAndPickingInCloneDoesNotChangeTheOriginal()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Board(g.Player1, "GVG_058");
            CardPlayTestHelper.PlayFromHand(g, "BE_588");
            Game clone = g.Clone(resetRandomSeed: false, history: g.History);
            Assert.Equal(CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id), CardPlayTestHelper.ChoiceCards(clone).Select(c => c.Id));
            CardPlayTestHelper.Pick(clone, 0);
            Assert.Empty(g.Player1.HandZone);
            Assert.NotNull(g.Player1.Choice);
            Assert.Single(clone.Player1.HandZone);
        }
    }
}
