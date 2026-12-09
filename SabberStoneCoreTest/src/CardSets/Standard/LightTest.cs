// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class LightTest
    {
        [Fact]
        public void Light_UpgradesAfterThreeSpellsAndReturnsFreshCopy()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.Hand(game, "FIR_918");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Single(game.Player1.HandZone, p => p.Card.Id == "FIR_918");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            var upgraded = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "FIR_918t");
            var target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.Play(game, upgraded, target);
            Assert.Equal(7, target.AttackDamage);
            Assert.Equal(8, target.Health);
            var returned = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "FIR_918");
            Assert.Equal(3, returned[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Single(game.Player1.HandZone, p => p.Card.Id == "FIR_918");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Single(game.Player1.HandZone, p => p.Card.Id == "FIR_918t");
        }

        [Fact]
        public void Light_BeforeUpgradeBuffsWithoutReturning()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            var target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, "FIR_918", target);
            Assert.Equal(7, target.AttackDamage);
            Assert.Equal(8, target.Health);
            Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "FIR_918");
        }

        [Fact]
        public void Light_CountsSolarRepeatedSpellOnlyOnce()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
            CardPlayTestHelper.PlayFromHand(game, "DMF_058");
            var light = CardPlayTestHelper.Hand(game, "FIR_918");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(2, light[GameTag.TAG_SCRIPT_DATA_NUM_1]);
        }

        [Fact]
        public void Light_ReturnedCopyCountsSolarAndRepeatedSpellAsTwoSpells()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Hand(game, "FIR_918");
            for (int i = 0; i < 3; i++) CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            var upgraded = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "FIR_918t");
            CardPlayTestHelper.Play(game, upgraded, CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti));
            var returned = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "FIR_918");
            CardPlayTestHelper.PlayFromHand(game, "DMF_058");
            Assert.Equal(2, returned[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(1, returned[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Single(game.Player1.HandZone, p => p.Card.Id == "FIR_918t");
        }
    }
}
