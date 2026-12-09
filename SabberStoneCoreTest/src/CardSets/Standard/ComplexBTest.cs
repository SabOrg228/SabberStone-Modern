// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>Complex Wild queue B. Every assertion observes the public action path.</summary>
    public sealed class ComplexBTest
    {
        [Fact]
        public void DMF_068_OptimisticOgre_ReroutesATauntAttackOnTheSuccessfulRoll()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion ogre = (Minion)CardPlayTestHelper.PlayFromHand(game, "DMF_068");
            Minion declaredTarget = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion alternateTarget = CardPlayTestHelper.Board(game.Player2, "CS2_231");
            declaredTarget.HasTaunt = true;
            ogre.IsExhausted = false;
            game.SetRandomSeed(0);

            CardPlayTestHelper.Attack(game, ogre, declaredTarget);

            Assert.Equal(0, declaredTarget.Damage);
            Assert.Equal(6, alternateTarget.Damage);
        }

        [Fact]
        public void DMF_068_OptimisticOgre_LeavesTheDeclaredTargetOnTheFailedRoll()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion ogre = (Minion)CardPlayTestHelper.PlayFromHand(game, "DMF_068");
            Minion declaredTarget = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion alternateTarget = CardPlayTestHelper.Board(game.Player2, "CS2_231");
            declaredTarget.HasTaunt = true;
            ogre.IsExhausted = false;
            game.SetRandomSeed(3);

            CardPlayTestHelper.Attack(game, ogre, declaredTarget);

            Assert.Equal(6, declaredTarget.Damage);
            Assert.Equal(0, alternateTarget.Damage);
        }

        [Fact]
        public void DRG_239_BlazingBattlemage_PlaysAsThePrintedTwoTwo()
        {
            Game game = FixtureGameBuilder.NewGame();

            Minion battlemage = FixtureGameBuilder.PlayMinion(game, "DRG_239");

            Assert.Equal(2, battlemage.AttackDamage);
            Assert.Equal(2, battlemage.Health);
        }

        [Fact]
        public void EDR_455_SuccumbToMadness_OffersAFriendlyDragonThatDied()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion dragon = CardPlayTestHelper.Board(game.Player1, "EX1_043");
            FixtureGameBuilder.Kill(game, dragon);

            CardPlayTestHelper.PlayFromHand(game, "EDR_455");

            Card[] offers = CardPlayTestHelper.ChoiceCards(game);
            Assert.NotEmpty(offers);
            Assert.All(offers, offer => Assert.True(offer.IsRace(Race.DRAGON), offer.Id));

            string chosenId = offers[0].Id;
            CardPlayTestHelper.Pick(game);

            Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == chosenId);
        }

        [Fact]
        public void ETC_363_VerseRiff_GivesTheHeroAttackAndArmor()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);

            CardPlayTestHelper.PlayFromHand(game, "ETC_363");

            Assert.Equal(2, game.Player1.Hero.AttackDamage);
            Assert.Equal(2, game.Player1.Hero.Armor);
        }

        [Fact]
        public void GIL_655_FesterootHulk_GainsAttackAfterAFriendlyMinionAttacks()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion hulk = FixtureGameBuilder.PlayMinion(game, "GIL_655");
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            int attackBefore = hulk.AttackDamage;

            CardPlayTestHelper.Attack(game, attacker, game.Player2.Hero);

            Assert.Equal(attackBefore + 1, hulk.AttackDamage);
        }

        [Fact]
        public void RLK_221_CrystalBroker_UsesTheEightCostManathirstBranchAtTenMana()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion broker = FixtureGameBuilder.PlayMinion(game, "RLK_221");

            RandomCostSummonAssertions.AssertRandomCostMinions(
                game.Player1.BoardZone.Where(minion => minion != broker).ToArray(), expectedCount: 1, cost: 8, "Crystal Broker");
        }

        [Fact]
        public void RLK_221_CrystalBroker_UsesTheThreeCostBranchAtFiveMana()
        {
            Game game = FixtureGameBuilder.NewGame();
            game.Player1.BaseMana = 5;
            Minion broker = FixtureGameBuilder.PlayMinion(game, "RLK_221");

            Assert.Equal(2, game.Player1.BoardZone.Count);
            Minion summoned = Assert.Single(game.Player1.BoardZone, minion => minion != broker);
            Assert.Equal(3, summoned.Card.Cost);
        }

        [Fact]
        public void RLK_570_GhoulishAlchemist_MakesTheNextConcoctionFreeOnlyOnce()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable first = CardPlayTestHelper.Hand(game, "RLK_570t1");
            CardPlayTestHelper.PlayFromHand(game, "RLK_570");

            Assert.Equal(0, first.Cost);
            CardPlayTestHelper.Play(game, first);

            IPlayable second = CardPlayTestHelper.Hand(game, "RLK_570t1");
            Assert.Equal(3, second.Cost);
        }
    }
}
