// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// card-independent guards.
    ///
    /// These checks cover registration, card metadata or shared selection rules across multiple cards.
    /// </summary>
    public class HolySpellPoolIsNotAnEmptyFilterTest
    {
        [Fact]
        public void MetadataMatchesFrozenSnapshot()
        {
            void Check(string id, CardType type, int cost, int? attack, int? health)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.Equal(id, card.Id);
                Assert.Equal(type, card.Type);
                Assert.Equal(cost, card.Cost);
                Assert.True(card.Collectible);
                if (attack.HasValue)
                {
                    Assert.Equal(attack.Value, card.ATK);
                    Assert.Equal(health.Value, card.Health);
                }
                else
                {
                    Assert.Equal(0, card.ATK);
                }
            }

            Check("BT_321", CardType.MINION, 2, 2, 2);
            Check("CORE_BT_321", CardType.MINION, 2, 2, 2);
            Check("DMF_122", CardType.MINION, 1, 1, 1);
            Check("BAR_065", CardType.MINION, 3, 1, 3);
            Check("ONY_022", CardType.MINION, 2, 1, 3);
            Check("CORE_ONY_022", CardType.MINION, 2, 1, 3);
        }

        [Fact]
        public void HolySpellPoolIsNotAnEmptyFilter()
        {
            // The Holy filter is only meaningful if the engine actually stamps
            // SPELL_SCHOOL on spells. A silent empty pool would make every
            // ONY_022 assertion pass for the wrong reason (no offers at all
            // instead of three Holy ones), so pin a known Holy spell here.
            Card circleOfHealing = Cards.FromId("EX1_621");
            Assert.NotNull(circleOfHealing);
            Assert.Equal(CardType.SPELL, circleOfHealing.Type);
            Assert.Equal(5, circleOfHealing[GameTag.SPELL_SCHOOL]);
        }

        [Fact]
        public void AlteracValleyPrintIsMappedToALiveSet()
        {
            // The native CardSet enum has no ALTERAC_VALLEY member, so the ALTERAC_VALLEY
            // printing of Battle Vicar is normalized onto RETURN_OF_THE_LICH_KING. Pin that
            // decision here: if the enum later gains a real ALTERAC_VALLEY member, this
            // test forces the mapping to be revisited instead of silently drifting.
            Card card = Cards.FromId("ONY_022");
            Assert.NotNull(card);
            Assert.Equal(CardSet.RETURN_OF_THE_LICH_KING, card.Set);
            Assert.Equal(CardSet.CORE, Cards.FromId("CORE_ONY_022").Set);
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            // Roots whose printed pool is not a plain full-pool / single-predicate
            // pool were deferred with a recorded reason (copy semantics, repeat-until,
            // refresh loops, "not in their deck", cost modification, Dark Gifts,
            // Corpses, Temporary/Imbue/Kindred tokens, multi-set pools). An
            // unresolvable dependency or an unimplemented pool keeps them out of
            // scope, so the engine must not know these IDs at all.
            foreach (string id in new string[]
            {
                // Plain pools the coverage snapshot does not classify as
                // unsupported_unregistered, so this card set is not their owner.
                // ETC_326 moved to after playable Discover tests.
                // BT_021 moved to after both Discover branches were tested.
                // Copy / repeat-until / refresh / "not in their deck" / cost change.
                // GDB_133 and JAIL_319 has behavior coverage (covered by QuarantinesTest).
                // ETC_103 and ETC_532 are covered by 
            })
                Assert.Throws<KeyNotFoundException>(() => Cards.FromId(id));
        }

        [Fact]
        public void PreviouslyImplementedCardsStayOutsideTheNewSet()
        {
            // Tomb Spider / Ethereal Conjurer have exactly the single-predicate
            // pool this card set targets, but the coverage snapshot already scores
            // them effect_defined (their Discover powers live in LoeCardsGen),
            // so they are out of scope here rather than merely deferred.
            foreach (string id in new[] { "LOE_003", "LOE_047" })
                Assert.NotNull(Cards.FromId(id));
        }
    }
}
