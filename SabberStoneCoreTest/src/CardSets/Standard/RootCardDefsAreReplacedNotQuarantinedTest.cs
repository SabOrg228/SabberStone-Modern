// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // Checks loaded card identity, stats, keywords and collectibility independently of game state.
    public sealed class RootCardDefsAreReplacedNotQuarantinedTest
    {
        // (id, cost, atk, health) of the LOADED card. Since the loader applies the
        // build-251952 stats, so AT_047 4/4/5 and ULD_178 7/7/7 follow the snapshot (build 38377
        // CardDefs.xml: health 4, 6/6). DRG_403 follows 251952 too (3/3/3, build 38377: 4).
        private static readonly (string Id, int Cost, int Atk, int Hp)[] Stats =
        {
            ("AT_047", 4, 4, 5),
            ("AT_081", 7, 3, 7),
            ("AT_115", 3, 2, 2),
            ("BOT_543", 2, 2, 3),
            ("DRG_010", 3, 4, 1),
            ("DRG_020", 3, 2, 3),
            ("DRG_026", 8, 12, 12),
            ("DRG_034", 5, 4, 4),
            ("DRG_035", 1, 1, 1),
            ("DRG_037", 6, 4, 4),
            ("DRG_055", 4, 4, 2),
            ("DRG_059", 3, 3, 3),
            ("DRG_063", 4, 4, 4),
            ("DRG_069", 5, 5, 5),
            ("DRG_075", 5, 3, 5),
            ("DRG_077", 6, 5, 5),
            ("DRG_090", 8, 8, 8),
            ("DRG_095", 6, 7, 6),
            ("DRG_099", 6, 6, 6),
            ("DRG_207", 6, 2, 2),
            ("DRG_208", 7, 4, 4),
            ("DRG_223", 5, 5, 5),
            ("DRG_224", 6, 5, 5),
            ("DRG_225", 3, 1, 2),
            ("DRG_226", 5, 4, 6),
            ("DRG_232", 4, 4, 2),
            ("DRG_257", 4, 5, 4),
            ("DRG_319", 7, 5, 10),
            ("DRG_403", 3, 3, 3),
            ("EX1_112", 6, 6, 6),
            ("GVG_092", 3, 3, 2),
            ("GVG_097", 3, 2, 3),
            ("LOE_073", 8, 8, 8),
            ("LOOT_526", 4, 20, 20),
            ("TRL_522", 1, 2, 1),
            ("ULD_157", 2, 2, 3),
            ("ULD_163", 2, 2, 1),
            ("ULD_165", 6, 7, 5),
            ("ULD_168", 5, 4, 4),
            ("ULD_178", 7, 7, 7),
            ("ULD_212", 6, 6, 9),
            ("ULD_269", 3, 3, 3),
            ("ULD_288", 5, 5, 5),
            ("ULD_705", 1, 1, 1),
            ("UNG_926", 2, 2, 6),
        };

        private static readonly string[] KeywordsOwnedElsewhere =
        {
            // Taunt printed on the root card (from snapshot)
            "GVG_097", "DRG_319", "UNG_926", "DRG_207t",
            // Rush printed on the root card
            "DRG_010", "DRG_225t2",
            // Dormant
            "LOOT_526",
        };

        [Fact]
        public void SelectedRootsAreRegisteredNotQuarantined()
        {
            Assert.Equal(45, Stats.Length);
            foreach ((string id, int cost, int atk, int hp) in Stats)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.Equal(id, card.Id);
                Assert.True(card.Collectible, $"Card {id} not collectible");
                Assert.True(cost == card.Cost, $"Card {id} cost {card.Cost} != frozen {cost}");
                Assert.True(atk == card.ATK, $"Card {id} atk {card.ATK} != frozen {atk}");
                Assert.True(hp == card.Health, $"Card {id} health {card.Health} != frozen {hp}");
            }
        }

        [Fact]
        public void SelectedRootsPrintExpectedMechanics()
        {
            // all 45 roots carry the Battlecry flag in the printed snapshot
            foreach ((string id, _, _, _) in Stats)
            {
                Card card = Cards.FromId(id);
                Assert.Equal(1, card[GameTag.BATTLECRY]);
            }
            // keywords printed on specific roots
            Assert.Equal(1, Cards.FromId("DRG_010")[GameTag.RUSH]);
            Assert.Equal(1, Cards.FromId("GVG_097")[GameTag.TAUNT]);
            Assert.Equal(1, Cards.FromId("DRG_319")[GameTag.TAUNT]);
            Assert.Equal(1, Cards.FromId("UNG_926")[GameTag.TAUNT]);
        }

        [Fact]
        public void RootCardDefsAreReplacedNotQuarantined()
        {
            // after the card set registration every root resolves a CardDef whose
            // Power is non-null (the battlecry implementation lives there)
            foreach ((string id, _, _, _) in Stats)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.NotNull(card.Power);
            }
        }

        [Fact]
        public void ChoiceTokensExistForSiamat()
        {
            // Siamat's choice cards are used by the battlecry; they must resolve
            Assert.NotNull(Cards.FromId("ULD_178a"));
            Assert.NotNull(Cards.FromId("ULD_178a2"));
            Assert.NotNull(Cards.FromId("ULD_178a3"));
            Assert.NotNull(Cards.FromId("ULD_178a4"));
        }
    }
}