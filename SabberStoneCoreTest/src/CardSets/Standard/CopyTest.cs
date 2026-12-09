// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class CopyTest
    {
        [Fact]
        public void ClockworkAssistant_CopyPreservesItsFrozenHandStatsWithoutCountingThemTwice()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Minion original = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_464t11");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", original);
            Assert.Equal((4, 4, 1, 3), (original.AttackDamage, original.BaseHealth, original.Damage, original.Health));
            CardPlayTestHelper.PlayFromHand(game, "TLC_624");
            Minion copy = Assert.Single(game.Player1.BoardZone, card => card.Card.Id == "VAC_464t11" && card.Id != original.Id);
            Assert.Equal("VAC_464t11", copy.Card.Id);
            Assert.Equal((4, 4, 1, 3), (original.AttackDamage, original.BaseHealth, original.Damage, original.Health));
            Assert.Equal((4, 4, 1, 3), (copy.AttackDamage, copy.BaseHealth, copy.Damage, copy.Health));
            Assert.True(copy.IsRush);
            Assert.Equal(3, game.Player1.BoardZone.Count);
        }
    }
}
