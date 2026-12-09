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
    /// metadata for the random-pool family: minions and spells whose
    /// printed text resolves a random choice inside the engine and gives the player
    /// no offer to accept.
    ///
    /// Every row is copied verbatim from the frozen HearthstoneJSON build-251952
    /// snapshot:
    /// dbfId, name, text, cost, attack, health, rarity, race, mechanics and collectible
    /// are taken from that file, not invented. PoolIsNotAnEmptyFilterTest pins each one
    /// against the engine's own card table.
    ///
    /// Set mapping. The native CardSet enum (SabberStoneCore/src/Enums/Native.cs)
    /// has no STORMWIND, REVENDRETH, ALTERAC_VALLEY or WHIZBANGS_WORKSHOP members, so
    /// those printings cannot be normalized onto a live set without inventing a
    /// mapping decision. Every set referenced below already exists natively:
    /// RETURN_OF_THE_LICH_KING, TITANS, SCHOLOMANCE, CORE and DARKMOON_FAIRE. No
    /// normalization was needed, and PoolIsNotAnEmptyFilterTest asserts each set so a
    /// future enum change cannot silently drift the mapping.
    ///
    /// Why printRequirements are empty for all six roots. None of the six printed
    /// texts names a target ("a random enemy", "a random enemy minion", "a random
    /// N-Cost minion" are all engine-side resolutions, not choices). The snapshot
    /// itself carries playRequirements = null for all 36022 rows, so writing a
    /// REQ_TARGET_TO_PLAY here would be an invention: it would make
    /// Card.MustHaveTargetToPlay true and Controller.GetPlayCardTasks would then
    /// refuse to offer the card at all (the same trap documented for
    /// locations). PoolIsNotAnEmptyFilterTest asserts MustHaveTargetToPlay is false for
    /// every root.
    ///
    /// TRIGGER_VISUAL is a rules-client keyword, not a rules effect. It is carried
    /// verbatim from the snapshot for Runaway Blackwing so the printed text matches
    /// the source data, but it adds no behavior of its own; the effect is the
    /// TURN_END trigger, not the flag.
    /// </summary>
    internal static class RandomPoolMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                // ---- deathrattle: damage to a random enemy (hero included) ----
                Define("RLK_029", 78329, CardTextCatalog.Get("RLK_029", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("RLK_029", "CARDTEXT", "XML255"),
                    CardSet.RETURN_OF_THE_LICH_KING, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON,
                    cost: 6, attack: 4, health: 6, race: Race.UNDEAD,
                    flags: new[] { GameTag.TAUNT, GameTag.DEATHRATTLE }),

                // ---- battlecry: damage to a random enemy MINION only ----
                Define("TTN_456", 97397, CardTextCatalog.Get("TTN_456", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("TTN_456", "CARDTEXT", "XML255"),
                    CardSet.TITANS, CardClass.WARLOCK, CardType.MINION, Rarity.COMMON,
                    cost: 2, attack: 2, health: 2,
                    flags: new[] { GameTag.LIFESTEAL, GameTag.BATTLECRY }),

                // ---- deathrattle: summon a random 7-Cost minion ----
                Define("SCH_711", 59948, CardTextCatalog.Get("SCH_711", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("SCH_711", "CARDTEXT", "XML255"),
                    CardSet.SCHOLOMANCE, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON,
                    cost: 8, attack: 8, health: 8, race: Race.DRAGON,
                    flags: new[] { GameTag.DEATHRATTLE }),

                // ---- battlecry: summon a random 2-Cost minion ----
                Define("CORE_REV_308", 118076, CardTextCatalog.Get("CORE_REV_308", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("CORE_REV_308", "CARDTEXT", "NXML255"),
                    CardSet.CORE, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON,
                    cost: 2, attack: 1, health: 1,
                    flags: new[] { GameTag.BATTLECRY }),

                // ---- end of your turn: damage to a random enemy minion ----
                Define("YOP_034", 61972, CardTextCatalog.Get("YOP_034", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("YOP_034", "CARDTEXT", "NXML255"),
                    CardSet.DARKMOON_FAIRE, CardClass.NEUTRAL, CardType.MINION, Rarity.RARE,
                    cost: 10, attack: 10, health: 10, race: Race.DRAGON,
                    flags: new[] { GameTag.TRIGGER_VISUAL }),

                Define("CORE_YOP_034", 121240, CardTextCatalog.Get("CORE_YOP_034", "CARDNAME", "XML255"),
                    CardTextCatalog.Get("CORE_YOP_034", "CARDTEXT", "NXML255"),
                    CardSet.CORE, CardClass.NEUTRAL, CardType.MINION, Rarity.RARE,
                    cost: 10, attack: 10, health: 10, race: Race.DRAGON,
                    flags: new[] { GameTag.TRIGGER_VISUAL }),
            };
        }

        private static Card Define(string id, int assetId, string name, string text,
            CardSet set, CardClass cardClass, CardType type, Rarity rarity,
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
                new Tag(GameTag.RARITY, (int)rarity),
                new Tag(GameTag.COLLECTIBLE, 1)
            };
            if (cost >= 0) tags.Add(new Tag(GameTag.COST, cost));
            if (attack >= 0) tags.Add(new Tag(GameTag.ATK, attack));
            if (health >= 0) tags.Add(new Tag(GameTag.HEALTH, health));
            if (race != Race.INVALID) tags.Add(new Tag(GameTag.CARDRACE, (int)race));
            foreach (GameTag flag in flags) tags.Add(new Tag(flag, 1));
            return new Card(id, assetId, tags.ToArray(),
                new Dictionary<PlayReq, int>(), new string[0], new Tag[0]);
        }
    }
}