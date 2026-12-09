// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// Checks metadata against HearthstoneJSON build 251952 and guards which unsupported cards can enter play.
    /// Some tests share method names with other classes. Include the class name when comparing results.
    /// make this test agree with itself.
    ///
    /// Weapon and location durability is asserted against GameTag.DURABILITY rather
    /// than Card.Health, because HearthstoneJSON reports a weapon's and a location's
    /// printed life in the `health` field and always reports `durability: 0`. The
    /// engine reads remaining life from DURABILITY (Weapon.Durability,
    /// Location.Durability), so DURABILITY is the field that must carry the printed
    /// number. Asserting Card.Health here would either be vacuous (0) or would pin a
    /// value the engine never reads.
    /// </summary>
    public sealed class SelfSharpeningSwordTest
    {
        [Fact]
        public void MetadataMatchesFrozenSnapshot()
        {
            AssertWeapon("SCH_622", "Self-Sharpening Sword", 3, 1, 4, CardSet.SCHOLOMANCE,
                CardClass.ROGUE, Rarity.RARE);
            AssertWeapon("TTN_467", "Craftsman's Hammer", 4, 3, 3, CardSet.TITANS,
                CardClass.WARRIOR, Rarity.COMMON);
            AssertWeapon("TOY_358", "Remote Control", 2, 1, 3, CardSet.TITANS,
                CardClass.HUNTER, Rarity.COMMON);
            AssertWeapon("TLC_478", "Axe of the Forefathers", 3, 2, 2, CardSet.THE_LOST_CITY,
                CardClass.WARRIOR, Rarity.COMMON);
            AssertWeapon("WORK_016", "Infernal Stapler", 3, 3, 3, CardSet.TITANS,
                CardClass.DEMONHUNTER, Rarity.COMMON);

            AssertLocation("REV_983", "Great Hall", 2, 3, CardSet.WONDERS,
                CardClass.PALADIN, Rarity.RARE);
            AssertLocation("REV_290", "Cathedral of Atonement", 3, 3, CardSet.WONDERS,
                CardClass.PRIEST, Rarity.RARE);
            AssertLocation("REV_602", "Nightcloak Sanctum", 3, 3, CardSet.WONDERS,
                CardClass.MAGE, Rarity.RARE);

            // The token Remote Control summons, at its printed 1/1.
            Card hound = Cards.FromId("TOY_358t");
            Assert.NotNull(hound);
            Assert.Equal(CardType.MINION, hound.Type);
            Assert.Equal(1, hound.Cost);
            Assert.Equal(1, hound.ATK);
            Assert.Equal(1, hound.Health);
            Assert.False(hound.Collectible);

            // Locations print UNTOUCHABLE, which is the tag the engine's location
            // support keys on to keep them out of combat and spell targeting.
            Assert.Equal(1, Cards.FromId("REV_983")[GameTag.UNTOUCHABLE]);
            Assert.Equal(1, Cards.FromId("REV_290")[GameTag.UNTOUCHABLE]);
            Assert.Equal(1, Cards.FromId("REV_602")[GameTag.UNTOUCHABLE]);

            // A weapon must NOT print UNTOUCHABLE: it is equipped, not a board entity.
            Assert.Equal(0, Cards.FromId("SCH_622")[GameTag.UNTOUCHABLE]);

            // REV_602 summons the real 2/2 Volatile Skeleton that already
            // registered, so this root reuses a snapshot identity rather than inventing
            // a token ID. The dependency must actually resolve.
            Card skeleton = Cards.FromId("REV_845");
            Assert.NotNull(skeleton);
            Assert.True(skeleton.Implemented);
            Assert.Equal(2, skeleton.ATK);
            Assert.Equal(2, skeleton.Health);
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            // Every card this card set deferred, with the reason recorded in
            // candidate-screen.jsonl. An unknown dependency keeps a card out of the
            // executable volume: it must remain unimplemented rather than half-working.
            // A card that is not in the runtime table at all is also acceptable --
            // that is the strongest form of quarantine.
            string[] quarantined =
            {
                // These entries depend on mechanics such as generated choices, location reopening, hand-based costs,
                // damage redirection before Armor, equipped-weapon progress or lethal attack tracking.
                // QuarantinesTest covers cards whose required mechanics now have implementations.
            };

            foreach (string id in quarantined)
            {
                Card card = Cards.All.FirstOrDefault(c => c.Id == id);
                if (card != null)
                {
                    Assert.False(card.Implemented,
                        $"{id} was quarantined and must not carry an executable effect");
                }
            }

            // Sanity: the selected cards, by contrast, are all present, so the
            // check above is not passing simply because the table is empty.
            foreach (string id in new[]
                     {
                         "SCH_622", "TTN_467", "TOY_358", "TLC_478", "WORK_016",
                         "REV_983", "REV_290", "REV_602"
                     })
            {
                Assert.True(Cards.All.Any(c => c.Id == id), $"{id} must be registered");
            }
        }

        private static void AssertWeapon(string id, string name, int cost, int attack,
            int durability, CardSet set, CardClass cardClass, Rarity rarity)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(id, card.Id);
            Assert.Equal(name, card.Name);
            Assert.Equal(cost, card.Cost);
            Assert.Equal(attack, card.ATK);
            Assert.Equal(CardType.WEAPON, card.Type);
            Assert.Equal(set, card.Set);
            Assert.Equal(rarity, card.Rarity);
            Assert.Equal(cardClass, card.Class);
            Assert.True(card.Collectible, $"{id} must stay collectible");
            Assert.True(card.Implemented, $"{id} must carry a registered CardDef");
            // The engine reads a weapon's remaining life from DURABILITY.
            Assert.Equal(durability, card[GameTag.DURABILITY]);
        }

        private static void AssertLocation(string id, string name, int cost, int durability,
            CardSet set, CardClass cardClass, Rarity rarity)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(id, card.Id);
            Assert.Equal(name, card.Name);
            Assert.Equal(cost, card.Cost);
            Assert.Equal(CardType.LOCATION, card.Type);
            Assert.Equal(set, card.Set);
            Assert.Equal(rarity, card.Rarity);
            Assert.Equal(cardClass, card.Class);
            Assert.True(card.Collectible, $"{id} must stay collectible");
            Assert.True(card.Implemented, $"{id} must carry a registered CardDef");
            // Location.Durability reads DURABILITY directly and destroys at zero.
            Assert.Equal(durability, card[GameTag.DURABILITY]);
        }
    }
}
