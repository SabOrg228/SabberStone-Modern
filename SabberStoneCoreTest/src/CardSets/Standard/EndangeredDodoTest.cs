// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class EndangeredDodoTest
    {
        [Fact]
        public void EndangeredDodo_BuffsAndSummonsCopyAtTenHealth()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            g.Player1.Hero.Damage = 20;
            CardPlayTestHelper.PlayFromHand(g, "TIME_703");
            Assert.Equal(2, g.Player1.BoardZone.Count);
            Assert.All(g.Player1.BoardZone, m =>
            {
                Assert.Equal("TIME_703", m.Card.Id);
                Assert.Equal(10, m.AttackDamage);
                Assert.Equal(10, m.Health);
            });
        }

        [Fact]
        public void HighborneMentor_GivesPupilAndDiscoversExpensiveSpell()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            CardPlayTestHelper.PlayFromHand(g, "TIME_704");
            Card[] choices = CardPlayTestHelper.ChoiceCards(g);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, c => { Assert.Equal(CardType.SPELL, c.Type); Assert.True(c.Cost >= 7); });
            IPlayable picked = CardPlayTestHelper.Pick(g, 0);
            IPlayable pupil = Assert.Single(g.Player1.HandZone, p => p.Card.Id == "TIME_704t");
            Assert.Equal(picked.Card.AssetId, pupil[(GameTag)90938]);
            CardPlayTestHelper.Play(g, pupil);
            Assert.Contains(g.Player1.BoardZone, p => p.Card.Id == "TIME_704t");
        }

        [Fact]
        public void UndefeatedChampion_FillsOpponentBoardWithOneCostMinions()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.PlayFromHand(g, "TIME_872");
            Assert.Equal(7, g.Player2.BoardZone.Count);
            Assert.All(g.Player2.BoardZone, m => Assert.Equal(1, m.Card.Cost));
        }

        [Fact]
        public void Torga_DrawsKindredAndMatchingTribe()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.Deck(g.Player1, "CS2_023", "CS2_125", "DINO_435");
            CardPlayTestHelper.PlayFromHand(g, "TLC_102");
            Assert.Equal(new[] { "CS2_125", "DINO_435" }, g.Player1.HandZone.Select(p => p.Card.Id).OrderBy(id => id));
        }

        [Fact]
        public void Stormbrewer_DamagesDefenderBeforeCombat()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(g, "CS2_033");
            CardPlayTestHelper.PassRound(g);
            CardPlayTestHelper.PassRound(g);
            Minion source = CardPlayTestHelper.Board(g.Player1, "TLC_107");
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_181");
            int healthBefore = target.Health;
            CardPlayTestHelper.Attack(g, source, target);
            Assert.Equal(healthBefore - source.AttackDamage - 3, target.Health);
            Assert.Equal(2, source.Health);
        }

        [Fact]
        public void AncientStegodon_AppliesEachChosenAdaptation()
        {
            foreach (string option in new[] { "UNG_999t6", "UNG_999t13", "UNG_999t14" })
            {
                Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
                Minion stegodon = (Minion)CardPlayTestHelper.PlayFromHand(g, "TLC_242");
                Card[] choices = CardPlayTestHelper.ChoiceCards(g);
                Assert.Equal(3, choices.Length);
                int index = System.Array.FindIndex(choices, card => card.Id == option);
                Assert.InRange(index, 0, 2);
                CardPlayTestHelper.Pick(g, index);
                if (option == "UNG_999t6")
                    Assert.True(stegodon.HasTaunt);
                else if (option == "UNG_999t13")
                    Assert.True(stegodon.Poisonous);
                else
                {
                    Assert.Equal(2, stegodon.AttackDamage);
                    Assert.Equal(6, stegodon.Health);
                }
            }
        }

        [Fact]
        public void PrimalSabretooth_CopiesVictimAfterKillingIt()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            Minion source = CardPlayTestHelper.Board(g.Player1, "TLC_247");
            Minion victim = CardPlayTestHelper.Board(g.Player2, "CS2_101t");
            CardPlayTestHelper.Attack(g, source, victim);
            Assert.Equal("CS2_101t", Assert.Single(g.Player1.HandZone).Card.Id);
        }

        [Fact]
        public void CraterGator_PreventsEnemyHeroHealing()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
            g.Player2.Hero.Damage = 5;
            Minion gator = (Minion)CardPlayTestHelper.PlayFromHand(g, "TLC_250");
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.UseHeroPower(g, g.Player2.Hero);
            Assert.Equal(25, g.Player2.Hero.Health);
            CardPlayTestHelper.EndTurn(g);
            FixtureGameBuilder.Kill(g, gator);
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.UseHeroPower(g, g.Player2.Hero);
            Assert.Equal(27, g.Player2.Hero.Health);
        }

        [Fact]
        public void WhisperingStone_GivesTwoHealthCostFelSpells()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            Minion m = CardPlayTestHelper.Board(g.Player1, "TLC_467");
            FixtureGameBuilder.Kill(g, m);
            Assert.Equal(2, g.Player1.HandZone.Count);
            Assert.All(g.Player1.HandZone, p =>
            {
                Assert.Equal(CardType.SPELL, p.Card.Type);
                Assert.Equal(7, p.Card[GameTag.SPELL_SCHOOL]);
                Assert.True(p.CostsHealth);
            });
        }

        [Fact]
        public void TunnelTerror_GivesTwoTemporaryTwoCostMinions()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            Minion m = CardPlayTestHelper.Board(g.Player1, "TLC_469");
            FixtureGameBuilder.Kill(g, m);
            Assert.Equal(2, g.Player1.HandZone.Count);
            Assert.All(g.Player1.HandZone, p =>
            {
                Assert.Equal(CardType.MINION, p.Card.Type);
                Assert.Equal(2, p.Card.Cost);
                Assert.Equal(1, p[GameTag.TEMPORARY]);
            });
        }

        [Fact]
        public void SpinelSpellstone_UpgradesAfterEachFiveCorpses()
        {
            Game g = SabberStoneCoreTest.Basic.DeathKnightTestHelper.CreateGame();
            CardPlayTestHelper.Hand(g, "TOY_825");
            Minion[] baggers = new Minion[5];

            for (int i = 0; i < 5; i++)
                baggers[i] = (Minion)SabberStoneCoreTest.Basic.DeathKnightTestHelper.Play(g, "RLK_503");

            IPlayable firstUpgrade = Assert.Single(g.Player1.HandZone, p => p.Card.Id == "TOY_825t");
            Assert.Equal(5, firstUpgrade[(GameTag)90939]);

            for (int i = 0; i < 4; i++)
                FixtureGameBuilder.Kill(g, baggers[i]);

            Assert.Equal(9, firstUpgrade[(GameTag)90939]);
            FixtureGameBuilder.Kill(g, baggers[4]);

            IPlayable secondUpgrade = Assert.Single(g.Player1.HandZone, p => p.Card.Id == "TOY_825t2");
            Assert.Equal(10, secondUpgrade[(GameTag)90939]);
        }

    }
}
