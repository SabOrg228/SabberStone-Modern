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
    public class PrintedKeywordFlagsAreCarriedTest
    {
        [Fact]
        public void MetadataMatchesFrozenSnapshot()
        {
            void Check(string id, CardClass cardClass, CardSet set, int cost,
                int attack, int health)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.Equal(id, card.Id);
                Assert.Equal(cardClass, card.Class);
                Assert.Equal(set, card.Set);
                Assert.Equal(CardType.MINION, card.Type);
                Assert.Equal(cost, card.Cost);
                Assert.Equal(attack, card.ATK);
                Assert.Equal(health, card.Health);
                Assert.True(card.Collectible);
            }

            // Values are the pinned build-251952 printings; the scope test fails
            // if a later edit changes a cost, a stat or the set mapping.
            Check("SCH_133", CardClass.HUNTER, CardSet.SCHOLOMANCE, 1, 1, 1);
            Check("TSC_960", CardClass.NEUTRAL, CardSet.THE_SUNKEN_CITY, 3, 2, 1);
            Check("BAR_846", CardClass.WARRIOR, CardSet.THE_BARRENS, 5, 4, 4);
            Check("TIME_710", CardClass.ROGUE, CardSet.TIME_TRAVEL, 4, 3, 3);
            Check("YOG_501", CardClass.WARRIOR, CardSet.TITANS, 2, 2, 2);
        }

        [Fact]
        public void PrintedKeywordFlagsAreCarried()
        {
            // The copy is built from the source's native tags, so the printed
            // keywords must exist on the CARD or the copy silently loses them.
            Assert.Equal(1, Cards.FromId("SCH_133")[GameTag.BATTLECRY]);
            Assert.Equal(1, Cards.FromId("TSC_960")[GameTag.RUSH]);
            Assert.Equal(1, Cards.FromId("TSC_960")[GameTag.BATTLECRY]);
            Assert.Equal(1, Cards.FromId("BAR_846")[GameTag.TAUNT]);
            Assert.Equal(1, Cards.FromId("BAR_846")[GameTag.BATTLECRY]);
            Assert.Equal(1, Cards.FromId("TIME_710")[GameTag.COMBO]);
            Assert.Equal(1, Cards.FromId("TIME_710")[GameTag.STEALTH]);
            Assert.Equal(1, Cards.FromId("YOG_501")[GameTag.BATTLECRY]);
        }

        [Fact]
        public void TransformRootRequiresADamagedMinion()
        {
            // REQ_DAMAGED_TARGET is the only thing that stops YOG_501 from being a
            // no-op when nothing is damaged. Pin the printed requirement shape:
            // a minion target that is allowed to be an enemy, and must be damaged.
            Card card = Cards.FromId("YOG_501");
            Assert.True(card.Implemented);
            Assert.True(card.RequiresTarget);
            Assert.Contains(PlayReq.REQ_MINION_TARGET, card.PlayRequirements.Keys);
            Assert.Contains(PlayReq.REQ_DAMAGED_TARGET, card.PlayRequirements.Keys);
        }

        [Fact]
        public void SelfCopyRootsDoNotRequireATarget()
        {
            // A self-copy battlecry needs no target: if one of these cards ever
            // grew a target requirement, its acceptance test would start choosing
            // a target and stop proving the printed behaviour.
            foreach (string id in new[] { "SCH_133", "TSC_960", "BAR_846" })
                Assert.False(Cards.FromId(id).RequiresTarget, id + " must not require a target");

            // TIME_710 is Combo-gated, not target-gated.
            Assert.False(Cards.FromId("TIME_710").RequiresTarget);
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            foreach (string id in new[] { "SCH_530", "REV_900", "DMF_116", "BT_488" })
                Assert.True(Cards.FromId(id).Implemented);
        }

        [Fact]
        public void PreviouslyImplementedCopyCardsStayOutsideTheNewSet()
        {
            // TIME_605 Epoch Stalker ("Battlecry: Summon a copy of this") and
            // EX1_564 Faceless Manipulator ("become a copy of it") are exactly the
            // shapes this card set adds, but the coverage snapshot already scores them
            // effect_defined, so they are out of scope rather than deferred.
            Card selfCopy = Cards.FromId("TIME_605");
            Assert.NotNull(selfCopy);
            Assert.True(selfCopy.Implemented);

            Card transform = Cards.FromId("EX1_564");
            Assert.NotNull(transform);
            Assert.True(transform.Implemented);
            Assert.Contains(PlayReq.REQ_MINION_TARGET, transform.PlayRequirements.Keys);
        }
    }
}
