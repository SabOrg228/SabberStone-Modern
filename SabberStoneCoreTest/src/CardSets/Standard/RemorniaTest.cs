// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class RemorniaTest
    {
        [Fact]
        public void Remornia_TransfersDamageAndReturnsAfterHeroAttack()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            IPlayable blade = CardPlayTestHelper.Hand(g, "REV_316");
            CardPlayTestHelper.Play(g, blade);
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_231");
            CardPlayTestHelper.Attack(g, (Minion)blade, enemy);
            Weapon weapon = g.Player1.Hero.Weapon;
            Assert.NotNull(weapon);
            Assert.Equal("REV_316t", weapon.Card.Id);
            Assert.Equal((5, 10, 1, 9), (weapon.AttackDamage, weapon[GameTag.DURABILITY], weapon.Damage, weapon.Durability));
            Assert.DoesNotContain(g.Player1.BoardZone, p => p.Id == blade.Id);
            Assert.Equal(Zone.SETASIDE, blade.Zone.Type);
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Minion restored = Assert.Single(g.Player1.BoardZone, p => p.Card.Id == "REV_316");
            Assert.Equal((5, 10, 2, 8), (restored.AttackDamage, restored.BaseHealth, restored.Damage, restored.Health));
            Assert.True(restored.IsRush);
            Assert.Null(g.Player1.Hero.Weapon);
            Assert.DoesNotContain(g.Player1.GraveyardZone, p => p.Card.Id == "REV_316" || p.Card.Id == "REV_316t");
            Assert.Equal(0, g.Player1.NumFriendlyMinionsThatDiedThisGame);
        }

        [Fact]
        public void Remornia_PreservesBuffsThroughBothFormsAndSilenceRemovesThem()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion blade = CardPlayTestHelper.Board(g.Player1, "REV_316");
            CardPlayTestHelper.PlayFromHand(g, "CS2_009", blade);
            CardPlayTestHelper.Attack(g, blade, CardPlayTestHelper.Board(g.Player2, "CS2_231"));
            Assert.Equal((7, 12), (g.Player1.Hero.Weapon.AttackDamage, g.Player1.Hero.Weapon.Durability));
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Minion restored = Assert.Single(g.Player1.BoardZone);
            Assert.Equal((7, 13, 11), (restored.AttackDamage, restored.BaseHealth, restored.Health));
            CardPlayTestHelper.PlayFromHand(g, "EX1_332", restored);
            Assert.Equal((5, 10, 10), (restored.AttackDamage, restored.BaseHealth, restored.Health));
        }

        [Fact]
        public void Remornia_LethalRetaliationDoesNotEquipIt()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion blade = CardPlayTestHelper.Board(g.Player1, "REV_316");
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_200");
            enemy.AttackDamage = 10;
            CardPlayTestHelper.Attack(g, blade, enemy);
            Assert.Null(g.Player1.Hero.Weapon);
            Assert.Equal(Zone.GRAVEYARD, blade.Zone.Type);
        }

        [Fact]
        public void Remornia_TemporaryAttackBuffExpiresOnWeaponForm()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion blade = CardPlayTestHelper.Board(g.Player1, "REV_316");
            CardPlayTestHelper.PlayFromHand(g, "CS2_045", blade);
            CardPlayTestHelper.Attack(g, blade, CardPlayTestHelper.Board(g.Player2, "CS2_231"));
            Assert.Equal(8, g.Player1.Hero.Weapon.AttackDamage);
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(5, g.Player1.Hero.Weapon.AttackDamage);
        }

        [Fact]
        public void Remornia_ReturnedMinionCanRushAgainButHeroCannotAttackAgain()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion blade = CardPlayTestHelper.Board(g.Player1, "REV_316");
            CardPlayTestHelper.Attack(g, blade, CardPlayTestHelper.Board(g.Player2, "CS2_231"));
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Minion returned = Assert.Single(g.Player1.BoardZone);
            CardPlayTestHelper.Attack(g, returned, CardPlayTestHelper.Board(g.Player2, "CS2_231"));
            Assert.Equal((5, 7), (g.Player1.Hero.Weapon.AttackDamage, g.Player1.Hero.Weapon.Durability));
            Assert.DoesNotContain(g.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.HERO_ATTACK);
        }

        [Fact]
        public void Remornia_WeaponDamageAndEnchantsAreIsolatedInClone()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion blade = CardPlayTestHelper.Board(g.Player1, "REV_316");
            CardPlayTestHelper.PlayFromHand(g, "CS2_009", blade);
            CardPlayTestHelper.Attack(g, blade, CardPlayTestHelper.Board(g.Player2, "CS2_231"));
            Game clone = g.Clone(resetRandomSeed: false);
            CardPlayTestHelper.Attack(clone, clone.Player1.Hero, clone.Player2.Hero);
            Assert.Equal((7, 12), (g.Player1.Hero.Weapon.AttackDamage, g.Player1.Hero.Weapon.Durability));
            Minion returned = Assert.Single(clone.Player1.BoardZone);
            Assert.Equal((7, 13, 11), (returned.AttackDamage, returned.BaseHealth, returned.Health));
            Assert.NotSame(g.Player1.Hero.Weapon.AppliedEnchantments[0], returned.AppliedEnchantments[0]);
        }

        [Theory]
        [InlineData(false, 2)]
        [InlineData(true, 4)]
        public void Remornia_TransferredWindfuryAllowsTheCorrectNumberOfHeroAttacks(bool mega, int attacks)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion blade = CardPlayTestHelper.Board(g.Player1, "REV_316");
            CardPlayTestHelper.PlayFromHand(g, mega ? "CATA_564" : "CS2_039", blade);
            for (int i = 0; i < attacks; i++)
            {
                Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_231");
                enemy.AttackDamage = 0;
                CardPlayTestHelper.Attack(g, blade, enemy);
                if (mega)
                    Assert.DoesNotContain(g.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.HERO_ATTACK && o.Target == g.Player2.Hero);
                Minion heroTarget = CardPlayTestHelper.Board(g.Player2, "CS2_231");
                heroTarget.AttackDamage = 0;
                CardPlayTestHelper.Attack(g, g.Player1.Hero, heroTarget);
                blade = g.Player1.BoardZone.Single(p => p.Card.Id == "REV_316");
            }
            Minion last = CardPlayTestHelper.Board(g.Player2, "CS2_231");
            last.AttackDamage = 0;
            CardPlayTestHelper.Attack(g, blade, last);
            Assert.DoesNotContain(g.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.HERO_ATTACK);
            Assert.Equal(attacks, g.Player1.Hero.NumAttacksThisTurn);
        }

        [Fact]
        public void Remornia_CommandingShoutDamageTriggerInWeaponFormDoesNotThrow()
        {
            // Commanding Shout leaves a PREDAMAGE trigger on Remornia; in the weapon form the target is
            // no longer a minion, so the trigger is skipped instead of failing the game.
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion blade = CardPlayTestHelper.Board(g.Player1, "REV_316");
            CardPlayTestHelper.PlayFromHand(g, "NEW1_036");
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_200");
            enemy.AttackDamage = 20;

            CardPlayTestHelper.Attack(g, blade, enemy);

            Assert.Equal("REV_316t", g.Player1.Hero.Weapon.Card.Id);
            Assert.Equal(1, g.Player1.Hero.Weapon.Durability);
        }

        [Fact]
        public void Remornia_FinalDurabilityBreaksBeforeItCanReturn()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion blade = CardPlayTestHelper.Board(g.Player1, "REV_316");
            blade.Damage = 8;
            CardPlayTestHelper.Attack(g, blade, CardPlayTestHelper.Board(g.Player2, "CS2_231"));
            Assert.Equal(1, g.Player1.Hero.Weapon.Durability);
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Assert.Null(g.Player1.Hero.Weapon);
            Assert.Empty(g.Player1.BoardZone);
            Assert.Single(g.Player1.GraveyardZone, p => p.Card.Id == "REV_316t");
        }

        [Fact]
        public void Remornia_EnemyHeroAttackDoesNotReturnYourWeapon()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.WARRIOR);
            Minion blade = CardPlayTestHelper.Board(g.Player1, "REV_316");
            CardPlayTestHelper.Attack(g, blade, CardPlayTestHelper.Board(g.Player2, "CS2_231"));
            Weapon weapon = g.Player1.Hero.Weapon;
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "CS2_106");
            CardPlayTestHelper.Attack(g, g.Player2.Hero, g.Player1.Hero);
            Assert.Same(weapon, g.Player1.Hero.Weapon);
            Assert.Empty(g.Player1.BoardZone);
        }

        [Fact]
        public void Remornia_TransferredEndOfTurnDestructionDestroysTheWeaponForm()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            Minion blade = CardPlayTestHelper.Board(g.Player1, "REV_316");
            CardPlayTestHelper.PlayFromHand(g, "EX1_316", blade);
            CardPlayTestHelper.Attack(g, blade, CardPlayTestHelper.Board(g.Player2, "CS2_231"));
            Assert.Equal((9, 13), (g.Player1.Hero.Weapon.AttackDamage, g.Player1.Hero.Weapon.Durability));
            CardPlayTestHelper.EndTurn(g);
            Assert.Null(g.Player1.Hero.Weapon);
            Assert.Empty(g.Player1.BoardZone);
            Assert.Single(g.Player1.GraveyardZone, p => p.Card.Id == "REV_316t");
        }

        [Fact]
        public void Remornia_BoardAuraDoesNotBecomeAPermanentWeaponBuff()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            FixtureGameBuilder.PlayMinion(g, "CS2_222");
            g.Player1.UsedMana = 0;
            Minion blade = FixtureGameBuilder.PlayMinion(g, "REV_316");
            Assert.Equal((6, 11), (blade.AttackDamage, blade.Health));
            CardPlayTestHelper.Attack(g, blade, CardPlayTestHelper.Board(g.Player2, "CS2_231"));
            Assert.Equal((5, 9), (g.Player1.Hero.Weapon.AttackDamage, g.Player1.Hero.Weapon.Durability));
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Minion returned = Assert.Single(g.Player1.BoardZone, p => p.Card.Id == "REV_316");
            Assert.Equal((6, 11, 9), (returned.AttackDamage, returned.BaseHealth, returned.Health));
        }

        [Fact]
        public void Remornia_WeaponBuffsBecomeMinionStatsOnReturn()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion blade = CardPlayTestHelper.Board(g.Player1, "REV_316");
            CardPlayTestHelper.Attack(g, blade, CardPlayTestHelper.Board(g.Player2, "CS2_231"));
            CardPlayTestHelper.PlayFromHand(g, "EX1_409");
            Assert.Equal((6, 10), (g.Player1.Hero.Weapon.AttackDamage, g.Player1.Hero.Weapon.Durability));
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Minion returned = Assert.Single(g.Player1.BoardZone);
            Assert.Equal((6, 11, 9), (returned.AttackDamage, returned.BaseHealth, returned.Health));
        }

        [Fact]
        public void Remornia_AcquiredAttackTriggerReturnsWithItsMinionForm()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion blade = CardPlayTestHelper.Board(g.Player1, "REV_316");
            CardPlayTestHelper.PlayFromHand(g, "EX1_363", blade);
            int before = g.Player1.DeckZone.Count;
            CardPlayTestHelper.Attack(g, blade, CardPlayTestHelper.Board(g.Player2, "CS2_231"));
            Assert.Equal(before - 1, g.Player1.DeckZone.Count);
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Assert.Equal(before - 1, g.Player1.DeckZone.Count);
            Minion returned = Assert.Single(g.Player1.BoardZone);
            CardPlayTestHelper.Attack(g, returned, CardPlayTestHelper.Board(g.Player2, "CS2_231"));
            Assert.Equal(before - 2, g.Player1.DeckZone.Count);
        }
    }
}
