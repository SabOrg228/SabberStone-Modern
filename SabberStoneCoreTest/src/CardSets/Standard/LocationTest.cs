// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class LocationTest
    {
        [Fact]
        public void WelcomeHome_RequiresALocationAndRejectsOrdinaryMinions()
        {
            Game g = BoardAndWeaponFixture.NewGame();
            IPlayable spell = CardPlayTestHelper.Hand(g, "TIME_EVENT_997");
            Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
            Assert.Null(CardPlayTestHelper.PlayOption(g, spell));
            Assert.False(spell.IsValidPlayTarget(yeti));
            Assert.False(spell.IsValidPlayTarget(g.Player2.Hero));
        }

        [Fact]
        public void WelcomeHome_CanReopenAnOpponentsLocation()
        {
            Game g = BoardAndWeaponFixture.NewGame();
            Location location = (Location)CardPlayTestHelper.Board(g.Player2, "VAC_334");
            CardPlayTestHelper.EndTurn(g);
            LocationAndEnchantFixture.Activate(g, location);
            Assert.False(location.CanActivate);
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "TIME_EVENT_997", location);
            Assert.Equal(g.Turn, location.ReadyTurn);
            CardPlayTestHelper.EndTurn(g);
            Assert.True(location.CanActivate);
            int before = location.Durability;
            LocationAndEnchantFixture.Activate(g, location);
            Assert.Equal(before - 1, location.Durability);
        }
    }
}
