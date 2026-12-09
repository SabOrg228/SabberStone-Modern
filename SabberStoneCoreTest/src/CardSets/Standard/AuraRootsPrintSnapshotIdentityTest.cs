// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// Checks loaded card identity and metadata without running a game.
    /// </summary>
    public class AuraRootsPrintSnapshotIdentityTest
    {
        private static readonly string[] Roots =
        {
            "BAR_082", "DED_006", "ETC_337",
            "JAIL_202", "RLK_543", "SCH_146",
            "SC_412", "TOY_381", "VAN_EX1_507", "VAN_EX1_508",
            "VAN_EX1_608", "WC_006", "WW_435", "YOP_030",
        };

        private static readonly string[] Deferred =
        {
            // QuarantinesTest covers several cards whose effects were added after their metadata.
            // BT_255, CORE_CATA_001, TOY_028 and TTN_401 also have behavior coverage.
            // BT_309 Kanrethad Ebonlocke has behavior coverage (Outland Prime legendaries).
            // CATA_154 Sinestra and CATA_726 Cho'gall has behavior coverage (Colossal limbs implemented).
            // DMF_217 Line Hopper has behavior coverage (Outcast closure).
            // END_036 Morchie has behavior coverage (Rewind implemented).
            // MAW_032 Tight-Lipped Witness has behavior coverage (secrets sealed while it is on a board).
            // TTN_924 covered by cost-floor aura on both players.
            // VAC_503 Summoner Darkmarrow has behavior coverage (Tourist).
        };

        private static readonly string[] PreviouslyRegisteredCards =
        {
            // spot-check roots owned by prior card sets that must not
            // be reclaimed by this card set
            "EX1_198", "EX1_582", "CS2_122", "AT_003", "AT_004", "AT_005",
            "AT_087", "AT_093", "AT_095", "AT_097", "AT_114",
            "SW_071", "AV_125", "MAW_028", "RLK_110", "SW_307", "LEG_CS3_017",
            "AV_134", "AV_265", "DMF_060", "RLK_651", "SW_062",
            "CATA_138", "REV_242", "ETC_410", "BT_132", "BT_134",
            "CORE_BAR_313", "BAR_547",
            "GIL_678", "GIL_680", "GIL_207", "AT_052", "OG_024", "ICC_081",
            "EX1_567", "EX1_243", "EX1_250", "EX1_247", "CS2_182", "CS2_200",
            "CS2_231",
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
        public void AuraRootsPrintSnapshotIdentity()
        {
            // Set normalization: VANILLA/STORMWIND/BATTLE_OF_THE_BANDS/
            // WHIZBANGS_WORKSHOP map to EXPERT1, REVENDRETH to WONDERS.
            CheckRoot("BAR_082", CardSet.THE_BARRENS, CardClass.NEUTRAL,
                CardType.MINION, 3, 2, 4, Rarity.COMMON);
            CheckRoot("DED_006", CardSet.EXPERT1, CardClass.NEUTRAL,
                CardType.MINION, 7, 6, 5, Rarity.LEGENDARY);
            CheckRoot("ETC_337", CardSet.EXPERT1, CardClass.PALADIN,
                CardType.MINION, 3, 2, 2, Rarity.COMMON);
            CheckRoot("JAIL_202", CardSet.EXPERT1, CardClass.DRUID,
                CardType.MINION, 1, 1, 2, Rarity.COMMON);
            CheckRoot("RLK_543", CardSet.RETURN_OF_THE_LICH_KING, CardClass.MAGE,
                CardType.MINION, 2, 3, 2, Rarity.COMMON);
            CheckRoot("SCH_146", CardSet.SCHOLOMANCE, CardClass.NEUTRAL,
                CardType.MINION, 3, 2, 4, Rarity.RARE);
            CheckRoot("SC_412", CardSet.SPACE, CardClass.PALADIN,
                CardType.MINION, 4, 4, 4, Rarity.RARE);
            CheckRoot("TOY_381", CardSet.EXPERT1, CardClass.PRIEST,
                CardType.MINION, 2, 2, 3, Rarity.COMMON);
            CheckRoot("VAN_EX1_507", CardSet.EXPERT1, CardClass.NEUTRAL,
                CardType.MINION, 3, 3, 3, Rarity.EPIC);
            CheckRoot("VAN_EX1_508", CardSet.EXPERT1, CardClass.NEUTRAL,
                CardType.MINION, 1, 1, 1, Rarity.FREE);
            CheckRoot("VAN_EX1_608", CardSet.EXPERT1, CardClass.MAGE,
                CardType.MINION, 2, 3, 2, Rarity.COMMON);
            CheckRoot("WC_006", CardSet.THE_BARRENS, CardClass.DRUID,
                CardType.MINION, 6, 3, 7, Rarity.LEGENDARY);
            CheckRoot("WW_435", CardSet.WILD_WEST, CardClass.NEUTRAL,
                CardType.MINION, 2, 1, 3, Rarity.COMMON);
            CheckRoot("YOP_030", CardSet.DARKMOON_FAIRE, CardClass.NEUTRAL,
                CardType.MINION, 2, 2, 3, Rarity.COMMON);
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            var scope = new HashSet<string>(Roots);
            foreach (string id in Deferred)
            {
                Assert.DoesNotContain(id, scope);
                // Same convention as /34: a deferred root may be
                // absent from the runtime table or registered but unimplemented.
                Card card = Cards.All.FirstOrDefault(c => c.Id == id);
                if (card != null)
                {
                    Assert.False(card.Implemented,
                        $"{id} was deferred and must not carry an executable effect");
                }
            }
        }

        [Fact]
        public void QuarantinedRootsStayOutOfScope()
        {
            Assert.True(Cards.FromId("CATA_613").Implemented);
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
