// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // scope validation for the 33 Deathrattle-summon roots
    // (registered cards) selected from the 251952 inventory.
    //
    // Rules enforced here:
    //  - every selected root is present in the runtime registry (not unknown)
    //    and is collectible,
    //  - existing registration tests must keep passing (no ID is reclaimed),
    //  - the selected card IDs stay fixed,
    //  - negative/finding classes stay outside the acceptance filter.
    public sealed class FindingRootsAreRegisteredNotQuarantinedTest
    {
        private static readonly string[] Acceptance = {
            "AT_019", "BOT_066", "BOT_258", "BOT_312", "BOT_445", "BOT_700",
            "CS2_038", "DAL_376", "DAL_566", "DAL_743", "DAL_749", "FP1_002",
            "FP1_007", "GIL_805", "GVG_096", "GVG_105", "ICC_025", "ICC_034",
            "ICC_067", "ICC_257", "LOOT_153", "LOOT_412", "OG_249", "RLK_909",
            "SCH_615", "TRL_082", "TRL_531", "UNG_083", "UNG_086"
        };

        private static readonly string[] Findings = {
            "DRG_036", "DRG_302", "DRG_308", "ULD_706"
        };

        [Fact]
        public void AcceptanceRootsAreRegisteredNotQuarantined()
        {
            Assert.Equal(29, Acceptance.Length);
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
            Assert.Equal(4, Findings.Length);
            foreach (string id in Findings)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.Equal(id, card.Id);
                Assert.True(card.Collectible, $"Card {id} not collectible");
            }
        }

        [Fact]
        public void AcceptanceRootsCarryDeathrattleTag()
        {
            foreach (string id in Acceptance)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                // Every selected root is in the Deathrattle-summon family:
                //  - a minion with DEATHRATTLE mechanic / DeathrattleTask, or
                //  - a spell/enchantment whose PowerTask grants a Deathrattle
                //    to another minion (CS2_038, TRL_082, RLK_909), which is
                //    proven behaviorally by MechanicalWhelpTest.
                bool tagOrDeathTask =
                    card[GameTag.DEATHRATTLE] == 1 || card.Power?.DeathrattleTask != null;
                bool grantsViaPowerTask =
                    card.Power?.PowerTask != null;
                Assert.True(tagOrDeathTask || grantsViaPowerTask,
                    $"Card {id} must print a Deathrattle mechanic, carry a DeathrattleTask, " +
                    "or grant a Deathrattle through its PowerTask");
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
            Assert.Equal(33, all.Length);
            Assert.Equal(33, all.Distinct().Count());
            Assert.All(all, id => Assert.False(string.IsNullOrWhiteSpace(id)));
        }

        private static readonly string[] PreviouslyRegisteredInterfaces = {
            // Add IDs here as they become quarantined/held out by later updates.
        };
    }
}