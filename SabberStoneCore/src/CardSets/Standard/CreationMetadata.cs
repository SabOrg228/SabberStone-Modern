// Hearthstone game data © Blizzard Entertainment. All rights reserved.
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class CreationMetadata
	{
		internal static Card[] GetCards()
		{
			return new[]
			{
				new Card("CATA_470", 122778, new Tag[]
				{
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CATA_470", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, "<b>Battlecry:</b> Craft a custom\nUndead Dragon. If you're\nholding a Dragon, reduce the\nCreation's Cost by (3)."),
					new Tag(GameTag.COST, 4), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.CLASS, (int)CardClass.DEATHKNIGHT),
					new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.CARDRACE, (int)Race.UNDEAD)
				}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
				new Card("CATA_470t1", 127644, new Tag[]
				{
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CATA_470t1", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 1),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.CLASS, (int)CardClass.DEATHKNIGHT),
					new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag(GameTag.CARDRACE, (int)Race.DRAGON)
				}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
				new Card("CORE_GIL_191t", 71812, new Tag[]
				{
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_GIL_191t", "CARDNAME", "XML255")),
					new Tag(GameTag.HEALTH, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.COST, 1),
					new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK),
					new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag((GameTag)1965, 1)
				}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
				new Card("TIME_720", 120847, new Tag[]
				{
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TIME_720", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TIME_720", "CARDTEXT", "XML255")),
					new Tag(GameTag.COST, 5), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 3),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag(GameTag.RARITY, (int)Rarity.RARE),
					new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDRACE, (int)Race.DRAGON),
					new Tag(GameTag.TAUNT, 1), new Tag(GameTag.BATTLECRY, 1)
				}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
				new Card("TIME_051", 120949, new Tag[]
				{
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TIME_051", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TIME_051", "CARDTEXT", "XML255")),
					new Tag(GameTag.COST, 5), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 5),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag(GameTag.RARITY, (int)Rarity.RARE),
					new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDRACE, (int)Race.DRAGON),
					new Tag(GameTag.RUSH, 1), new Tag(GameTag.BATTLECRY, 1)
				}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
				new Card("JAM_021", 95377, new Tag[]
				{
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("JAM_021", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("JAM_021", "CARDTEXT", "XML255")),
					new Tag(GameTag.COST, 2), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.CLASS, (int)CardClass.ROGUE),
					new Tag(GameTag.CARD_SET, (int)CardSet.BATTLE_OF_THE_BANDS), new Tag(GameTag.RARITY, (int)Rarity.COMMON),
					new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD),
					new Tag(GameTag.RUSH, 1), new Tag(GameTag.COMBO, 1)
				}, new Dictionary<PlayReq, int>(), new string[0], new[] { new Tag(GameTag.POISONOUS, 1) }),
				new Card("TIME_041", 120784, new Tag[]
				{
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TIME_041", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TIME_041", "CARDTEXT", "XML255+strip-x")),
					new Tag(GameTag.COST, 4), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4),
					new Tag(GameTag.TAUNT, 1), new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL),
					new Tag(GameTag.COLLECTIBLE, 1)
				}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
				new Card("TIME_041e2", 120535, new Tag[]
				{
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TIME_041e2", "CARDNAME", "XML255")), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TIME_041e2", "CARDTEXT", "XML255")),
					new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL)
				}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
				new Card("DED_504", 65605, new Tag[]
				{
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("DED_504", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("DED_504", "CARDTEXT", "JSON255+strip-x")),
					new Tag(GameTag.COST, 1), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL),
					new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARD_SET, (int)CardSet.STORMWIND),
					new Tag(GameTag.TRADEABLE, 1), new Tag(GameTag.COLLECTIBLE, 1)
				}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0])
			};
		}
	}
}
