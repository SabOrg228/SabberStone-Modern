// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Auras;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class RegressionTest
    {
        private static Game NewMadnessGame() => FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 252709);
        private static IPlayable LeylineFromMadness(Game game)
        {
            IPlayable elemental = CardPlayTestHelper.Hand(game, "BE_870");
            CardPlayTestHelper.PlayFromHand(game, "CFM_305");
            CardPlayTestHelper.PlayFromHand(game, "CFM_305");
            Assert.Equal(4, ((Minion)elemental).AttackDamage);
            game.SetRandomSeed(69);
            CardPlayTestHelper.Play(game, elemental);
            int index = System.Array.FindIndex(CardPlayTestHelper.ChoiceCards(game), c => c.Id == "MEND_500");
            Assert.InRange(index, 0, 2);
            return CardPlayTestHelper.Pick(game, index);
        }

        [Fact]
        public void Madness_ReplacingNativeCostDoesNotLeaveAnOrphanAuraAfterPlay()
        {
            Game game = NewMadnessGame();
            IPlayable spell = LeylineFromMadness(game);
            Assert.Equal(0, spell.Cost);
            Game clone = game.Clone(resetRandomSeed: false);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            CardPlayTestHelper.Play(game, spell);
            Assert.Equal(4, enemy.Damage);
            Assert.DoesNotContain(game.Auras.OfType<AdaptiveCostEffect>(), a => a.Owner.Id == spell.Id);
            Assert.Equal(0, clone.IdEntityDic[spell.Id].Cost);
        }

        [Fact]
        public void Madness_ExpiryRestoresTheNativeCostAura()
        {
            Game game = NewMadnessGame();
            IPlayable spell = LeylineFromMadness(game);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(4, spell.Cost);
            Assert.Single(game.Auras.OfType<AdaptiveCostEffect>(), a => a.Owner.Id == spell.Id);
            Game clone = game.Clone(resetRandomSeed: false);
            Assert.Equal(4, clone.IdEntityDic[spell.Id].Cost);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "MEND_501");
            Assert.Equal(3, spell.Cost);
            Assert.Equal(4, clone.IdEntityDic[spell.Id].Cost);
        }
    }
}
