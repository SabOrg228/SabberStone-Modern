// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class FacelessTest
    {
        [Theory]
        [InlineData("CS2_182")]
        [InlineData("FP1_010")]
        public void Replicator_TransformsSurvivingCombatKillerOnItsOwnSide(string killerId)
        {
            Game g = BoardAndWeaponFixture.NewGame();
            Minion replicator = FixtureGameBuilder.PlayMinion(g, "CATA_185");
            CardPlayTestHelper.EndTurn(g);
            Minion killer = CardPlayTestHelper.Board(g.Player2, killerId);
            CardPlayTestHelper.Attack(g, killer, replicator);
            Minion transformed = Assert.Single(g.Player2.BoardZone);
            Assert.Equal("CATA_185", transformed.Card.Id);
            Assert.Equal(3, transformed.AttackDamage);
            Assert.Equal(3, transformed.Health);
            Assert.Same(g.Player2, transformed.Controller);
            Assert.Empty(g.Player1.BoardZone);
        }

        [Fact]
        public void Replicator_TransformsFriendlyMinionThatDealsLethalBattlecryDamage()
        {
            Game g = BoardAndWeaponFixture.NewGame();
            Minion replicator = FixtureGameBuilder.PlayMinion(g, "CATA_185");
            IPlayable killer = CardPlayTestHelper.PlayFromHand(g, "CS2_042", replicator);
            Minion transformed = Assert.Single(g.Player1.BoardZone);
            Assert.Equal(killer.Id, transformed.Id);
            Assert.Equal("CATA_185", transformed.Card.Id);
            Assert.Equal(3, transformed.Health);
        }

        [Fact]
        public void Replicator_TransformsTheMinionExecutingADestroyBattlecry()
        {
            Game g = BoardAndWeaponFixture.NewGame();
            Minion replicator = FixtureGameBuilder.PlayMinion(g, "CATA_185");
            CardPlayTestHelper.PlayFromHand(g, "CS2_188", replicator);
            CardPlayTestHelper.PlayFromHand(g, "CS2_188", replicator);
            Assert.Equal(7, replicator.AttackDamage);
            IPlayable killer = CardPlayTestHelper.PlayFromHand(g, "EX1_005", replicator);
            Assert.Equal("CATA_185", g.IdEntityDic[killer.Id].Card.Id);
            Assert.Equal(3, ((Minion)g.IdEntityDic[killer.Id]).Health);
            Assert.DoesNotContain(replicator, g.Player1.BoardZone);
        }

        [Fact]
        public void Replicator_DoesNotTransformAnEarlierNonlethalAttackerWhenASpellKillsIt()
        {
            Game g = BoardAndWeaponFixture.NewGame();
            Minion replicator = FixtureGameBuilder.PlayMinion(g, "CATA_185");
            CardPlayTestHelper.EndTurn(g);
            Minion earlier = CardPlayTestHelper.Board(g.Player2, "CS2_127");
            CardPlayTestHelper.Attack(g, earlier, replicator);
            Assert.Equal(2, replicator.Health);
            CardPlayTestHelper.PlayFromHand(g, "CS2_032");
            Assert.Equal("CS2_127", Assert.Single(g.Player2.BoardZone).Card.Id);
            Assert.Empty(g.Player1.BoardZone);
        }
    }
}
