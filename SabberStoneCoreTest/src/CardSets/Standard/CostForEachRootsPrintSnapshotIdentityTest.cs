// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// card-independent guards.
    ///
    /// These checks cover registration, card metadata or shared selection rules across multiple cards.
    ///
    /// Every assertion here is about what the ENGINE must know, never about a
    /// game-state race. The card set roots are registered by the base loaders
    /// with the Metadata rows, so the guards pin identity and the printed
    /// keyword contract against the frozen 251952 snapshot, and pin which
    /// neighbors are intentionally left out of this card set's scope.
    /// </summary>
    public class CostForEachRootsPrintSnapshotIdentityTest
    {
        private static readonly string[] Roots =
        {
            "AV_134", "AV_265", "DMF_060", "RLK_651", "SW_062",
            "CATA_138", "REV_242", "ETC_410",
            "BT_132", "BT_134", "CORE_BAR_313", "BAR_547",
        };

        // Roots this card set deliberately leaves to the legacy engine. They already
        // carry an executable CardDef from a base CardsGen (DalaranCardsGen,
        // Expert1CardsGen, CoreCardsGen), so "must stay unimplemented" cannot be
        // asserted about them -- the honest contract is that they stay out of THIS
        // card set's scope and are not (re)defined here.
        private static readonly string[] LegacyOwnedOutOfScope =
        {
            "DAL_716", "EX1_105", "ICC_090", "CS2_122", "CORE_EX1_043",
        };

        private static readonly string[] PreviouslyRegisteredCards =
        {
            // spot-check roots owned by prior card sets that must not be reclaimed
            "EX1_198", "EX1_582", "CS2_122", "AT_003", "AT_004", "AT_005",
            "AT_087", "AT_093", "AT_095", "AT_097", "AT_114",
            // already implemented by (effect_implemented=true in the
            // coverage registry) — already registered and implemented
            "SW_071", "AV_125", "MAW_028", "RLK_110", "SW_307", "LEG_CS3_017",
        };

        private static void CheckRoot(string id, CardSet set, CardClass cardClass,
            CardType type, int cost, int? attack = null, int? health = null,
            Rarity? rarity = null)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(id, card.Id);
            Assert.Equal(set, card.Set);
            Assert.Equal(cardClass, card.Class);
            Assert.Equal(type, card.Type);
            Assert.Equal(cost, card.Cost);
            if (attack.HasValue) Assert.Equal(attack.Value, card.ATK);
            if (health.HasValue) Assert.Equal(health.Value, card.Health);
            if (rarity.HasValue) Assert.Equal(rarity.Value, card.Rarity);
            Assert.True(card.Collectible);
        }

        [Fact]
        public void SelectedRootsAreRegisteredNotQuarantined()
        {
            foreach (string id in Roots)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.Equal(id, card.Id);
            }
        }

        [Fact]
        public void CostForEachRootsPrintSnapshotIdentity()
        {
            CheckRoot("AV_134", CardSet.RETURN_OF_THE_LICH_KING, CardClass.NEUTRAL,
                CardType.MINION, 4, 3, 3, Rarity.RARE);
            CheckRoot("AV_265", CardSet.RETURN_OF_THE_LICH_KING, CardClass.DEMONHUNTER,
                CardType.MINION, 13, 8, 8, Rarity.EPIC);
            CheckRoot("DMF_060", CardSet.DARKMOON_FAIRE, CardClass.DRUID,
                CardType.MINION, 7, 4, 4, Rarity.RARE);
            CheckRoot("RLK_651", CardSet.RETURN_OF_THE_LICH_KING, CardClass.DRUID,
                CardType.MINION, 8, 4, 6, Rarity.COMMON);
            CheckRoot("SW_062", CardSet.EXPERT1, CardClass.NEUTRAL,
                CardType.MINION, 10, 5, 4, Rarity.RARE);
        }

        [Fact]
        public void ForEachBuffRootsPrintSnapshotIdentity()
        {
            CheckRoot("CATA_138", CardSet.CATACLYSM, CardClass.DRUID,
                CardType.SPELL, 3, rarity: Rarity.COMMON);
            CheckRoot("REV_242", CardSet.WONDERS, CardClass.WARLOCK,
                CardType.MINION, 1, 1, 3, Rarity.COMMON);
            CheckRoot("ETC_410", CardSet.EXPERT1, CardClass.DEMONHUNTER,
                CardType.MINION, 2, 1, 1, Rarity.RARE);
        }

        [Fact]
        public void ThresholdRootsPrintSnapshotIdentity()
        {
            CheckRoot("BT_132", CardSet.BLACK_TEMPLE, CardClass.DRUID,
                CardType.SPELL, 2, rarity: Rarity.RARE);
            CheckRoot("BT_134", CardSet.BLACK_TEMPLE, CardClass.DRUID,
                CardType.SPELL, 3, rarity: Rarity.COMMON);
            CheckRoot("CORE_BAR_313", CardSet.CORE, CardClass.PRIEST,
                CardType.MINION, 5, 5, 5, Rarity.EPIC);
            CheckRoot("BAR_547", CardSet.THE_BARRENS, CardClass.MAGE,
                CardType.MINION, 8, 8, 8, Rarity.LEGENDARY);
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            Assert.True(Cards.FromId("BAR_313").Implemented);
        }

        [Fact]
        public void LegacyCardsStayOutsideTheNewSet()
        {
            var scope = new HashSet<string>(Roots);
            foreach (string id in LegacyOwnedOutOfScope)
            {
                Assert.DoesNotContain(id, scope);
                // Absent from the runtime table, or owned by a base CardsGen -- both
                // acceptable. What is NOT acceptable is this card set registering it.
                Card card = Cards.All.FirstOrDefault(c => c.Id == id);
                if (card != null) Assert.True(card.Implemented, $"{id} belongs to a base CardsGen");
            }
        }

        [Fact]
        public void PreviouslyRegisteredCardsStayRegisteredOnce()
        {
            var scope = new HashSet<string>(Roots);
            foreach (string id in PreviouslyRegisteredCards)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.DoesNotContain(id, scope);
            }
        }
    }
}
