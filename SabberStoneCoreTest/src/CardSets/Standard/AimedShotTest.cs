// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class AimedShotTest
    {
        [Fact]
        public void AimedShot_ImprovesNextHeroPowerAcrossTurnsOnlyOnce()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(game, "SW_321", game.Player2.Hero);
            Assert.Equal(27, game.Player2.Hero.Health);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.UseHeroPower(game);
            Assert.Equal(23, game.Player2.Hero.Health);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.UseHeroPower(game);
            Assert.Equal(21, game.Player2.Hero.Health);
        }

        [Fact]
        public void AimedShot_MultipleCopiesStackOnNextHeroPower()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(game, "SW_321", game.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(game, "SW_321", game.Player2.Hero);
            CardPlayTestHelper.UseHeroPower(game);
            Assert.Equal(18, game.Player2.Hero.Health);
        }

        [Fact]
        public void AimedShot_NonDamagingHeroPowerConsumesBonus()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            game.Player1.Hero.Damage = 5;
            CardPlayTestHelper.PlayFromHand(game, "SW_321", game.Player2.Hero);
            Assert.Equal(2, game.Player1.Hero.HeroPowerDamage);
            CardPlayTestHelper.UseHeroPower(game, game.Player1.Hero);
            Assert.Equal(27, game.Player1.Hero.Health);
            Assert.Equal(0, game.Player1.Hero.HeroPowerDamage);
        }
    }
}
