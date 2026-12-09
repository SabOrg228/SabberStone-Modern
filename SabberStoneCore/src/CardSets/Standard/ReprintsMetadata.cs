// Hearthstone game data © Blizzard Entertainment. All rights reserved.
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// metadata for 24 collectible reprints that the HearthstoneJSON
    /// build-251952 snapshot carries but the engine card table did not. Each one
    /// matches an already-tested source card by name, text, type, class and stats
    ///
    /// LegacyStubsCardsGen registers the source CardDef under the alias.
    ///
    /// Every row is copied from enUS.cards.json of the snapshot: dbfId, name, text,
    /// cost, attack, health/durability, rarity, races, mechanics, spell school and
    /// rune cost. Set mapping: the native CardSet enum has no VANILLA,
    /// BATTLE_OF_THE_BANDS or REVENDRETH members, so VANILLA and BATTLE_OF_THE_BANDS
    /// go to EXPERT1 (their source cards' set) and REVENDRETH goes to WONDERS
    /// (Maze Guide's later printing).
    /// </summary>
    internal static class ReprintsMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                // AT_123
                Define("CORE_AT_123", 120524, CardTextCatalog.Get("CORE_AT_123", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_AT_123", "CARDTEXT", "XML255"), CardSet.CORE, CardClass.NEUTRAL, CardType.MINION, Rarity.LEGENDARY,
                    cost: 7, attack: 6, health: 6, races: new[] { Race.UNDEAD, Race.DRAGON }, flags: new[] { GameTag.DEATHRATTLE, GameTag.TAUNT, GameTag.ELITE }),
                // BAR_812
                Define("CORE_BAR_812", 120392, CardTextCatalog.Get("CORE_BAR_812", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_BAR_812", "CARDTEXT", "XML255"), CardSet.CORE, CardClass.MAGE, CardType.SPELL, Rarity.COMMON,
                    cost: 3, spellSchool: 3, flags: new[] { GameTag.SECRET }),
                // -
                Define("CORE_DRG_024", 127088, CardTextCatalog.Get("CORE_DRG_024", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_DRG_024", "CARDTEXT", "NXML255"), CardSet.CORE, CardClass.WARRIOR, CardType.MINION, Rarity.COMMON,
                    cost: 1, attack: 1, health: 2, races: new[] { Race.PIRATE }, flags: new[] { GameTag.BATTLECRY }),
                // DRG_256
                Define("CORE_DRG_256", 102191, CardTextCatalog.Get("CORE_DRG_256", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_DRG_256", "CARDTEXT", "NXML255"), CardSet.CORE, CardClass.HUNTER, CardType.MINION, Rarity.LEGENDARY,
                    cost: 4, attack: 3, health: 5, races: new[] { Race.MECHANICAL }, flags: new[] { GameTag.TRIGGER_VISUAL, GameTag.ELITE }),
                // DRG_403
                Define("CORE_DRG_403", 120433, CardTextCatalog.Get("CORE_DRG_403", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_DRG_403", "CARDTEXT", "JSON255"), CardSet.CORE, CardClass.NEUTRAL, CardType.MINION, Rarity.EPIC,
                    cost: 3, attack: 3, health: 3, flags: new[] { GameTag.BATTLECRY }),
                // EX1_383
                Define("CORE_EX1_383", 69613, CardTextCatalog.Get("CORE_EX1_383", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_EX1_383", "CARDTEXT", "NJSON255"), CardSet.CORE, CardClass.PALADIN, CardType.MINION, Rarity.LEGENDARY,
                    cost: 8, attack: 8, health: 8, flags: new[] { GameTag.DEATHRATTLE, GameTag.DIVINE_SHIELD, GameTag.TAUNT, GameTag.ELITE }),
                // LOE_039
                Define("CORE_LOE_039", 86548, CardTextCatalog.Get("CORE_LOE_039", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_LOE_039", "CARDTEXT", "NXML255"), CardSet.CORE, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON,
                    cost: 3, attack: 3, health: 4, races: new[] { Race.MECHANICAL, Race.BEAST }, flags: new[] { GameTag.BATTLECRY, GameTag.DISCOVER }),
                // -
                Define("CORE_TRL_345", 87920, CardTextCatalog.Get("CORE_TRL_345", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_TRL_345", "CARDTEXT", "JSON255"), CardSet.CORE, CardClass.SHAMAN, CardType.MINION, Rarity.LEGENDARY,
                    cost: 6, attack: 4, health: 6, races: new[] { Race.BEAST }, flags: new[] { GameTag.BATTLECRY, GameTag.ELITE }),
                // -
                Define("CORE_ULD_133", 129170, CardTextCatalog.Get("CORE_ULD_133", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_ULD_133", "CARDTEXT", "NXML255"), CardSet.CORE, CardClass.DRUID, CardType.MINION, Rarity.EPIC,
                    cost: 2, attack: 1, health: 4, flags: new[] { GameTag.TRIGGER_VISUAL }),
                // ULD_165
                Define("CORE_ULD_165", 129221, CardTextCatalog.Get("CORE_ULD_165", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_ULD_165", "CARDTEXT", "XML255"), CardSet.CORE, CardClass.WARLOCK, CardType.MINION, Rarity.EPIC,
                    cost: 6, attack: 7, health: 5, races: new[] { Race.DEMON }, flags: new[] { GameTag.BATTLECRY }),
                // ULD_178
                Define("CORE_ULD_178", 111464, CardTextCatalog.Get("CORE_ULD_178", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_ULD_178", "CARDTEXT", "XML255"), CardSet.CORE, CardClass.NEUTRAL, CardType.MINION, Rarity.LEGENDARY,
                    cost: 7, attack: 7, health: 7, races: new[] { Race.ELEMENTAL }, flags: new[] { GameTag.BATTLECRY, GameTag.ELITE }),
                // ULD_280
                Define("CORE_ULD_280", 129343, CardTextCatalog.Get("CORE_ULD_280", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_ULD_280", "CARDTEXT", "JSON255"), CardSet.CORE, CardClass.ROGUE, CardType.MINION, Rarity.RARE,
                    cost: 4, attack: 4, health: 4, races: new[] { Race.PIRATE }, flags: new[] { GameTag.DEATHRATTLE }),
                // -
                Define("CORE_WON_096", 120467, CardTextCatalog.Get("CORE_WON_096", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_WON_096", "CARDTEXT", "XML251"), CardSet.CORE, CardClass.WARLOCK, CardType.MINION, Rarity.COMMON,
                    cost: 2, attack: 2, health: 3, races: new[] { Race.UNDEAD }, flags: new[] { GameTag.BATTLECRY, GameTag.DISCOVER }),
                // CORE_DMF_067
                Define("DMF_067", 61622, CardTextCatalog.Get("DMF_067", "CARDNAME", "XML255"), CardTextCatalog.Get("DMF_067", "CARDTEXT", "NXML255"), CardSet.DARKMOON_FAIRE, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON,
                    cost: 2, attack: 2, health: 3, races: new[] { Race.MURLOC }, flags: new[] { GameTag.BATTLECRY, GameTag.DEATHRATTLE }),
                // CORE_ETC_523
                Define("ETC_523", 90484, CardTextCatalog.Get("ETC_523", "CARDNAME", "XML255"), CardTextCatalog.Get("ETC_523", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.DEATHKNIGHT, CardType.MINION, Rarity.RARE,
                    cost: 3, attack: 3, health: 4, races: new[] { Race.UNDEAD }, costBlood: 2, flags: new[] { GameTag.TAUNT }),
                // CORE_REV_308
                Define("REV_308", 77491, CardTextCatalog.Get("REV_308", "CARDNAME", "XML255"), CardTextCatalog.Get("REV_308", "CARDTEXT", "NXML255"), CardSet.WONDERS, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON,
                    cost: 2, attack: 1, health: 1, flags: new[] { GameTag.BATTLECRY }),
                // EX1_112
                Define("VAN_EX1_112", 68539, CardTextCatalog.Get("VAN_EX1_112", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_EX1_112", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.LEGENDARY,
                    cost: 6, attack: 6, health: 6, flags: new[] { GameTag.BATTLECRY, GameTag.ELITE }),
                // -
                Define("VAN_NEW1_016", 68549, CardTextCatalog.Get("VAN_NEW1_016", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_NEW1_016", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.EPIC,
                    cost: 2, attack: 1, health: 1, races: new[] { Race.BEAST }, flags: new[] { GameTag.BATTLECRY }),
                // PRO_001
                Define("VAN_PRO_001", 68550, CardTextCatalog.Get("VAN_PRO_001", "CARDNAME", "XML255"), CardTextCatalog.Get("VAN_PRO_001", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.LEGENDARY,
                    cost: 5, attack: 5, health: 5, flags: new[] { GameTag.BATTLECRY, GameTag.ELITE }),
                // -
                Define("WON_096", 102639, CardTextCatalog.Get("WON_096", "CARDNAME", "XML255"), CardTextCatalog.Get("WON_096", "CARDTEXT", "XML251"), CardSet.WONDERS, CardClass.WARLOCK, CardType.MINION, Rarity.COMMON,
                    cost: 2, attack: 2, health: 3, races: new[] { Race.UNDEAD }, flags: new[] { GameTag.BATTLECRY, GameTag.DISCOVER }),
                // GVG_046
                Define("WON_162", 102981, CardTextCatalog.Get("WON_162", "CARDNAME", "XML255"), CardTextCatalog.Get("WON_162", "CARDTEXT", "XML255"), CardSet.WONDERS, CardClass.HUNTER, CardType.MINION, Rarity.RARE,
                    cost: 3, attack: 1, health: 5, races: new[] { Race.BEAST }, flags: new[] { GameTag.TAUNT }),
                // -
                Define("WON_318", 103221, CardTextCatalog.Get("WON_318", "CARDNAME", "XML255"), CardTextCatalog.Get("WON_318", "CARDTEXT", "JSON255"), CardSet.WONDERS, CardClass.ROGUE, CardType.WEAPON, Rarity.EPIC,
                    cost: 2, attack: 1, durability: 3),
                // GVG_050
                Define("WON_325", 103228, CardTextCatalog.Get("WON_325", "CARDNAME", "XML255"), CardTextCatalog.Get("WON_325", "CARDTEXT", "XML255"), CardSet.WONDERS, CardClass.WARRIOR, CardType.SPELL, Rarity.EPIC,
                    cost: 2),
                // -
                Define("WON_334", 103237, CardTextCatalog.Get("WON_334", "CARDNAME", "XML255"), CardTextCatalog.Get("WON_334", "CARDTEXT", "XML255"), CardSet.WONDERS, CardClass.PALADIN, CardType.MINION, Rarity.EPIC,
                    cost: 5, attack: 5, health: 5, flags: new[] { GameTag.BATTLECRY }),
            };
        }

        private static Card Define(string id, int assetId, string name, string text,
            CardSet set, CardClass cardClass, CardType type, Rarity rarity,
            int cost = -1, int attack = -1, int health = -1, int durability = -1,
            Race[] races = null, int spellSchool = 0, int costBlood = 0,
            params GameTag[] flags)
        {
            var tags = new List<Tag>
            {
                new Tag(GameTag.CARDNAME, name),
                new Tag(GameTag.CARDTEXT, text),
                new Tag(GameTag.CARD_SET, (int)set),
                new Tag(GameTag.CLASS, (int)cardClass),
                new Tag(GameTag.CARDTYPE, (int)type),
                new Tag(GameTag.RARITY, (int)rarity),
                new Tag(GameTag.COLLECTIBLE, 1)
            };
            if (cost >= 0) tags.Add(new Tag(GameTag.COST, cost));
            if (attack >= 0) tags.Add(new Tag(GameTag.ATK, attack));
            if (health >= 0) tags.Add(new Tag(GameTag.HEALTH, health));
            if (durability >= 0) tags.Add(new Tag(GameTag.DURABILITY, durability));
            if (races != null && races.Length > 0) tags.Add(new Tag(GameTag.CARDRACE, (int)races[0]));
            if (spellSchool > 0) tags.Add(new Tag(GameTag.SPELL_SCHOOL, spellSchool));
            if (costBlood > 0) tags.Add(new Tag(GameTag.COST_BLOOD, costBlood));
            foreach (GameTag flag in flags) tags.Add(new Tag(flag, 1));
            var card = new Card(id, assetId, tags.ToArray(),
                new Dictionary<PlayReq, int>(), new string[0], new Tag[0]);
            if (races != null)
                for (int i = 1; i < races.Length; i++) card.AddRace(races[i]);
            return card;
        }
    }
}
