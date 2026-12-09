// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class DeathwingMadAspectFuzzRegressionTest
    {
        private static Minion DormantRat(Game game)
        {
            var rat = CardPlayTestHelper.Board(game.Player2, "SW_323");
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", rat);
            Assert.True(rat.Untouchable);
            Assert.False(rat.ToBeDestroyed);
            return rat;
        }

        [Fact]
        public void DeathwingMadAspect_DoesNotAttackDormantMinions()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
            var rat = DormantRat(game);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "DRG_026");
            Assert.True(rat.Untouchable);
            Assert.False(rat.ToBeDestroyed);
            Assert.Equal(0, rat.Damage);
        }

        [Fact]
        public void SpawnOfDeathwing_DoesNotDestroyDormantMinions()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
            var rat = DormantRat(game);
            CardPlayTestHelper.PlayFromHand(game, "ONY_035");
            Assert.True(rat.Untouchable);
            Assert.False(rat.ToBeDestroyed);
            Assert.Equal(0, rat.Damage);
        }

        [Fact]
        public void MagtheridonAwakening_DoesNotDestroyOtherDormantMinions()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, CardClass.WARLOCK);
            var rat = DormantRat(game);
            CardPlayTestHelper.EndTurn(game);
            var magtheridon = CardPlayTestHelper.PlayFromHand(game, "BT_850");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_062");
            Assert.True(rat.Untouchable);
            Assert.False(rat.ToBeDestroyed);
            Assert.False(((Minion)magtheridon).Untouchable);
        }

        // Regression: Ozumat's Deathrattle destroyed a Dormant Rat King, which stayed on the board dead.
        [Fact]
        public void Ozumat_DoesNotDestroyDormantMinions()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.WARRIOR);
            var rat = CardPlayTestHelper.Board(game.Player1, "SW_323");
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", rat);
            Assert.True(rat.Untouchable);
            var ozumat = CardPlayTestHelper.Board(game.Player2, "TID_711");
            CardPlayTestHelper.Board(game.Player2, "TID_711t");
            CardPlayTestHelper.PlayFromHand(game, "CS2_076", ozumat);
            Assert.True(ozumat.IsDead || ozumat.Zone?.Type != Zone.PLAY);
            Assert.True(rat.Untouchable);
            Assert.False(rat.ToBeDestroyed);
            Assert.Same(game.Player1.BoardZone, rat.Zone);
        }

        [Fact]
        public void Tinkmaster_DoesNotTransformEnemyLocation()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.WARRIOR);
            CardPlayTestHelper.EndTurn(game);
            Location cathedral = LocationAndEnchantFixture.PlayLocation(game, "DEEP_019");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_083");
            Assert.Same(cathedral, Assert.Single(game.Player2.BoardZone));
            Assert.Same(game.Player2, cathedral.Controller);
        }
    }
}
