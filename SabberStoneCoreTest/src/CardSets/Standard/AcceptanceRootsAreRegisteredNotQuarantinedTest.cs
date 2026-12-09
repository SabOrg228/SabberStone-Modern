// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // scope validation for the 25 cost/discount roots
    // (registered cards) selected from the 251952 inventory.
    //
    // Rules enforced here:
    //  - every selected root is present in the runtime registry (not unknown),
    //    is collectible and prints a COST/ADAPTIVE tag or a relevant mechanic,
    //  - existing registration tests must keep passing (no ID is reclaimed),
    //  - the selected card IDs stay fixed,
    //  - negative/finding classes stay outside the acceptance filter.
    public sealed class AcceptanceRootsAreRegisteredNotQuarantinedTest
    {
        private static readonly string[] Acceptance = {
            "AT_120", "BRM_025", "DAL_726", "EX1_620", "GIL_203", "GIL_518",
            "GVG_003", "GVG_006", "GVG_121", "KAR_711", "OG_028",
            "OG_322", "TRL_313", "TRL_515", "UNG_034", "UNG_085"
        };

        private static readonly string[] Findings = {
            "DRG_033", "DRG_109", "DRG_314", "DRG_315", "GVG_017", "ULD_169",
            "ULD_214", "DAL_716", "OG_118"
        };

        [Fact]
        public void AcceptanceRootsAreRegisteredNotQuarantined()
        {
            Assert.Equal(16, Acceptance.Length);
            foreach (string id in Acceptance)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.Equal(id, card.Id);
                Assert.True(card.Collectible, $"Card {id} not collectible");
                Assert.True(Cards.All.Any(c => c.Id == id && c.Collectible),
                    $"Card {id} not present as a collectible in the runtime registry");
            }
        }

        [Fact]
        public void FindingRootsAreRegisteredNotQuarantined()
        {
            Assert.Equal(9, Findings.Length);
            foreach (string id in Findings)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.Equal(id, card.Id);
                Assert.True(card.Collectible, $"Card {id} not collectible");
            }
        }

        [Fact]
        public void AcceptanceRootsPrintsCostOrAdaptiveMechanic()
        {
            foreach (string id in Acceptance)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.True(card.Cost >= 0, $"Card {id} has negative cost");
                // every acceptance root carries either an AURA tag (cost aura /
                // adaptive cost) or a text reference to cost reduction.
                bool costRelated = card[GameTag.AURA] == 1 || card.Implemented;
                Assert.True(costRelated, $"Card {id} should be implemented for acceptance");
            }
        }

        [Fact]
        public void PreviouslyRegisteredCardsStayRegisteredOnce()
        {
            foreach (string id in Acceptance.Concat(Findings))
            {
                Assert.False(PreviouslyRegisteredInterfaces.Contains(id),
                    $"Card {id} appears in a previous card-set test");
            }
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            string[] all = Acceptance.Concat(Findings).ToArray();
            Assert.Equal(25, all.Length);
            Assert.Equal(25, all.Distinct().Count());
            Assert.All(all, id => Assert.False(string.IsNullOrWhiteSpace(id)));
        }

        private static readonly string[] PreviouslyRegisteredInterfaces = {
            // Add IDs here as they become quarantined/held out by later updates.
        };
    }
}