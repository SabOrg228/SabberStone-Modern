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
    /// metadata for the deterministic simple-effect family
    /// (fixed single-target battlecry and plain minion stat modification).
    ///
    /// Every row is taken verbatim from the frozen HearthstoneJSON build-251952
    /// snapshot:
    /// dbfId, name, cost, attack, health, rarity, race, keyword flags and text are
    /// copied, not invented. Roots whose effect needs an enchantment or token that
    /// the snapshot does not contain (BT_142, SW_093, BT_720) are NOT part of this
    /// card set: an unknown dependency keeps the card out of executable scope.
    ///
    /// Set mapping: the native CardSet enum has no LEGACY / ALTERAC_VALLEY /
    /// STORMWIND members. Following FixedSummonsMetadata and
    /// DeterministicDeathrattlesMetadata, ALTERAC_VALLEY printings map to
    /// CardSet.RETURN_OF_THE_LICH_KING and LEGACY/STORMWIND printings to
    /// CardSet.EXPERT1. Only the set field is normalized.
    /// </summary>
    internal static class SimpleEffectsMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                Define("AV_138", 70243, CardTextCatalog.Get("AV_138", "CARDNAME", "XML255"), CardTextCatalog.Get("AV_138", "CARDTEXT", "XML255"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.NEUTRAL, CardType.MINION, Rarity.EPIC, true, cost: 3, attack: 4, health: 2, flags: new[] { GameTag.BATTLECRY }),
                Define("CORE_EX1_198", 69617, CardTextCatalog.Get("CORE_EX1_198", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_EX1_198", "CARDTEXT", "XML255"), CardSet.CORE, CardClass.PRIEST, CardType.MINION, Rarity.LEGENDARY, true, cost: 7, attack: 7, health: 1, flags: new[] { GameTag.BATTLECRY }),
                Define("EX1_198", 60071, CardTextCatalog.Get("EX1_198", "CARDNAME", "XML255"), CardTextCatalog.Get("EX1_198", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.PRIEST, CardType.MINION, Rarity.LEGENDARY, true, cost: 7, attack: 7, health: 1, flags: new[] { GameTag.BATTLECRY }),
                Define("BT_714", 57174, CardTextCatalog.Get("BT_714", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_714", "CARDTEXT", "XML255+underscore-nbsp+collapse-ws"), CardSet.BLACK_TEMPLE, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, cost: 3, attack: 4, health: 3, flags: new[] { GameTag.BATTLECRY }),
                Define("CATA_612", 123383, CardTextCatalog.Get("CATA_612", "CARDNAME", "XML255"), CardTextCatalog.Get("CATA_612", "CARDTEXT", "XML255"), CardSet.CATACLYSM, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, cost: 2, attack: 5, health: 3, race: Race.DEMON, flags: new[] { GameTag.BATTLECRY }),
                Define("DMF_091", 61898, CardTextCatalog.Get("DMF_091", "CARDNAME", "XML255"), CardTextCatalog.Get("DMF_091", "CARDTEXT", "XML255"), CardSet.DARKMOON_FAIRE, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, cost: 2, attack: 2, health: 1, flags: new[] { GameTag.BATTLECRY }),
                Define("SW_054", 64702, CardTextCatalog.Get("SW_054", "CARDNAME", "XML255"), CardTextCatalog.Get("SW_054", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, cost: 5, attack: 4, health: 5, flags: new[] { GameTag.BATTLECRY, GameTag.TAUNT }),
                Define("BAR_534", 63027, CardTextCatalog.Get("BAR_534", "CARDNAME", "XML255"), CardTextCatalog.Get("BAR_534", "CARDTEXT", "XML255"), CardSet.THE_BARRENS, CardClass.DRUID, CardType.SPELL, Rarity.COMMON, true, cost: 4),
                Define("EX1_194", 60067, CardTextCatalog.Get("EX1_194", "CARDNAME", "XML255"), CardTextCatalog.Get("EX1_194", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.PRIEST, CardType.SPELL, Rarity.FREE, true, cost: 4),
            };
        }

        private static Card Define(string id, int assetId, string name, string text,
            CardSet set, CardClass cardClass, CardType type, Rarity rarity, bool collectible,
            int cost = -1, int attack = -1, int health = -1, Race race = Race.INVALID,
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
            if (health >= 0) tags.Add(new Tag(GameTag.HEALTH, health));
            if (durability >= 0) tags.Add(new Tag(GameTag.DURABILITY, durability));
            if (collectible) tags.Add(new Tag(GameTag.COLLECTIBLE, 1));
            if (race != Race.INVALID) tags.Add(new Tag(GameTag.CARDRACE, (int)race));
            foreach (GameTag flag in flags) tags.Add(new Tag(flag, 1));
            return new Card(id, assetId, tags.ToArray(), new Dictionary<PlayReq, int>(),
                new string[0], new Tag[0]);
        }
    }
}