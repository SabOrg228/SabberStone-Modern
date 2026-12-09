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
    /// metadata for the SECRET family.
    ///
    /// Every row is taken verbatim from the frozen HearthstoneJSON build-251952
    /// snapshot:
    /// dbfId, name, cost, rarity, class, set and text are copied, not invented.
    /// The eleven collectible roots are SECRET = 1 spells; the two tokens
    /// (BT_707t Ambusher, REV_827t Stealth Spider) are non-collectible minions
    /// summoned by the effects and need a Card row so SummonTask(cardId)
    /// resolves. The effects are attached in SecretsCardsGen as
    /// CardDef powers, so this metadata only registers collectible identity
    /// (including the SECRET tag that makes Playable.IsPlayableByPlayer route
    /// the card into SecretZone).
    ///
    /// Registration notes:
    /// - LOE_021 Dart Trap and LOE_027 Sacred Trial are already registered and
    ///   covered by regression tests via
    ///   LoeCardsGen; re-registering them here would overwrite the legacy
    ///   implementations, so they stay out of scope.
    /// - AV_226 Ice Trap requires bouncing the cast spell back to the opponent
    ///   hand. The engine's counter flow (Counterspell) moves a countered spell
    ///   to the graveyard unconditionally (PlayCard.cs PlaySpell:
    ///   if (spell.IsCountered) c.GraveyardZone.Add(spell)), so a spell-return
    ///   cannot be expressed without engine changes; the card is deferred with
    ///   this reason and stays out of scope.
    ///
    /// Set mapping: the native CardSet enum has no ALTERAC_VALLEY /
    /// REVENDRETH members. Following SimpleEffectsMetadata and
    /// persistent aura metadata, ALTERAC_VALLEY printings map to
    /// CardSet.RETURN_OF_THE_LICH_KING and REVENDRETH printings to
    /// CardSet.WONDERS. Only the set field is normalized.
    /// </summary>
    internal static class SecretsMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                Define("BAR_812", 63553, CardTextCatalog.Get("BAR_812", "CARDNAME", "XML255"), CardTextCatalog.Get("BAR_812", "CARDTEXT", "XML255+newline-escape"), CardSet.THE_BARRENS, CardClass.MAGE, CardType.SPELL, Rarity.COMMON, true, cost: 3, flags: new[] { GameTag.SECRET }),
                Define("BT_003", 56386, CardTextCatalog.Get("BT_003", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_003", "CARDTEXT", "XML255+newline-escape"), CardSet.BLACK_TEMPLE, CardClass.MAGE, CardType.SPELL, Rarity.COMMON, true, cost: 3, flags: new[] { GameTag.SECRET }),
                Define("BT_042", 57145, CardTextCatalog.Get("BT_042", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_042", "CARDTEXT", "XML255+newline-escape"), CardSet.BLACK_TEMPLE, CardClass.ROGUE, CardType.SPELL, Rarity.EPIC, true, cost: 2, flags: new[] { GameTag.SECRET }),
                Define("BT_707", 56524, CardTextCatalog.Get("BT_707", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_707", "CARDTEXT", "XML255+newline-escape"), CardSet.BLACK_TEMPLE, CardClass.ROGUE, CardType.SPELL, Rarity.RARE, true, cost: 2, flags: new[] { GameTag.SECRET }),
                Define("BT_707t", 57218, "Ambusher", CardTextCatalog.Get("BT_707t", "CARDTEXT", "XML255"), CardSet.BLACK_TEMPLE, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, false, cost: 2, attack: 2, health: 3, flags: new[] { GameTag.POISONOUS }),
                Define("BT_709", 56526, CardTextCatalog.Get("BT_709", "CARDNAME", "XML255"), CardTextCatalog.Get("BT_709", "CARDTEXT", "XML255+newline-escape"), CardSet.BLACK_TEMPLE, CardClass.ROGUE, CardType.SPELL, Rarity.COMMON, true, cost: 2, flags: new[] { GameTag.SECRET }),
                Define("CORE_ULD_152", 126890, CardTextCatalog.Get("CORE_ULD_152", "CARDNAME", "XML255"), "<b>Secret:</b> After your opponent casts a spell, destroy a random enemy\\xa0minion.", CardSet.CORE, CardClass.HUNTER, CardType.SPELL, Rarity.COMMON, true, cost: 2, flags: new[] { GameTag.SECRET }),
                Define("DMF_513", 61156, CardTextCatalog.Get("DMF_513", "CARDNAME", "XML255"), "<b>Secret:</b> After a minion attacks your hero, summon a copy of it with\\xa0<b>Stealth</b>.", CardSet.DARKMOON_FAIRE, CardClass.ROGUE, CardType.SPELL, Rarity.RARE, true, cost: 2, flags: new[] { GameTag.SECRET }),
                Define("MAW_010", 79555, CardTextCatalog.Get("MAW_010", "CARDNAME", "XML255"), CardTextCatalog.Get("MAW_010", "CARDTEXT", "XML255+newline-escape"), CardSet.WONDERS, CardClass.HUNTER, CardType.SPELL, Rarity.COMMON, true, cost: 2, flags: new[] { GameTag.SECRET }),
                Define("REV_827", 77150, CardTextCatalog.Get("REV_827", "CARDNAME", "XML255"), CardTextCatalog.Get("REV_827", "CARDTEXT", "XML255"), CardSet.WONDERS, CardClass.ROGUE, CardType.SPELL, Rarity.COMMON, true, cost: 2, flags: new[] { GameTag.SECRET }),
                Define("REV_827t", 77153, CardTextCatalog.Get("OG_216a", "CARDNAME", "XML255"), CardTextCatalog.Get("REV_827t", "CARDTEXT", "XML255"), CardSet.WONDERS, CardClass.NEUTRAL, CardType.MINION, Rarity.COMMON, false, cost: 3, attack: 3, health: 4, flags: new[] { GameTag.STEALTH }),
                Define("TTN_504", 101869, CardTextCatalog.Get("TTN_504", "CARDNAME", "XML255"), CardTextCatalog.Get("TTN_504", "CARDTEXT", "XML255"), CardSet.TITANS, CardClass.HUNTER, CardType.SPELL, Rarity.COMMON, true, cost: 2, flags: new[] { GameTag.SECRET }),
                Define("TTN_504e", 101870, CardTextCatalog.Get("TTN_504e", "CARDNAME", "XML255"), CardTextCatalog.Get("TTN_504e", "CARDTEXT", "XML255"), CardSet.TITANS, CardClass.HUNTER, CardType.ENCHANTMENT, Rarity.COMMON, false),
                Define("WC_033", 62921, CardTextCatalog.Get("WC_033", "CARDNAME", "XML255"), CardTextCatalog.Get("WC_033", "CARDTEXT", "XML255"), CardSet.THE_BARRENS, CardClass.PALADIN, CardType.SPELL, Rarity.COMMON, true, cost: 1, flags: new[] { GameTag.SECRET }),
            };
        }

        private static Card Define(string id, int assetId, string name, string text,
            CardSet set, CardClass cardClass, CardType type, Rarity rarity, bool collectible,
            int cost = -1, int attack = -1, int health = -1, params GameTag[] flags)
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
            foreach (GameTag flag in flags) tags.Add(new Tag(flag, 1));
            return new Card(id, assetId, tags.ToArray(), new Dictionary<PlayReq, int>(),
                new string[0], new Tag[0]);
        }
    }
}