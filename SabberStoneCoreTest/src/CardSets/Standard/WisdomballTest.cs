// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class WisdomballTest
    {
        private static readonly string[] Pool =
        {
            "CORE_CS2_023", "CORE_CS2_032", "CS2_022", "EX1_277", "CS2_027",
            "CORE_EX1_287", "CORE_EX1_289", "CORE_CS2_028", "CORE_CS2_024", "CORE_CS2_029"
        };

        [Fact]
        public void Wisdomball_UsesTheFullTenCardPool_AndEveryMemberIsImplemented()
        {
            Assert.Equal(10, Pool.Distinct().Count());
            Assert.All(Pool, id => Assert.True(Cards.FromId(id).Implemented, id));
        }

        [Fact]
        public void Khadgar_EquipsZeroAttackSixDurabilityBall_AndItTriggersOnlyOnItsOwnEndTurn()
        {
            Game g = FixtureGameBuilder.NewGame(seed: 1);
            CardPlayTestHelper.PlayFromHand(g, "TOY_373");

            Weapon weapon = g.Player1.Hero.Weapon;
            Assert.NotNull(weapon);
            Assert.Equal(0, weapon.AttackDamage);
            Assert.Equal(6, weapon.Durability);

            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(5, g.Player1.Hero.Weapon.Durability);
            int afterOwnerTurn = g.Player1.Hero.Weapon.Durability;

            // The opponent's end turn must not fire the friendly Wisdomball trigger.
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(afterOwnerTurn, g.Player1.Hero.Weapon.Durability);
            Assert.Equal(0, g.Player1.Hero.Weapon.AttackDamage);
        }

        [Fact]
        public void Wisdomball_LosesOneDurabilityPerFriendlyTurn_AndBreaksWithoutHarmingFriendlyCharacters()
        {
            Game g = FixtureGameBuilder.NewGame(seed: 29);
            Minion ally = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "TOY_373");

            for (int ownerTurn = 0; ownerTurn < 6; ownerTurn++)
            {
                CardPlayTestHelper.EndTurn(g);
                if (ownerTurn < 5)
                    Assert.Equal(5 - ownerTurn, g.Player1.Hero.Weapon.Durability);
                CardPlayTestHelper.EndTurn(g);
            }

            Assert.Null(g.Player1.Hero.Weapon);
            Assert.Equal(0, ally.Damage);
        }

        [Fact]
        public void Wisdomball_CloneWithPreservedRandomStateDoesNotMutateTheOriginal()
        {
            Game g = FixtureGameBuilder.NewGame(seed: 17);
            CardPlayTestHelper.PlayFromHand(g, "TOY_373");
            Game clone = g.Clone(resetRandomSeed: false, history: g.History);

            Assert.Equal(g.Hash(), clone.Hash());
            CardPlayTestHelper.EndTurn(clone);

            Assert.Equal(6, g.Player1.Hero.Weapon.Durability);
            Assert.Equal(5, clone.Player1.Hero.Weapon.Durability);
            Assert.Equal(0, g.Player1.Hero.Weapon.AttackDamage);
            Assert.Equal(0, clone.Player1.Hero.Weapon.AttackDamage);
        }

        [Fact]
        public void Wisdomball_FireballCanTargetTheEnemyHeroEvenWithAnEnemyMinion()
        {
            bool observed = false;
            for (int seed = 1; seed <= 600 && !observed; seed++)
            {
                Game g = FixtureGameBuilder.NewGame(seed: seed);
                Minion untargetableEnemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
                untargetableEnemy.IsImmune = true;
                CardPlayTestHelper.PlayFromHand(g, "TOY_373");
                CardPlayTestHelper.EndTurn(g);
                observed = g.Player2.Hero.Health == 24;
            }

            Assert.True(observed, "No sampled Wisdomball cast selected Fireball at the enemy hero.");
        }

        [Fact]
        public void Wisdomball_FrostboltUsesTheFullDamageAndFreezeEffect()
        {
            bool observed = false;
            for (int seed = 1; seed <= 600 && !observed; seed++)
            {
                Game g = FixtureGameBuilder.NewGame(seed: seed);
                Minion untargetableEnemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
                untargetableEnemy.IsImmune = true;
                CardPlayTestHelper.PlayFromHand(g, "TOY_373");
                CardPlayTestHelper.EndTurn(g);
                observed = g.Player2.Hero.Health == 27 && g.Player2.Hero.IsFrozen;
            }

            Assert.True(observed, "No sampled Wisdomball cast selected Frostbolt at the enemy hero.");
        }

        [Fact]
        public void Wisdomball_FlamestrikeDealsFiveToEveryEnemyMinion()
        {
            bool observed = false;
            for (int seed = 1; seed <= 800 && !observed; seed++)
            {
                Game g = FixtureGameBuilder.NewGame(seed: seed);
                Minion first = CardPlayTestHelper.Board(g.Player2, "CS2_182");
                Minion second = CardPlayTestHelper.Board(g.Player2, "CS2_182");
                first.Health = 20;
                second.Health = 20;
                CardPlayTestHelper.PlayFromHand(g, "TOY_373");
                CardPlayTestHelper.EndTurn(g);
                observed = first.Damage == 5 && second.Damage == 5;
            }

            Assert.True(observed, "No sampled Wisdomball cast selected Flamestrike.");
        }

        [Fact]
        public void Wisdomball_BlizzardDealsTwoAndFreezesEveryEnemyMinion()
        {
            bool observed = false;
            for (int seed = 1; seed <= 800 && !observed; seed++)
            {
                Game g = FixtureGameBuilder.NewGame(seed: seed);
                Minion first = CardPlayTestHelper.Board(g.Player2, "CS2_182");
                Minion second = CardPlayTestHelper.Board(g.Player2, "CS2_182");
                first.Health = 20;
                second.Health = 20;
                CardPlayTestHelper.PlayFromHand(g, "TOY_373");
                CardPlayTestHelper.EndTurn(g);
                observed = first.Damage == 2 && second.Damage == 2 && first.IsFrozen && second.IsFrozen;
            }

            Assert.True(observed, "No sampled Wisdomball cast selected Blizzard.");
        }

        [Fact]
        public void Wisdomball_FullSecretZoneDoesNotAttemptAnEmptySecretPool()
        {
            Game g = FixtureGameBuilder.NewGame(seed: 3);
            foreach (string id in new[] { "CORE_EX1_287", "CORE_EX1_289", "EX1_294", "EX1_295", "EX1_594" })
            {
                Spell secret = (Spell)Entity.FromCard(g.Player1, Cards.FromId(id));
                g.Player1.SecretZone.Add(secret);
            }

            CardPlayTestHelper.PlayFromHand(g, "TOY_373");
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(5, g.Player1.Hero.Weapon.Durability);
        }

        [Fact]
        public void Wisdomball_DuplicateSecretIsExcludedWithoutFizzlingTheTrigger()
        {
            Game g = FixtureGameBuilder.NewGame(seed: 4);
            Spell active = (Spell)Entity.FromCard(g.Player1, Cards.FromId("CORE_EX1_287"));
            g.Player1.SecretZone.Add(active);

            CardPlayTestHelper.PlayFromHand(g, "TOY_373");
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(5, g.Player1.Hero.Weapon.Durability);
            Assert.Single(g.Player1.SecretZone,
                p => p.Card.Id == "CORE_EX1_287" || p.Card.Id == "EX1_287");
        }
    }
}
