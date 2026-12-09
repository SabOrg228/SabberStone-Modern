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
    public class MetadataMatchesFrozenSnapshotTest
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

            Check("AV_138", CardType.MINION, 3, 4, 2);
            Check("EX1_198", CardType.MINION, 7, 7, 1);
            Check("CORE_EX1_198", CardType.MINION, 7, 7, 1);
            Check("BT_714", CardType.MINION, 3, 4, 3);
            Check("CATA_612", CardType.MINION, 2, 5, 3);
            Check("DMF_091", CardType.MINION, 2, 2, 1);
            Check("SW_054", CardType.MINION, 5, 4, 5);
            Check("BAR_534", CardType.SPELL, 4, null, null);
            Check("EX1_194", CardType.SPELL, 4, null, null);
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            Assert.True(Cards.FromId("BT_720").Implemented);
        }
    }
}
