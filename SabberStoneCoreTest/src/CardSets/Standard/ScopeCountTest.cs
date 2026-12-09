// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// Checks the 22 cards
    /// are known, collectible, and have correct loaded stats.
    /// </summary>
    public sealed class ScopeCountTest
    {
        private static readonly (string Id, int Cost, int Atk, int Hp)[] MinionStats =
        {
            ("DRG_049", 2, 2, 2),
            ("DRG_056", 2, 2, 2),
            ("DRG_096", 5, 5, 5),
            ("DRG_104", 3, 2, 5),
            ("DRG_107", 1, 2, 1), // 251952 atk 2 (build 38377: 1)
            ("DRG_235", 3, 3, 3),
            ("DRG_304", 5, 4, 5),
            ("GVG_077", 6, 9, 9),
            ("LOE_061", 5, 4, 4),
            ("ULD_266", 2, 1, 2),
            ("ULD_280", 4, 4, 4),
            ("ULD_282", 1, 1, 1),
            ("ULD_292", 5, 3, 3)
        };

        private static readonly (string Id, int Cost)[] SpellStats =
        {
            ("DAL_377", 3),
            ("DRG_217", 5),
            ("DRG_246", 5),
            ("DRG_311", 1),
            ("ULD_134", 3),
            ("ULD_135", 6),
            ("ULD_152", 2),
            ("ULD_172", 3),
            ("ULD_717", 1)
        };

        [Fact]
        public void AllMinions_LoadedWithCorrectStats()
        {
            foreach (var (id, cost, atk, hp) in MinionStats)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.True(card.Collectible);
                Assert.True(card.Implemented);
                Assert.Equal(CardType.MINION, card.Type);
                Assert.Equal(cost, card.Cost);
                Assert.Equal(atk, card.ATK);
                Assert.Equal(hp, card.Health);
            }
        }

        [Fact]
        public void AllSpells_LoadedWithCorrectStats()
        {
            foreach (var (id, cost) in SpellStats)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.True(card.Collectible);
                Assert.True(card.Implemented);
                Assert.Equal(CardType.SPELL, card.Type);
                Assert.Equal(cost, card.Cost);
            }
        }

        [Fact]
        public void ScopeCount_Equals22Roots()
        {
            Assert.Equal(22, MinionStats.Length + SpellStats.Length);
        }
    }
}
