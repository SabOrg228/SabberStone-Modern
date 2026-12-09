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
    /// metadata for the conditional battlecry/deathrattle family:
    /// effects whose result depends on observable state rather than on a random
    /// pool or a per-turn history.
    ///
    /// Every row is taken verbatim from the frozen HearthstoneJSON build-251952
    /// snapshot: dbfId,
    /// name, cost, attack, health, rarity, race, keyword flags and text are copied,
    /// not invented. Roots whose condition needs a primitive that the engine does not support
    /// (aura-on-absence, summon-a-copy-of-self, per-turn history, random pool) are
    /// NOT part of this card set: an unknown dependency keeps the card out of the
    /// executable volume. See candidate-screen.jsonl for each reason.
    ///
    /// Set mapping: the native CardSet enum has no LEGACY / ALTERAC_VALLEY /
    /// BATTLE_OF_THE_BANDS members. Following FixedSummonsMetadata,
    /// DeterministicDeathrattlesMetadata and
    /// SimpleEffectsMetadata, ALTERAC_VALLEY printings map to
    /// CardSet.RETURN_OF_THE_LICH_KING and LEGACY / STORMWIND /
    /// BATTLE_OF_THE_BANDS printings to CardSet.EXPERT1. Only the set field is
    /// normalized; no other field is reinterpreted.
    /// </summary>
    internal static class ConditionalBattlecriesMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                // conditional-battlecry-hero-state
                Define("SW_071", 64719, CardTextCatalog.Get("SW_071", "CARDNAME", "XML255"), CardTextCatalog.Get("SW_071", "CARDTEXT", "XML255+strip-x+newline-space"), CardSet.EXPERT1, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, cost: 5, attack: 4, health: 6, flags: new[] { GameTag.BATTLECRY }),
                Define("MAW_028", 79771, CardTextCatalog.Get("MAW_028", "CARDNAME", "XML255"), CardTextCatalog.Get("MAW_028", "CARDTEXT", "XML255"), CardSet.EXPERT1, CardClass.WARRIOR, CardType.MINION, Rarity.COMMON, true, cost: 5, attack: 4, health: 4, flags: new[] { GameTag.BATTLECRY, GameTag.TAUNT }),

                // conditional-battlecry-board-state
                Define("ETC_035", 87682, CardTextCatalog.Get("ETC_035", "CARDNAME", "XML255"), "[x]<b>Taunt</b>\n<b>Battlecry:</b> If you control no other minions, gain +2/+2 and <b>Rush</b>.", CardSet.EXPERT1, CardClass.WARRIOR, CardType.MINION, Rarity.COMMON, true, cost: 5, attack: 5, health: 5, race: Race.DRAGON, flags: new[] { GameTag.BATTLECRY, GameTag.TAUNT }),
                Define("ETC_034", 87681, CardTextCatalog.Get("ETC_034", "CARDNAME", "XML255"), CardTextCatalog.Get("ETC_034", "CARDTEXT", "XML255+newline-space"), CardSet.EXPERT1, CardClass.WARLOCK, CardType.MINION, Rarity.COMMON, true, cost: 5, attack: 4, health: 6, race: Race.DEMON, flags: new[] { GameTag.BATTLECRY }),
                Define("AV_125", 70225, CardTextCatalog.Get("AV_125", "CARDNAME", "XML255"), CardTextCatalog.Get("AV_125", "CARDTEXT", "XML255+underscore-nbsp+collapse-ws"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, cost: 4, attack: 4, health: 4, race: Race.UNDEAD, flags: new[] { GameTag.BATTLECRY }),
                Define("TTN_080", 97051, CardTextCatalog.Get("TTN_080", "CARDNAME", "XML255"), "[x]<b>Rush</b>\n<b>Battlecry:</b> If you control a minion with 4 or more Attack, gain +2/+2.", CardSet.TITANS, CardClass.HUNTER, CardType.MINION, Rarity.COMMON, true, cost: 3, attack: 3, health: 3, flags: new[] { GameTag.BATTLECRY, GameTag.RUSH }),
                Define("BT_140", 56734, CardTextCatalog.Get("BT_140", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_140", "CARDTEXT", "XML255"), CardSet.BLACK_TEMPLE, CardClass.WARRIOR, CardType.MINION, Rarity.COMMON, true, cost: 3, attack: 3, health: 3, flags: new[] { GameTag.BATTLECRY }),

                // conditional-deathrattle-turn-state
                Define("RLK_113", 80019, CardTextCatalog.Get("RLK_113", "CARDNAME", "XML255"), CardTextCatalog.Get("RLK_113", "CARDTEXT", "XML255"), CardSet.RETURN_OF_THE_LICH_KING, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, true, cost: 3, attack: 4, health: 3, race: Race.UNDEAD, flags: new[] { GameTag.DEATHRATTLE }),

                // Native enchantments used by the conditional effects above. These
                // are not collectible roots; they are registered so that
                // AddEnchantmentTask can resolve the exact snapshot IDs instead of an
                // invented placeholder.
                Enchant("SW_071e", 64771, "Defend the King!", "+2/+4 and <b>Taunt</b>", CardSet.EXPERT1, CardClass.NEUTRAL),
                Enchant("MAW_028e2", 86899, "This Man Is Charged!", "+4/+4.", CardSet.EXPERT1, CardClass.WARRIOR),
                Enchant("ETC_035e", 87683, "Drum Solo", "+2/+2.", CardSet.EXPERT1, CardClass.WARRIOR),
                Enchant("AV_125e", 80081, "Shielded", "+2/+2.", CardSet.RETURN_OF_THE_LICH_KING, CardClass.NEUTRAL),
                Enchant("TTN_080e1", 98305, "Seeking Myth", "+2/+2.", CardSet.TITANS, CardClass.NEUTRAL),
                Enchant("BT_140e", 56748, "Worg-mounted", "+1/+1 and <b>Rush</b>.", CardSet.BLACK_TEMPLE, CardClass.NEUTRAL),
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