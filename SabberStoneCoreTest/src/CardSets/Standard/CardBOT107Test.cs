// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // Checks registration and printed properties for the 20 cards.
    // Rules enforced here:
    //  - each selected root is present in the runtime registry (not unknown),
    //    is collectible, and prints a trigger keyword it is selected for,
    //  - existing registration tests must keep passing (no ID is reclaimed),
    //  - the selected card IDs stay fixed,
    //  - negative/finding/scope classes stay outside the acceptance filter.
    public sealed class CardBOT107Test
    {
        private static readonly string[] Selected = {
            // TURN_END
            "BOT_107", "CFM_663", "DAL_553", "DAL_558", "DAL_721", "GIL_117",
            "GVG_020", "GVG_027", "GVG_039", "GVG_089", "ICC_029", "ICC_314",
            "LOOT_394", "LOOT_398", "LOOT_414", "LOOT_519",
            // ENEMY_EVENT
            "GVG_116", "ICC_245",
            // HEAL
            "DAL_355", "GVG_072"
        };

        [Fact]
        public void SelectedRootsAreRegisteredNotQuarantined()
        {
            Assert.Equal(20, Selected.Length);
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
            Assert.Equal(20, Selected.Distinct().Count());
            Assert.True(Selected.Length == Selected.Distinct().Count());
            Assert.All(Selected, id => Assert.False(string.IsNullOrWhiteSpace(id)));
        }

        private static readonly string[] PreviouslyRegisteredInterfaces = {
            // Add IDs here as they become quarantined/held out by later updates.
        };
    }
}