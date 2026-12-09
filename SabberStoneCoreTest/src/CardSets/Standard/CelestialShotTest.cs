// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class CelestialShotTest
    {
        [Fact]
        public void CelestialShot_BonusAppliesOnlyToNextSpell()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(game, "YOG_082", game.Player2.Hero);
            Assert.Equal(27, game.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(24, game.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(23, game.Player2.Hero.Health);
        }

        [Fact]
        public void CelestialShot_SecondShotConsumesPreviousBonusAndCreatesAnother()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(game, "YOG_082", game.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(game, "YOG_082", game.Player2.Hero);
            Assert.Equal(22, game.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(19, game.Player2.Hero.Health);
        }

        [Fact]
        public void CelestialShot_NonDamageSpellConsumesBonusAndCloneIsIndependent()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(game, "YOG_082", game.Player2.Hero);
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PlayFromHand(clone, "GAME_005");
            CardPlayTestHelper.PlayFromHand(clone, "CS2_008", clone.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(26, clone.Player2.Hero.Health);
            Assert.Equal(24, game.Player2.Hero.Health);
        }
    }
}
