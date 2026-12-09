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
    /// These checks span every card set root and cannot belong to one root's
    /// acceptance batch, so they run as the scope risk-regression batch. Every
    /// assertion is about what the ENGINE must know, never about a game-state
    /// race.
    /// </summary>
    public class SecretRootsPrintSnapshotIdentityTest
    {
        private static readonly string[] Roots =
        {
            "BAR_812", "BT_003", "BT_042", "BT_707", "BT_709",
            "CORE_ULD_152", "DMF_513", "MAW_010", "REV_827", "TTN_504",
            "WC_033",
        };

        private static readonly string[] Deferred =
        {
            // MAW_006 Objection! has behavior coverage (Counter of a played minion).
            // 3/3 copy: needs SummonCopy + stat-overwrite enchantment pairing
            // that is not expressible through a single snapshot token.
            // BT_203 has behavior coverage (covered by QuarantinesTest).
            // Complex stateful conditions tracked per turn: DMF_236 (cast a
            // random same-cost spell), SCH_706 (copies of cards the opponent
            // played that turn), YOP_017 (second draw of a turn), WW_422
            // (card played the same turn it entered hand), DMF_107 (no damage
            // taken during opponent turn), CS3_016 (enemy minion deals 3+
            // damage), JAM_003 (opponent ends turn with no mana), REV_825
            // (opponent spends all their mana), END_024 (infinite damage),
            // TIME_620 (friendly minion dies the turn after being played),
            // REV_828 (0/4 Sack transform), MIS_105 (missing-type draws),
            // NX2_013 (Zombees attack).
            // DMF_236, WW_422, YOP_017, TIME_620, MIS_105, NX2_013, CS3_016 and JAM_003 left this list in
            // (covered by QuarantinesTest).
            // REV_828 is implemented by capturing the minion in a Sack after the Battlecry.
        };

        private static readonly string[] Quarantined =
        {
            // none: the previous updates did not pin any SECRET root.
        };

        private static readonly string[] LegacyRegistered =
        {
            // LOE_021 Dart Trap / LOE_027 Sacred Trial are already registered
            // and covered by regression tests
            // via LoeCardsGen; this card set must not reclaim them.
            "LOE_021", "LOE_027",
            // 19 roots already registered in UnregisteredCardsGen with a
            // legacy alias Power: they are legacy-owned, not new behavior.
            "CORE_EX1_287", "VAN_EX1_287", "VAN_EX1_130", "VAN_EX1_533",
            "CORE_EX1_289", "CORE_EX1_610", "CORE_EX1_611", "CORE_GIL_577",
            "CORE_LOOT_101", "VAN_EX1_132", "VAN_EX1_136", "VAN_EX1_289",
            "VAN_EX1_294", "VAN_EX1_295", "VAN_EX1_379", "VAN_EX1_554",
            "VAN_EX1_594", "VAN_EX1_609", "VAN_EX1_610", "VAN_EX1_611",
            "VAN_tt_010", "WON_018",
        };

        private static readonly string[] PreviouslyRegisteredCards =
        {
            // spot-check roots owned by prior card sets that must
            // not be reclaimed by this card set
            "EX1_198", "EX1_582", "CS2_122", "AT_003", "AT_004", "AT_005",
            "AT_087", "AT_093", "AT_095", "AT_097", "AT_114",
            "AV_134", "AV_265", "DMF_060", "RLK_651", "SW_062",
            "CATA_138", "REV_242", "ETC_410", "BT_132", "BT_134",
            "CORE_BAR_313", "BAR_547",
            "BAR_082", "DED_006", "ETC_337", "JAIL_202", "RLK_543",
            "SCH_146", "SC_412", "TOY_381", "VAN_EX1_507", "VAN_EX1_508",
            "VAN_EX1_608", "WC_006", "WW_435", "YOP_030",
        };

        private static void CheckRoot(string id, CardSet set, CardClass cardClass,
            CardType type, int cost, Rarity rarity)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(id, card.Id);
            Assert.Equal(set, card.Set);
            Assert.Equal(cardClass, card.Class);
            Assert.Equal(type, card.Type);
            Assert.Equal(cost, card.Cost);
            Assert.Equal(rarity, card.Rarity);
            Assert.True(card.Collectible);
            Assert.True(card.IsSecret, $"{id} must carry SECRET=1");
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
        public void SecretRootsPrintSnapshotIdentity()
        {
            // Set normalization: REVENDRETH maps to WONDERS.
            CheckRoot("BAR_812", CardSet.THE_BARRENS, CardClass.MAGE,
                CardType.SPELL, 3, Rarity.COMMON);
            CheckRoot("BT_003", CardSet.BLACK_TEMPLE, CardClass.MAGE,
                CardType.SPELL, 3, Rarity.COMMON);
            CheckRoot("BT_042", CardSet.BLACK_TEMPLE, CardClass.ROGUE,
                CardType.SPELL, 2, Rarity.EPIC);
            CheckRoot("BT_707", CardSet.BLACK_TEMPLE, CardClass.ROGUE,
                CardType.SPELL, 2, Rarity.RARE);
            CheckRoot("BT_709", CardSet.BLACK_TEMPLE, CardClass.ROGUE,
                CardType.SPELL, 2, Rarity.COMMON);
            CheckRoot("CORE_ULD_152", CardSet.CORE, CardClass.HUNTER,
                CardType.SPELL, 2, Rarity.COMMON);
            CheckRoot("DMF_513", CardSet.DARKMOON_FAIRE, CardClass.ROGUE,
                CardType.SPELL, 2, Rarity.RARE);
            CheckRoot("MAW_010", CardSet.WONDERS, CardClass.HUNTER,
                CardType.SPELL, 2, Rarity.COMMON);
            CheckRoot("REV_827", CardSet.WONDERS, CardClass.ROGUE,
                CardType.SPELL, 2, Rarity.COMMON);
            CheckRoot("TTN_504", CardSet.TITANS, CardClass.HUNTER,
                CardType.SPELL, 2, Rarity.COMMON);
            CheckRoot("WC_033", CardSet.THE_BARRENS, CardClass.PALADIN,
                CardType.SPELL, 1, Rarity.COMMON);
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            var scope = new HashSet<string>(Roots);
            foreach (string id in Deferred)
            {
                Assert.DoesNotContain(id, scope);
                // A deferred root may be absent from the runtime table or
                // registered but unimplemented.
                Card card = Cards.All.FirstOrDefault(c => c.Id == id);
                if (card != null)
                {
                    Assert.False(card.Implemented,
                        $"{id} was deferred and must not carry an executable effect");
                }
            }
        }

        [Fact]
        public void LegacyRegisteredRootsAreNotReclaimed()
        {
            var scope = new HashSet<string>(Roots).Union(Deferred);
            foreach (string id in LegacyRegistered)
            {
                // A legacy root may be absent from the runtime table (not yet
                // metadata-registered in this fork); when present it must not
                // be reclaimed by this card set's scope.
                Card card = Cards.All.FirstOrDefault(c => c.Id == id);
                if (card == null)
                    continue;
                Assert.DoesNotContain(id, scope);
            }
        }

        [Fact]
        public void QuarantinedRootsStayOutOfScope()
        {
            var scope = new HashSet<string>(Roots);
            foreach (string id in Quarantined)
            {
                Assert.DoesNotContain(id, scope);
                Card card = Cards.All.FirstOrDefault(c => c.Id == id);
                if (card != null)
                {
                    Assert.False(card.Implemented,
                        $"{id} is quarantined and must not carry an executable effect");
                }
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
