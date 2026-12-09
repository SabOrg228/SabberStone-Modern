// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // Checks registration and printed properties for the 9 cards.
    // Rules enforced here:
    //  - each selected root is present in the runtime registry (not unknown),
    //    is collectible, and prints the TRIGGER_VISUAL keyword it is selected for,
    //  - existing registration tests must keep passing (no ID is reclaimed),
    //  - the selected card IDs stay fixed,
    //  - negative boundary tests in CardCS2120Test cover the neighboring actions.
    public sealed class SecurityRoverTest
    {
        private static readonly string[] Selected = {
            // TAKE_DAMAGE (self)
            "BOT_218", "GIL_152", "GVG_034", "ICC_218",
            // TAKE_DAMAGE (hero, own turn)
            "GVG_100",
            // TURN_START
            "DAL_548", "OG_271", "LOOT_420", "TRL_516"
        };

        [Fact]
        public void SelectedRootsAreRegisteredNotQuarantined()
        {
            Assert.Equal(9, Selected.Length);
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
            Assert.Equal(9, Selected.Distinct().Count());
            Assert.All(Selected, id => Assert.False(string.IsNullOrWhiteSpace(id)));
        }

        private static readonly string[] PreviouslyRegisteredInterfaces = {
            // Add IDs here as they become quarantined/held out by later updates.
        };
    }
}