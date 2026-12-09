// Hearthstone game data © Blizzard Entertainment. All rights reserved.
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// metadata: 44 collectible Vanilla (VAN_) printings, four exact reprints
    /// (CORE_AT_037, CORE_OG_047, Core_LOE_115, WON_302) and the Vanilla tokens, options and
    /// enchantments they need. Rows are copied from enUS.cards.json of the build-251952 snapshot
    /// (dbfId, name, text, cost, attack, health, rarity, races, mechanics, spell school); the native
    /// CardSet enum has no VANILLA member, so VANILLA maps to EXPERT1, as in.
    /// Emperor Cobra and Patient Assassin carry POISONOUS: their Vanilla text spells the keyword out.
    /// CFM_066e has no entity in 251952 (Kabal Lackey's "next Secret costs (1)"): it is a
    /// local enchantment with an id and dbfId absent from both card databases.
    /// </summary>
    internal static class DriftVanillaMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                Define("VAN_CS2_038", 69749, CardTextCatalog.Get("VAN_CS2_038", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_CS2_038", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.SHAMAN, CardType.SPELL, Rarity.RARE,
                    cost: 2),
                Define("VAN_CS2_088", 68361, CardTextCatalog.Get("VAN_CS2_088", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_CS2_088", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.PALADIN, CardType.MINION, Rarity.FREE,
                    cost: 7, attack: 5, health: 6, flags: new[] { GameTag.BATTLECRY }),
                Define("VAN_CS2_221", 69763, CardTextCatalog.Get("VAN_CS2_221", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_CS2_221", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON,
                    cost: 5, attack: 4, health: 6, races: new[] { Race.UNDEAD }),
                Define("VAN_DS1_184", 68433, CardTextCatalog.Get("VAN_DS1_184", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_DS1_184", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.HUNTER, CardType.SPELL, Rarity.FREE,
                    cost: 1),
                Define("VAN_EX1_002", 69805, CardTextCatalog.Get("VAN_EX1_002", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_002", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.LEGENDARY,
                    cost: 6, attack: 4, health: 5, flags: new[] { GameTag.BATTLECRY, GameTag.ELITE }),
                Define("VAN_EX1_005", 69807, CardTextCatalog.Get("VAN_EX1_005", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_005", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.EPIC,
                    cost: 3, attack: 4, health: 2, flags: new[] { GameTag.BATTLECRY }),
                Define("VAN_EX1_009", 69811, CardTextCatalog.Get("VAN_EX1_009", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_009", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.RARE,
                    cost: 1, attack: 1, health: 1, races: new[] { Race.BEAST }),
                Define("VAN_EX1_045", 69826, CardTextCatalog.Get("VAN_EX1_045", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_045", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.RARE,
                    cost: 2, attack: 4, health: 5, flags: new[] { GameTag.CANT_ATTACK }),
                Define("VAN_EX1_085", 69840, CardTextCatalog.Get("VAN_EX1_085", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_085", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.RARE,
                    cost: 3, attack: 3, health: 3, flags: new[] { GameTag.BATTLECRY }),
                Define("VAN_EX1_170", 69874, CardTextCatalog.Get("VAN_EX1_170", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_170", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.RARE,
                    cost: 3, attack: 2, health: 3, races: new[] { Race.BEAST }, flags: new[] { GameTag.POISONOUS }),
                Define("VAN_EX1_522", 69961, CardTextCatalog.Get("VAN_EX1_522", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_522", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.ROGUE, CardType.MINION, Rarity.EPIC,
                    cost: 2, attack: 1, health: 1, flags: new[] { GameTag.STEALTH, GameTag.POISONOUS }),
                Define("VAN_EX1_258", 69901, CardTextCatalog.Get("VAN_EX1_258", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_258", "CARDTEXT", "JSON255"), CardSet.EXPERT1, CardClass.SHAMAN, CardType.MINION, Rarity.COMMON,
                    cost: 3, attack: 2, health: 4, flags: new[] { GameTag.TRIGGER_VISUAL }),
                Define("VAN_EX1_277", 68457, CardTextCatalog.Get("VAN_EX1_277", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_277", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.MAGE, CardType.SPELL, Rarity.FREE,
                    cost: 1, flags: new[] { GameTag.ImmuneToSpellpower }),
                Define("VAN_EX1_289", 69909, CardTextCatalog.Get("VAN_EX1_289", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_289", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.MAGE, CardType.SPELL, Rarity.COMMON,
                    cost: 3, flags: new[] { GameTag.SECRET }),
                Define("VAN_EX1_312", 69918, CardTextCatalog.Get("VAN_EX1_312", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_312", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.WARLOCK, CardType.SPELL, Rarity.EPIC,
                    cost: 8),
                Define("VAN_EX1_323", 69925, CardTextCatalog.Get("VAN_EX1_323", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_323", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.WARLOCK, CardType.MINION, Rarity.LEGENDARY,
                    cost: 9, attack: 3, health: 15, races: new[] { Race.DEMON }, flags: new[] { GameTag.BATTLECRY, GameTag.ELITE }),
                Define("VAN_EX1_365", 69938, CardTextCatalog.Get("VAN_EX1_365", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_365", "CARDTEXT", "JSON255"), CardSet.EXPERT1, CardClass.PALADIN, CardType.SPELL, Rarity.RARE,
                    cost: 5, flags: new[] { GameTag.AFFECTED_BY_SPELL_POWER }),
                Define("VAN_EX1_384", 69943, CardTextCatalog.Get("VAN_EX1_384", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_384", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.PALADIN, CardType.SPELL, Rarity.EPIC,
                    cost: 6, flags: new[] { GameTag.ImmuneToSpellpower }),
                Define("VAN_EX1_390", 69944, CardTextCatalog.Get("VAN_EX1_390", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_390", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON,
                    cost: 3, attack: 2, health: 3, flags: new[] { GameTag.TAUNT }),
                Define("VAN_EX1_393", 69947, CardTextCatalog.Get("VAN_EX1_393", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_393", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON,
                    cost: 2, attack: 2, health: 3),
                Define("VAN_EX1_412", 69957, CardTextCatalog.Get("VAN_EX1_412", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_412", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON,
                    cost: 3, attack: 3, health: 3),
                Define("VAN_EX1_414", 69958, CardTextCatalog.Get("VAN_EX1_414", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_414", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.WARRIOR, CardType.MINION, Rarity.LEGENDARY,
                    cost: 8, attack: 4, health: 9, flags: new[] { GameTag.CHARGE, GameTag.ELITE }),
                Define("VAN_EX1_572", 70980, CardTextCatalog.Get("VAN_EX1_572", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_572", "CARDTEXT", "JSON255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.LEGENDARY,
                    cost: 9, attack: 4, health: 12, races: new[] { Race.DRAGON }, flags: new[] { GameTag.TRIGGER_VISUAL, GameTag.ELITE }),
                Define("VAN_EX1_613", 70053, CardTextCatalog.Get("VAN_EX1_613", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_613", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.ROGUE, CardType.MINION, Rarity.LEGENDARY,
                    cost: 3, attack: 2, health: 2, flags: new[] { GameTag.COMBO, GameTag.ELITE }),
                Define("VAN_EX1_614", 70054, CardTextCatalog.Get("VAN_EX1_614", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_614", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.LEGENDARY,
                    cost: 6, attack: 7, health: 5, races: new[] { Race.DEMON }, flags: new[] { GameTag.TRIGGER_VISUAL, GameTag.ELITE }),
                Define("VAN_EX1_620", 70058, CardTextCatalog.Get("VAN_EX1_620", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_620", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.EPIC,
                    cost: 20, attack: 8, health: 8),
                Define("VAN_EX1_625", 70062, CardTextCatalog.Get("VAN_EX1_625", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_625", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.PRIEST, CardType.SPELL, Rarity.EPIC,
                    cost: 3),
                Define("VAN_NEW1_003", 68526, CardTextCatalog.Get("VAN_NEW1_003", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_NEW1_003", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.WARLOCK, CardType.SPELL, Rarity.FREE,
                    cost: 0),
                Define("VAN_CS2_009", 68311, CardTextCatalog.Get("VAN_CS2_009", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_CS2_009", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.SPELL, Rarity.FREE,
                    cost: 2),
                Define("VAN_CS2_097", 68368, CardTextCatalog.Get("VAN_CS2_097", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_CS2_097", "CARDTEXT", "JSON255"), CardSet.EXPERT1, CardClass.PALADIN, CardType.WEAPON, Rarity.FREE,
                    cost: 4, attack: 4, durability: 2, flags: new[] { GameTag.TRIGGER_VISUAL }),
                Define("VAN_EX1_134", 69860, CardTextCatalog.Get("VAN_EX1_134", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_134", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.ROGUE, CardType.MINION, Rarity.RARE,
                    cost: 3, attack: 3, health: 3, flags: new[] { GameTag.COMBO }),
                Define("VAN_EX1_609", 70049, CardTextCatalog.Get("VAN_EX1_609", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_609", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.HUNTER, CardType.SPELL, Rarity.COMMON,
                    cost: 2, flags: new[] { GameTag.SECRET }),
                Define("VAN_CS2_233", 69766, CardTextCatalog.Get("VAN_CS2_233", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_CS2_233", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.ROGUE, CardType.SPELL, Rarity.RARE,
                    cost: 2, flags: new[] { GameTag.AFFECTED_BY_SPELL_POWER }),
                Define("VAN_EX1_103", 69849, CardTextCatalog.Get("VAN_EX1_103", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_103", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.RARE,
                    cost: 3, attack: 2, health: 3, races: new[] { Race.MURLOC }, flags: new[] { GameTag.BATTLECRY }),
                Define("VAN_EX1_145", 69864, CardTextCatalog.Get("VAN_EX1_145", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_145", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.ROGUE, CardType.SPELL, Rarity.EPIC,
                    cost: 0),
                Define("VAN_EX1_165", 69872, CardTextCatalog.Get("VAN_EX1_165", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_165", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.MINION, Rarity.COMMON,
                    cost: 5, attack: 4, health: 4, flags: new[] { GameTag.CHOOSE_ONE }),
                Define("VAN_EX1_169", 68445, CardTextCatalog.Get("VAN_EX1_169", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_169", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.SPELL, Rarity.FREE,
                    cost: 0),
                Define("VAN_EX1_294", 69910, CardTextCatalog.Get("VAN_EX1_294", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_294", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.MAGE, CardType.SPELL, Rarity.COMMON,
                    cost: 3, flags: new[] { GameTag.SECRET }),
                Define("VAN_EX1_509", 69960, CardTextCatalog.Get("VAN_EX1_509", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_509", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.RARE,
                    cost: 1, attack: 1, health: 2, races: new[] { Race.MURLOC }, flags: new[] { GameTag.TRIGGER_VISUAL }),
                Define("VAN_EX1_536", 69965, CardTextCatalog.Get("VAN_EX1_536", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_536", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.HUNTER, CardType.WEAPON, Rarity.RARE,
                    cost: 3, attack: 3, durability: 2, flags: new[] { GameTag.TRIGGER_VISUAL }),
                Define("VAN_EX1_549", 69970, CardTextCatalog.Get("VAN_EX1_549", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_549", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.HUNTER, CardType.SPELL, Rarity.EPIC,
                    cost: 1),
                Define("VAN_EX1_571", 70981, CardTextCatalog.Get("VAN_EX1_571", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_571", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.SPELL, Rarity.EPIC,
                    cost: 6),
                Define("VAN_NEW1_008", 70077, CardTextCatalog.Get("VAN_NEW1_008", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_NEW1_008", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.MINION, Rarity.EPIC,
                    cost: 7, attack: 5, health: 5, flags: new[] { GameTag.CHOOSE_ONE }),
                Define("VAN_NEW1_014", 70080, CardTextCatalog.Get("VAN_NEW1_014", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_NEW1_014", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.ROGUE, CardType.MINION, Rarity.RARE,
                    cost: 4, attack: 4, health: 4, flags: new[] { GameTag.BATTLECRY }),
                Define("CORE_AT_037", 76289, CardTextCatalog.Get("CORE_AT_037", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_AT_037", "CARDTEXT", "XML255"), CardSet.CORE, CardClass.DRUID, CardType.SPELL, Rarity.COMMON,
                    cost: 1, spellSchool: 4, flags: new[] { GameTag.CHOOSE_ONE }),
                Define("CORE_OG_047", 69688, CardTextCatalog.Get("CORE_OG_047", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_OG_047", "CARDTEXT", "XML255"), CardSet.CORE, CardClass.DRUID, CardType.SPELL, Rarity.COMMON,
                    cost: 3, flags: new[] { GameTag.CHOOSE_ONE }),
                Define("Core_LOE_115", 113109, CardTextCatalog.Get("Core_LOE_115", "CARDNAME", "XML255"), CardTextCatalog.Get("Core_LOE_115", "CARDTEXT", "XML255"), CardSet.CORE, CardClass.DRUID, CardType.SPELL, Rarity.COMMON,
                    cost: 1, flags: new[] { GameTag.CHOOSE_ONE, GameTag.DISCOVER }),
                Define("WON_302", 103109, CardTextCatalog.Get("WON_302", "CARDNAME", "XML255"), CardTextCatalog.Get("WON_302", "CARDTEXT", "XML255"), CardSet.WONDERS, CardClass.DRUID, CardType.MINION, Rarity.RARE,
                    cost: 4, attack: 3, health: 4, flags: new[] { GameTag.CHOOSE_ONE }),
                Define("VAN_CS2_009e", 70454, CardTextCatalog.Get("VAN_CS2_009e", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_CS2_009e", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.ENCHANTMENT, Rarity.INVALID,
                    collectible: false),
                Define("VAN_EX1_145o", 70415, CardTextCatalog.Get("VAN_EX1_145o", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_145o", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.ROGUE, CardType.ENCHANTMENT, Rarity.INVALID,
                    collectible: false, flags: new[] { GameTag.CANT_BE_SILENCED, GameTag.TAG_ONE_TURN_EFFECT }),
                Define("VAN_EX1_165a", 70463, CardTextCatalog.Get("VAN_EX1_165a", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_165a", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.SPELL, Rarity.COMMON,
                    collectible: false, cost: 0, flags: new[] { GameTag.CHARGE }),
                Define("VAN_EX1_165b", 70465, CardTextCatalog.Get("VAN_EX1_165b", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_165b", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.SPELL, Rarity.COMMON,
                    collectible: false, cost: 0),
                Define("VAN_EX1_165t1", 70464, CardTextCatalog.Get("VAN_EX1_165t1", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_165t1", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.MINION, Rarity.COMMON,
                    collectible: false, cost: 5, attack: 4, health: 4, flags: new[] { GameTag.CHARGE }),
                Define("VAN_EX1_165t2", 70466, CardTextCatalog.Get("VAN_EX1_165t2", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_165t2", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.MINION, Rarity.COMMON,
                    collectible: false, cost: 5, attack: 4, health: 6, flags: new[] { GameTag.TAUNT }),
                Define("VAN_NEW1_008a", 70407, CardTextCatalog.Get("VAN_NEW1_008a", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_NEW1_008a", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.SPELL, Rarity.INVALID,
                    collectible: false, cost: 7),
                Define("VAN_NEW1_008b", 71500, CardTextCatalog.Get("VAN_NEW1_008b", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_NEW1_008b", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.SPELL, Rarity.INVALID,
                    collectible: false, cost: 7),
                Define("VAN_EX1_tk9b", 71310, CardTextCatalog.Get("VAN_EX1_tk9b", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_tk9b", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DRUID, CardType.MINION, Rarity.INVALID,
                    collectible: false, cost: 1, attack: 2, health: 2, flags: new[] { GameTag.CHARGE, GameTag.TRIGGER_VISUAL }),
                Define("CFM_066e", 958066, CardTextCatalog.Get("CFM_066", "CARDNAME", "XML255"), "Your next <b>Secret</b> this turn costs (1).", CardSet.GANGS, CardClass.MAGE, CardType.ENCHANTMENT, Rarity.INVALID,
                    collectible: false, flags: new[] { GameTag.TAG_ONE_TURN_EFFECT }),
            };
        }

        private static Card Define(string id, int assetId, string name, string text,
            CardSet set, CardClass cardClass, CardType type, Rarity rarity,
            bool collectible = true, int cost = -1, int attack = -1, int health = -1, int durability = -1,
            Race[] races = null, int spellSchool = 0, int overload = 0,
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
            if (collectible) tags.Add(new Tag(GameTag.COLLECTIBLE, 1));
            if (cost >= 0) tags.Add(new Tag(GameTag.COST, cost));
            if (attack >= 0) tags.Add(new Tag(GameTag.ATK, attack));
            if (health >= 0) tags.Add(new Tag(GameTag.HEALTH, health));
            if (durability >= 0) tags.Add(new Tag(GameTag.DURABILITY, durability));
            if (races != null && races.Length > 0) tags.Add(new Tag(GameTag.CARDRACE, (int)races[0]));
            if (spellSchool > 0) tags.Add(new Tag(GameTag.SPELL_SCHOOL, spellSchool));
            if (overload > 0) tags.Add(new Tag(GameTag.OVERLOAD, overload));
            foreach (GameTag flag in flags) tags.Add(new Tag(flag, 1));
            var card = new Card(id, assetId, tags.ToArray(),
                new Dictionary<PlayReq, int>(), new string[0], new Tag[0]);
            if (races != null)
                for (int i = 1; i < races.Length; i++) card.AddRace(races[i]);
            return card;
        }
    }
}
