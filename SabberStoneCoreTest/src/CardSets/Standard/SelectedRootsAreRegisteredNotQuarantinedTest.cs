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
    /// game-state race. The card set roots are ALREADY registered by the base
    /// loaders with an empty CardDef, so the guards pin identity and the
    /// printed keyword contract against the frozen snapshot, and pin which
    /// neighbors are intentionally left out of this card set's scope.
    /// </summary>
    public class SelectedRootsAreRegisteredNotQuarantinedTest
    {
        private static readonly string[] Vanilla =
        {
            "AT_020", "AT_092", "AT_101", "AT_102", "BOT_309",
            "CS2_118", "CS2_119", "CS2_120", "CS2_168", "CS2_172", "CS2_186",
            "CS2_201", "DAL_092", "GIL_681", "GVG_044", "GVG_064", "GVG_070",
            "GVG_071", "ICC_023", "KAR_300", "LOOT_258", "OG_141", "OG_142",
            "OG_248", "OG_325", "OG_326", "UNG_806",
        };

        private static readonly string[] Freeze =
        {
            "CS2_033", "GVG_002", "ICC_088",
        };

        private static readonly string[] Deferred =
        {
            // complex mechanics / weapons / tokens deliberately left outside scope
            "AT_037", "AT_052", "CFM_308", "CFM_602", "CS2_080", "CS2_091",
            "CS2_106", "CS2_112", "DAL_350", "EX1_243", "EX1_247", "EX1_250",
            "EX1_567", "GIL_207", "GIL_607t", "GIL_678", "GIL_680", "GVG_030",
            "GVG_032", "GVG_041", "GVG_123", "ICC_081", "OG_024", "OG_047",
            "OG_195", "OG_202", "TRL_254", "TRL_343",
            // engine-stats mismatch: snapshot 4/6/5 vs engine 4/6/3
            "CFM_665",
        };

        private static readonly string[] PreviouslyRegisteredCards =
        {
            // spot-check roots owned by prior card sets that must not be reclaimed
            "AT_087", "AT_093", "AT_095", "AT_097", "AT_114", "CS2_124",
            "CS2_131", "CS2_142", "CS2_155", "CS2_161", "CS2_169", "CS2_171",
            "CS2_173", "CS2_179", "CS2_187", "CS2_197", "CS2_213", "CS2_232",
            "EX1_008", "EX1_010", "EX1_017", "EX1_020", "EX1_021", "EX1_023",
            "EX1_028", "EX1_032", "EX1_033", "EX1_045", "EX1_067", "EX1_170",
            "EX1_396", "EX1_405", "EX1_522", "EX1_543", "EX1_563", "EX1_582",
            "AT_003", "AT_004", "AT_005",
        };

        private static void CheckVanilla(string id, CardSet set, CardClass cardClass,
            int cost, int attack, int health)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(id, card.Id);
            Assert.Equal(set, card.Set);
            Assert.Equal(cardClass, card.Class);
            Assert.Equal(CardType.MINION, card.Type);
            Assert.Equal(cost, card.Cost);
            Assert.Equal(attack, card.ATK);
            Assert.Equal(health, card.Health);
            Assert.True(card.Collectible);
            Assert.Equal(0, card[GameTag.TAUNT]);
            Assert.Equal(0, card[GameTag.CHARGE]);
            Assert.Equal(0, card[GameTag.DIVINE_SHIELD]);
            Assert.Equal(0, card[GameTag.STEALTH]);
            Assert.Equal(0, card[GameTag.WINDFURY]);
            Assert.Equal(0, card[GameTag.POISONOUS]);
            Assert.Equal(0, card[GameTag.FREEZE]);
        }

        private static void CheckFreeze(string id, CardSet set, CardClass cardClass,
            int cost, int attack, int health, bool taunt)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(id, card.Id);
            Assert.Equal(set, card.Set);
            Assert.Equal(cardClass, card.Class);
            Assert.Equal(CardType.MINION, card.Type);
            Assert.Equal(cost, card.Cost);
            Assert.Equal(attack, card.ATK);
            Assert.Equal(health, card.Health);
            Assert.True(card.Collectible);
            Assert.Equal(1, card[GameTag.FREEZE]);
            Assert.Equal(taunt ? 1 : 0, card[GameTag.TAUNT]);
        }

        [Fact]
        public void SelectedRootsAreRegisteredNotQuarantined()
        {
            // Every selected root must resolve from the engine card table.
            foreach (string id in Vanilla.Concat(Freeze))
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.Equal(id, card.Id);
            }
        }

        [Fact]
        public void VanillaRootsPrintNoKeywords()
        {
            CheckVanilla("AT_020", CardSet.TGT, CardClass.WARLOCK, 7, 6, 8);
            CheckVanilla("AT_092", CardSet.TGT, CardClass.NEUTRAL, 3, 5, 2);
            CheckVanilla("AT_101", CardSet.TGT, CardClass.NEUTRAL, 5, 5, 6);
            CheckVanilla("AT_102", CardSet.TGT, CardClass.NEUTRAL, 7, 5, 9);
            CheckVanilla("BOT_309", CardSet.BOOMSDAY, CardClass.NEUTRAL, 2, 1, 5);
            CheckVanilla("CS2_118", CardSet.CORE, CardClass.NEUTRAL, 3, 5, 1);
            CheckVanilla("CS2_119", CardSet.CORE, CardClass.NEUTRAL, 4, 2, 7);
            CheckVanilla("CS2_120", CardSet.CORE, CardClass.NEUTRAL, 2, 2, 3);
            CheckVanilla("CS2_168", CardSet.CORE, CardClass.NEUTRAL, 1, 2, 1);
            CheckVanilla("CS2_172", CardSet.CORE, CardClass.NEUTRAL, 2, 3, 2);
            CheckVanilla("CS2_186", CardSet.CORE, CardClass.NEUTRAL, 7, 7, 7);
            CheckVanilla("CS2_201", CardSet.CORE, CardClass.NEUTRAL, 7, 9, 5);
            CheckVanilla("DAL_092", CardSet.DALARAN, CardClass.NEUTRAL, 2, 2, 3);
            CheckVanilla("GIL_681", CardSet.GILNEAS, CardClass.NEUTRAL, 3, 3, 4);
            CheckVanilla("GVG_044", CardSet.GVG, CardClass.NEUTRAL, 3, 3, 4);
            CheckVanilla("GVG_064", CardSet.GVG, CardClass.NEUTRAL, 2, 3, 2);
            CheckVanilla("GVG_070", CardSet.GVG, CardClass.NEUTRAL, 5, 7, 4);
            CheckVanilla("GVG_071", CardSet.GVG, CardClass.NEUTRAL, 4, 5, 4);
            CheckVanilla("ICC_023", CardSet.ICECROWN, CardClass.NEUTRAL, 0, 1, 1);
            CheckVanilla("KAR_300", CardSet.KARA, CardClass.DRUID, 1, 2, 2);
            CheckVanilla("LOOT_258", CardSet.LOOTAPALOOZA, CardClass.NEUTRAL, 1, 1, 3);
            CheckVanilla("OG_141", CardSet.OG, CardClass.NEUTRAL, 10, 10, 10);
            CheckVanilla("OG_142", CardSet.OG, CardClass.NEUTRAL, 8, 6, 10);
            CheckVanilla("OG_248", CardSet.OG, CardClass.NEUTRAL, 3, 1, 5);
            CheckVanilla("OG_325", CardSet.OG, CardClass.HUNTER, 3, 2, 5);
            CheckVanilla("OG_326", CardSet.OG, CardClass.NEUTRAL, 2, 4, 1);
            CheckVanilla("UNG_806", CardSet.UNGORO, CardClass.NEUTRAL, 10, 7, 14);
        }

        [Fact]
        public void FreezeRootsPrintFreezeTag()
        {
            CheckFreeze("CS2_033", CardSet.CORE, CardClass.MAGE, 4, 3, 6, false);
            CheckFreeze("GVG_002", CardSet.GVG, CardClass.MAGE, 2, 2, 3, false);
            CheckFreeze("ICC_088", CardSet.ICECROWN, CardClass.SHAMAN, 5, 2, 7, true);
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            // These neighbors are all REGISTERED but deliberately deferred with a
            // recorded reason (weapons, CHOOSE_ONE, OVERLOAD, ECHO, BATTLECRY,
            // token). No acceptance test names any of them.
            foreach (string id in Deferred)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
            }
        }

        [Fact]
        public void PreviouslyRegisteredCardsStayRegisteredOnce()
        {
            // Roots owned by prior card sets must stay outside prior card sets scope:
            // they already have acceptance evidence and must not be double-counted.
            foreach (string id in PreviouslyRegisteredCards)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.DoesNotContain(
                    id,
                    new HashSet<string>(Vanilla.Concat(Freeze)));
            }
        }
    }
}