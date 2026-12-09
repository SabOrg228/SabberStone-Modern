// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class VolcorossSpecialTest
    {
        [Theory]
        [InlineData(10, 0, 15)]
        [InlineData(20, 1, 25)]
        [InlineData(30, 2, 35)]
        public void Volcoross_PlayerChoosesExactCorpsePayment(int corpses, int option, int stats)
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
            g.Player1.GainCorpses(corpses);
            Minion m = FixtureGameBuilder.PlayMinion(g, "FIR_951");
            Assert.Equal(3, CardPlayTestHelper.ChoiceCards(g).Length);
            CardPlayTestHelper.Pick(g, option);
            Assert.Equal(stats, m.AttackDamage);
            Assert.Equal(stats, m.Health);
            Assert.Equal(0, g.Player1.Corpses);
        }

        [Fact]
        public void Volcoross_DoesNotSpendPartialAmountAndTenCanBeChosenWithThirty()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
            g.Player1.GainCorpses(30);
            Minion m = FixtureGameBuilder.PlayMinion(g, "FIR_951");
            CardPlayTestHelper.Pick(g, 0);
            Assert.Equal(20, g.Player1.Corpses);
            Assert.Equal(15, m.AttackDamage);
        }

        [Fact]
        public void Agamaggan_PaysOpponentHealthBypassingArmorAndConsumesOnce()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
            FixtureGameBuilder.PlayMinion(g, "EDR_489");
            g.Player2.Hero.Armor = 20;
            CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Yeti);
            Assert.Equal(4, g.Player2.Hero.Damage);
            Assert.Equal(20, g.Player2.Hero.Armor);
            Assert.Equal(0, g.Player1.RemainingMana);
            Assert.Null(CardPlayTestHelper.PlayOption(g, CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti)));
        }

        [Fact]
        public void Agamaggan_HealthPaymentIsCappedAtTen()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
            FixtureGameBuilder.PlayMinion(g, "EDR_489");
            CardPlayTestHelper.PlayFromHand(g, "EX1_620");
            Assert.Equal(10, g.Player2.Hero.Damage);
            Assert.Equal(0, g.Player1.RemainingMana);
        }

        [Fact]
        public void Magmaw_FillsBoardAndReservesNinetyThreeAppendages()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            Minion magmaw = FixtureGameBuilder.PlayMinion(g, "CATA_550");
            Assert.Equal(7, g.Player1.BoardZone.Count);
            Assert.Equal(93, magmaw[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Equal(6, g.Player1.BoardZone.Count(m => m.Card.Name == "Magmaw's Body"));
        }

        [Fact]
        public void Magmaw_DeathrattleBuffResolvesBeforeReplacement()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            Minion magmaw = FixtureGameBuilder.PlayMinion(g, "CATA_550");
            Minion body = g.Player1.BoardZone.First(m => m != magmaw);
            int lastId = g.IdEntityDic.Values.Max(p => p.Id);
            CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, body);
            Assert.Equal(7, g.Player1.BoardZone.Count);
            Assert.Equal(92, magmaw[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Equal(16, g.Player1.BoardZone.Sum(m => m.AttackDamage));
            Minion replacement = Assert.Single(g.Player1.BoardZone, m => m.Id > lastId);
            Assert.Equal(2, replacement.AttackDamage);
        }

        [Fact]
        public void Magmaw_ExactlyNinetyNineBodiesAcrossItsLifetime()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            Minion magmaw = FixtureGameBuilder.PlayMinion(g, "CATA_550");
            for (int i = 0; i < 99; i++)
                CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player1.BoardZone.First(m => m != magmaw));
            Assert.Same(magmaw, Assert.Single(g.Player1.BoardZone));
            Assert.Equal(0, magmaw[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Equal(99, g.Player1.GraveyardZone.Count(p => p.Card.Name == "Magmaw's Body"));
        }

        [Fact]
        public void Magmaw_CloneReserveIsIndependent()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            Minion magmaw = FixtureGameBuilder.PlayMinion(g, "CATA_550");
            Game clone = g.Clone(resetRandomSeed: false);
            string before = g.Hash();
            CardPlayTestHelper.PlayFromHand(clone, BoardAndWeaponFixture.Moonfire, clone.Player1.BoardZone.First(m => m.Card.Id != "CATA_550"));
            Assert.Equal(before, g.Hash());
            Assert.Equal(93, magmaw[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Equal(92, clone.IdEntityDic[magmaw.Id][GameTag.TAG_SCRIPT_DATA_NUM_1]);
        }

        [Fact]
        public void Agamaggan_UnaffordableCardKeepsThePaymentForANextLegalCard()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
            FixtureGameBuilder.PlayMinion(g, "EDR_489");
            g.Player2.Hero.Damage = 27;
            IPlayable yeti = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
            Assert.Null(CardPlayTestHelper.PlayOption(g, yeti));
            CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Croc);
            Assert.Equal(1, g.Player2.Hero.Health);
            Assert.Equal(0, g.Player1.RemainingMana);
            Assert.Null(CardPlayTestHelper.PlayOption(g, CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Raider)));
        }

        [Fact]
        public void Agamaggan_CloneConsumesOnlyItsOwnPayment()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
            FixtureGameBuilder.PlayMinion(g, "EDR_489");
            IPlayable card = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
            Game clone = g.Clone(resetRandomSeed: false);
            string before = g.Hash();
            CardPlayTestHelper.Play(clone, clone.IdEntityDic[card.Id]);
            Assert.Equal(before, g.Hash());
            Assert.Equal(4, clone.Player2.Hero.Damage);
            CardPlayTestHelper.Play(g, card);
            Assert.Equal(4, g.Player2.Hero.Damage);
        }

        [Fact]
        public void Magmaw_SimultaneousDeathsBuffSurvivorBeforeRefillingSixBodies()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            Minion magmaw = FixtureGameBuilder.PlayMinion(g, "CATA_550");
            CardPlayTestHelper.PlayFromHand(g, "EX1_400");
            Assert.Equal(7, g.Player1.BoardZone.Count);
            Assert.Equal(87, magmaw[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Equal(14, magmaw.AttackDamage);
            Assert.All(g.Player1.BoardZone.Where(m => m != magmaw), m => Assert.Equal(2, m.AttackDamage));
        }

        [Fact]
        public void Magmaw_RefillsSpaceFreedByReturningABodyToHand()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            Minion magmaw = FixtureGameBuilder.PlayMinion(g, "CATA_550");
            Minion body = g.Player1.BoardZone.First(m => m != magmaw);
            CardPlayTestHelper.PlayFromHand(g, "EX1_144", body);
            Assert.Equal(7, g.Player1.BoardZone.Count);
            Assert.Equal(92, magmaw[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            Assert.Contains(body, g.Player1.HandZone);
        }

        [Fact]
        public void Magmaw_ReturnedSourceStartsAFreshReserveOnReplay()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            Minion magmaw = FixtureGameBuilder.PlayMinion(g, "CATA_550");
            CardPlayTestHelper.PlayFromHand(g, "EX1_144", magmaw);
            CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player1.BoardZone.First());
            CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player1.BoardZone.First());
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.Play(g, magmaw);
            Assert.Equal(7, g.Player1.BoardZone.Count);
            Assert.Equal(97, magmaw[GameTag.TAG_SCRIPT_DATA_NUM_1]);
        }

        [Fact]
        public void Magmaw_DoesNotRefillWhenSilenced()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            Minion magmaw = FixtureGameBuilder.PlayMinion(g, "CATA_550");
            CardPlayTestHelper.PlayFromHand(g, "EX1_332", magmaw);
            CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player1.BoardZone.First(m => m != magmaw));
            Assert.Equal(6, g.Player1.BoardZone.Count);
            Assert.Equal(93, magmaw[GameTag.TAG_SCRIPT_DATA_NUM_1]);
        }
    }
}
