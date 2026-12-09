// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    public class ForgetfulFoundationTest
    {
        [Fact]
        public void Forgetful_DeterministicSuccess_ReroutesToStealthAndReplaysFromClone()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion source = MultiKeywordMechanicsTest.PlayMinion(game, "GVG_065");
            Minion declaredTarget = AddEnemy(game, "CFM_300", taunt: true, stealth: false);
            Minion stealthTarget = AddEnemy(game, "EX1_010", taunt: false, stealth: true);
            source.IsExhausted = false;
            game.SetRandomSeed(0);

            var expectedRandom = game.Random.Clone();
            Assert.Equal(0, expectedRandom.Next(2));
            Assert.Equal(0, expectedRandom.Next(2));
            int expectedNext = expectedRandom.Next();

            Game clone = game.Clone(resetRandomSeed: false);
            Minion cloneSource = (Minion)clone.IdEntityDic[source.Id];
            Minion cloneDeclaredTarget = (Minion)clone.IdEntityDic[declaredTarget.Id];
            Minion cloneStealthTarget = (Minion)clone.IdEntityDic[stealthTarget.Id];
            PlayerTask originalTask = AttackOption(game, source, declaredTarget);
            PlayerTask cloneTask = AttackOption(clone, cloneSource, cloneDeclaredTarget);
            Assert.NotSame(originalTask, cloneTask);

            Assert.True(clone.Process(cloneTask));
            Assert.True(game.Process(originalTask));

            Assert.Equal(0, declaredTarget.Damage);
            Assert.Equal(4, stealthTarget.Damage);
            Assert.Equal(0, game.CurrentOpponent.Hero.Damage);
            Assert.Equal(0, cloneDeclaredTarget.Damage);
            Assert.Equal(4, cloneStealthTarget.Damage);
            Assert.Equal(0, clone.CurrentOpponent.Hero.Damage);
            Assert.Equal(expectedNext, game.Random.Next());
            Assert.Equal(expectedNext, clone.Random.Next());
            AssertAttackLifecycle(source, declaredTarget, stealthTarget);
            AssertAttackLifecycle(cloneSource, cloneDeclaredTarget, cloneStealthTarget);
        }

        [Fact]
        public void Forgetful_DeterministicFailure_LeavesDeclaredTauntTarget()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion source = MultiKeywordMechanicsTest.PlayMinion(game, "GVG_065");
            Minion declaredTarget = AddEnemy(game, "CFM_300", taunt: true, stealth: false);
            Minion stealthTarget = AddEnemy(game, "EX1_010", taunt: false, stealth: true);
            source.IsExhausted = false;
            game.SetRandomSeed(3);

            var expectedRandom = game.Random.Clone();
            Assert.Equal(1, expectedRandom.Next(2));
            int expectedNext = expectedRandom.Next();

            Assert.True(game.Process(AttackOption(game, source, declaredTarget)));

            Assert.Equal(4, declaredTarget.Damage);
            Assert.Equal(0, stealthTarget.Damage);
            Assert.Equal(0, game.CurrentOpponent.Hero.Damage);
            Assert.Equal(expectedNext, game.Random.Next());
            AssertAttackLifecycle(source, declaredTarget, stealthTarget);
        }

        [Fact]
        public void Forgetful_SilencedThroughPublicSpell_UsesDeclaredTargetWithoutRandom()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion source = MultiKeywordMechanicsTest.PlayMinion(game, "GVG_065");
            Minion declaredTarget = AddEnemy(game, "CFM_300", taunt: true, stealth: false);
            Minion stealthTarget = AddEnemy(game, "EX1_010", taunt: false, stealth: true);
            SilenceThroughPublicAction(game, source);
            source.IsExhausted = false;
            game.SetRandomSeed(0);
            var expectedRandom = game.Random.Clone();
            int expectedNext = expectedRandom.Next();

            Assert.True(game.Process(AttackOption(game, source, declaredTarget)));

            Assert.Equal(4, declaredTarget.Damage);
            Assert.Equal(0, stealthTarget.Damage);
            Assert.Equal(0, game.CurrentOpponent.Hero.Damage);
            Assert.Equal(expectedNext, game.Random.Next());
            AssertAttackLifecycle(source, declaredTarget, stealthTarget);
        }

        [Fact]
        public void OrdinaryAttacker_NegativeControl_UsesDeclaredTargetWithoutRandom()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion source = MultiKeywordMechanicsTest.PlayMinion(game, "CS2_231");
            Minion declaredTarget = AddEnemy(game, "CFM_300", taunt: true, stealth: false);
            Minion stealthTarget = AddEnemy(game, "EX1_010", taunt: false, stealth: true);
            source.IsExhausted = false;
            game.SetRandomSeed(0);
            var expectedRandom = game.Random.Clone();
            int expectedNext = expectedRandom.Next();

            Assert.Equal(0, source[GameTag.FORGETFUL]);
            Assert.True(game.Process(AttackOption(game, source, declaredTarget)));

            Assert.Equal(1, declaredTarget.Damage);
            Assert.Equal(0, stealthTarget.Damage);
            Assert.Equal(0, game.CurrentOpponent.Hero.Damage);
            Assert.Equal(expectedNext, game.Random.Next());
            AssertAttackLifecycle(source, declaredTarget, stealthTarget);
        }

        [Fact]
        public void Forgetful_SingleEnemyHeroAttack_DoesNotConsumeRandom()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion source = MultiKeywordMechanicsTest.PlayMinion(game, "GVG_065");
            source.IsExhausted = false;
            game.SetRandomSeed(0);
            var expectedRandom = game.Random.Clone();
            int expectedNext = expectedRandom.Next();

            Assert.True(game.CurrentOpponent.BoardZone.IsEmpty);
            Assert.True(game.Process(AttackOption(game, source, game.CurrentOpponent.Hero)));

            Assert.Equal(4, game.CurrentOpponent.Hero.Damage);
            Assert.Equal(expectedNext, game.Random.Next());
            Assert.Equal(1, source.NumAttacksThisTurn);
            Assert.True(source.IsExhausted);
            Assert.False(source.IsAttacking);
            Assert.False(game.CurrentOpponent.Hero.IsDefending);
        }

        [Fact]
        public void Forgetful_AttackableByRush_DoesNotAddHeroAlternative()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion source = MultiKeywordMechanicsTest.PlayMinion(game, "GVG_065");
            Minion declaredTarget = AddEnemy(game, "CFM_300", taunt: true, stealth: false);
            Minion stealthTarget = AddEnemy(game, "EX1_010", taunt: false, stealth: true);
            source.IsExhausted = false;
            source.AttackableByRush = true;
            game.SetRandomSeed(1);

            var expectedRandom = game.Random.Clone();
            Assert.Equal(0, expectedRandom.Next(2));
            Assert.Equal(0, expectedRandom.Next(1));
            int expectedNext = expectedRandom.Next();

            Assert.True(game.Process(AttackOption(game, source, declaredTarget)));

            Assert.Equal(0, declaredTarget.Damage);
            Assert.Equal(4, stealthTarget.Damage);
            Assert.Equal(0, game.CurrentOpponent.Hero.Damage);
            Assert.Equal(expectedNext, game.Random.Next());
            AssertAttackLifecycle(source, declaredTarget, stealthTarget);
        }

        private static Minion AddEnemy(Game game, string cardId, bool taunt, bool stealth)
        {
            Minion minion = (Minion)Entity.FromCard(game.CurrentOpponent, Cards.FromId(cardId), zone: game.CurrentOpponent.BoardZone);
            minion.BaseHealth = 20;
            minion.HasTaunt = taunt;
            minion.HasStealth = stealth;
            return minion;
        }

        private static PlayerTask AttackOption(Game game, ICharacter source, ICharacter target)
        {
            return game.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                option.Source == source && option.Target == target);
        }

        private static void SilenceThroughPublicAction(Game game, Minion source)
        {
            game.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(game, MultiKeywordMechanicsTest.Hand(game, "EX1_332"), source);
            Assert.True(source.IsSilenced);
        }

        private static void AssertAttackLifecycle(Minion source, Minion declaredTarget, Minion actualTarget)
        {
            Assert.Equal(1, source.NumAttacksThisTurn);
            Assert.True(source.IsExhausted);
            Assert.False(source.IsAttacking);
            Assert.False(declaredTarget.IsDefending);
            Assert.False(actualTarget.IsDefending);
        }
    }
}
