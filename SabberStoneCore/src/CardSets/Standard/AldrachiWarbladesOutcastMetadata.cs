// Hearthstone game data © Blizzard Entertainment. All rights reserved.
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// metadata: the three non-collectible "mint condition" Demon Hunter cards that
    /// Ci'Cigi (TOY_913) hands out. Rows are copied from enUS.cards.json of the build-251952 snapshot
    /// (dbfId, name, text, cost, attack, health/durability, rarity, race); the native CardSet enum has
    /// no LEGACY (1635) or DEMON_HUNTER_INITIATE (1463) member, so the tag carries the raw value.
    /// </summary>
    internal static class AldrachiWarbladesOutcastMetadata
    {
        internal static Card[] GetCards()
        {
            return new[]
            {
                // TOY_913t1 Aldrachi Warblades: 3 mana 2/3 weapon, Lifesteal.
                new Card("TOY_913t1", 103174, new[]
                {
                    new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TOY_913t1", "CARDNAME", "XML255")), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TOY_913t1", "CARDTEXT", "XML255")),
                    new Tag(GameTag.HEALTH, 3), new Tag(GameTag.ATK, 2), new Tag(GameTag.COST, 3),
                    new Tag(GameTag.CARD_SET, 1635), new Tag(GameTag.CLASS, (int)CardClass.DEMONHUNTER),
                    new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.FREE),
                    new Tag(GameTag.LIFESTEAL, 1), new Tag(GameTag.DURABILITY, 3)
                }, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
                // TOY_913t2 Battlefiend: 1 mana 2/2 Demon, after your hero attacks gain +1 Attack.
                Demon(),
                // TOY_913t3 Glaivebound Adept: 5 mana 7/4, Battlecry: if your hero attacked this turn, deal 4 damage.
                new Card("TOY_913t3", 103176, new[]
                {
                    new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TOY_913t3", "CARDNAME", "XML255")),
                    new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TOY_913t3", "CARDTEXT", "XML255")),
                    new Tag(GameTag.HEALTH, 4), new Tag(GameTag.ATK, 7), new Tag(GameTag.COST, 5),
                    new Tag(GameTag.CARD_SET, 1635), new Tag(GameTag.CLASS, (int)CardClass.DEMONHUNTER),
                    new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE),
                    new Tag(GameTag.BATTLECRY, 1)
                }, new Dictionary<PlayReq, int>(), new string[0], new Tag[0])
            };
        }

        private static Card Demon()
        {
            return new Card("TOY_913t2", 103175, new[]
            {
                new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TOY_913t2", "CARDNAME", "XML255")), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TOY_913t2", "CARDTEXT", "XML255")),
                new Tag(GameTag.TRIGGER_VISUAL, 1),
                new Tag(GameTag.HEALTH, 2), new Tag(GameTag.ATK, 2), new Tag(GameTag.COST, 1),
                new Tag(GameTag.CARD_SET, 1463), new Tag(GameTag.CLASS, (int)CardClass.DEMONHUNTER),
                new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON),
                new Tag(GameTag.CARDRACE, (int)Race.DEMON)
            }, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]);
        }
    }
}
