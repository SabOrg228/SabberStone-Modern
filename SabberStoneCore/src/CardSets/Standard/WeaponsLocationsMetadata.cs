// Hearthstone game data © Blizzard Entertainment. All rights reserved.
// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// metadata for the weapon/location trigger family: effects whose
    /// result depends on a phase of the turn rather than on a random pool or a
    /// searched history.
    ///
    /// Every row is taken verbatim from the frozen HearthstoneJSON build-251952
    /// snapshot: dbfId,
    /// name, cost, attack, health, rarity and text are copied, not invented.
    ///
    /// Weapon durability: HearthstoneJSON reports a weapon's printed durability in
    /// the <c>health</c> field and always reports <c>durability: 0</c>, because it
    /// derives both numbers from the same source field. The engine reads a weapon's
    /// remaining life from GameTag.DURABILITY (see Weapon.Durability), so each
    /// weapon row below carries the snapshot's <c>health</c> value as DURABILITY and
    /// deliberately does NOT emit GameTag.HEALTH. Emitting HEALTH as well would be
    /// harmless for play but would make the metadata row disagree with the snapshot
    /// row it claims to copy, and the scope regression asserts the copied value.
    ///
    /// Location durability: Location.Durability reads GameTag.DURABILITY directly
    /// and Destroy()s at zero, so location rows carry the snapshot's printed health
    /// as DURABILITY for the same reason. Locations additionally print
    /// GameTag.UNTOUCHABLE = 1, which is what the engine's location support keys on
    /// to keep them out of combat and spell targeting.
    ///
    /// Set mapping: the native CardSet enum has no ISLAND_VACATION /
    /// WHIZBANGS_WORKSHOP / REVENDRETH members. Following ConditionalBattlecriesMetadata,
    /// ISLAND_VACATION and WHIZBANGS_WORKSHOP printings map to CardSet.TITANS and
    /// REVENDRETH printings to CardSet.WONDERS. Only the set field is normalized;
    /// no other field is reinterpreted.
    ///
    /// Roots whose effect needs a primitive that the engine does not support (Discover/random
    /// pools, replay, reopen, per-turn history, cost reduction by hand size,
    /// "would take damage" redirection) are NOT part of this card set; see
    /// candidate-screen.jsonl for each reason.
    /// </summary>
    internal static class WeaponsLocationsMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                // weapon-after-hero-attack
                Define("SCH_622", 59989, CardTextCatalog.Get("SCH_622", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("SCH_622", "CARDTEXT", "XML255"),
                    CardSet.SCHOLOMANCE, CardClass.ROGUE, CardType.WEAPON, Rarity.RARE, true,
                    cost: 3, attack: 1, durability: 4),
                Define("TTN_467", 97680, CardTextCatalog.Get("TTN_467", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("TTN_467", "CARDTEXT", "XML255"),
                    CardSet.TITANS, CardClass.WARRIOR, CardType.WEAPON, Rarity.COMMON, true,
                    cost: 4, attack: 3, durability: 3),
                Define("TOY_358", 103167, CardTextCatalog.Get("TOY_358", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("TOY_358", "CARDTEXT", "XML255"),
                    CardSet.TITANS, CardClass.HUNTER, CardType.WEAPON, Rarity.COMMON, true,
                    cost: 2, attack: 1, durability: 3),
                Define("TLC_478", 119637, CardTextCatalog.Get("TLC_478", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("TLC_478", "CARDTEXT", "NXML255"),
                    CardSet.THE_LOST_CITY, CardClass.WARRIOR, CardType.WEAPON, Rarity.COMMON, true,
                    cost: 3, attack: 2, durability: 2),
                Define("WORK_016", 110769, CardTextCatalog.Get("WORK_016", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("WORK_016", "CARDTEXT", "XML255"),
                    CardSet.TITANS, CardClass.DEMONHUNTER, CardType.WEAPON, Rarity.COMMON, true,
                    cost: 3, attack: 3, durability: 3),

                // location-activation
                Define("REV_983", 82316, CardTextCatalog.Get("REV_983", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("REV_983", "CARDTEXT", "XML255"),
                    CardSet.WONDERS, CardClass.PALADIN, CardType.LOCATION, Rarity.RARE, true,
                    cost: 2, durability: 3),
                Define("REV_290", 82310, CardTextCatalog.Get("REV_290", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("REV_290", "CARDTEXT", "XML255"),
                    CardSet.WONDERS, CardClass.PRIEST, CardType.LOCATION, Rarity.RARE, true,
                    cost: 3, durability: 3),
                Define("REV_602", 84356, CardTextCatalog.Get("REV_602", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("REV_602", "CARDTEXT", "XML255+strip-b"),
                    CardSet.WONDERS, CardClass.MAGE, CardType.LOCATION, Rarity.RARE, true,
                    cost: 3, durability: 3),

                // Token the weapon family summons. Non-collectible, so it is not a
                // root, but it must resolve by its exact snapshot identity.
                Token("TOY_358t", 103168, "R.C. Hound", CardSet.TITANS, CardClass.HUNTER,
                    cost: 1, attack: 1, health: 1),

                // Native enchantments used by the location effects above.
                Enchant("REV_290e", 82312, "Atoned", "+2/+1.", CardSet.WONDERS, CardClass.PRIEST),
                Enchant("REV_983e", 84047, "Good Food", "Stats changed to 3/3.", CardSet.WONDERS, CardClass.PALADIN),
            };
        }

        /// <summary>
        /// Non-collectible summon token row. It keeps its printed stats because the
        /// summon itself is observable: the acceptance test asserts the resulting
        /// board minion is a 1/1.
        /// </summary>
        private static Card Token(string id, int assetId, string name,
            CardSet set, CardClass cardClass, int cost, int attack, int health)
        {
            return new Card(id, assetId, new[]
            {
                new Tag(GameTag.CARDNAME, name),
                new Tag(GameTag.CARD_SET, (int)set),
                new Tag(GameTag.CLASS, (int)cardClass),
                new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
                new Tag(GameTag.COST, cost),
                new Tag(GameTag.ATK, attack),
                new Tag(GameTag.HEALTH, health)
            }, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]);
        }

        /// <summary>
        /// Non-collectible enchantment row. Rarity is left out because the frozen
        /// snapshot does not define one for these IDs; the engine only needs the
        /// identity, set and class to resolve the enchantment.
        /// </summary>
        private static Card Enchant(string id, int assetId, string name, string text,
            CardSet set, CardClass cardClass)
        {
            return new Card(id, assetId, new[]
            {
                new Tag(GameTag.CARDNAME, name),
                new Tag(GameTag.CARDTEXT, text),
                new Tag(GameTag.CARD_SET, (int)set),
                new Tag(GameTag.CLASS, (int)cardClass),
                new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
            }, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]);
        }

        private static Card Define(string id, int assetId, string name, string text,
            CardSet set, CardClass cardClass, CardType type, Rarity rarity, bool collectible,
            int cost = -1, int attack = -1, Race race = Race.INVALID,
            int durability = -1, params GameTag[] flags)
        {
            var tags = new List<Tag>
            {
                new Tag(GameTag.CARDNAME, name),
                new Tag(GameTag.CARDTEXT, text),
                new Tag(GameTag.CARD_SET, (int)set),
                new Tag(GameTag.CLASS, (int)cardClass),
                new Tag(GameTag.CARDTYPE, (int)type),
                new Tag(GameTag.RARITY, (int)rarity)
            };
            if (cost >= 0) tags.Add(new Tag(GameTag.COST, cost));
            if (attack >= 0) tags.Add(new Tag(GameTag.ATK, attack));
            if (durability >= 0) tags.Add(new Tag(GameTag.DURABILITY, durability));
            if (collectible) tags.Add(new Tag(GameTag.COLLECTIBLE, 1));
            if (race != Race.INVALID) tags.Add(new Tag(GameTag.CARDRACE, (int)race));
            // Locations occupy a board slot but must never be attacked or targeted by
            // spells; UNTOUCHABLE is the tag the engine's location support keys on.
            if (type == CardType.LOCATION) tags.Add(new Tag(GameTag.UNTOUCHABLE, 1));
            foreach (GameTag flag in flags) tags.Add(new Tag(flag, 1));
            return new Card(id, assetId, tags.ToArray(), new Dictionary<PlayReq, int>(),
                new string[0], new Tag[0]);
        }
    }
}