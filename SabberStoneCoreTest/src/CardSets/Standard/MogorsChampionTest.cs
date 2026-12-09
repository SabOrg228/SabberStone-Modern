// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// Checks the 51 cards
    /// are known, collectible, and have correct loaded stats.
    /// </summary>
    public sealed class MogorsChampionTest
    {
        private static readonly (string Id, int Cost, int Atk, int Hp)[] MinionStats =
        {
            ("AT_088", 6, 8, 5),
            ("DRG_058", 4, 2, 5),
            ("DRG_068", 3, 3, 4),
            ("DRG_088", 3, 3, 4),
            ("DRG_211", 4, 5, 7),
            ("DRG_216", 1, 1, 3),
            ("DRG_252", 2, 2, 3),
            ("DRG_256", 4, 3, 5),
            ("GVG_021", 9, 9, 7),
            ("GVG_046", 3, 1, 5), // 251952 3-cost 1/5 (build 38377: 5-cost 2/6)
            ("GVG_066", 4, 5, 4),
            ("GVG_112", 6, 7, 6),
            ("GVG_113", 8, 6, 9),
            ("GVG_122", 4, 2, 5),
            ("LOE_107", 4, 7, 7),
            ("TRL_319", 2, 0, 3),
            ("TRL_532", 5, 6, 5),
            ("ULD_138", 5, 3, 5),
            ("ULD_173", 4, 2, 6),
            ("ULD_231", 2, 1, 2),
            ("ULD_290", 3, 3, 4)
        };

        private static readonly (string Id, int Cost, int Atk, int Durability)[] WeaponStats =
        {
            ("GVG_054", 3, 4, 2),
            ("LOE_118", 1, 2, 3)
        };

        private static readonly (string Id, int Cost)[] SpellStats =
        {
            ("BOT_436", 4),
            ("DRG_006", 2),
            ("DRG_022", 3),
            ("DRG_028", 1),
            ("DRG_030", 1),
            ("DRG_106", 1),
            ("DRG_204", 3),
            ("DRG_205", 2),
            ("DRG_215", 1),
            ("DRG_219", 3),
            ("DRG_233", 1),
            ("DRG_247", 3),
            ("DRG_248", 1),
            ("DRG_249", 3),
            ("DRG_250", 3),
            ("DRG_301", 0),
            ("DRG_307", 3),
            ("DRG_318", 2),
            ("DRG_321", 5),
            ("DRG_500", 4),
            ("GVG_050", 2), // 251952 cost 2 (build 38377: 3)
            ("ULD_136", 1),
            ("ULD_160", 1),
            ("ULD_216", 10),
            ("ULD_265", 1),
            ("ULD_328", 2),
            ("ULD_429", 3),
            ("ULD_715", 1)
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
        public void AllWeapons_LoadedWithCorrectStats()
        {
            foreach (var (id, cost, atk, dur) in WeaponStats)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.True(card.Collectible);
                Assert.True(card.Implemented);
                Assert.Equal(CardType.WEAPON, card.Type);
                Assert.Equal(cost, card.Cost);
                Assert.Equal(atk, card.ATK);
                Assert.Equal(dur, card[GameTag.DURABILITY]);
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
        public void ScopeCount_Equals51Roots()
        {
            Assert.Equal(51, MinionStats.Length + WeaponStats.Length + SpellStats.Length);
        }
    }
}
