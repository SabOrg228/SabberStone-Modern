// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class HipHopTest
    {
        [Fact]
        public void HipHop_HarmonicDealsOneAndBuffsWeaponByThree()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(game, "CS2_106");
            CardPlayTestHelper.PlayFromHand(game, "ETC_717", game.Player2.Hero);
            Assert.Equal(29, game.Player2.Hero.Health);
            Assert.Equal(6, game.Player1.Hero.Weapon.AttackDamage);
        }

        [Fact]
        public void HipHop_SwapsAtEndOfOwnerTurnAndDealsThreeInDissonantForm()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Hand(game, "ETC_717");
            CardPlayTestHelper.EndTurn(game);
            Assert.Single(game.Player1.HandZone, p => p.Card.Id == "ETC_717t");
            CardPlayTestHelper.EndTurn(game);
            var changed = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "ETC_717t");
            CardPlayTestHelper.PlayFromHand(game, "CS2_106");
            CardPlayTestHelper.Play(game, changed, game.Player2.Hero);
            Assert.Equal(27, game.Player2.Hero.Health);
            Assert.Equal(4, game.Player1.Hero.Weapon.AttackDamage);
        }

        [Fact]
        public void HipHop_SwapsBackOnNextOwnerTurnAndCanBeCastWithoutWeapon()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Hand(game, "ETC_717");
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PassRound(game);
            var changed = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "ETC_717");
            CardPlayTestHelper.Play(game, changed, game.Player2.Hero);
            Assert.Equal(29, game.Player2.Hero.Health);
        }
    }
}
