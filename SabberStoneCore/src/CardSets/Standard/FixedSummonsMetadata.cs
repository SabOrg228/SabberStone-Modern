// Hearthstone game data © Blizzard Entertainment. All rights reserved.
// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class FixedSummonsMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                Define("BAR_060", 62481, CardTextCatalog.Get("BAR_060", "CARDNAME", "XML255"), CardTextCatalog.Get("BAR_060", "CARDTEXT", "XML255"), CardSet.THE_BARRENS, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, 3, 3, 2, flags: new[] { GameTag.BATTLECRY }),
                Define("BAR_060t", 63189, CardTextCatalog.Get("BAR_060t", "CARDNAME", "XML255"), CardTextCatalog.Get("BAR_060t", "CARDTEXT", "XML255"), CardSet.THE_BARRENS, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, false, 1, 2, 1, race: Race.BEAST, flags: new[] { GameTag.RUSH }),
                Define("BAR_327", 63165, CardTextCatalog.Get("BAR_327", "CARDNAME", "XML255"), CardTextCatalog.Get("BAR_327", "CARDTEXT", "XML255"), CardSet.THE_BARRENS, CardClass.DEMONHUNTER, CardType.SPELL, Rarity.COMMON, true, 3, flags: Array.Empty<GameTag>()),
                Define("BAR_327t", 63410, CardTextCatalog.Get("BAR_327t", "CARDNAME", "XML255"), CardTextCatalog.Get("BAR_327t", "CARDTEXT", "XML255"), CardSet.THE_BARRENS, CardClass.DEMONHUNTER, CardType.MINION, Rarity.COMMON, false, 2, 2, 2, race: Race.DEMON, flags: new[] { GameTag.LIFESTEAL }),
                Define("BAR_533", 63021, CardTextCatalog.Get("BAR_533", "CARDNAME", "XML255"), CardTextCatalog.Get("BAR_533", "CARDTEXT", "XML255"), CardSet.THE_BARRENS, CardClass.DRUID, CardType.SPELL, Rarity.COMMON, true, 2, flags: Array.Empty<GameTag>()),
                Define("BAR_533t", 63026, CardTextCatalog.Get("BAR_533t", "CARDNAME", "XML255"), CardTextCatalog.Get("BAR_533t", "CARDTEXT", "XML255"), CardSet.THE_BARRENS, CardClass.DRUID, CardType.MINION, Rarity.COMMON, false, 1, 1, 2, race: Race.BEAST, flags: new[] { GameTag.TAUNT }),
                Define("BT_024", 56554, CardTextCatalog.Get("BT_024", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_024", "CARDTEXT", "XML255+underscore-nbsp+collapse-ws"), CardSet.BLACK_TEMPLE, CardClass.PALADIN, CardType.SPELL, Rarity.EPIC, true, 9, flags: Array.Empty<GameTag>()),
                Define("BT_024t", 57471, CardTextCatalog.Get("BT_024t", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_024t", "CARDTEXT", "XML255"), CardSet.BLACK_TEMPLE, CardClass.PALADIN, CardType.MINION, Rarity.COMMON, false, 8, 8, 8, flags: new[] { GameTag.TAUNT, GameTag.DIVINE_SHIELD }),
                Define("BT_036", 56792, CardTextCatalog.Get("BT_036", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_036", "CARDTEXT", "XML255+underscore-nbsp+collapse-ws"), CardSet.BLACK_TEMPLE, CardClass.DEMONHUNTER, CardType.SPELL, Rarity.FREE, true, 3, flags: Array.Empty<GameTag>()),
                Define("BT_159", 56823, CardTextCatalog.Get("BT_159", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_159", "CARDTEXT", "XML255+underscore-nbsp+collapse-ws"), CardSet.BLACK_TEMPLE, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, 3, 3, 7, race: Race.DEMON, flags: new[] { GameTag.BATTLECRY }),
                Define("BT_159t", 57960, CardTextCatalog.Get("BT_159t", "CARDNAME", "XML255"), "", CardSet.BLACK_TEMPLE, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, false, 1, 1, 1),
                Define("BT_173", 56841, CardTextCatalog.Get("BT_173", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_173", "CARDTEXT", "XML255+underscore-nbsp+collapse-ws"), CardSet.BLACK_TEMPLE, CardClass.DEMONHUNTER, CardType.SPELL, Rarity.COMMON, true, 5, flags: Array.Empty<GameTag>()),
                Define("BT_922", 56587, CardTextCatalog.Get("BT_922", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_922", "CARDTEXT", "XML255"), CardSet.BLACK_TEMPLE, CardClass.DEMONHUNTER, CardType.WEAPON, Rarity.COMMON, true, 2, 1, durability: 2, flags: new[] { GameTag.BATTLECRY }),
                Define("BT_922t", 56592, CardTextCatalog.Get("BT_922t", "CARDNAME", "XML255"), "", CardSet.BLACK_TEMPLE, CardClass.DEMONHUNTER, CardType.MINION, Rarity.COMMON, false, 1, 1, 1),
                Define("DMF_238", 61189, CardTextCatalog.Get("DMF_238", "CARDNAME", "XML255"), CardTextCatalog.Get("DMF_238", "CARDTEXT", "XML255"), CardSet.DARKMOON_FAIRE, CardClass.PALADIN, CardType.WEAPON, Rarity.EPIC, true, 6, 3, durability: 3, flags: new[] { GameTag.BATTLECRY }),
                Define("DMF_238t", 62190, CardTextCatalog.Get("DMF_238t", "CARDNAME", "XML255"), CardTextCatalog.Get("DMF_238t", "CARDTEXT", "XML255"), CardSet.DARKMOON_FAIRE, CardClass.PALADIN, CardType.MINION, Rarity.COMMON, false, 6, 6, 6, flags: new[] { GameTag.TAUNT }),
                Define("EDR_492", 115365, CardTextCatalog.Get("EDR_492", "CARDNAME", "XML255"), CardTextCatalog.Get("EDR_492", "CARDTEXT", "NXML255"), CardSet.EMERALD_DREAM, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, 4, 2, 3, flags: new[] { GameTag.BATTLECRY }),
                Define("EDR_492t", 117208, CardTextCatalog.Get("EDR_492t", "CARDNAME", "XML255"), CardTextCatalog.Get("EDR_492t", "CARDTEXT", "XML255"), CardSet.EMERALD_DREAM, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, false, 1, 1, 1, flags: new[] { GameTag.RUSH }),
                Define("REV_307", 77490, CardTextCatalog.Get("REV_307", "CARDNAME", "XML255"), CardTextCatalog.Get("REV_307", "CARDTEXT", "XML255+dollar-hash"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.DRUID, CardType.SPELL, Rarity.COMMON, true, 2, flags: Array.Empty<GameTag>()),
                Define("REV_505", 77659, CardTextCatalog.Get("REV_505", "CARDNAME", "XML255"), CardTextCatalog.Get("REV_505", "CARDTEXT", "XML255"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.MAGE, CardType.SPELL, Rarity.COMMON, true, 4, flags: Array.Empty<GameTag>()),
                Define("REV_845", 84169, CardTextCatalog.Get("REV_845", "CARDNAME", "XML255"), CardTextCatalog.Get("REV_845", "CARDTEXT", "XML255"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, false, 2, 2, 2, flags: new[] { GameTag.DEATHRATTLE }),
                Define("REV_936", 77428, CardTextCatalog.Get("REV_936", "CARDNAME", "XML255"), CardTextCatalog.Get("REV_936", "CARDTEXT", "XML255"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.SHAMAN, CardType.MINION, Rarity.COMMON, true, 4, 1, 1, flags: new[] { GameTag.BATTLECRY }),
                Define("REV_936t", 79529, CardTextCatalog.Get("REV_936t", "CARDNAME", "XML255"), CardTextCatalog.Get("REV_936t", "CARDTEXT", "XML255"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.SHAMAN, CardType.MINION, Rarity.COMMON, false, 4, 3, 5, flags: new[] { GameTag.TAUNT }),
                Define("SW_076", 64724, CardTextCatalog.Get("SW_076", "CARDNAME", "XML255"), CardTextCatalog.Get("SW_076", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, 6, 4, 4, flags: new[] { GameTag.BATTLECRY }),
                Define("SW_076t", 65549, CardTextCatalog.Get("SW_076t", "CARDNAME", "XML255"), CardTextCatalog.Get("SW_076t", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, false, 2, 0, 5, flags: new[] { GameTag.TAUNT }),
                Define("SW_088", 64897, CardTextCatalog.Get("SW_088", "CARDNAME", "XML255"), CardTextCatalog.Get("SW_088", "CARDTEXT", "XML255+dollar-hash"), CardSet.EXPERT1, CardClass.WARLOCK, CardType.SPELL, Rarity.COMMON, true, 4, flags: Array.Empty<GameTag>()),
                Define("CORE_SW_088", 117062, CardTextCatalog.Get("CORE_SW_088", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_SW_088", "CARDTEXT", "XML255+dollar-hash"), CardSet.CORE, CardClass.WARLOCK, CardType.SPELL, Rarity.COMMON, true, 4, flags: Array.Empty<GameTag>()),
                Define("TSC_076", 80112, CardTextCatalog.Get("TSC_076", "CARDNAME", "XML255"), CardTextCatalog.Get("TSC_076", "CARDTEXT", "XML255"), CardSet.THE_SUNKEN_CITY, CardClass.PALADIN, CardType.SPELL, Rarity.COMMON, true, 7, flags: Array.Empty<GameTag>()),
                Define("TSC_076t", 80113, CardTextCatalog.Get("TSC_076t", "CARDNAME", "XML255"), CardTextCatalog.Get("TSC_076t", "CARDTEXT", "XML255"), CardSet.THE_SUNKEN_CITY, CardClass.PALADIN, CardType.MINION, Rarity.COMMON, false, 1, 1, 2, flags: new[] { GameTag.TAUNT }),
                Define("TSC_076t2", 80115, CardTextCatalog.Get("TSC_076t2", "CARDNAME", "XML255"), CardTextCatalog.Get("TSC_076t2", "CARDTEXT", "XML255"), CardSet.THE_SUNKEN_CITY, CardClass.PALADIN, CardType.MINION, Rarity.COMMON, false, 3, 2, 4, flags: new[] { GameTag.TAUNT }),
                Define("TSC_076t3", 80116, CardTextCatalog.Get("TSC_076t3", "CARDNAME", "XML255"), CardTextCatalog.Get("TSC_076t3", "CARDTEXT", "XML255"), CardSet.THE_SUNKEN_CITY, CardClass.PALADIN, CardType.MINION, Rarity.COMMON, false, 5, 4, 8, flags: new[] { GameTag.TAUNT }),
                Define("CORE_TSC_076", 116713, CardTextCatalog.Get("CORE_TSC_076", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_TSC_076", "CARDTEXT", "XML255"), CardSet.CORE, CardClass.PALADIN, CardType.SPELL, Rarity.COMMON, true, 7, flags: Array.Empty<GameTag>()),
                Define("TSC_932", 72473, CardTextCatalog.Get("TSC_932", "CARDNAME", "XML255"), CardTextCatalog.Get("TSC_932", "CARDTEXT", "XML255+dollar-hash"), CardSet.THE_SUNKEN_CITY, CardClass.ROGUE, CardType.SPELL, Rarity.COMMON, true, 6, flags: Array.Empty<GameTag>()),
                Define("TSC_932t", 72532, CardTextCatalog.Get("TSC_932t", "CARDNAME", "XML255"), CardTextCatalog.Get("TSC_932t", "CARDTEXT", "XML255"), CardSet.THE_SUNKEN_CITY, CardClass.ROGUE, CardType.MINION, Rarity.COMMON, false, 5, 5, 5, race: Race.BEAST, flags: new[] { GameTag.RUSH }),
                Define("TSC_941", 72590, CardTextCatalog.Get("TSC_941", "CARDNAME", "XML255"), CardTextCatalog.Get("TSC_941", "CARDTEXT", "XML255"), CardSet.THE_SUNKEN_CITY, CardClass.WARRIOR, CardType.SPELL, Rarity.COMMON, true, 2, flags: Array.Empty<GameTag>()),
                Define("TSC_941t", 74675, CardTextCatalog.Get("TSC_941t", "CARDNAME", "XML255"), CardTextCatalog.Get("TSC_941t", "CARDTEXT", "XML255"), CardSet.THE_SUNKEN_CITY, CardClass.WARRIOR, CardType.MINION, Rarity.COMMON, false, 2, 2, 3, race: Race.NAGA, flags: new[] { GameTag.TAUNT }),
                Define("VAC_305", 106307, CardTextCatalog.Get("VAC_305", "CARDNAME", "XML255"), CardTextCatalog.Get("VAC_305", "CARDTEXT", "XML255+newline-space"), CardSet.THE_LOST_CITY, CardClass.SHAMAN, CardType.SPELL, Rarity.RARE, true, 5, flags: Array.Empty<GameTag>()),
                Define("VAC_305t", 109353, CardTextCatalog.Get("VAC_305t", "CARDNAME", "XML255"), CardTextCatalog.Get("VAC_305t", "CARDTEXT", "XML255"), CardSet.THE_LOST_CITY, CardClass.SHAMAN, CardType.MINION, Rarity.COMMON, false, 3, 2, 4, flags: new[] { GameTag.DEATHRATTLE, GameTag.TAUNT }),
                Define("WW_806", 100171, CardTextCatalog.Get("WW_806", "CARDNAME", "XML255"), CardTextCatalog.Get("WW_806", "CARDTEXT", "XML255"), CardSet.WILD_WEST, CardClass.HUNTER, CardType.SPELL, Rarity.COMMON, true, 1, flags: Array.Empty<GameTag>()),
                Define("WW_806t", 100185, CardTextCatalog.Get("WW_806t", "CARDNAME", "XML255"), CardTextCatalog.Get("WW_806t", "CARDTEXT", "XML255"), CardSet.WILD_WEST, CardClass.HUNTER, CardType.MINION, Rarity.COMMON, false, 1, 1, 1, race: Race.BEAST, flags: new[] { GameTag.STEALTH }),
                Define("WW_090", 102059, CardTextCatalog.Get("WW_090", "CARDNAME", "XML255"), CardTextCatalog.Get("WW_090", "CARDTEXT", "XML255+dollar-hash"), CardSet.WILD_WEST, CardClass.SHAMAN, CardType.SPELL, Rarity.RARE, true, 7, flags: Array.Empty<GameTag>()),
                Define("WW_090t", 102060, CardTextCatalog.Get("WW_090t", "CARDNAME", "XML255"), "", CardSet.WILD_WEST, CardClass.SHAMAN, CardType.MINION, Rarity.COMMON, false, 6, 6, 6),
                Define("YOD_029", 56118, CardTextCatalog.Get("YOD_029", "CARDNAME", "XML255"), CardTextCatalog.Get("YOD_029", "CARDTEXT", "XML255"), CardSet.DRAGONS, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, 5, 3, 4, flags: new[] { GameTag.BATTLECRY }),
                Define("YOD_029t", 56117, CardTextCatalog.Get("YOD_029t", "CARDNAME", "XML255"), CardTextCatalog.Get("YOD_029t", "CARDTEXT", "XML255"), CardSet.DRAGONS, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, false, 1, 1, 1, flags: new[] { GameTag.FREEZE }),
                Define("YOP_026", 61964, CardTextCatalog.Get("YOP_026", "CARDNAME", "XML255"), CardTextCatalog.Get("YOP_026", "CARDTEXT", "XML255"), CardSet.DARKMOON_FAIRE, CardClass.DRUID, CardType.SPELL, Rarity.RARE, true, 5, flags: Array.Empty<GameTag>()),
                Define("YOP_026e", 63818, CardTextCatalog.Get("YOP_026e", "CARDNAME", "XML255"), CardTextCatalog.Get("YOP_026e", "CARDTEXT", "XML255"), CardSet.DARKMOON_FAIRE, CardClass.DRUID, CardType.ENCHANTMENT, Rarity.COMMON, false, flags: Array.Empty<GameTag>())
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
