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
    /// metadata for the persistent-aura family.
    ///
    /// Every row is taken verbatim from the frozen HearthstoneJSON build-251952
    /// snapshot:
    /// dbfId, name, cost, attack, health, rarity, race, keyword flags and text are
    /// copied, not invented. The effects are attached in
    /// PersistentAurasCardsGen as CardDef powers; this metadata only
    /// registers the collectible identity so Cards.FromId resolves.
    ///
    /// Set mapping: the native CardSet enum has no VANILLA / STORMWIND /
    /// REVENDRETH / BATTLE_OF_THE_BANDS / WHIZBANGS_WORKSHOP members.
    /// Following CountersThresholdsMetadata, VANILLA / STORMWIND /
    /// BATTLE_OF_THE_BANDS / WHIZBANGS_WORKSHOP printings map to
    /// CardSet.EXPERT1, and REVENDRETH printings map to CardSet.WONDERS.
    /// Only the set field is normalized.
    /// </summary>
    internal static class PersistentAurasMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                Define("BAR_082", 63381, CardTextCatalog.Get("BAR_082", "CARDNAME", "XML255"), CardTextCatalog.Get("BAR_082", "CARDTEXT", "XML255"), CardSet.THE_BARRENS, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, cost: 3, attack: 2, health: 4, flags: new GameTag[0]),
                Define("DED_006", 65599, CardTextCatalog.Get("DED_006", "CARDNAME", "XML255"), CardTextCatalog.Get("DED_006", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.LEGENDARY, true, cost: 7, attack: 6, health: 5, race: Race.PIRATE, flags: new GameTag[0]),
                Define("ETC_337", 91066, CardTextCatalog.Get("ETC_337", "CARDNAME", "XML255"), "<b>Divine Shield</b>\nYour minions with\n<b>Divine Shield</b> have +2 Attack.", CardSet.EXPERT1, CardClass.PALADIN, CardType.MINION, Rarity.COMMON, true, cost: 3, attack: 2, health: 2, race: Race.MURLOC, flags: new[] { GameTag.DIVINE_SHIELD }),
                Define("JAIL_202", 127946, CardTextCatalog.Get("JAIL_202", "CARDNAME", "XML255"), CardTextCatalog.Get("JAIL_202", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.MINION, Rarity.COMMON, true, cost: 1, attack: 1, health: 2, race: Race.BEAST, flags: new GameTag[0]),
                Define("RLK_543", 84426, CardTextCatalog.Get("RLK_543", "CARDNAME", "XML255"), CardTextCatalog.Get("RLK_543", "CARDTEXT", "XML255"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.MAGE, CardType.MINION, Rarity.COMMON, true, cost: 2, attack: 3, health: 2, flags: new GameTag[0]),
                Define("SCH_146", 59601, CardTextCatalog.Get("SCH_146", "CARDNAME", "XML255"), CardTextCatalog.Get("SCH_146", "CARDTEXT", "XML255"), CardSet.SCHOLOMANCE, CardClass.NEUTRAL, CardType.MINION, Rarity.RARE, true, cost: 3, attack: 2, health: 4, flags: new GameTag[0]),
                Define("SC_412", 113855, CardTextCatalog.Get("SC_412", "CARDNAME", "XML255"), CardTextCatalog.Get("SC_412", "CARDTEXT", "XML255"), CardSet.SPACE, CardClass.PALADIN, CardType.MINION, Rarity.RARE, true, cost: 4, attack: 4, health: 4, race: Race.MECHANICAL, flags: new GameTag[0]),
                Define("SC_412t", 113858, CardTextCatalog.Get("SC_412t", "CARDNAME", "XML255"), CardTextCatalog.Get("SC_412t", "CARDTEXT", "XML255"), CardSet.SPACE, CardClass.PALADIN, CardType.MINION, Rarity.RARE, false, cost: 4, attack: 4, health: 4, race: Race.MECHANICAL, flags: new GameTag[0]),
                Define("TOY_381", 103492, CardTextCatalog.Get("TOY_381", "CARDNAME", "XML255"), CardTextCatalog.Get("TOY_381", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.PRIEST, CardType.MINION, Rarity.COMMON, true, cost: 2, attack: 2, health: 3, flags: new GameTag[0]),
                Define("VAN_EX1_507", 69959, CardTextCatalog.Get("VAN_EX1_507", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_507", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.EPIC, true, cost: 3, attack: 3, health: 3, race: Race.MURLOC, flags: new GameTag[0]),
                Define("VAN_EX1_508", 68470, CardTextCatalog.Get("VAN_EX1_508", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_508", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.FREE, true, cost: 1, attack: 1, health: 1, race: Race.MURLOC, flags: new GameTag[0]),
                Define("VAN_EX1_608", 70048, CardTextCatalog.Get("VAN_EX1_608", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_608", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.MAGE, CardType.MINION, Rarity.COMMON, true, cost: 2, attack: 3, health: 2, flags: new GameTag[0]),
                Define("WC_006", 63332, CardTextCatalog.Get("WC_006", "CARDNAME", "XML255"), CardTextCatalog.Get("WC_006", "CARDTEXT", "XML255"), CardSet.THE_BARRENS, CardClass.DRUID, CardType.MINION, Rarity.LEGENDARY, true, cost: 6, attack: 3, health: 7, flags: new GameTag[0]),
                Define("WW_435", 101971, CardTextCatalog.Get("WW_435", "CARDNAME", "XML255"), CardTextCatalog.Get("WW_435", "CARDTEXT", "XML255"), CardSet.WILD_WEST, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, cost: 2, attack: 1, health: 3, race: Race.BEAST, flags: new GameTag[0]),
                Define("YOP_030", 61968, CardTextCatalog.Get("YOP_030", "CARDNAME", "XML255"), CardTextCatalog.Get("YOP_030", "CARDTEXT", "XML255"), CardSet.DARKMOON_FAIRE, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, cost: 2, attack: 2, health: 3, flags: new GameTag[0]),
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
