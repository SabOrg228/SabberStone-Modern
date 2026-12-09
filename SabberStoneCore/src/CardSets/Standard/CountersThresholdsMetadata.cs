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
    /// metadata for the counter/threshold/for-each family.
    ///
    /// Every row is taken verbatim from the frozen HearthstoneJSON build-251952
    /// snapshot:
    /// dbfId, name, cost, attack, health, rarity, race, keyword flags and text are
    /// copied, not invented. The non-collectible enchantment children used by the
    /// effects (CATA_138e, ETC_410e, BT_132e, BAR_313e) are registered from the
    /// snapshot as well so AddEnchantmentTask resolves exact IDs; the CORE printing
    /// of Priest of An'she has no separate child enchantment in the build and
    /// reuses BAR_313e.
    ///
    /// Set mapping: the native CardSet enum has no ALTERAC_VALLEY / STORMWIND /
    /// REVENDRETH / BATTLE_OF_THE_BANDS members. Following
    /// ConditionalBattlecriesMetadata and
    /// CopyTransformMetadata, ALTERAC_VALLEY printings map to
    /// CardSet.RETURN_OF_THE_LICH_KING, STORMWIND / BATTLE_OF_THE_BANDS printings
    /// map to CardSet.EXPERT1, and REVENDRETH printings map to CardSet.WONDERS.
    /// Only the set field is normalized.
    /// </summary>
    internal static class CountersThresholdsMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                // --------------------------------------------------------------
                // cost-for-each
                // --------------------------------------------------------------
                Define("AV_134", 70238, CardTextCatalog.Get("AV_134", "CARDNAME", "XML255"), CardTextCatalog.Get("AV_134", "CARDTEXT", "XML255"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.NEUTRAL, CardType.MINION, Rarity.RARE, true, cost: 4, attack: 3, health: 3),
                Define("AV_265", 67894, CardTextCatalog.Get("AV_265", "CARDNAME", "XML255"), CardTextCatalog.Get("AV_265", "CARDTEXT", "XML255"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.DEMONHUNTER, CardType.MINION, Rarity.EPIC, true, cost: 13, attack: 8, health: 8, race: Race.DEMON),
                Define("DMF_060", 61461, CardTextCatalog.Get("DMF_060", "CARDNAME", "XML255"), CardTextCatalog.Get("DMF_060", "CARDTEXT", "XML255"), CardSet.DARKMOON_FAIRE, CardClass.DRUID, CardType.MINION, Rarity.RARE, true, cost: 7, attack: 4, health: 4, race: Race.BEAST, flags: new[] { GameTag.RUSH }),
                Define("RLK_651", 85046, CardTextCatalog.Get("RLK_651", "CARDNAME", "XML255"), CardTextCatalog.Get("RLK_651", "CARDTEXT", "XML255"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.DRUID, CardType.MINION, Rarity.COMMON, true, cost: 8, attack: 4, health: 6, race: Race.UNDEAD, flags: new[] { GameTag.TAUNT }),
                Define("SW_062", 64710, CardTextCatalog.Get("SW_062", "CARDNAME", "XML255"), CardTextCatalog.Get("SW_062", "CARDTEXT", "JSON255"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.RARE, true, cost: 10, attack: 5, health: 4, flags: new[] { GameTag.RUSH }),

                // --------------------------------------------------------------
                // for-each buffs
                // --------------------------------------------------------------
                Define("CATA_138", 122988, CardTextCatalog.Get("CATA_138", "CARDNAME", "XML255"), CardTextCatalog.Get("CATA_138", "CARDTEXT", "XML255"), CardSet.CATACLYSM, CardClass.DRUID, CardType.SPELL, Rarity.COMMON, true, cost: 3),
                Define("REV_242", 77057, CardTextCatalog.Get("REV_242", "CARDNAME", "XML255"), CardTextCatalog.Get("REV_242", "CARDTEXT", "XML255"), CardSet.WONDERS, CardClass.WARLOCK, CardType.MINION, Rarity.COMMON, true, cost: 1, attack: 1, health: 3),
                Define("ETC_410", 90608, CardTextCatalog.Get("ETC_410", "CARDNAME", "XML255"), "<b>Rush</b>\n<b>Battlecry:</b> Gain +1/+1\nfor each minion that died this turn.", CardSet.EXPERT1, CardClass.DEMONHUNTER, CardType.MINION, Rarity.RARE, true, cost: 2, attack: 1, health: 1, race: Race.NAGA, flags: new[] { GameTag.RUSH, GameTag.BATTLECRY }),

                // --------------------------------------------------------------
                // threshold costs
                // --------------------------------------------------------------
                Define("BT_132", 56684, CardTextCatalog.Get("BT_132", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_132", "CARDTEXT", "XML255"), CardSet.BLACK_TEMPLE, CardClass.DRUID, CardType.SPELL, Rarity.RARE, true, cost: 2),
                Define("BT_134", 56686, CardTextCatalog.Get("BT_134", "CARDNAME", "XML255"), "Deal $3 damage to\xa0a minion.\nCosts (0) if you have at least 7 Mana Crystals.", CardSet.BLACK_TEMPLE, CardClass.DRUID, CardType.SPELL, Rarity.COMMON, true, cost: 3),

                // --------------------------------------------------------------
                // threshold battlecries
                // --------------------------------------------------------------
                // Only the CORE printing of Priest of An'she is in scope: the
                // Barrens printing BAR_313 is quarantined by and must
                // keep card.Implemented == false. BAR_313e (Sun's Strength) is the
                // native enchantment both printings use; CORE_BAR_313 shares it.
                Define("CORE_BAR_313", 129172, CardTextCatalog.Get("CORE_BAR_313", "CARDNAME", "XML255"), CardTextCatalog.Get("CORE_BAR_313", "CARDTEXT", "NXML255"), CardSet.CORE, CardClass.PRIEST, CardType.MINION, Rarity.EPIC, true, cost: 5, attack: 5, health: 5, flags: new[] { GameTag.TAUNT, GameTag.BATTLECRY }),
                Define("BAR_547", 63064, CardTextCatalog.Get("BAR_547", "CARDNAME", "XML255"), "[x]<b>Battlecry:</b> If you've dealt 10\ndamage with your Hero Power\n this game, deal 10 damage\nto all enemies.", CardSet.THE_BARRENS, CardClass.MAGE, CardType.MINION, Rarity.LEGENDARY, true, cost: 8, attack: 8, health: 8, race: Race.UNDEAD, flags: new[] { GameTag.BATTLECRY }),

                // --------------------------------------------------------------
                // Native enchantments used by the effects above. These are not
                // collectible roots; they are registered so AddEnchantmentTask can
                // resolve the exact snapshot IDs.
                // --------------------------------------------------------------
                Enchant("CATA_138e", 127198, "Tree Hugged", "Increased stats.", CardSet.CATACLYSM, CardClass.NEUTRAL),
                Enchant("ETC_410e", 90609, "Piercing", "+1/+1.", CardSet.EXPERT1, CardClass.DEMONHUNTER),
                Enchant("BT_132e", 57976, "Ironbark", "+1/+3 and <b>Taunt</b>.", CardSet.BLACK_TEMPLE, CardClass.DRUID),
                Enchant("BAR_313e", 62882, "Sun's Strength", "+3/+3.", CardSet.THE_BARRENS, CardClass.PRIEST),
            };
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