// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// Checks registered card metadata against HearthstoneJSON build 251952.
    /// The expected values are independent of the loader. The second test checks unsupported cards.
    /// </summary>
    public sealed class DeferredRootsStayOutOfScopeTest
    {
        [Fact]
        public void MetadataMatchesFrozenSnapshot()
        {
            AssertRow("SW_071", "Lion's Guard", 5, 4, 6, CardSet.EXPERT1,
                CardType.MINION, Rarity.COMMON, CardClass.NEUTRAL);
            AssertRow("MAW_028", "Mawsworn Bailiff", 5, 4, 4, CardSet.EXPERT1,
                CardType.MINION, Rarity.COMMON, CardClass.WARRIOR);
            AssertRow("ETC_035", "Drum Soloist", 5, 5, 5, CardSet.EXPERT1,
                CardType.MINION, Rarity.COMMON, CardClass.WARRIOR);
            AssertRow("ETC_034", "Opera Soloist", 5, 4, 6, CardSet.EXPERT1,
                CardType.MINION, Rarity.COMMON, CardClass.WARLOCK);
            AssertRow("AV_125", "Tower Sergeant", 4, 4, 4, CardSet.RETURN_OF_THE_LICH_KING,
                CardType.MINION, Rarity.COMMON, CardClass.NEUTRAL);
            AssertRow("TTN_080", "Fable Stablehand", 3, 3, 3, CardSet.TITANS,
                CardType.MINION, Rarity.COMMON, CardClass.HUNTER);
            AssertRow("BT_140", "Bonechewer Raider", 3, 3, 3, CardSet.BLACK_TEMPLE,
                CardType.MINION, Rarity.COMMON, CardClass.WARRIOR);
            AssertRow("RLK_113", "Brittleskin Zombie", 3, 4, 3, CardSet.RETURN_OF_THE_LICH_KING,
                CardType.MINION, Rarity.COMMON, CardClass.NEUTRAL);

            // Printed race from the frozen snapshot.
            Assert.True(Cards.FromId("ETC_035").IsRace(Race.DRAGON));
            Assert.True(Cards.FromId("ETC_034").IsRace(Race.DEMON));
            Assert.True(Cards.FromId("AV_125").IsRace(Race.UNDEAD));
            Assert.True(Cards.FromId("RLK_113").IsRace(Race.UNDEAD));

            // Printed keywords must survive as properties, because several
            // acceptance assertions rely on Taunt/Rush being present regardless of
            // the conditional effect.
            Assert.True(Cards.FromId("MAW_028").Taunt);
            Assert.True(Cards.FromId("ETC_035").Taunt);
            Assert.True(Cards.FromId("TTN_080").Rush);

            // SW_071 must NOT have Taunt printed: its Taunt is the conditional effect.
            Assert.False(Cards.FromId("SW_071").Taunt);
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            string[] released =
            {
                "ETC_101", "CATA_613", "WC_015", "WON_052",
                "BAR_313", "AV_335", "BAR_062"
            };

            foreach (string id in released)
                Assert.True(Cards.FromId(id).Implemented);

            foreach (string id in new[]
                     {
                         "SW_071", "MAW_028", "ETC_035", "ETC_034",
                         "AV_125", "TTN_080", "BT_140", "RLK_113"
                     })
            {
                Assert.True(Cards.All.Any(c => c.Id == id), $"{id} must be registered");
            }
        }

        private static void AssertRow(string id, string name, int cost, int attack, int health,
            CardSet set, CardType type, Rarity rarity, CardClass cardClass)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(id, card.Id);
            Assert.Equal(name, card.Name);
            Assert.Equal(cost, card.Cost);
            Assert.Equal(attack, card.ATK);
            Assert.Equal(health, card.Health);
            Assert.Equal(set, card.Set);
            Assert.Equal(type, card.Type);
            Assert.Equal(rarity, card.Rarity);
            Assert.Equal(cardClass, card.Class);
            Assert.True(card.Collectible, $"{id} must stay collectible");
            Assert.True(card.Implemented, $"{id} must carry a registered CardDef");
        }
    }
}
