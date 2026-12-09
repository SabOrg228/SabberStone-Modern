// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class DeathKnightTest
    {
        [Fact]
        public void Bloodfiend_DealsSeparateHitsThatBreakDivineShield()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT, CardClass.MAGE);
            Minion squire = CardPlayTestHelper.Board(game.Player2, "EX1_008");
            Assert.True(squire.HasDivineShield);
            game.Player1.GainCorpses(2);
            FixtureGameBuilder.PlayMinion(game, "BE_283");
            Assert.Empty(game.Player2.BoardZone);
            Assert.Equal(0, game.Player1.Corpses);
        }
        [Theory]
        [InlineData(0, 0)]
        [InlineData(2, 2)]
        [InlineData(6, 4)]
        public void Bloodfiend_SpendsAtMostFourCorpsesAndDamagesOtherMinions(int available, int damage)
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT, CardClass.MAGE);
            Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.CoreHound);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
            game.Player1.GainCorpses(available);
            Minion bloodfiend = FixtureGameBuilder.PlayMinion(game, "BE_283");
            Assert.Equal(available - damage, game.Player1.Corpses);
            Assert.Equal(5 - damage, friend.Health);
            Assert.Equal(5 - damage, enemy.Health);
            Assert.Equal(4, bloodfiend.Health);
        }
    }
}
