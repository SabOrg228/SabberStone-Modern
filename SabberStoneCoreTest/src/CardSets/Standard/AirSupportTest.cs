// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class AirSupportTest
    {
        private static bool CanAttack(Game game, ICharacter minion, ICharacter target = null) =>
            game.CurrentPlayer.Options().Any(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                o.Source == minion && (target == null || o.Target == target));

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void AirSupport_GrantsFourTotalAttacksWithoutResettingSpentAttacks(int spent)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion attacker = CardPlayTestHelper.Board(game.Player1, spent == 2 ? "EX1_021" : "CS2_120");
            Minion defender = CardPlayTestHelper.Board(game.Player2, "CS2_200");
            defender.AttackDamage = 0;
            defender.Health = 100;
            for (int i = 0; i < spent; i++) CardPlayTestHelper.Attack(game, attacker, defender);

            CardPlayTestHelper.PlayFromHand(game, "CATA_564", attacker);

            Assert.Equal(spent, attacker.NumAttacksThisTurn);
            Assert.Equal(1, attacker[GameTag.MEGA_WINDFURY]);
            Assert.False(CanAttack(game, attacker, game.Player2.Hero));
            for (int i = spent; i < 4; i++)
            {
                Assert.True(CanAttack(game, attacker, defender));
                CardPlayTestHelper.Attack(game, attacker, defender);
            }
            Assert.Equal(4, attacker.NumAttacksThisTurn);
            Assert.Equal(4 * attacker.AttackDamage, defender.Damage);
            Assert.False(CanAttack(game, attacker));
        }

        [Fact]
        public void AirSupport_DoesNotWakeAnUnreadyMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion minion = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_120");
            CardPlayTestHelper.Board(game.Player2, "CS2_200");
            CardPlayTestHelper.PlayFromHand(game, "CATA_564", minion);
            Assert.Equal(0, minion.NumAttacksThisTurn);
            Assert.False(CanAttack(game, minion));
        }

        [Fact]
        public void AirSupport_SilenceRemovesBothRestrictionsAndCloneIsIndependent()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion minion = CardPlayTestHelper.Board(game.Player1, "CS2_120");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
            enemy.AttackDamage = 0;
            CardPlayTestHelper.PlayFromHand(game, "CATA_564", minion);
            CardPlayTestHelper.Attack(game, minion, enemy);
            Game clone = game.Clone(resetRandomSeed: false);
            Minion copied = (Minion)clone.IdEntityDic[minion.Id];
            Assert.Equal(1, copied.NumAttacksThisTurn);
            Assert.False(CanAttack(clone, copied, clone.Player2.Hero));
            CardPlayTestHelper.PlayFromHand(clone, "CS2_203", copied);
            Assert.Equal(0, copied[GameTag.MEGA_WINDFURY]);
            Assert.False(copied.CantAttackHeroes);
            Assert.False(CanAttack(clone, copied));
            Assert.Equal(1, minion[GameTag.MEGA_WINDFURY]);
            Assert.True(minion.CantAttackHeroes);
            Assert.True(CanAttack(game, minion, enemy));
            CardPlayTestHelper.PassRound(clone);
            Assert.True(CanAttack(clone, copied, clone.Player2.Hero));
            CardPlayTestHelper.Attack(clone, copied, clone.Player2.Hero);
            Assert.False(CanAttack(clone, copied));
        }

        [Fact]
        public void WhirlwindTempest_EnteringAfterTwoWindfuryAttacksMakesTwoMoreAvailable()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "EX1_021");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
            enemy.Health = 100;
            enemy.AttackDamage = 0;
            CardPlayTestHelper.Attack(game, attacker, enemy);
            CardPlayTestHelper.Attack(game, attacker, enemy);
            Assert.False(CanAttack(game, attacker));
            CardPlayTestHelper.PlayFromHand(game, "DAL_742");
            Assert.Equal(2, attacker.NumAttacksThisTurn);
            CardPlayTestHelper.Attack(game, attacker, enemy);
            CardPlayTestHelper.Attack(game, attacker, enemy);
            Assert.Equal(4, attacker.NumAttacksThisTurn);
            Assert.False(CanAttack(game, attacker));
        }

        [Fact]
        public void WhirlwindTempest_LeavingAfterTwoAttacksClosesTheAdditionalAttacks()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion tempest = CardPlayTestHelper.Board(game.Player1, "DAL_742");
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "EX1_021");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
            enemy.Health = 100;
            enemy.AttackDamage = 0;
            CardPlayTestHelper.Attack(game, attacker, enemy);
            CardPlayTestHelper.Attack(game, attacker, enemy);
            CardPlayTestHelper.PlayFromHand(game, "EX1_161", tempest);
            Assert.Equal(2, attacker.NumAttacksThisTurn);
            Assert.False(CanAttack(game, attacker));
        }

        [Theory]
        [InlineData("EX1_332")]
        [InlineData("CS2_022")]
        public void WhirlwindTempest_SilenceOrTransformationClosesTheAdditionalAttacks(string removal)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion tempest = CardPlayTestHelper.Board(game.Player1, "DAL_742");
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "EX1_021");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
            enemy.Health = 100;
            enemy.AttackDamage = 0;
            CardPlayTestHelper.Attack(game, attacker, enemy);
            CardPlayTestHelper.Attack(game, attacker, enemy);
            CardPlayTestHelper.PlayFromHand(game, removal, tempest);
            Assert.Equal(2, attacker.NumAttacksThisTurn);
            Assert.False(CanAttack(game, attacker));
        }
    }
}
