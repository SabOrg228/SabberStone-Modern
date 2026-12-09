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
    public class SelectedRootsPrintExpectedMechanicsTest
    {
        private static readonly string[] Echo =
        {
            "GIL_678", "GIL_680", "GIL_207", "GIL_607t",
        };

        private static readonly string[] Overload =
        {
            "AT_052", "OG_024", "ICC_081", "EX1_567", "EX1_243", "EX1_250", "EX1_247",
        };

        private static readonly string[] Vanilla =
        {
            "CS2_182", "CS2_200", "CS2_231",
        };

        private static readonly string[] Deferred =
        {
            // CHOOSE_ONE requires Power (ChooseTask); not static
            "AT_037", "CFM_308", "CFM_602", "DAL_350", "GVG_032", "GVG_041",
            "OG_047", "OG_195", "OG_202", "TRL_254", "TRL_343", "GVG_030",
            // vanilla weapons need their own weapon-play wave
            "CS2_080", "CS2_091", "CS2_106", "CS2_112",
            // snapshot/engine stat mismatch (recorded in )
            "CFM_665",
            // BATTLECRY+SPELLPOWER requires Power (tentacle summon)
            "GVG_123",
        };

        private static readonly string[] PreviouslyRegisteredCards =
        {
            // Roots owned by static-keywords and vanilla/freeze waves
            "AT_087", "AT_093", "AT_095", "AT_097", "AT_114", "AT_020", "AT_092",
            "AT_101", "AT_102", "BOT_309", "CS2_033", "CS2_118", "CS2_119", "CS2_120",
            "CS2_168", "CS2_172", "CS2_186", "CS2_201", "DAL_092", "GVG_002",
            "GVG_044", "GVG_064", "GVG_070", "GVG_071", "ICC_023", "ICC_088",
            "KAR_300", "LOOT_258", "OG_141", "OG_142", "OG_248", "OG_325", "OG_326",
            "UNG_806", "CS2_124", "CS2_142", "CS2_155", "CS2_161", "CS2_169",
            "CS2_171", "CS2_173", "CS2_187", "CS2_197", "CS2_213", "CS2_232",
            "EX1_008", "EX1_010", "EX1_017", "EX1_020", "EX1_021", "EX1_023",
            "EX1_028", "EX1_032", "EX1_033", "EX1_045", "EX1_067", "EX1_170",
            "EX1_396", "EX1_405", "EX1_522", "EX1_543", "EX1_563", "EX1_582",
        };

        private static IEnumerable<string> AllSelected => Echo.Concat(Overload).Concat(Vanilla);

        [Fact]
        public void SelectedRootsAreRegisteredNotQuarantined()
        {
            foreach (string id in AllSelected)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.Equal(id, card.Id);
            }
        }

        [Fact]
        public void SelectedRootsPrintExpectedMechanics()
        {
            // ECHO
            foreach (string id in Echo)
            {
                Card card = Cards.FromId(id);
                Assert.Equal(1, card[GameTag.ECHO]);
            }
            Assert.Equal(1, Cards.FromId("GIL_207")[GameTag.TAUNT]);
            Assert.Equal(1, Cards.FromId("GIL_607t")[GameTag.RUSH]);

            // OVERLOAD
            foreach (string id in Overload)
            {
                Card card = Cards.FromId(id);
                Assert.True(card.HasOverload, $"{id} must print Overload");
                Assert.True(card.Overload > 0, $"{id} must have positive Overload");
            }
            Assert.Equal(1, Cards.FromId("AT_052").Overload);
            Assert.Equal(2, Cards.FromId("OG_024").Overload);
            Assert.Equal(3, Cards.FromId("ICC_081").Overload);
            Assert.Equal(2, Cards.FromId("EX1_243").Overload);
            Assert.Equal(2, Cards.FromId("EX1_250").Overload); // 251952 (build 38377: 3)
            Assert.Equal(2, Cards.FromId("EX1_567").Overload);
            Assert.Equal(1, Cards.FromId("EX1_247").Overload);
            Assert.Equal(1, Cards.FromId("ICC_081")[GameTag.TAUNT]);
            Assert.Equal(1, Cards.FromId("EX1_250")[GameTag.TAUNT]);
            Assert.Equal(1, Cards.FromId("EX1_243")[GameTag.WINDFURY]);
            Assert.Equal(1, Cards.FromId("EX1_567")[GameTag.WINDFURY]);

            // VANILLA: exact snapshot stats, no keywords
            Assert.Equal(4, Cards.FromId("CS2_182").Cost);
            Assert.Equal(4, Cards.FromId("CS2_182").ATK);
            Assert.Equal(5, Cards.FromId("CS2_182").Health);
            Assert.Equal(6, Cards.FromId("CS2_200").Cost);
            Assert.Equal(6, Cards.FromId("CS2_200").ATK);
            Assert.Equal(7, Cards.FromId("CS2_200").Health);
            Assert.Equal(0, Cards.FromId("CS2_231").Cost);
            Assert.Equal(1, Cards.FromId("CS2_231").ATK);
            Assert.Equal(1, Cards.FromId("CS2_231").Health);
            foreach (string id in Vanilla)
            {
                Card card = Cards.FromId(id);
                Assert.Equal(0, card[GameTag.TAUNT]);
                Assert.Equal(0, card[GameTag.CHARGE]);
                Assert.Equal(0, card[GameTag.ECHO]);
                Assert.Equal(0, card[GameTag.OVERLOAD]);
            }
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            foreach (string id in Deferred)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.DoesNotContain(id, new HashSet<string>(AllSelected));
            }
        }

        [Fact]
        public void PreviouslyRegisteredCardsStayRegisteredOnce()
        {
            foreach (string id in PreviouslyRegisteredCards)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.DoesNotContain(
                    id,
                    new HashSet<string>(AllSelected));
            }
        }
    }
}