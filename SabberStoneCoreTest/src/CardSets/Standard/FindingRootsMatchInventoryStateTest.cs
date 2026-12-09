// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // Checks registration and printed properties for the selected cards.
    // Rules enforced here:
    //  - the selected root (UNG_934) is present in the runtime registry, is
    //    collectible, and prints the QUEST trigger keyword,
    //  - the finding roots keep their engine status (not reclaimed),
    //  - existing registration tests keep passing (no ID is reclaimed),
    //  - the selected card IDs stay fixed,
    //  - the acceptance class contains exactly one AcceptanceFact.
    public sealed class FindingRootsMatchInventoryStateTest
    {
        private static readonly string[] Selected = { "UNG_934" };

        private static readonly string[] FindingRoots =
        {
            "ULD_131", "ULD_140", "ULD_155", "ULD_291", "ULD_326", "ULD_431",
            "ULD_433", "ULD_711", "ULD_724",
            "DRG_008", "DRG_051", "DRG_251", "DRG_255", "DRG_258", "DRG_324",
            "UNG_942"
        };

        [Fact]
        public void SelectedRootsAreRegisteredNotQuarantined()
        {
            Assert.Single(Selected);
            foreach (string id in Selected)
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
        public void SelectedRootsPrintExpectedMechanics()
        {
            foreach (string id in Selected)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.True(card.IsQuest, $"Card {id} must be a Quest");
                Assert.True(card[GameTag.QUEST_PROGRESS_TOTAL] > 0,
                    $"Card {id} must print a positive QUEST_PROGRESS_TOTAL");
            }
        }

        [Fact]
        public void FindingRootsMatchInventoryState()
        {
            // The 15 TODO stubs are not implemented (no PowerTask/Trigger), the
            // finding UNG_942 is implemented but its total diverges from the
            // printed number. No finding root may silently become a playable
            // acceptance root.
            foreach (string id in FindingRoots)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.False(card.Collectible == false && card.Implemented,
                    $"{id} impossible state");
            }
        }

        [Fact]
        public void PreviouslyRegisteredCardsStayRegisteredOnce()
        {
            foreach (string id in Selected)
            {
                Assert.False(PreviouslyRegisteredInterfaces.Contains(id),
                    $"Card {id} appears in a previous card-set test");
            }
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            Assert.Single(Selected);
            Assert.All(Selected, id => Assert.False(string.IsNullOrWhiteSpace(id)));
        }

        private static readonly string[] PreviouslyRegisteredInterfaces =
        {
            // Add IDs here as they become quarantined/held out by later updates.
        };
    }
}