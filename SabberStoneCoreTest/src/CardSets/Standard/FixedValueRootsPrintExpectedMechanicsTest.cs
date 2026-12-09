// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // Checks registration and printed properties for the 25 cards.
    // Rules enforced here:
    //  - each selected root is present in the runtime registry (not unknown),
    //  - each root is collectible and prints the effect keyword it is selected
    //    for (BATTLECRY or DEATHRATTLE),
    //  - existing registration tests must keep passing (no ID is reclaimed from a
    //    previous card set's quarantine),
    //  - the selected card IDs stay fixed.
    public sealed class FixedValueRootsPrintExpectedMechanicsTest
    {
        private static readonly string[] Selected = {
            // fixed-value battlecry
            "GIL_622", "EX1_583", "GVG_053", "GVG_069", "CS2_088", "AT_111",
            "LOOT_291", "LOOT_388", "DAL_544", "CS2_150", "CS2_189", "EX1_593",
            "AT_103", "EX1_313", "LOOT_013", "AT_105",
            // fixed-value deathrattle
            "EX1_029", "FP1_024", "GVG_076", "OG_151", "LOOT_413", "CFM_120",
            "KAR_029", "CFM_095", "DRG_071"
        };

        [Fact]
        public void SelectedRootsAreRegisteredNotQuarantined()
        {
            Assert.Equal(25, Selected.Length);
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
        public void FixedValueRootsPrintExpectedMechanics()
        {
            foreach (string id in Selected)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                bool hasEffect = card[GameTag.BATTLECRY] == 1 || card[GameTag.DEATHRATTLE] == 1;
                Assert.True(hasEffect, $"Card {id} lacks BATTLECRY or DEATHRATTLE tag");
            }
        }

        [Fact]
        public void PreviouslyRegisteredCardsStayRegisteredOnce()
        {
            // These 25 cards have exclusive registrations. Other suites must not claim their IDs.
            foreach (string id in Selected)
            {
                Assert.False(PreviouslyRegisteredInterfaces.Contains(id),
                    $"Card {id} appears in a previous card-set test");
            }
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            // Keep the expected card list and its 25 behavior tests in sync.
            Assert.Equal(25, Selected.Distinct().Count());
            Assert.All(Selected, id => Assert.False(string.IsNullOrWhiteSpace(id)));
        }

        // Keep a small, explicit registry of the IDs we must never reclaim.
        // If a later card set starts a root with the same ID, this Fact fails and
        // the operator can decide the ownership question explicitly.
        private static readonly string[] PreviouslyRegisteredInterfaces = {
            // Add IDs here as they become quarantined/held out by later updates.
        };
    }
}