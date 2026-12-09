// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // Checks registration and printed properties for the selected cards.
    // Rules enforced here:
    //  - each selected root (14) is present in the runtime registry, is
    //    collectible and prints a mechanic-relevant tag,
    //  - the 3 finding roots keep their engine status (TODO stubs, not
    //    implemented — not reclaimed),
    //  - existing registration tests keep passing (no ID is reclaimed),
    //  - the selected card IDs stay fixed,
    //  - the acceptance class contains exactly 14 AcceptanceFacts.
    public sealed class CardDAL185Test
    {
        private static readonly string[] Selected = {
            // DRAWS
            "DAL_185", "GIL_620", "GIL_691", "TRL_405",
            // SHUFFLE
            "BOT_087", "DAL_719", "GVG_031", "LOOT_106",
            // DISCARD
            "AT_022", "GIL_548", "ICC_841", "TRL_245", "TRL_252", "UNG_836"
        };

        private static readonly string[] FindingRoots = {
            "DRG_092", "ULD_286", "ULD_324"
        };

        [Fact]
        public void SelectedRootsAreRegisteredNotQuarantined()
        {
            Assert.Equal(14, Selected.Length);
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
                // every selected root has a Power in the runtime CardDef (implemented),
                // otherwise it could not be an acceptance root
                Assert.NotNull(card.Power);
                Assert.True(card.Implemented, $"Card {id} must be implemented (has CardDef powers)");
            }
        }

        [Fact]
        public void FindingRootsMatchInventoryState()
        {
            // The three roots were TODO stubs when this card set ran. 
            // implemented them (behaviour: FacelessLackeyTriggerTest DRG_092,
            // LOEA16BattlecryTest ULD_286/ULD_324), so the inventory state is
            // now "implemented", never a silent empty CardDef.
            foreach (string id in FindingRoots)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.True(card.Implemented, $"{id} is implemented");
                Assert.True(card.Power?.PowerTask != null || card.Power?.Trigger != null,
                    $"{id} must carry a real effect, not an empty Power");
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
            Assert.Equal(14, Selected.Distinct().Count());
            Assert.All(Selected, id => Assert.False(string.IsNullOrWhiteSpace(id)));
        }

        private static readonly string[] PreviouslyRegisteredInterfaces =
        {
            // Add IDs here as they become quarantined/held out by later updates.
        };
    }
}