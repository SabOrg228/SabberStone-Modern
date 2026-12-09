// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// Checks the 49 cards
    /// are known, collectible, and have correct loaded stats.
    /// </summary>
    public sealed class MadameLazulTest
    {
        private static readonly (string Id, int Cost, int Atk, int Hp)[] Stats =
        {
            ("DAL_729", 3, 3, 2),
            ("DRG_062", 2, 3, 2),
            ("DRG_064", 4, 3, 9),
            ("DRG_067", 4, 3, 3),
            ("DRG_070", 2, 2, 3),
            ("DRG_072", 5, 3, 3),
            ("DRG_074", 6, 6, 6),
            ("DRG_076", 5, 5, 4), // 251952 atk 5 (build 38377: 4)
            ("DRG_081", 3, 3, 3),
            ("DRG_082", 5, 4, 4),
            ("DRG_084", 5, 6, 5),
            ("DRG_089", 9, 8, 8),
            ("DRG_102", 4, 2, 3),
            ("DRG_201", 5, 5, 5),
            ("DRG_213", 8, 4, 10),
            ("DRG_229", 3, 3, 3), // 251952 atk 3 (build 38377: 2)
            ("DRG_231", 7, 7, 7),
            ("DRG_254", 3, 2, 3),
            ("DRG_270", 5, 2, 8),
            ("DRG_309", 4, 8, 8),
            ("DRG_313", 6, 4, 8),
            ("DRG_320", 9, 4, 12),
            ("DRG_322", 6, 4, 4),
            ("DRG_401", 2, 3, 2),
            ("DRG_402", 9, 5, 5),
            ("GVG_014", 5, 6, 2),
            ("GVG_043", 2, 2, 2),
            ("GVG_074", 4, 4, 3),
            ("GVG_107", 4, 3, 2),
            ("GVG_108", 2, 3, 2),
            ("GVG_119", 5, 3, 4),
            ("LOOT_539", 6, 4, 4), // 251952 cost 6 (build 38377: 7)
            ("PRO_001", 5, 5, 5),
            ("ULD_137", 4, 2, 3),
            ("ULD_139", 5, 5, 5),
            ("ULD_151", 3, 4, 3),
            ("ULD_156", 7, 2, 4),
            ("ULD_186", 1, 1, 2),
            ("ULD_188", 3, 2, 2),
            ("ULD_195", 2, 2, 3), // 251952 health 3 (build 38377: 2)
            ("ULD_209", 3, 2, 3),
            ("ULD_236", 8, 5, 5),
            ("ULD_238", 6, 4, 6),
            ("ULD_268", 4, 3, 1),
            ("ULD_289", 2, 3, 2),
            ("ULD_304", 10, 5, 5),
            ("ULD_309", 3, 3, 3), // 251952 3/3/3 (build 38377: 2/2/3)
            ("ULD_327", 5, 3, 5),
            ("ULD_727", 4, 4, 4)
        };

        [Fact]
        public void All49RootsAreKnownAndCollectible()
        {
            Assert.Equal(49, Stats.Length);
            foreach (var (id, cost, atk, hp) in Stats)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.True(card.Collectible, $"card {id} must be collectible");
                Assert.True(cost == card.Cost, $"Card {id} cost {card.Cost} != {cost}");
                Assert.True(atk == card.ATK, $"Card {id} atk {card.ATK} != {atk}");
                if (card.Type == CardType.WEAPON)
                    Assert.True(hp == card[GameTag.DURABILITY], $"Card {id} durability {card[GameTag.DURABILITY]} != {hp}");
                else
                    Assert.True(hp == card.Health, $"Card {id} hp {card.Health} != {hp}");
            }
        }
    }
}
