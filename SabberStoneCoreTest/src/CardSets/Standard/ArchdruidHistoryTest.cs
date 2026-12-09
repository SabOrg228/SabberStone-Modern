// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class ArchdruidHistoryTest
    {
        [Fact]
        public void Archdruid_CopiesGrantedDeathrattleWithIndependentCloneHistoryAndTurnReset()
        {
            Game g = BoardAndWeaponFixture.NewGame();
            Minion wisp = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Wisp);
            CardPlayTestHelper.PlayFromHand(g, "EX1_158");
            FixtureGameBuilder.Kill(g, wisp);
            Assert.Equal("EX1_158t", Assert.Single(g.Player1.BoardZone).Card.Id);
            IPlayable druid = CardPlayTestHelper.Hand(g, "EDR_491");
            Game clone = g.Clone(resetRandomSeed: false);
            Assert.Equal(g.Hash(), clone.Hash());
            string before = g.Hash();
            CardPlayTestHelper.Play(clone, clone.IdEntityDic[druid.Id]);
            FixtureGameBuilder.Kill(clone, (Minion)clone.IdEntityDic[druid.Id]);
            Assert.Equal(2, clone.Player1.BoardZone.Count);
            Assert.All(clone.Player1.BoardZone, m => Assert.Equal("EX1_158t", m.Card.Id));
            Assert.Equal(before, g.Hash());

            CardPlayTestHelper.PassRound(g);
            CardPlayTestHelper.Play(g, druid);
            FixtureGameBuilder.Kill(g, (Minion)druid);
            Assert.Equal("EX1_158t", Assert.Single(g.Player1.BoardZone).Card.Id);
        }

        [Fact]
        public void Archdruid_DoesNotGainDeathrattleFromASilencedDeath()
        {
            Game g = BoardAndWeaponFixture.NewGame();
            CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Coin, BoardAndWeaponFixture.Coin);
            Minion loot = CardPlayTestHelper.Board(g.Player1, "EX1_096");
            CardPlayTestHelper.PlayFromHand(g, "EX1_332", loot);
            FixtureGameBuilder.Kill(g, loot);
            Minion druid = FixtureGameBuilder.PlayMinion(g, "EDR_491");
            FixtureGameBuilder.Kill(g, druid);
            Assert.Empty(g.Player1.HandZone);
        }
    }
}
