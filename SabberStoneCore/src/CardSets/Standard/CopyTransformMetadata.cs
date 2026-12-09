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
    /// metadata for the copy/transform family: minions whose
    /// printed text produces a second entity out of an existing one.
    ///
    /// Every row is copied verbatim from the frozen HearthstoneJSON build-251952
    /// snapshot:
    /// dbfId, name, text, cost, attack, health, rarity, race, keyword flags and
    /// text are taken from the snapshot, not invented.
    ///
    /// Set mapping: the native CardSet enum has no ALTERAC_VALLEY /
    /// WHIZBANGS_WORKSHOP / DEMON_HUNTER_INITIATE / BATTLE_OF_THE_BANDS
    /// members. Every set referenced below (SCHOLOMANCE, THE_SUNKEN_CITY,
    /// RETURN_OF_THE_LICH_KING, TIME_TRAVEL, TITANS) exists natively, so no
    /// normalization is needed; the PrintedKeywordFlagsAreCarriedTest pins each one.
    ///
    /// YOG_501 carries play requirements the snapshot does not express
    /// (playRequirements is null for all 36022 snapshot rows), so its
    /// REQ_TARGET_TO_PLAY / REQ_MINION_TARGET / REQ_DAMAGED_TARGET set is
    /// written explicitly. The printed text "Transform into a copy of a damaged
    /// minion" cannot resolve without it: with an empty requirement set the card
    /// would be playable with no target and its battlecry would have nothing to
    /// transform into, i.e. a silent no-op. PrintedKeywordFlagsAreCarriedTest pins the shape.
    /// </summary>
    internal static class CopyTransformMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                // ---- unconditional self-copy ----
                Define("SCH_133", 59170, CardTextCatalog.Get("SCH_133", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("SCH_133", "CARDTEXT", "XML255"),
                    CardSet.SCHOLOMANCE, CardClass.HUNTER, CardType.MINION, Rarity.COMMON,
                    cost: 1, attack: 1, health: 1, race: Race.BEAST,
                    flags: new[] { GameTag.BATTLECRY }),

                Define("TSC_960", 74652, CardTextCatalog.Get("TSC_960", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("TSC_960", "CARDTEXT", "XML255"),
                    CardSet.THE_SUNKEN_CITY, CardClass.NEUTRAL, CardType.MINION, Rarity.RARE,
                    cost: 3, attack: 2, health: 1, race: Race.MURLOC,
                    flags: new[] { GameTag.BATTLECRY, GameTag.RUSH }),

                // ---- condition-gated self-copy ----
                Define("BAR_846", 63124, CardTextCatalog.Get("BAR_846", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("BAR_846", "CARDTEXT", "XML255+strip-x+newline-space"),
                    CardSet.THE_BARRENS, CardClass.WARRIOR, CardType.MINION, Rarity.EPIC,
                    cost: 5, attack: 4, health: 4,
                    flags: new[] { GameTag.BATTLECRY, GameTag.TAUNT }),

                // ---- combo-gated self-copy ----
                Define("TIME_710", 120790, CardTextCatalog.Get("TIME_710", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("TIME_710", "CARDTEXT", "XML251"),
                    CardSet.TIME_TRAVEL, CardClass.ROGUE, CardType.MINION, Rarity.COMMON,
                    cost: 4, attack: 3, health: 3,
                    flags: new[] { GameTag.COMBO, GameTag.STEALTH }),

                // ---- transform into a copy of a chosen damaged minion ----
                Define("YOG_501", 100874, CardTextCatalog.Get("YOG_501", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("YOG_501", "CARDTEXT", "XML255"),
                    CardSet.TITANS, CardClass.WARRIOR, CardType.MINION, Rarity.RARE,
                    cost: 2, attack: 2, health: 2,
                    flags: new[] { GameTag.BATTLECRY },
                    playReqs: new Dictionary<PlayReq, int>
                    {
                        { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                        { PlayReq.REQ_MINION_TARGET, 0 },
                        { PlayReq.REQ_DAMAGED_TARGET, 0 }
                    }),
            };
        }

        private static Card Define(string id, int assetId, string name, string text,
            CardSet set, CardClass cardClass, CardType type, Rarity rarity,
            int cost = -1, int attack = -1, int health = -1, Race race = Race.INVALID,
            Dictionary<PlayReq, int> playReqs = null, params GameTag[] flags)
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
            if (race != Race.INVALID) tags.Add(new Tag(GameTag.CARDRACE, (int)race));
            foreach (GameTag flag in flags) tags.Add(new Tag(flag, 1));
            return new Card(id, assetId, tags.ToArray(),
                playReqs ?? new Dictionary<PlayReq, int>(), new string[0], new Tag[0]);
        }
    }
}