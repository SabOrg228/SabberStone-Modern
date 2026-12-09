// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class CoreRegressionTest
    {
        [Theory]
        [InlineData("ONY_005")]
        [InlineData("CATA_470")]
        [InlineData("GIFT_01")]
        [InlineData("WORK_027")]
        public void DeferredUnknownCreations_DoNotEnterRuntimeAsVanilla(string id)
        {
            Game game = FixtureGameBuilder.NewGame();
            if (id == "ONY_005")
                for (int i = 0; i < 4; i++)
                {
                    game.Player1.UsedMana = 0;
                    CardPlayTestHelper.PlayFromHand(game, "DRG_019");
                }
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(game, id);
            if (id == "GIFT_01")
                Assert.Equal(8, game.Player1.HandZone.Count);
            else
            {
                Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
                if (id == "WORK_027")
                {
                    CardPlayTestHelper.Pick(game, 0);
                    Assert.Equal(2, game.Player1.HandZone.Count);
                }
                else if (id == "CATA_470")
                {
                    CardPlayTestHelper.Pick(game, 0);
                    CardPlayTestHelper.Pick(game, 0);
                    Assert.Equal("CATA_470t1", Assert.Single(game.Player1.HandZone).Card.Id);
                }
                else
                {
                    for (int i = 0; i < 5; i++)
                    {
                        Card[] offers = CardPlayTestHelper.ChoiceCards(game);
                        int pick = System.Array.FindIndex(offers, card => card.Id != "ONY_005tc5" && card.Id != "ONY_005tc6");
                        CardPlayTestHelper.Pick(game, pick);
                    }
                    Assert.Equal(10, game.Player1.DeckZone.Count);
                }
            }
        }

        [Fact]
        public void CollateralDamage_EmptyEnemyBoard_DoesNotHitHero()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "REV_369");
            Assert.Equal(30, g.Player2.Hero.Health);
        }

        [Fact]
        public void Harp_ImmuneHeroDoesNotConsumeDurability()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.PlayFromHand(g, "ETC_084");
            g.Player1.Hero.IsImmune = true;
            CardPlayTestHelper.UseHeroPower(g);
            Assert.Equal(30, g.Player1.Hero.Health);
            Assert.Equal(3, g.Player1.Hero.Weapon.Durability);
        }

        [Fact]
        public void Stars_UseSpellDamage_AndConsumeBothStarsBeforeTheHit()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Board(g.Player1, "EX1_012");
            CardPlayTestHelper.PlayFromHand(g, "GDB_118");
            Assert.Empty(g.Player1.HandZone);
            Assert.Equal(24, g.Player2.Hero.Health);
            Assert.Equal(2, g.Player1.GraveyardZone.Count(p => p.Card.Id.StartsWith("GDB_118t")));
        }

        [Fact]
        public void Crewmate_SummonsOnlyContiguousNeighbours_WithoutTheirBattlecries()
        {
            Game g = FixtureGameBuilder.NewGame();
            IPlayable left = CardPlayTestHelper.Hand(g, "GDB_471t2");
            IPlayable played = CardPlayTestHelper.Hand(g, "GDB_471t");
            IPlayable right = CardPlayTestHelper.Hand(g, "GDB_471t3");
            IPlayable gap = CardPlayTestHelper.Hand(g, "GAME_005");
            IPlayable isolated = CardPlayTestHelper.Hand(g, "GDB_471t4");
            CardPlayTestHelper.Play(g, played);
            Assert.Equal(3, g.Player1.BoardZone.Count);
            Assert.Contains(g.Player1.BoardZone, p => p.Id == left.Id);
            Assert.Contains(g.Player1.BoardZone, p => p.Id == right.Id);
            Assert.Equal(new[] { gap.Id, isolated.Id }, g.Player1.HandZone.Select(p => p.Id));
            Assert.Equal(4, g.Player1.UsedMana);
        }

        [Fact]
        public void EmpoweredZinAzshari_CopiesCurrentStats_AndDoublesThem()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion original = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            Location location = LocationAndEnchantFixture.PlayLocation(g, "TIME_211t2t");
            LocationAndEnchantFixture.Activate(g, location, original);
            Minion copy = Assert.Single(g.Player1.BoardZone.GetAll(), p => p != original);
            Assert.Equal(8, copy.AttackDamage);
            Assert.Equal(10, copy.Health);
            Assert.Equal(2, location.Durability);
        }

        [Fact]
        public void EmpoweredZinAzshari_CopiesEnchantmentsBeforeDoublingStats()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion original = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "CS2_092", original);
            Location location = LocationAndEnchantFixture.PlayLocation(g, "TIME_211t2t");
            LocationAndEnchantFixture.Activate(g, location, original);
            Minion copy = Assert.Single(g.Player1.BoardZone.GetAll(), p => p != original);
            Assert.Equal(16, copy.AttackDamage);
            Assert.Equal(18, copy.Health);
        }

        [Fact]
        public void Amanthul_CopiesEnchantmentsBeforeAddingPlusTwo()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion original = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "CS2_092", original);
            g.Player1.UsedMana = 0;
            Minion titan = (Minion)CardPlayTestHelper.PlayFromHand(g, "TTN_429");
            var action = g.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.TITAN_ABILITY &&
                o.Source == titan && o.ChooseOne == 1 && o.Target == original);
            Assert.True(g.Process(action));
            Minion copy = Assert.Single(g.Player1.BoardZone.GetAll(), p => p != original && p != titan);
            Assert.Equal(10, copy.AttackDamage);
            Assert.Equal(11, copy.Health);
        }

        [Fact]
        public void Vereesa_CountsEachOtherSisterOnce_AndBuffsDeckEntitiesInCloneOnly()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "TIME_609");
            CardPlayTestHelper.PlayFromHand(g, "TIME_609t1");
            while (g.Player1.Choice != null) CardPlayTestHelper.Pick(g);
            CardPlayTestHelper.Deck(g.Player1, "CS2_182");
            Game clone = g.Clone(resetRandomSeed: false);
            clone.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(clone, "TIME_609t2");
            Assert.Equal(7, ((Minion)clone.Player1.DeckZone[0]).AttackDamage);
            Assert.Equal(8, ((Minion)clone.Player1.DeckZone[0]).Health);
            Assert.Equal(4, ((Minion)g.Player1.DeckZone[0]).AttackDamage);
        }

        [Fact]
        public void KabalCoin_CreatesPotionWithTwoDifferentRealEffects_AndCloneKeepsThem()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "JAIL_504t3");
            IPlayable potion = Assert.Single(g.Player1.HandZone);
            Assert.Equal(1, potion.Cost);
            Assert.NotEqual(potion.Card[GameTag.MODULAR_ENTITY_PART_1], potion.Card[GameTag.MODULAR_ENTITY_PART_2]);
            Assert.NotNull(potion.Card.Power.PowerTask);
            Game clone = g.Clone(resetRandomSeed: false);
            Assert.Equal(g.Hash(), clone.Hash());
            Assert.Equal(potion.Card.Text, clone.Player1.HandZone[0].Card.Text);
        }
    }
}
