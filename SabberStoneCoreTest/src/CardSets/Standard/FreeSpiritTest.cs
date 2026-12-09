// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class FreeSpiritTest
    {
        [Fact]
        public void FreeSpirit_IncreasesHeroPowerArmorAfterBattlecryAndDeathrattle()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
            var spirit = CardPlayTestHelper.PlayFromHand(game, "ETC_382");
            CardPlayTestHelper.UseHeroPower(game);
            Assert.Equal(2, game.Player1.Hero.Armor);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", (SabberStoneCore.Model.Entities.ICharacter)spirit);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.UseHeroPower(game);
            Assert.Equal(5, game.Player1.Hero.Armor);
        }

        [Fact]
        public void FreeSpirit_DoesNotIncreaseArmorFromSpellsAndCloneIsIndependent()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.PlayFromHand(game, "ETC_382");
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.UseHeroPower(clone);
            Assert.Equal(3, clone.Player1.Hero.Armor);
            Assert.Equal(0, game.Player1.Hero.Armor);
            CardPlayTestHelper.PlayFromHand(game, "EX1_606");
            Assert.Equal(5, game.Player1.Hero.Armor);
            CardPlayTestHelper.UseHeroPower(game);
            Assert.Equal(8, game.Player1.Hero.Armor);
        }
    }
}
