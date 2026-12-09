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
    /// metadata: the nine Prime legendaries of Ashes of Outland, their Prime tokens and the
    /// Msshi'fn Prime choice spells and fungals, and the Deathrattle family of the same set (with its tokens and
    /// enchantments). Rows are copied from enUS.cards.json of the build-251952 snapshot
    /// (dbfId, name, text, cost, attack, health, rarity, races). Six Primes carry Mech as a second race there;
    /// it is added through <see cref="Card.AddRace"/>. Tokens have no rarity in the snapshot and get COMMON.
    /// </summary>
    internal static class PrimeMetadata
    {
        // Imp marker of 251952 (AdditionalKeywordMetadata); Rusted Devil is in the pinned REV_835 Imp pool.
        private const GameTag Imp = (GameTag)1965;

        internal static Card[] GetCards()
        {
            return new[]
            {
                Define("BT_019", 56444, CardTextCatalog.Get("BT_019", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_019", "CARDTEXT", "XML255"), CardClass.PALADIN, CardType.MINION, Rarity.LEGENDARY, true, 2, 2, 1, Race.MURLOC, flags: new[] { GameTag.DEATHRATTLE, GameTag.DIVINE_SHIELD }),
                Define("BT_019t", 57478, CardTextCatalog.Get("BT_019t", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_019t", "CARDTEXT", "XML255"), CardClass.PALADIN, CardType.MINION, Rarity.COMMON, false, 8, 6, 3, Race.MURLOC, Race.MECHANICAL, new[] { GameTag.BATTLECRY, GameTag.DIVINE_SHIELD }),
                Define("BT_028", 56717, CardTextCatalog.Get("BT_028", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_028", "CARDTEXT", "XML255"), CardClass.MAGE, CardType.MINION, Rarity.LEGENDARY, true, 2, 3, 2, flags: new[] { GameTag.DEATHRATTLE, GameTag.SPELLPOWER }),
                Define("BT_028t", 56718, CardTextCatalog.Get("BT_028t", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_028t", "CARDTEXT", "XML255"), CardClass.MAGE, CardType.MINION, Rarity.COMMON, false, 7, 7, 7, Race.DEMON, flags: new[] { GameTag.BATTLECRY, GameTag.SPELLPOWER }),
                Define("BT_109", 56420, CardTextCatalog.Get("BT_109", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_109", "CARDTEXT", "XML255"), CardClass.SHAMAN, CardType.MINION, Rarity.LEGENDARY, true, 3, 4, 3, Race.NAGA, flags: new[] { GameTag.DEATHRATTLE, GameTag.SPELLPOWER }),
                Define("BT_109t", 56626, CardTextCatalog.Get("BT_109t", "CARDNAME", "XML255"), "[x]<b>Spell Damage +1</b>\n<b>Battlecry:</b> Draw 3 spells.\nReduce their Cost by (3).", CardClass.SHAMAN, CardType.MINION, Rarity.COMMON, false, 7, 5, 4, Race.NAGA, Race.MECHANICAL, new[] { GameTag.BATTLECRY, GameTag.SPELLPOWER }),
                Define("BT_123", 56510, CardTextCatalog.Get("BT_123", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_123", "CARDTEXT", "XML255"), CardClass.WARRIOR, CardType.MINION, Rarity.LEGENDARY, true, 4, 4, 4, flags: new[] { GameTag.DEATHRATTLE, GameTag.RUSH }),
                Define("BT_123t", 56656, CardTextCatalog.Get("BT_123t", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_123t", "CARDTEXT", "XML255"), CardClass.WARRIOR, CardType.MINION, Rarity.COMMON, false, 8, 10, 10, Race.MECHANICAL, flags: new[] { GameTag.RUSH, GameTag.TRIGGER_VISUAL }),
                Define("BT_136", 56689, CardTextCatalog.Get("BT_136", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_136", "CARDTEXT", "XML255"), CardClass.DRUID, CardType.MINION, Rarity.LEGENDARY, true, 3, 3, 4, flags: new[] { GameTag.DEATHRATTLE, GameTag.TAUNT }),
                Define("BT_136t", 57782, CardTextCatalog.Get("BT_136t", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_136t", "CARDTEXT", "XML255"), CardClass.DRUID, CardType.MINION, Rarity.COMMON, false, 10, 9, 9, Race.MECHANICAL, flags: new[] { GameTag.CHOOSE_ONE, GameTag.TAUNT }),
                Define("BT_136ta", 57783, CardTextCatalog.Get("BT_136ta", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_136ta", "CARDTEXT", "XML255"), CardClass.DRUID, CardType.SPELL, Rarity.COMMON, false, 10),
                Define("BT_136tb", 57784, CardTextCatalog.Get("BT_136tb", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_136tb", "CARDTEXT", "XML255"), CardClass.DRUID, CardType.SPELL, Rarity.COMMON, false, 10),
                Define("BT_136tt", 57986, CardTextCatalog.Get("BT_136tt", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_136tt", "CARDTEXT", "XML255"), CardClass.DRUID, CardType.MINION, Rarity.COMMON, false, 10, 9, 9, flags: new[] { GameTag.TAUNT }),
                Define("BT_136tt2", 57987, CardTextCatalog.Get("BT_136tt2", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_136tt2", "CARDTEXT", "XML255"), CardClass.DRUID, CardType.MINION, Rarity.COMMON, false, 10, 9, 9, flags: new[] { GameTag.RUSH }),
                Define("BT_136tt3", 57988, CardTextCatalog.Get("BT_136tt3", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_136tt3", "CARDTEXT", "XML255"), CardClass.DRUID, CardType.MINION, Rarity.COMMON, false, 10, 9, 9, flags: new[] { GameTag.RUSH, GameTag.TAUNT }),
                Define("BT_197", 57166, CardTextCatalog.Get("BT_197", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_197", "CARDTEXT", "XML255"), CardClass.PRIEST, CardType.MINION, Rarity.LEGENDARY, true, 1, 1, 3, flags: new[] { GameTag.DEATHRATTLE, GameTag.LIFESTEAL }),
                Define("BT_197t", 57172, CardTextCatalog.Get("BT_197t", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_197t", "CARDTEXT", "XML255"), CardClass.PRIEST, CardType.MINION, Rarity.COMMON, false, 7, 6, 8, flags: new[] { GameTag.LIFESTEAL, GameTag.TAUNT }),
                Define("BT_210", 56451, CardTextCatalog.Get("BT_210", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_210", "CARDTEXT", "XML255"), CardClass.HUNTER, CardType.MINION, Rarity.LEGENDARY, true, 3, 2, 4, Race.BEAST, flags: new[] { GameTag.DEATHRATTLE, GameTag.RUSH }),
                Define("BT_210t", 57631, CardTextCatalog.Get("BT_210t", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_210t", "CARDTEXT", "XML255"), CardClass.HUNTER, CardType.MINION, Rarity.COMMON, false, 8, 4, 4, Race.BEAST, Race.MECHANICAL, new[] { GameTag.BATTLECRY, GameTag.RUSH }),
                Define("BT_309", 56534, CardTextCatalog.Get("BT_309", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_309", "CARDTEXT", "XML255"), CardClass.WARLOCK, CardType.MINION, Rarity.LEGENDARY, true, 2, 3, 2, flags: new[] { GameTag.AURA, GameTag.DEATHRATTLE }),
                Define("BT_309t", 57155, CardTextCatalog.Get("BT_309t", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_309t", "CARDTEXT", "XML255+underscore-nbsp+collapse-ws"), CardClass.WARLOCK, CardType.MINION, Rarity.COMMON, false, 8, 7, 6, Race.DEMON, Race.MECHANICAL, new[] { GameTag.BATTLECRY }),
                Define("BT_713", 56530, CardTextCatalog.Get("BT_713", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_713", "CARDTEXT", "XML255"), CardClass.ROGUE, CardType.MINION, Rarity.LEGENDARY, true, 3, 3, 4, Race.DRAENEI, flags: new[] { GameTag.DEATHRATTLE, GameTag.STEALTH }),
                Define("BT_713t", 57156, CardTextCatalog.Get("BT_713t", "CARDNAME", "XML255"), "Permanently <b>Stealthed</b>.", CardClass.ROGUE, CardType.MINION, Rarity.COMMON, false, 6, 6, 5, Race.DRAENEI, flags: new[] { GameTag.STEALTH }),
                // Deathrattle family of Ashes of Outland
                Define("BT_014", 56439, CardTextCatalog.Get("BT_014", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_014", "CARDTEXT", "NXML255"), CardClass.MAGE, CardType.MINION, Rarity.COMMON, true, 2, 3, 1, flags: new[] { GameTag.DEATHRATTLE }),
                Define("BT_025", 56555, CardTextCatalog.Get("BT_025", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_025", "CARDTEXT", "XML255"), CardClass.PALADIN, CardType.SPELL, Rarity.RARE, true, 2),
                Define("BT_025e", 57472, CardTextCatalog.Get("BT_025e", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_025e", "CARDTEXT", "XML255"), CardClass.PALADIN, CardType.ENCHANTMENT, Rarity.COMMON, false),
                Define("BT_101", 56412, CardTextCatalog.Get("BT_101", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_101", "CARDTEXT", "XML255"), CardClass.SHAMAN, CardType.SPELL, Rarity.RARE, true, 4),
                Define("BT_101e", 57684, CardTextCatalog.Get("BT_101e", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_101e", "CARDTEXT", "XML255"), CardClass.SHAMAN, CardType.ENCHANTMENT, Rarity.COMMON, false, flags: new[] { GameTag.DEATHRATTLE }),
                Define("BT_126", 56660, CardTextCatalog.Get("BT_126", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_126", "CARDTEXT", "XML255"), CardClass.NEUTRAL, CardType.MINION, Rarity.LEGENDARY, true, 3, 3, 4, Race.UNDEAD, flags: new[] { GameTag.BATTLECRY, GameTag.DEATHRATTLE }),
                Define("BT_126e", 57798, CardTextCatalog.Get("BT_126e", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_126e", "CARDTEXT", "XML255"), CardClass.NEUTRAL, CardType.ENCHANTMENT, Rarity.COMMON, false),
                Define("BT_126e2", 58532, CardTextCatalog.Get("BT_126e2", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_126e2", "CARDTEXT", "XML255"), CardClass.NEUTRAL, CardType.ENCHANTMENT, Rarity.COMMON, false),
                Define("BT_160", 56824, CardTextCatalog.Get("BT_160", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_160", "CARDTEXT", "XML255"), CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, 4, 3, 3, flags: new[] { GameTag.BATTLECRY }),
                Define("BT_160e", 59672, CardTextCatalog.Get("BT_160e", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_160e", "CARDTEXT", "XML255"), CardClass.NEUTRAL, CardType.ENCHANTMENT, Rarity.COMMON, false),
                Define("BT_160t", 56851, CardTextCatalog.Get("BT_160t", "CARDNAME", "XML255"), "", CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, false, 1, 1, 1, Race.DEMON, flags: new[] { Imp }),
                Define("BT_201", 56398, CardTextCatalog.Get("BT_201", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_201", "CARDTEXT", "XML255"), CardClass.HUNTER, CardType.MINION, Rarity.EPIC, true, 3, 2, 4, Race.BEAST, Race.MECHANICAL, new[] { GameTag.DEATHRATTLE }),
                Define("BT_202", 56483, CardTextCatalog.Get("BT_202", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_202", "CARDTEXT", "XML255"), CardClass.HUNTER, CardType.MINION, Rarity.COMMON, true, 1, 2, 1, Race.BEAST, flags: new[] { GameTag.DEATHRATTLE }),
                Define("BT_202e", 56487, CardTextCatalog.Get("BT_202e", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_202e", "CARDTEXT", "XML255"), CardClass.HUNTER, CardType.ENCHANTMENT, Rarity.COMMON, false),
                Define("BT_249", 57165, CardTextCatalog.Get("BT_249", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_249", "CARDTEXT", "XML255"), CardClass.WARRIOR, CardType.MINION, Rarity.RARE, true, 5, 4, 5, Race.MECHANICAL, flags: new[] { GameTag.DEATHRATTLE, GameTag.TAUNT }),
                Define("BT_509", 59864, CardTextCatalog.Get("BT_509", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_509", "CARDTEXT", "XML255+underscore-nbsp+collapse-ws"), CardClass.DEMONHUNTER, CardType.MINION, Rarity.COMMON, true, 6, 8, 3, flags: new[] { GameTag.DEATHRATTLE }),
                Define("BT_735", 57195, CardTextCatalog.Get("BT_735", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_735", "CARDTEXT", "XML255+collapse-ws"), CardClass.NEUTRAL, CardType.MINION, Rarity.LEGENDARY, true, 5, 7, 3, Race.ELEMENTAL, Race.BEAST, new[] { GameTag.DEATHRATTLE }),
                Define("BT_735t", 57982, CardTextCatalog.Get("BT_735t", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_735t", "CARDTEXT", "XML255"), CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, false, 1, 0, 3, flags: new[] { GameTag.TRIGGER_VISUAL }),
            };
        }

        private static Card Define(string id, int assetId, string name, string text,
            CardClass cardClass, CardType type, Rarity rarity, bool collectible,
            int cost = -1, int attack = -1, int health = -1, Race race = Race.INVALID,
            Race secondRace = Race.INVALID, GameTag[] flags = null)
        {
            var tags = new List<Tag>
            {
                new Tag(GameTag.CARDNAME, name),
                new Tag(GameTag.CARDTEXT, text),
                new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE),
                new Tag(GameTag.CLASS, (int)cardClass),
                new Tag(GameTag.CARDTYPE, (int)type),
                new Tag(GameTag.RARITY, (int)rarity)
            };
            if (cost >= 0) tags.Add(new Tag(GameTag.COST, cost));
            if (attack >= 0) tags.Add(new Tag(GameTag.ATK, attack));
            if (health >= 0) tags.Add(new Tag(GameTag.HEALTH, health));
            if (collectible) tags.Add(new Tag(GameTag.COLLECTIBLE, 1));
            if (race != Race.INVALID) tags.Add(new Tag(GameTag.CARDRACE, (int)race));
            foreach (GameTag flag in flags ?? Array.Empty<GameTag>()) tags.Add(new Tag(flag, 1));
            var card = new Card(id, assetId, tags.ToArray(), new Dictionary<PlayReq, int>(),
                new string[0], new Tag[0]);
            if (secondRace != Race.INVALID) card.AddRace(secondRace);
            return card;
        }
    }
}
