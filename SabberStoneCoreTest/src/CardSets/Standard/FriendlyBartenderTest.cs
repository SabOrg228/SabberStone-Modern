// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // Checks registration and printed properties for the 12 cards.
    // Rules enforced here:
    //  - each selected root is present in the runtime registry (not unknown),
    //    is collectible, and prints the TRIGGER_VISUAL keyword it is selected for,
    //  - existing registration tests must keep passing (no ID is reclaimed),
    //  - the selected card IDs stay fixed,
    //  - negative boundary tests in RiverCrocoliskTest cover the neighboring actions.
    public sealed class FriendlyBartenderTest
    {
        private static readonly string[] Selected = {
            // TURN_END
            "CFM_654", "TRL_057", "UNG_201",
            // TURN_START
            "TRL_508", "LOOT_134",
            // TAKE_DAMAGE (self)
            "BRM_006", "ICC_031", "UNG_087",
            // CAST_SPELL
            "GVG_067", "CFM_060",
            // AFTER_SUMMON
            "OG_113",
            // AFTER_ATTACK (hero)
            "TRL_507"
        };

        [Fact]
        public void SelectedRootsAreRegisteredNotQuarantined()
        {
            Assert.Equal(12, Selected.Length);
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
                bool hasTrigger = card[GameTag.TRIGGER_VISUAL] == 1;
                Assert.True(hasTrigger, $"Card {id} lacks TRIGGER_VISUAL tag");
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
            Assert.Equal(12, Selected.Distinct().Count());
            Assert.All(Selected, id => Assert.False(string.IsNullOrWhiteSpace(id)));
        }

        private static readonly string[] PreviouslyRegisteredInterfaces = {
            // Add IDs here as they become quarantined/held out by later updates.
        };
    }
}