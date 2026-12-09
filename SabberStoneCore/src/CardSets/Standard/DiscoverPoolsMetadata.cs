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
    /// metadata for the Discover family whose printed pool is a
    /// single engine-owned predicate (a race, a keyword tag, a card type, or a
    /// card type plus the spell-school tag).
    ///
    /// Every row is copied verbatim from the frozen HearthstoneJSON build-251952
    /// snapshot:
    /// dbfId, name, cost, attack, health, rarity, race, keyword flags and text
    /// are taken from the snapshot, not invented.
    ///
    /// The spell-school tag is deliberately NOT written here. CardLoader already
    /// derives GameTag.SPELL_SCHOOL for every card from SpellSchoolMetadata
    /// (1 ARCANE, 2 FIRE, 3 FROST, 4 NATURE, 5 HOLY, 6 SHADOW, 7 FEL), generated
    /// from that same pinned snapshot. Writing a second local school
    /// table would create a second source of truth for a value the engine already
    /// owns, so the Holy filter reads the real metadata instead.
    ///
    /// Set mapping: the native CardSet enum has no LEGACY / ALTERAC_VALLEY /
    /// BATTLE_OF_THE_BANDS / ISLAND_VACATION members. Following
    /// SimpleEffectsMetadata, ALTERAC_VALLEY printings map to
    /// CardSet.RETURN_OF_THE_LICH_KING. Only the set field is normalized.
    /// </summary>
    internal static class DiscoverPoolsMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                // ---- race pool: Discover a Demon ----
                Define("BT_321", 56985, CardTextCatalog.Get("BT_321", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_321", "CARDTEXT", "NXML255"), CardSet.BLACK_TEMPLE, CardClass.DEMONHUNTER, CardType.MINION, Rarity.COMMON, true, cost: 2, attack: 2, health: 2, flags: new[] { GameTag.BATTLECRY }),
                Define("CORE_BT_321", 129167, CardTextCatalog.Get("CORE_BT_321", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_BT_321", "CARDTEXT", "NXML255"), CardSet.CORE, CardClass.DEMONHUNTER, CardType.MINION, Rarity.COMMON, true, cost: 2, attack: 2, health: 2, flags: new[] { GameTag.BATTLECRY }),

                // ---- keyword-tag pool: Discover a Secret ----
                Define("DMF_122", 61682, CardTextCatalog.Get("DMF_122", "CARDNAME", "XML255"), CardTextCatalog.Get("DMF_122", "CARDTEXT", "XML255"), CardSet.DARKMOON_FAIRE, CardClass.HUNTER, CardType.MINION, Rarity.COMMON, true, cost: 1, attack: 1, health: 1, race: Race.DRAENEI, flags: new[] { GameTag.BATTLECRY }),

                // ---- card-type pool: Discover a spell ----
                Define("BAR_065", 62486, CardTextCatalog.Get("BAR_065", "CARDNAME", "XML255"), CardTextCatalog.Get("BAR_065", "CARDTEXT", "XML255+newline-space"), CardSet.THE_BARRENS, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, cost: 3, attack: 1, health: 3, race: Race.BEAST, flags: new[] { GameTag.BATTLECRY, GameTag.POISONOUS }),

                // ---- card-type + school pool: Discover a Holy spell ----
                Define("ONY_022", 71248, CardTextCatalog.Get("ONY_022", "CARDNAME", "XML255"), CardTextCatalog.Get("ONY_022", "CARDTEXT", "NXML255+newline-space"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.PALADIN, CardType.MINION, Rarity.RARE, true, cost: 2, attack: 1, health: 3, race: Race.DRAENEI, flags: new[] { GameTag.BATTLECRY }),
                Define("CORE_ONY_022", 128336, CardTextCatalog.Get("CORE_ONY_022", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_ONY_022", "CARDTEXT", "NXML255+newline-space"), CardSet.CORE, CardClass.PALADIN, CardType.MINION, Rarity.RARE, true, cost: 2, attack: 1, health: 3, race: Race.DRAENEI, flags: new[] { GameTag.BATTLECRY }),
            };
        }

        private static Card Define(string id, int assetId, string name, string text,
            CardSet set, CardClass cardClass, CardType type, Rarity rarity, bool collectible,
            int cost = -1, int attack = -1, int health = -1, Race race = Race.INVALID,
            params GameTag[] flags)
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
            if (health >= 0) tags.Add(new Tag(GameTag.HEALTH, health));
            if (collectible) tags.Add(new Tag(GameTag.COLLECTIBLE, 1));
            if (race != Race.INVALID) tags.Add(new Tag(GameTag.CARDRACE, (int)race));
            foreach (GameTag flag in flags) tags.Add(new Tag(flag, 1));
            return new Card(id, assetId, tags.ToArray(), new Dictionary<PlayReq, int>(),
                new string[0], new Tag[0]);
        }
    }
}
