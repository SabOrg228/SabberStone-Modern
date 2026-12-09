// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Enums;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    public class StarshipFoundationTest
    {
        private static Minion Pending(Game g) => StarshipMechanics.Construction(g.CurrentPlayer);

        private static Minion Launch(Game g)
        {
            g.CurrentPlayer.UsedMana = 0;
            Assert.True(g.Process(g.CurrentPlayer.Options().Single(a => a.PlayerTaskType == PlayerTaskType.LAUNCH_STARSHIP)));
            return g.CurrentPlayer.BoardZone.Single(m => m.Card[GameTag.STARSHIP] > 0);
        }

        [Fact]
        public void PieceDeath_BuildsUntouchableWithStatsAndArmor()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion piece = MultiKeywordMechanicsTest.PlayMinion(g, "GDB_100");
            MultiKeywordMechanicsTest.Damage(g, piece, 6);
            Minion ship = Pending(g);
            Assert.NotNull(ship);
            Assert.Equal(3, ship.AttackDamage); Assert.Equal(4, ship.BaseHealth);
            Assert.Equal(4, g.CurrentPlayer.Hero.Armor);
            Assert.DoesNotContain(g.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == ship);
        }

        [Fact]
        public void Launch_LegalActionCostsFiveAndInheritsStackedDeathrattles()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            for (int i = 0; i < 2; i++)
            {
                Minion piece = MultiKeywordMechanicsTest.PlayMinion(g, "GDB_100");
                MultiKeywordMechanicsTest.Damage(g, piece, 6);
            }
            Minion pending = Pending(g);
            Assert.NotNull(pending);
            g.CurrentPlayer.UsedMana = 0;
            PlayerTask launch = g.CurrentPlayer.Options().SingleOrDefault(a => a.Source == pending && a.PlayerTaskType == (PlayerTaskType)11);
            Assert.NotNull(launch); Assert.True(g.Process(launch));
            Minion ship = g.CurrentPlayer.BoardZone.Single(m => m.Card[(GameTag)3555] > 0);
            Assert.False(ship.Untouchable); Assert.True(ship.HasTaunt);
            Assert.Equal(6, ship.AttackDamage); Assert.Equal(8, ship.Health);
            Assert.Equal(5, g.CurrentPlayer.UsedMana);
            Assert.True(ship.IsExhausted);
            MultiKeywordMechanicsTest.Damage(g, ship, 6);
            MultiKeywordMechanicsTest.Damage(g, ship, 3);
            Assert.Equal(16, g.CurrentPlayer.Hero.Armor);
            Assert.Null(Pending(g));
        }

        [Fact]
        public void SilencedPiece_DoesNotContributeAndOpponentDoesNotOwnLaunch()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion piece = MultiKeywordMechanicsTest.PlayMinion(g, "GDB_100");
            piece.Silence();
            MultiKeywordMechanicsTest.Damage(g, piece, 6);
            Assert.Null(Pending(g)); Assert.Equal(0, g.CurrentPlayer.Hero.Armor);
        }

        [Fact]
        public void BuffedDamagedPiece_ContributesPrintedBaseStatsOnly()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion piece = MultiKeywordMechanicsTest.PlayMinion(g, "GDB_100");
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "CS2_092"), piece);
            MultiKeywordMechanicsTest.Damage(g, piece, 3);
            MultiKeywordMechanicsTest.Damage(g, piece, 6);
            Assert.Equal(3, Pending(g).AttackDamage);
            Assert.Equal(4, Pending(g).BaseHealth);
            Minion ship = Launch(g);
            Assert.Equal(3, ship.AttackDamage);
            Assert.Equal(4, ship.Health);
            Assert.Equal(0, ship.Damage);
            Assert.Equal(4, g.CurrentPlayer.Hero.Armor); // No battlecry/deathrattle on launch.
        }

        [Fact]
        public void MixedPieces_StackArmorAndBiopodUsingLaunchedAttack()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            MultiKeywordMechanicsTest.Damage(g, MultiKeywordMechanicsTest.PlayMinion(g, "GDB_100"), 6);
            for (int i = 0; i < 2; i++)
                MultiKeywordMechanicsTest.Damage(g, MultiKeywordMechanicsTest.PlayMinion(g, "GDB_111"), 3);
            Assert.Equal(26, g.CurrentOpponent.Hero.Health);
            Game clone = g.Clone(resetRandomSeed: false);
            Minion ship = Launch(g);
            Assert.Equal(7, ship.AttackDamage);
            Assert.Equal(8, ship.Health);
            MultiKeywordMechanicsTest.Damage(g, ship, 6);
            MultiKeywordMechanicsTest.Damage(g, ship, 3);
            Assert.Equal(12, g.CurrentOpponent.Hero.Health); // Two inherited 7-damage effects.
            Assert.Equal(8, g.CurrentPlayer.Hero.Armor);
            Assert.NotNull(Pending(clone));
            Assert.Equal(26, clone.CurrentOpponent.Hero.Health);
            Minion cloneShip = Launch(clone);
            MultiKeywordMechanicsTest.Damage(clone, cloneShip, 6);
            MultiKeywordMechanicsTest.Damage(clone, cloneShip, 3);
            Assert.Equal(12, clone.CurrentOpponent.Hero.Health);
            Assert.Null(Pending(clone));
        }

        [Fact]
        public void Launch_AtFullBoardConsumesTemporaryManaAndSummonsOnce()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            MultiKeywordMechanicsTest.Damage(g, MultiKeywordMechanicsTest.PlayMinion(g, "GDB_100"), 6);
            while (g.CurrentPlayer.BoardZone.Count < 7) MultiKeywordMechanicsTest.PlayMinion(g, "CS2_182");
            Minion pending = Pending(g);
            Assert.False(StarshipMechanics.CanLaunch(g.CurrentOpponent, pending));
            g.CurrentPlayer.UsedMana = 8;
            Assert.DoesNotContain(g.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.LAUNCH_STARSHIP);
            g.CurrentPlayer.TemporaryMana = 3;
            int before = g.CurrentPlayer.TotalManaSpentThisGame;
            Assert.True(g.Process(g.CurrentPlayer.Options().Single(a => a.PlayerTaskType == PlayerTaskType.LAUNCH_STARSHIP)));
            Assert.Equal(7, g.CurrentPlayer.BoardZone.Count);
            Assert.Single(g.CurrentPlayer.BoardZone, m => m.Card[GameTag.STARSHIP] > 0);
            Assert.Equal(0, g.CurrentPlayer.TemporaryMana);
            Assert.Equal(10, g.CurrentPlayer.UsedMana);
            Assert.Equal(before + 5, g.CurrentPlayer.TotalManaSpentThisGame);
            Assert.Null(Pending(g));
            Assert.DoesNotContain(g.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.LAUNCH_STARSHIP);
        }

        [Fact]
        public void LaunchedShip_CopiesEffectsAndNextPieceBuildsNewShip()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            MultiKeywordMechanicsTest.Damage(g, MultiKeywordMechanicsTest.PlayMinion(g, "GDB_100"), 6);
            Minion ship = Launch(g);
            // Faceless Manipulator copies the launched stats and inherited deathrattle.
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "EX1_564"), ship);
            Minion copy = g.CurrentPlayer.BoardZone.Single(m => m != ship);
            Assert.Equal(3, copy.AttackDamage); Assert.Equal(4, copy.Health); Assert.True(copy.HasTaunt);
            MultiKeywordMechanicsTest.Damage(g, copy, 6);
            Assert.Equal(8, g.CurrentPlayer.Hero.Armor);
            Assert.Null(Pending(g));
            MultiKeywordMechanicsTest.Damage(g, MultiKeywordMechanicsTest.PlayMinion(g, "GDB_111"), 3);
            Assert.NotNull(Pending(g)); Assert.Equal(2, Pending(g).AttackDamage);
            Assert.Equal(2, Pending(g).BaseHealth);
            Assert.Contains(ship, g.CurrentPlayer.BoardZone);
        }

        [Theory]
        [InlineData(CardClass.MAGE, "GDB_100t2")]
        [InlineData(CardClass.PRIEST, "GDB_100t2")]
        [InlineData(CardClass.DEATHKNIGHT, "GDB_100t4")]
        [InlineData(CardClass.DEMONHUNTER, "GDB_100t5")]
        [InlineData(CardClass.DRUID, "GDB_100t6")]
        [InlineData(CardClass.HUNTER, "GDB_100t7")]
        [InlineData(CardClass.ROGUE, "GDB_100t8")]
        [InlineData(CardClass.WARLOCK, "GDB_100t9")]
        [InlineData(CardClass.PALADIN, "SC_999t")]
        [InlineData(CardClass.SHAMAN, "SC_999t")]
        [InlineData(CardClass.WARRIOR, "SC_999t")]
        public void ClassConstruction_UsesNativeIdentityIncludingMechanicalBattlecruiser(CardClass heroClass, string shipId)
        {
            var g = new Game(new GameConfig { RandomSeed = 251952, StartPlayer = 1, Shuffle = false,
                FillDecks = true, FillDecksPredictably = true,
                Player1HeroClass = heroClass, Player2HeroClass = CardClass.MAGE });
            g.StartGame();
            foreach (IPlayable held in g.CurrentPlayer.HandZone.GetAll()) g.CurrentPlayer.HandZone.Remove(held);
            g.CurrentPlayer.BaseMana = 10;
            MultiKeywordMechanicsTest.Damage(g, MultiKeywordMechanicsTest.PlayMinion(g, "GDB_100"), 6);
            Assert.Equal(shipId, Pending(g).Card.Id);
            Minion ship = Launch(g);
            Assert.Equal(shipId, ship.Card.Id);
            Assert.Equal(shipId == "SC_999t", ship.IsRace(Race.MECHANICAL));
        }

        [Fact]
        public void PieceOwnershipAndTransform_AreNotOpponentOrDeathContributions()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion enemy = (Minion)Entity.FromCard(g.CurrentOpponent, Cards.FromId("GDB_100"), zone: g.CurrentOpponent.BoardZone);
            MultiKeywordMechanicsTest.Damage(g, enemy, 6);
            Assert.Null(Pending(g));
            Assert.Equal(3, StarshipMechanics.Construction(g.CurrentOpponent).AttackDamage);
            Assert.Equal(4, g.CurrentOpponent.Hero.Armor);
            Minion piece = MultiKeywordMechanicsTest.PlayMinion(g, "GDB_100");
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "CS2_022"), piece);
            Minion sheep = g.CurrentPlayer.BoardZone.Single();
            MultiKeywordMechanicsTest.Damage(g, sheep, 3);
            Assert.Null(Pending(g));
            Assert.Equal(0, g.CurrentPlayer.Hero.Armor);
        }

        [Fact]
        public void PieceEnchantmentIsNotInherited_LaunchedShipBuffCopiesNormally()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion piece = MultiKeywordMechanicsTest.PlayMinion(g, "GDB_100");
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "CS2_039"), piece);
            MultiKeywordMechanicsTest.Damage(g, piece, 6);
            Assert.False(Pending(g).HasWindfury);
            Minion ship = Launch(g);
            Assert.False(ship.HasWindfury);
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "CS2_039"), ship);
            Assert.True(ship.HasWindfury);
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "UNG_948"), ship);
            Assert.True(g.CurrentPlayer.BoardZone.Single(m => m != ship).HasWindfury);
        }
    }
}
