// Hearthstone game data © Blizzard Entertainment. All rights reserved.
#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
#endregion
using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Metadata and shared CardDef registration for the baseline card set.</summary>
	public static class UnregisteredCardsGen
	{
		internal static Card[] GetCardMetadata()
		{
			return new[]
			{
				CreateCard("BT_701", 56377, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("BT_701", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("BT_701", "CARDTEXT", "XML255")), new Tag(GameTag.STEALTH, 1) }),
				CreateCard("HERO_10", 56550, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("HERO_10", "CARDNAME", "XML255")), new Tag(GameTag.HEALTH, 30), new Tag(GameTag.CARD_SET, (int)CardSet.HERO_SKINS), new Tag(GameTag.CLASS, (int)CardClass.DEMONHUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.HERO), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.HERO_POWER, 60224) }),
				CreateCard("HERO_10bp", 60224, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("HERO_10bp", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.DEMONHUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.HERO_POWER), new Tag(GameTag.CARDTEXT, "<b>Hero Power</b>\n+1 Attack this turn.") }),
				CreateCard("HERO_11", 78065, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("HERO_11", "CARDNAME", "XML255")), new Tag(GameTag.HEALTH, 30), new Tag(GameTag.CARD_SET, (int)CardSet.HERO_SKINS), new Tag(GameTag.CLASS, (int)CardClass.DEATHKNIGHT), new Tag(GameTag.CARDTYPE, (int)CardType.HERO), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.HERO_POWER, 78162) }),
				CreateCard("HERO_11bp", 78162, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("HERO_11bp", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.DEATHKNIGHT), new Tag(GameTag.CARDTYPE, (int)CardType.HERO_POWER), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.CARDTEXT, "<b>Hero Power</b>\nSummon a 1/1 Ghoul with <b>Charge</b>. It dies at end of turn.") }),
				CreateCard("HERO_11bpt", 78164, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("HERO_11bpt", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.DEATHKNIGHT), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, "<b>Charge</b>\nAt the end of your turn, this minion dies."), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.CHARGE, 1) }),
				CreateCard("CORE_AT_055", 69707, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_AT_055", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_AT_055", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_AT_062", 111364, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_AT_062", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_AT_062", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_AT_064", 76304, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_AT_064", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_AT_064", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_BOT_222", 102212, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_BOT_222", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_BOT_222", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_BOT_256", 129846, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_BOT_256", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_BOT_256", "CARDTEXT", "NXML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_BOT_451", 106323, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_BOT_451", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_BOT_451", "CARDTEXT", "XML255")), new Tag(GameTag.OVERLOAD, 1) }),
				CreateCard("CORE_BOT_576", 130525, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_BOT_576", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_BOT_576", "CARDTEXT", "XML255")), new Tag(GameTag.COMBO, 1) }),
				CreateCard("CORE_BRM_013", 69691, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_BRM_013", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_BRM_013", "CARDTEXT", "XML255")), new Tag(GameTag.AFFECTED_BY_SPELL_POWER, 1) }),
				CreateCard("CORE_CFM_344", 120428, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CFM_344", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CFM_344", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.MURLOC), new Tag(GameTag.ELITE, 1), new Tag(GameTag.STEALTH, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_CFM_604", 120459, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CFM_604", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CFM_604", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CFM_670", 130320, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CFM_670", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CFM_670", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_CFM_753", 102196, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CFM_753", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CFM_753", "CARDTEXT", "NXML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_CFM_781", 120463, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CFM_781", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CFM_781", "CARDTEXT", "XML251")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.STEALTH, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_CFM_790", 102225, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CFM_790", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CFM_790", "CARDTEXT", "NXML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_CS1_112", 69508, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS1_112", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS1_112", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CS1_130", 69509, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS1_130", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS1_130", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CS2_004", 120786, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_004", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_004", "CARDTEXT", "JSON255")) }),
				CreateCard("CORE_CS2_009", 69511, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_009", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_009", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CS2_023", 69500, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_023", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_023", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CS2_024", 111365, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_024", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_024", "CARDTEXT", "JSON255")), new Tag(GameTag.FREEZE, 1) }),
				CreateCard("CORE_CS2_028", 76273, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_028", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_028", "CARDTEXT", "XML255")), new Tag(GameTag.FREEZE, 1) }),
				CreateCard("CORE_CS2_029", 69501, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_029", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_029", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CS2_032", 69502, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_032", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_032", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CS2_042", 69516, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_042", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_042", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_CS2_053", 76293, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_053", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_053", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CS2_062", 69519, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_062", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_062", "CARDTEXT", "JSON255")) }),
				CreateCard("CORE_CS2_072", 69521, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_072", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_072", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CS2_074", 69522, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_074", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_074", "CARDTEXT", "JSON255")) }),
				CreateCard("CORE_CS2_076", 69525, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_076", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_076", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CS2_093", 69532, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_093", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_093", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CS2_094", 102790, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_094", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_094", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CS2_108", 69535, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_108", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_108", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_CS2_122", 69537, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_122", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_122", "CARDTEXT", "XML255")), new Tag(GameTag.AURA, 1) }),
				CreateCard("CORE_CS2_188", 69649, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_188", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_188", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_CS2_189", 69565, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_189", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_189", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_CS2_222", 69544, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_CS2_222", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 7), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_CS2_222", "CARDTEXT", "XML255")), new Tag(GameTag.AURA, 1) }),
				CreateCard("CORE_DAL_575", 126975, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_DAL_575", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_DAL_575", "CARDTEXT", "JSON255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_DAL_720", 120462, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_DAL_720", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.DURABILITY, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_DAL_720", "CARDTEXT", "XML255")), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("CORE_DS1_184", 69545, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_DS1_184", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_DS1_184", "CARDTEXT", "XML255")), new Tag(GameTag.DISCOVER, 1) }),
				CreateCard("CORE_DS1_185", 69546, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_DS1_185", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_DS1_185", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_EX1_007", 76316, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_007", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_007", "CARDTEXT", "NJSON255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_EX1_011", 69547, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_011", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_011", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_EX1_012", 69655, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_012", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_012", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.ELITE, 1), new Tag(GameTag.DEATHRATTLE, 1), new Tag(GameTag.SPELLPOWER, 1) }),
				CreateCard("CORE_EX1_014", 69656, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_014", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_014", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_EX1_043", 76325, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_043", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_043", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_EX1_058", 120578, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_058", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_058", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_EX1_059", 69661, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_059", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_059", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_EX1_082", 69662, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_082", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_082", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_EX1_096", 69665, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_096", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_096", "CARDTEXT", "XML255")), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("CORE_EX1_100", 120883, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_100", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_100", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_EX1_103", 69666, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_103", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_103", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MURLOC), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_EX1_110", 69667, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_110", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_110", "CARDTEXT", "NXML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.DEATHRATTLE, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_EX1_129", 102745, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_129", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_129", "CARDTEXT", "JSON255")) }),
				CreateCard("CORE_EX1_131", 120571, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_131", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_131", "CARDTEXT", "NXML255")), new Tag(GameTag.COMBO, 1) }),
				CreateCard("CORE_EX1_134", 69621, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_134", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_134", "CARDTEXT", "XML255")), new Tag(GameTag.COMBO, 1) }),
				CreateCard("CORE_EX1_145", 69623, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_145", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_145", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_EX1_154", 76288, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_154", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_154", "CARDTEXT", "XML255")), new Tag(GameTag.CHOOSE_ONE, 1) }),
				CreateCard("CORE_EX1_160", 69593, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_160", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_160", "CARDTEXT", "XML255")), new Tag(GameTag.CHOOSE_ONE, 1) }),
				CreateCard("CORE_EX1_162", 69668, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_162", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_162", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.ADJACENT_BUFF, 1), new Tag(GameTag.AURA, 1) }),
				CreateCard("CORE_EX1_169", 69550, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_169", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_169", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_EX1_189", 69672, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_189", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_189", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_EX1_238", 69625, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_238", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_238", "CARDTEXT", "XML255")), new Tag(GameTag.OVERLOAD, 1) }),
				CreateCard("CORE_EX1_246", 69551, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_246", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_246", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_EX1_259", 69629, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_259", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_259", "CARDTEXT", "JSON255")), new Tag(GameTag.OVERLOAD, 1) }),
				CreateCard("CORE_EX1_278", 126895, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_278", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_278", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_EX1_287", 69607, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_287", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_287", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("CORE_EX1_289", 69608, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_289", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_289", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("CORE_EX1_302", 69553, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_302", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_302", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_EX1_309", 69634, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_309", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_309", "CARDTEXT", "JSON255")) }),
				CreateCard("CORE_EX1_310", 111457, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_310", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_310", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.CHARGE, 1) }),
				CreateCard("CORE_EX1_312", 69635, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_312", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_312", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_EX1_319", 69636, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_319", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_319", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_EX1_362", 69611, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_362", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_362", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_EX1_391", 69638, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_391", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_391", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_EX1_414", 69643, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_414", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 9), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_414", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.CHARGE, 1), new Tag(GameTag.ENRAGED, 1) }),
				CreateCard("CORE_EX1_506", 69557, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_506", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_506", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.MURLOC), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_EX1_507", 76270, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_507", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_507", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MURLOC), new Tag(GameTag.AURA, 1) }),
				CreateCard("CORE_EX1_509", 69675, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_509", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_509", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MURLOC), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_EX1_559", 120426, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_559", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_559", "CARDTEXT", "NJSON255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_EX1_604", 69645, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_604", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_604", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_EX1_606", 76302, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_606", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_606", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_EX1_610", 69603, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_610", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_610", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("CORE_EX1_611", 69604, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_611", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_611", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("CORE_EX1_619", 69614, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_EX1_619", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_EX1_619", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_GIL_531", 130790, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_GIL_531", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_GIL_531", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_GIL_534", 97343, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_GIL_534", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_GIL_534", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.QUILBOAR), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_GIL_577", 111363, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_GIL_577", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_GIL_577", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("CORE_GIL_622", 76320, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_GIL_622", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_GIL_622", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_GIL_623", 130791, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_GIL_623", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 12), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_GIL_623", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_GIL_836", 120572, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_GIL_836", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_GIL_836", "CARDTEXT", "XML255")), new Tag(GameTag.DISCOVER, 1) }),
				CreateCard("CORE_GVG_059", 130820, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_GVG_059", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.DURABILITY, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_GVG_059", "CARDTEXT", "NXML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_GVG_061", 96916, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_GVG_061", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_GVG_061", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_GVG_085", 69718, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_GVG_085", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_GVG_085", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL), new Tag(GameTag.DIVINE_SHIELD, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_GVG_103", 130823, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_GVG_103", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_GVG_103", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_GVG_114", 120575, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_GVG_114", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_GVG_114", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL), new Tag(GameTag.ELITE, 1), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("CORE_ICC_038", 69705, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_ICC_038", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_ICC_038", "CARDTEXT", "XML255")), new Tag(GameTag.DIVINE_SHIELD, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_ICC_055", 69735, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_ICC_055", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_ICC_055", "CARDTEXT", "XML255")), new Tag(GameTag.LIFESTEAL, 1) }),
				CreateCard("CORE_ICC_210", 95746, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_ICC_210", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_ICC_210", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_ICC_214", 95732, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_ICC_214", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_ICC_214", "CARDTEXT", "XML251")), new Tag(GameTag.DEATHRATTLE, 1), new Tag(GameTag.LIFESTEAL, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_ICC_407", 95710, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_ICC_407", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_ICC_407", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_KAR_057", 130821, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_KAR_057", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_KAR_057", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DISCOVER, 1) }),
				CreateCard("CORE_KAR_061", 120180, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_KAR_061", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_KAR_061", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_KAR_062", 120172, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_KAR_062", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_KAR_062", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DISCOVER, 1) }),
				CreateCard("CORE_KAR_069", 69742, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_KAR_069", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_KAR_069", "CARDTEXT", "NJSON255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_KAR_077", 111367, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_KAR_077", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_KAR_077", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_LOOT_013", 117060, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_LOOT_013", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_LOOT_013", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_LOOT_044", 129222, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_LOOT_044", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.DURABILITY, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_LOOT_044", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_LOOT_309", 111355, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_LOOT_309", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_LOOT_309", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_LOOT_368", 126893, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_LOOT_368", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 9), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_LOOT_368", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.DEATHRATTLE, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_LOOT_413", 76323, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_LOOT_413", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_LOOT_413", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("CORE_NEW1_018", 69677, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_NEW1_018", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_NEW1_018", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_NEW1_020", 76321, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_NEW1_020", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_NEW1_020", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_NEW1_021", 76317, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_NEW1_021", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_NEW1_021", "CARDTEXT", "NXML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("CORE_NEW1_022", 102230, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_NEW1_022", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_NEW1_022", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_NEW1_027", 69679, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_NEW1_027", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_NEW1_027", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE), new Tag(GameTag.AURA, 1) }),
				CreateCard("CORE_NEW1_031", 76297, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_NEW1_031", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_NEW1_031", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_OG_031", 126892, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_OG_031", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.DURABILITY, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_OG_031", "CARDTEXT", "NXML255")), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("CORE_OG_044", 76287, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_OG_044", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_OG_044", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.AURA, 1) }),
				CreateCard("CORE_OG_149", 120573, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_OG_149", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_OG_149", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_OG_211", 130721, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_OG_211", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_OG_211", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_OG_218", 76303, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_OG_218", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_OG_218", "CARDTEXT", "XML255")), new Tag(GameTag.ENRAGED, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_TRL_111", 69695, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_TRL_111", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.DURABILITY, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_TRL_111", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_TRL_240", 126889, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_TRL_240", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_TRL_240", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_TRL_307", 76306, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_TRL_307", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_TRL_307", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_TRL_900", 126891, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_TRL_900", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_TRL_900", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.RUSH, 1) }),
				CreateCard("CORE_ULD_191", 76318, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_ULD_191", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_ULD_191", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_ULD_271", 86552, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_ULD_271", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_ULD_271", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_UNG_205", 102227, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_UNG_205", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_UNG_205", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_UNG_809", 111469, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_UNG_809", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_UNG_809", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_UNG_848", 76327, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_UNG_848", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_UNG_848", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_UNG_912", 97376, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_UNG_912", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_UNG_912", "CARDTEXT", "NXML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("CORE_UNG_928", 76319, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_UNG_928", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_UNG_928", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_UNG_952", 111369, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_UNG_952", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_UNG_952", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_WON_337", 127592, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_WON_337", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_WON_337", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_WON_350", 120468, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_WON_350", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_WON_350", "CARDTEXT", "XML255")), new Tag(GameTag.DISCOVER, 1) }),
				CreateCard("CORE_WON_351", 127089, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_WON_351", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_WON_351", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE) }),
				CreateCard("CS3_030", 89150, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CS3_030", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CS3_030", "CARDTEXT", "XML255")), new Tag(GameTag.RUSH, 1) }),
				CreateCard("Core_UNG_072", 112923, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("Core_UNG_072", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("Core_UNG_072", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DISCOVER, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("DMF_044", 60916, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("DMF_044", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("DMF_044", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("DMF_059", 61460, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("DMF_059", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 10), new Tag(GameTag.HEALTH, 10), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("DMF_059", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.RUSH, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("DMF_114", 61206, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("DMF_114", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("DMF_114", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("EDR_486", 115041, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("EDR_486", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.EMERALD_DREAM), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 7), new Tag(GameTag.HEALTH, 9), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("EDR_486", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.LIFESTEAL, 1), new Tag(GameTag.RUSH, 1) }),
				CreateCard("GDB_452", 110973, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("GDB_452", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("GDB_452", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAENEI), new Tag(GameTag.DIVINE_SHIELD, 1), new Tag(GameTag.LIFESTEAL, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("SCH_137", 59579, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_137", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 4) }),
				CreateCard("SCH_143", 59595, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_143", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_143", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.DIVINE_SHIELD, 1) }),
				CreateCard("SCH_145", 59599, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_145", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDRACE, (int)Race.DEMON) }),
				CreateCard("SCH_310", 59013, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_310", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_310", "CARDTEXT", "XML255")), new Tag(GameTag.SPELLPOWER, 1) }),
				CreateCard("SCH_712", 59963, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_712", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 9), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_712", "CARDTEXT", "XML255")), new Tag(GameTag.LIFESTEAL, 1) }),
				CreateCard("TIME_045", 120856, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TIME_045", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TIME_045", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.POISONOUS, 1), new Tag(GameTag.REBORN, 1) }),
				CreateCard("TIME_056", 120961, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TIME_056", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TIME_056", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.DIVINE_SHIELD, 1), new Tag(GameTag.LIFESTEAL, 1) }),
				CreateCard("TIME_856", 119632, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TIME_856", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TIME_856", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.SPELLPOWER, 2) }),
				CreateCard("TLC_248", 118238, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TLC_248", "CARDNAME", "XML255")), new Tag(GameTag.COST, 11), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 14), new Tag(GameTag.HEALTH, 28), new Tag(GameTag.CARDRACE, (int)Race.BEAST) }),
				CreateCard("TSC_053", 72648, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_053", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_053", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.NAGA), new Tag(GameTag.SPELLPOWER, 1) }),
				CreateCard("TTN_710", 97570, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TTN_710", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.TITANS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDRACE, (int)Race.TOTEM) }),
				CreateCard("VAN_CS1_113", 68300, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS1_113", "CARDNAME", "XML255")), new Tag(GameTag.COST, 10), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS1_113", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS1_129", 69746, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS1_129", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS1_129", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_003", 68303, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_003", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_003", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_004", 68304, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_004", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_004", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_CS2_005", 68307, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_005", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_005", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_CS2_007", 68309, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_007", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_007", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_008", 68310, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_008", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_008", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_011", 68313, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_011", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_011", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_CS2_012", 68315, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_012", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_012", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_013", 68316, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_013", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_013", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_022", 68319, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_022", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_022", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_023", 68321, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_023", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_023", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_024", 68322, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_024", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_024", "CARDTEXT", "JSON255")), new Tag(GameTag.FREEZE, 1) }),
				CreateCard("VAN_CS2_025", 68323, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_025", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_025", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_026", 68324, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_026", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_026", "CARDTEXT", "XML255")), new Tag(GameTag.FREEZE, 1) }),
				CreateCard("VAN_CS2_027", 68325, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_027", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_027", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_028", 69747, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_028", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_028", "CARDTEXT", "XML255")), new Tag(GameTag.FREEZE, 1) }),
				CreateCard("VAN_CS2_029", 68326, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_029", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_029", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_031", 69748, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_031", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_031", "CARDTEXT", "XML255")), new Tag(GameTag.FREEZE, 1) }),
				CreateCard("VAN_CS2_037", 68329, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_037", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_037", "CARDTEXT", "XML255")), new Tag(GameTag.FREEZE, 1) }),
				CreateCard("VAN_CS2_039", 68330, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_039", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_039", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_041", 68331, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_041", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_041", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_045", 68334, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_045", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_045", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_046", 68336, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_046", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_046", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_CS2_053", 69750, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_053", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_053", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_057", 68341, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_057", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_057", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_059", 69751, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_059", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_059", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.STEALTH, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_CS2_061", 68342, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_061", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_061", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_062", 68343, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_062", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_062", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_CS2_063", 68344, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_063", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_063", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_064", 68346, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_064", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_064", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_072", 68348, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_072", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_072", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_073", 69752, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_073", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_073", "CARDTEXT", "XML255")), new Tag(GameTag.COMBO, 1) }),
				CreateCard("VAN_CS2_074", 68349, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_074", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_074", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_CS2_075", 68351, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_075", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_075", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_CS2_076", 68352, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_076", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_076", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_077", 68353, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_077", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_077", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_080", 68354, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_080", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.DURABILITY, 4) }),
				CreateCard("VAN_CS2_084", 68357, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_084", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_084", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_087", 68359, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_087", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_087", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_CS2_091", 68363, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_091", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.DURABILITY, 4) }),
				CreateCard("VAN_CS2_092", 68364, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_092", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_092", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_093", 68366, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_093", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_093", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_094", 68367, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_094", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_094", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_103", 68371, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_103", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_103", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_104", 69753, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_104", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_104", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_105", 68373, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_105", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_105", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_CS2_106", 68375, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_106", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.DURABILITY, 2) }),
				CreateCard("VAN_CS2_108", 68376, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_108", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_108", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_112", 68377, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_112", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.DURABILITY, 2) }),
				CreateCard("VAN_CS2_114", 68378, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_114", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_114", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_117", 69754, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_117", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_117", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_122", 68383, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_122", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_122", "CARDTEXT", "XML255")), new Tag(GameTag.AURA, 1) }),
				CreateCard("VAN_CS2_141", 68389, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_141", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_141", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_142", 68390, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_142", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_142", "CARDTEXT", "XML255")), new Tag(GameTag.SPELLPOWER, 1) }),
				CreateCard("VAN_CS2_146", 69755, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_146", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_146", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE) }),
				CreateCard("VAN_CS2_147", 68391, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_147", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_147", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_150", 68392, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_150", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_150", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_151", 69756, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_151", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_151", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_155", 68393, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_155", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_155", "CARDTEXT", "XML255")), new Tag(GameTag.SPELLPOWER, 1) }),
				CreateCard("VAN_CS2_181", 69760, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_181", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_181", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_188", 69761, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_188", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_188", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_189", 68403, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_189", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_189", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_196", 68404, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_196", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_196", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_197", 68405, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_197", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_197", "CARDTEXT", "XML255")), new Tag(GameTag.SPELLPOWER, 1) }),
				CreateCard("VAN_CS2_203", 69762, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_203", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_203", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_222", 68409, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_222", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_222", "CARDTEXT", "XML255")), new Tag(GameTag.AURA, 1) }),
				CreateCard("VAN_CS2_226", 68411, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_226", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_226", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_227", 69764, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_227", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 7), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_227", "CARDTEXT", "XML255")), new Tag(GameTag.AURA, 1) }),
				CreateCard("VAN_CS2_234", 68414, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_234", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_234", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_CS2_235", 68535, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_235", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_235", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_CS2_236", 68536, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_236", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_236", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_237", 68416, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_237", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_237", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_DS1_055", 68425, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_DS1_055", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_DS1_055", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_DS1_070", 68426, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_DS1_070", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_DS1_070", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_DS1_175", 68428, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_DS1_175", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_DS1_175", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.AURA, 1) }),
				CreateCard("VAN_DS1_178", 68430, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_DS1_178", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_DS1_178", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.AURA, 1) }),
				CreateCard("VAN_DS1_183", 68432, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_DS1_183", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_DS1_183", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_DS1_185", 68434, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_DS1_185", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_DS1_185", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_DS1_188", 69803, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_DS1_188", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.DURABILITY, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_DS1_188", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_DS1_233", 68537, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_DS1_233", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_DS1_233", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_001", 69804, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_001", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_001", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_004", 69806, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_004", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_004", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_006", 69808, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_006", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_006", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_007", 69809, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_007", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_007", "CARDTEXT", "JSON255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_011", 68435, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_011", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_011", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_012", 69813, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_012", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_012", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.DEATHRATTLE, 1), new Tag(GameTag.SPELLPOWER, 1) }),
				CreateCard("VAN_EX1_014", 69814, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_014", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_014", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_015", 68436, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_015", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_015", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_016", 69815, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_016", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_016", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("VAN_EX1_019", 68437, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_019", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_019", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_025", 68439, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_025", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_025", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_029", 69821, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_029", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_029", "CARDTEXT", "JSON255")), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("VAN_EX1_032", 69822, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_032", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_032", "CARDTEXT", "XML255")), new Tag(GameTag.DIVINE_SHIELD, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("VAN_EX1_043", 69824, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_043", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_043", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_044", 69825, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_044", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_044", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_046", 69827, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_046", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_046", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_048", 69828, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_048", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_048", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_049", 69829, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_049", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_049", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_050", 69830, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_050", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_050", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MURLOC), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_055", 69831, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_055", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_055", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_057", 69832, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_057", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_057", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_058", 69833, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_058", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_058", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_059", 69834, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_059", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_059", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_062", 68538, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_062", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_062", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MURLOC), new Tag(GameTag.ELITE, 1), new Tag(GameTag.CHARGE, 1) }),
				CreateCard("VAN_EX1_066", 68441, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_066", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_066", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_067", 69835, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_067", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_067", "CARDTEXT", "XML255")), new Tag(GameTag.CHARGE, 1), new Tag(GameTag.DIVINE_SHIELD, 1) }),
				CreateCard("VAN_EX1_076", 69836, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_076", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_076", "CARDTEXT", "XML255")), new Tag(GameTag.AURA, 1) }),
				CreateCard("VAN_EX1_080", 69837, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_080", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_080", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_082", 69838, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_082", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_082", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_083", 69839, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_083", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_083", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_084", 68442, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_084", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_084", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_089", 69841, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_089", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_089", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.CHARGE, 1) }),
				CreateCard("VAN_EX1_091", 69842, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_091", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_091", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_093", 69843, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_093", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_093", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_095", 69844, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_095", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_095", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_096", 69845, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_096", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_096", "CARDTEXT", "XML255")), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("VAN_EX1_097", 69846, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_097", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_097", "CARDTEXT", "XML255")), new Tag(GameTag.DEATHRATTLE, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("VAN_EX1_100", 69847, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_100", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_100", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_102", 69848, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_102", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_102", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_105", 69850, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_105", "CARDNAME", "XML255")), new Tag(GameTag.COST, 12), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 8), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_105", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_116", 69852, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_116", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_116", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.CHARGE, 1) }),
				CreateCard("VAN_EX1_124", 69853, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_124", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_124", "CARDTEXT", "XML255")), new Tag(GameTag.COMBO, 1) }),
				CreateCard("VAN_EX1_126", 69854, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_126", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_126", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_128", 69855, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_128", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_128", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_EX1_129", 68444, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_129", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_129", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_EX1_130", 69856, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_130", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_130", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("VAN_EX1_131", 69857, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_131", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_131", "CARDTEXT", "XML255")), new Tag(GameTag.COMBO, 1) }),
				CreateCard("VAN_EX1_132", 69858, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_132", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_132", "CARDTEXT", "JSON255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("VAN_EX1_133", 69859, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_133", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.DURABILITY, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_133", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.COMBO, 1) }),
				CreateCard("VAN_EX1_136", 69861, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_136", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_136", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("VAN_EX1_137", 69862, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_137", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_137", "CARDTEXT", "XML255")), new Tag(GameTag.COMBO, 1) }),
				CreateCard("VAN_EX1_144", 69863, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_144", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_144", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_EX1_154", 69865, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_154", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_154", "CARDTEXT", "XML255")), new Tag(GameTag.CHOOSE_ONE, 1) }),
				CreateCard("VAN_EX1_155", 69866, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_155", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_155", "CARDTEXT", "XML255")), new Tag(GameTag.CHOOSE_ONE, 1) }),
				CreateCard("VAN_EX1_158", 69867, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_158", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_158", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_160", 69868, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_160", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_160", "CARDTEXT", "XML255")), new Tag(GameTag.CHOOSE_ONE, 1) }),
				CreateCard("VAN_EX1_161", 69869, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_161", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_161", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_EX1_162", 69870, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_162", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_162", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.ADJACENT_BUFF, 1), new Tag(GameTag.AURA, 1) }),
				CreateCard("VAN_EX1_164", 69871, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_164", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_164", "CARDTEXT", "JSON255")), new Tag(GameTag.CHOOSE_ONE, 1) }),
				CreateCard("VAN_EX1_166", 69873, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_166", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_166", "CARDTEXT", "JSON255")), new Tag(GameTag.CHOOSE_ONE, 1) }),
				CreateCard("VAN_EX1_173", 68446, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_173", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_173", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_178", 69875, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_178", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_178", "CARDTEXT", "XML255")), new Tag(GameTag.CHOOSE_ONE, 1) }),
				CreateCard("VAN_EX1_238", 69892, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_238", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_238", "CARDTEXT", "XML255")), new Tag(GameTag.OVERLOAD, 1) }),
				CreateCard("VAN_EX1_241", 69893, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_241", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_241", "CARDTEXT", "XML255")), new Tag(GameTag.OVERLOAD, 2) }),
				CreateCard("VAN_EX1_244", 68453, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_244", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_244", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_EX1_245", 69895, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_245", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_245", "CARDTEXT", "XML255")), new Tag(GameTag.SILENCE, 1) }),
				CreateCard("VAN_EX1_246", 68455, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_246", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_246", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_249", 69898, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_249", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 7), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_249", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_251", 69900, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_251", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_251", "CARDTEXT", "JSON255")), new Tag(GameTag.OVERLOAD, 2) }),
				CreateCard("VAN_EX1_274", 69903, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_274", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_274", "CARDTEXT", "JSON255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_275", 69904, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_275", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_275", "CARDTEXT", "XML255")), new Tag(GameTag.FREEZE, 1) }),
				CreateCard("VAN_EX1_278", 68458, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_278", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_278", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_279", 69905, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_279", "CARDNAME", "XML255")), new Tag(GameTag.COST, 10), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_279", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_283", 69906, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_283", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_283", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.FREEZE, 1) }),
				CreateCard("VAN_EX1_284", 69907, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_284", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_284", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.SPELLPOWER, 1) }),
				CreateCard("VAN_EX1_287", 69908, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_287", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_287", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("VAN_EX1_295", 69911, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_295", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_295", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("VAN_EX1_298", 69912, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_298", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 8), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_298", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.CANT_ATTACK, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_301", 69913, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_301", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_301", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("VAN_EX1_302", 68459, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_302", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_302", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_303", 69914, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_303", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_303", "CARDTEXT", "XML255")), new Tag(GameTag.AFFECTED_BY_SPELL_POWER, 1) }),
				CreateCard("VAN_EX1_304", 69915, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_304", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_304", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_306", 68460, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_306", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_306", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_308", 68461, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_308", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_308", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_309", 69916, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_309", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_309", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_EX1_310", 69917, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_310", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_310", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.CHARGE, 1) }),
				CreateCard("VAN_EX1_313", 69919, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_313", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_313", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_315", 69920, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_315", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_315", "CARDTEXT", "XML255")), new Tag(GameTag.AURA, 1) }),
				CreateCard("VAN_EX1_316", 69921, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_316", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_316", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_317", 69922, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_317", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_317", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_319", 69923, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_319", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_319", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_320", 69924, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_320", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_320", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_332", 69926, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_332", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_332", "CARDTEXT", "XML255")), new Tag(GameTag.SILENCE, 1) }),
				CreateCard("VAN_EX1_334", 69927, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_334", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_334", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_335", 69928, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_335", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_335", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_339", 69929, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_339", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_339", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_341", 69930, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_341", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_341", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_345", 69931, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_345", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_345", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_349", 69932, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_349", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_349", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_350", 69933, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_350", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 7), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_350", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1) }),
				CreateCard("VAN_EX1_354", 69934, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_354", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_354", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_EX1_355", 69935, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_355", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_355", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_360", 68462, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_360", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_360", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_362", 69936, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_362", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_362", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_363", 69937, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_363", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_363", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_366", 69939, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_366", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.DURABILITY, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_366", "CARDTEXT", "JSON255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_371", 68464, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_371", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_371", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_379", 69940, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_379", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_379", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("VAN_EX1_382", 69941, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_382", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_382", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_383", 69942, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_383", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_383", "CARDTEXT", "JSON255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.DEATHRATTLE, 1), new Tag(GameTag.DIVINE_SHIELD, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("VAN_EX1_391", 69945, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_391", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_391", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_392", 69946, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_392", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_392", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_398", 69949, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_398", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_398", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_399", 68465, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_399", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_399", "CARDTEXT", "JSON255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_400", 68467, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_400", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_400", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_EX1_402", 69950, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_402", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_402", "CARDTEXT", "JSON255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_407", 69952, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_407", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_407", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_408", 69953, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_408", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_408", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_409", 69954, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_409", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_409", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_410", 69955, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_410", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_410", "CARDTEXT", "XML255")), new Tag(GameTag.AFFECTED_BY_SPELL_POWER, 1) }),
				CreateCard("VAN_EX1_411", 69956, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_411", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 7), new Tag(GameTag.DURABILITY, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_411", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_506", 68468, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_506", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_506", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.MURLOC), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_531", 69962, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_531", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_531", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_533", 69963, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_533", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_533", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("VAN_EX1_534", 69964, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_534", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_534", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("VAN_EX1_537", 69966, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_537", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_537", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_538", 69967, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_538", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_538", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_539", 68472, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_539", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_539", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_544", 69969, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_544", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_544", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_554", 69971, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_554", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_554", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("VAN_EX1_556", 69972, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_556", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_556", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("VAN_EX1_557", 69973, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_557", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_557", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_558", 69974, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_558", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_558", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_559", 69975, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_559", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_559", "CARDTEXT", "JSON255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_560", 69976, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_560", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 8), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_560", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.ELITE, 1) }),
				CreateCard("VAN_EX1_561", 69977, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_561", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 8), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_561", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_562", 69978, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_562", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 8), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_562", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_563", 69979, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_563", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 12), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_563", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.ELITE, 1), new Tag(GameTag.SPELLPOWER, 5) }),
				CreateCard("VAN_EX1_564", 69980, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_564", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_564", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_565", 68473, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_565", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_565", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.TOTEM), new Tag(GameTag.ADJACENT_BUFF, 1), new Tag(GameTag.AURA, 1) }),
				CreateCard("VAN_EX1_570", 69982, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_570", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_570", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_EX1_573", 70031, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_573", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_573", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.CHOOSE_ONE, 1) }),
				CreateCard("VAN_EX1_575", 70032, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_575", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_575", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.TOTEM), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_577", 70033, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_577", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 9), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_577", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.ELITE, 1), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("VAN_EX1_578", 70034, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_578", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_578", "CARDTEXT", "XML255")), new Tag(GameTag.AFFECTED_BY_SPELL_POWER, 1) }),
				CreateCard("VAN_EX1_581", 68475, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_581", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_581", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_582", 68476, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_582", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_582", "CARDTEXT", "XML255")), new Tag(GameTag.SPELLPOWER, 1) }),
				CreateCard("VAN_EX1_583", 70035, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_583", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_583", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_584", 70036, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_584", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_584", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_586", 70037, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_586", "CARDNAME", "XML255")), new Tag(GameTag.COST, 10), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 8), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_586", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_587", 68477, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_587", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_587", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_590", 70038, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_590", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_590", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_591", 70039, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_591", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_591", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_593", 68478, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_593", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_593", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_594", 70040, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_594", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_594", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("VAN_EX1_595", 70041, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_595", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_595", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_596", 70042, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_596", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_596", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_597", 70043, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_597", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_597", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_603", 70045, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_603", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_603", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_604", 70046, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_604", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_604", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_EX1_606", 68479, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_606", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_606", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_607", 70047, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_607", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_607", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_EX1_610", 70050, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_610", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_610", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("VAN_EX1_611", 70051, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_611", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_611", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("VAN_EX1_612", 70052, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_612", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_612", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_616", 70055, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_616", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_616", "CARDTEXT", "XML255")), new Tag(GameTag.AURA, 1) }),
				CreateCard("VAN_EX1_617", 70056, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_617", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_617", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_619", 70057, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_619", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_619", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_621", 70059, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_621", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_621", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_EX1_622", 68480, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_622", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_622", "CARDTEXT", "JSON255")) }),
				CreateCard("VAN_EX1_623", 70060, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_623", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_623", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_EX1_624", 70061, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_624", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_624", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_626", 70063, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_626", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_626", "CARDTEXT", "XML255")), new Tag(GameTag.SILENCE, 1) }),
				CreateCard("VAN_NEW1_004", 68548, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_004", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_004", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_NEW1_005", 70075, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_005", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_005", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.COMBO, 1) }),
				CreateCard("VAN_NEW1_007", 70076, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_007", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_007", "CARDTEXT", "XML255")), new Tag(GameTag.CHOOSE_ONE, 1) }),
				CreateCard("VAN_NEW1_012", 70079, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_012", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_012", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_NEW1_017", 70081, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_017", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_017", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_NEW1_018", 70082, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_018", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_018", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_NEW1_019", 70083, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_019", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_019", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_NEW1_020", 70084, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_020", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_020", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_NEW1_021", 70085, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_021", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_021", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_NEW1_022", 70086, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_022", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_022", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("VAN_NEW1_024", 70088, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_024", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_024", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_NEW1_025", 70089, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_025", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_025", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_NEW1_026", 70090, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_026", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_026", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_NEW1_027", 70091, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_027", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_027", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE), new Tag(GameTag.AURA, 1) }),
				CreateCard("VAN_NEW1_029", 70092, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_029", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_029", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_NEW1_030", 70093, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_030", "CARDNAME", "XML255")), new Tag(GameTag.COST, 10), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 12), new Tag(GameTag.HEALTH, 12), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_030", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_NEW1_031", 68529, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_031", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_031", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_NEW1_036", 70094, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_036", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_036", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_NEW1_037", 70095, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_037", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_037", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_NEW1_038", 70096, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_038", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 7), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_038", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_NEW1_040", 70097, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_040", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_040", "CARDTEXT", "JSON255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_NEW1_041", 70098, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_041", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_041", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_tt_004", 70101, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_tt_004", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_tt_004", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("VAN_tt_010", 70102, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_tt_010", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_tt_010", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("WC_037", 63632, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WC_037", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.THE_BARRENS), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.DURABILITY, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WC_037", "CARDTEXT", "XML255")), new Tag(GameTag.POISONOUS, 1) }),
				CreateCard("WON_003", 102523, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_003", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_003", "CARDTEXT", "XML255")) }),
				CreateCard("WON_009", 102529, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_009", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_009", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_010", 102500, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_010", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_010", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("WON_011", 102530, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_011", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 9), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_011", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.ELITE, 1), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("WON_012", 102531, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_012", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_012", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.AURA, 1) }),
				CreateCard("WON_018", 102541, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_018", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_018", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1) }),
				CreateCard("WON_021", 102544, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_021", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_021", "CARDTEXT", "XML255")) }),
				CreateCard("WON_022", 102545, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_022", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_022", "CARDTEXT", "XML255")) }),
				CreateCard("WON_023", 102546, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_023", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_023", "CARDTEXT", "XML255")) }),
				CreateCard("WON_024", 102547, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_024", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_024", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_025", 102548, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_025", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_025", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_029", 102554, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_029", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_029", "CARDTEXT", "XML255")), new Tag(GameTag.INSPIRE, 1), new Tag(GameTag.SPELLPOWER, 1) }),
				CreateCard("WON_031", 102556, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_031", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_031", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_035", 102560, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_035", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_035", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_036", 102561, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_036", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_036", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_037", 102562, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_037", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_037", "CARDTEXT", "XML255")) }),
				CreateCard("WON_038", 102563, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_038", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 7), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_038", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL), new Tag(GameTag.ELITE, 1), new Tag(GameTag.RUSH, 1) }),
				CreateCard("WON_045", 102572, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_045", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_045", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DISCOVER, 1) }),
				CreateCard("WON_046", 102573, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_046", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_046", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_048", 102575, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_048", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_048", "CARDTEXT", "JSON255")) }),
				CreateCard("WON_049", 102576, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_049", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_049", "CARDTEXT", "XML255")) }),
				CreateCard("WON_056", 102590, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_056", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_056", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DISCOVER, 1) }),
				CreateCard("WON_057", 102591, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_057", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_057", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_058", 102592, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_058", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_058", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.INSPIRE, 1) }),
				CreateCard("WON_061", 102595, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_061", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_061", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_062", 102596, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_062", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_062", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_063", 102597, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_063", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_063", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.INSPIRE, 1) }),
				CreateCard("WON_067", 102602, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_067", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_067", "CARDTEXT", "JSON255")), new Tag(GameTag.DEATHRATTLE, 1), new Tag(GameTag.STEALTH, 1) }),
				CreateCard("WON_070", 102606, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_070", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_070", "CARDTEXT", "JSON255")), new Tag(GameTag.COMBO, 1) }),
				CreateCard("WON_071", 102607, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_071", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_071", "CARDTEXT", "XML255")) }),
				CreateCard("WON_073", 102609, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_073", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_073", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_075", 102611, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_075", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_075", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_076", 102612, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_076", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 8), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_076", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.ELITE, 1), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("WON_076t", 102751, new Tag[]
				{
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_076t", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_076t", "CARDTEXT", "XML255")),
					new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS),
					new Tag(GameTag.CLASS, (int)CardClass.ROGUE),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.CARDRACE, (int)Race.UNDEAD),
					new Tag(GameTag.COST, 4),
					new Tag(GameTag.ATK, 4),
					new Tag(GameTag.HEALTH, 4),
					new Tag(GameTag.DEATHRATTLE, 1)
				}),
				CreateCard("WON_081", 102623, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_081", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_081", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_082", 102624, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_082", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_082", "CARDTEXT", "JSON255")) }),
				CreateCard("WON_083", 102625, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_083", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_083", "CARDTEXT", "JSON255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_084", 102626, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_084", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_084", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_085", 102627, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_085", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_085", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.INSPIRE, 1) }),
				CreateCard("WON_086", 102628, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_086", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_086", "CARDTEXT", "XML255")) }),
				CreateCard("WON_093", 102636, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_093", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_093", "CARDTEXT", "XML255")) }),
				CreateCard("WON_095", 102638, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_095", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_095", "CARDTEXT", "XML255")) }),
				CreateCard("WON_099", 102642, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_099", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_099", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_100", 102643, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_100", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_100", "CARDTEXT", "XML255")) }),
				CreateCard("WON_105", 102648, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_105", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 8), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_105", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_108", 102652, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_108", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_108", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_110", 102654, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_110", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_110", "CARDTEXT", "XML255")) }),
				CreateCard("WON_111", 102655, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_111", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_111", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_114", 102658, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_114", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_114", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("WON_117", 102661, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_117", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_117", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_117e", 102842, new Tag[]
				{
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_117e", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_117e", "CARDTEXT", "XML255")),
					new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS),
					new Tag(GameTag.CLASS, (int)CardClass.WARRIOR),
					new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
				}),
				CreateCard("WON_118", 102662, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_118", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_118", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.JADE_GOLEM, 1), new Tag(GameTag.JADE_LOTUS, 1) }),
				CreateCard("WON_124", 102668, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_124", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_124", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("WON_125", 102669, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_125", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_125", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DIVINE_SHIELD, 1) }),
				CreateCard("WON_127", 102671, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_127", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_127", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_128", 102672, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_128", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_128", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.DEATHRATTLE, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("WON_130", 102674, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_130", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_130", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DISCOVER, 1), new Tag(GameTag.KABAL, 1) }),
				CreateCard("WON_131", 102675, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_131", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_131", "CARDTEXT", "XML255")), new Tag(GameTag.TAUNT, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_133", 102677, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_133", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_133", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_134", 102678, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_134", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_134", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("WON_135", 102680, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_135", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_135", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_136", 102681, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_136", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_136", "CARDTEXT", "JSON255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DEATHRATTLE, 1), new Tag(GameTag.JADE_GOLEM, 1), new Tag(GameTag.JADE_LOTUS, 1) }),
				CreateCard("WON_137", 102682, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_137", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_137", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.GRIMY_GOONS, 1) }),
				CreateCard("WON_300", 102993, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_300", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_300", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_303", 103193, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_303", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_303", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("WON_304", 103194, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_304", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_304", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("WON_305", 103195, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_305", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_305", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_306", 103196, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_306", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_306", "CARDTEXT", "XML255")) }),
				CreateCard("WON_307", 103197, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_307", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_307", "CARDTEXT", "XML255")), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("WON_308", 103203, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_308", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_308", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.DRAENEI) }),
				CreateCard("WON_309", 103212, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_309", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_309", "CARDTEXT", "XML255")) }),
				CreateCard("WON_310", 103213, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_310", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_310", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_311", 103214, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_311", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_311", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_312", 103215, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_312", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_312", "CARDTEXT", "XML255")), new Tag(GameTag.ELITE, 1), new Tag(GameTag.DIVINE_SHIELD, 1), new Tag(GameTag.LIFESTEAL, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("WON_313", 103216, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_313", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_313", "CARDTEXT", "XML255")), new Tag(GameTag.TAUNT, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_314", 103217, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_314", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_314", "CARDTEXT", "JSON255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_315", 103218, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_315", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_315", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_316", 103219, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_316", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_316", "CARDTEXT", "XML255")), new Tag(GameTag.COMBO, 1) }),
				CreateCard("WON_317", 103220, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_317", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_317", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("WON_320", 103223, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_320", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_320", "CARDTEXT", "XML255")) }),
				CreateCard("WON_321", 103224, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_321", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.DURABILITY, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_321", "CARDTEXT", "XML255")), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("WON_322", 103225, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_322", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_322", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_323", 103226, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_323", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_323", "CARDTEXT", "XML255")) }),
				CreateCard("WON_324", 103227, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_324", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 9), new Tag(GameTag.HEALTH, 9), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_324", "CARDTEXT", "JSON255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.ELITE, 1), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_326", 103229, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_326", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.DURABILITY, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_326", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_328", 103231, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_328", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_328", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.INSPIRE, 1) }),
				CreateCard("WON_329", 103232, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_329", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_329", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_330", 103233, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_330", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_330", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_331", 103234, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_331", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_331", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DISCOVER, 1), new Tag(GameTag.GRIMY_GOONS, 1) }),
				CreateCard("WON_332", 103235, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_332", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_332", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DISCOVER, 1), new Tag(GameTag.JADE_LOTUS, 1) }),
				CreateCard("WON_333", 103236, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_333", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_333", "CARDTEXT", "XML255")), new Tag(GameTag.DISCOVER, 1) }),
				CreateCard("WON_335", 103238, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_335", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_335", "CARDTEXT", "XML255")) }),
				CreateCard("WON_336", 103239, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_336", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_336", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.ELITE, 1), new Tag(GameTag.SPELLPOWER, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_337", 103240, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_337", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_337", "CARDTEXT", "XML255")) }),
				CreateCard("WON_338", 103241, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_338", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_338", "CARDTEXT", "XML255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_339", 103242, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_339", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_339", "CARDTEXT", "XML255")), new Tag(GameTag.TAUNT, 1), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_340", 105562, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_340", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_340", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.DEATHRATTLE, 1) }),
				CreateCard("WON_341", 105563, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_341", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_341", "CARDTEXT", "XML255")) }),
				CreateCard("WON_342", 105566, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_342", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_342", "CARDTEXT", "XML255")) }),
				CreateCard("WON_344", 105688, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_344", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_344", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("WON_347", 105901, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_347", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_347", "CARDTEXT", "XML255")) }),
				CreateCard("WON_350", 106465, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_350", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_350", "CARDTEXT", "XML255")), new Tag(GameTag.DISCOVER, 1) }),
				CreateCard("WON_351", 106467, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_351", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_351", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE) }),
				CreateCard("WON_357", 106559, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_357", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_357", "CARDTEXT", "JSON255")), new Tag(GameTag.TRIGGER_VISUAL, 1) }),
				CreateCard("WON_365", 106568, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_365", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 0), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_365", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DEMON), new Tag(GameTag.SPELLPOWER, 2) }),
				CreateCard("WON_366", 106578, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_366", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 5) }),
				CreateCard("WW_376", 101461, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WW_376", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WILD_WEST), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WW_376", "CARDTEXT", "XML255")), new Tag(GameTag.POISONOUS, 1) }),
				CreateCard("YOD_010", 56077, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("YOD_010", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.DRAGONS), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("YOD_010", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL), new Tag(GameTag.REBORN, 1) }),
				CreateCard("YOP_031", 61969, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("YOP_031", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("YOP_031", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.MURLOC), new Tag(GameTag.RUSH, 1), new Tag(GameTag.WINDFURY, 1) }),
				CreateCard("CORE_EX1_154a", 253, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("EX1_154a", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("EX1_154a", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_EX1_154b", 137, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("EX1_154b", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("EX1_154b", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_EX1_160a", 60, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("EX1_160a", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("EX1_160a", "CARDTEXT", "XML255")) }),
				CreateCard("CORE_EX1_160b", 835, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("EX1_160b", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("EX1_160b", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_154a", 70451, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_154a", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_154a", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_154b", 70452, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_154b", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_154b", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_155a", 71494, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_155a", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_155a", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_155b", 71495, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_155b", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_155b", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_160a", 71496, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_160a", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_160a", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_160b", 71497, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_160b", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_160b", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_164a", 70414, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_164a", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_164a", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_164b", 70413, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_164b", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_164b", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_166a", 71499, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_166a", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_166a", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_166b", 71498, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_166b", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_166b", "CARDTEXT", "XML255")), new Tag(GameTag.SILENCE, 1) }),
				CreateCard("VAN_EX1_178a", 71502, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_178a", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_178a", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_178b", 71501, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_178b", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_178b", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_573a", 71504, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_573a", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_573a", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_EX1_573b", 71503, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_EX1_573b", "CARDNAME", "XML255")), new Tag(GameTag.COST, 9), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_EX1_573b", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_NEW1_007a", 71367, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_007a", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_007a", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_NEW1_007b", 71365, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_007b", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.INVALID), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_007b", "CARDTEXT", "XML255")) }),
				CreateCard("CATA_558", 122937, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CATA_558", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CATA_558", "CARDTEXT", "XML255")), new Tag(GameTag.CANT_BE_TARGETED_BY_SPELLS, 1), new Tag(GameTag.CANT_BE_TARGETED_BY_HERO_POWERS, 1) }),
				CreateCard("CORE_NEW1_023", 76329, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_NEW1_023", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_NEW1_023", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.CANT_BE_TARGETED_BY_SPELLS, 1), new Tag(GameTag.CANT_BE_TARGETED_BY_HERO_POWERS, 1) }),
				CreateCard("EDR_598", 117420, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("EDR_598", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EMERALD_DREAM), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("EDR_598", "CARDTEXT", "XML255")), new Tag(GameTag.CANT_BE_TARGETED_BY_SPELLS, 1), new Tag(GameTag.CANT_BE_TARGETED_BY_HERO_POWERS, 1) }),
				CreateCard("VAN_NEW1_023", 70087, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_NEW1_023", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_NEW1_023", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.CANT_BE_TARGETED_BY_SPELLS, 1), new Tag(GameTag.CANT_BE_TARGETED_BY_HERO_POWERS, 1) }),
				CreateCard("CORE_LOOT_101", 86235, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_LOOT_101", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_LOOT_101", "CARDTEXT", "XML255")), new Tag(GameTag.SECRET, 1), new Tag(GameTag.ImmuneToSpellpower, 1) }),
				CreateCard("CORE_LOOT_373", 127471, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_LOOT_373", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_LOOT_373", "CARDTEXT", "XML255")), new Tag(GameTag.ImmuneToSpellpower, 1) }),
				CreateCard("WON_097", 102640, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_097", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_097", "CARDTEXT", "XML255")), new Tag(GameTag.ImmuneToSpellpower, 1) }),
				CreateCard("WON_098", 102641, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_098", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("WON_098", "CARDTEXT", "XML255")), new Tag(GameTag.InvisibleDeathrattle, 1) }),
				CreateCard("BAR_025", 62706, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("BAR_025", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.THE_BARRENS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("BAR_025", "CARDTEXT", "XML255")) }),
				CreateCard("BAR_896", 63701, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("BAR_896", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.THE_BARRENS), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("BAR_896", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE), new Tag(GameTag.RUSH, 1) }),
				CreateCard("AV_121", 70219, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_121", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_121", "CARDTEXT", "XML255")) }),
				CreateCard("AV_121e", 71423, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_121e", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_121e", "CARDTEXT", "XML255")) }),
				CreateCard("AV_122", 70220, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_122", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDRACE, (int)Race.DRAENEI), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_122", "CARDTEXT", "XML255+newline-space")) }),
				CreateCard("AV_123", 70221, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_123", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.STEALTH, 1), new Tag(GameTag.CARDTEXT, "<b>Stealth</b>\n<b>Honorable Kill:</b> Your next Hero Power costs (0).") }),
				CreateCard("AV_123e", 70222, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_123e", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("EDR_847e", "CARDTEXT", "XML255")) }),
				CreateCard("AV_124", 70223, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_124", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_124", "CARDTEXT", "XML255")) }),
				CreateCard("AV_131", 70234, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_131", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_131", "CARDTEXT", "XML255+strip-x+newline-space")) }),
				CreateCard("AV_131e", 74919, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_131e", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AT_024e", "CARDTEXT", "XML255")) }),
				CreateCard("AV_132", 70235, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_132", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 8), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.RUSH, 1), new Tag(GameTag.CARDTEXT, "<b>Rush</b>\n<b>Honorable Kill:</b> Deal 8 damage to the enemy hero.") }),
				CreateCard("AV_209", 67204, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_209", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, 14), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.DURABILITY, 3), new Tag(GameTag.TRIGGER_VISUAL, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_209", "CARDTEXT", "XML255+strip-x+newline-space")) }),
				CreateCard("AV_211t", 72718, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_211t", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.STEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_211t", "CARDTEXT", "XML255")) }),
				CreateCard("AV_212", 67210, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_212", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, "Deal $2 damage. <b>Honorable Kill:</b> Reduce the Cost of spells in your hand by (1).") }),
				CreateCard("AV_212e", 67285, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_212e", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_212e", "CARDTEXT", "XML255")) }),
				CreateCard("AV_215", 67217, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_215", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.RUSH, 1), new Tag(GameTag.CARDTEXT, "<b>Rush</b>\n<b>Honorable Kill:</b> Gain <b>Windfury</b>.") }),
				CreateCard("AV_224", 67241, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_224", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, "Deal $3 damage to a minion and cast a Secret from your deck. <b>Honorable Kill:</b> Cast 2.") }),
				CreateCard("AV_244", 67574, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_244", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.DURABILITY, 2), new Tag(GameTag.TRIGGER_VISUAL, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_244", "CARDTEXT", "XML255+newline-space")) }),
				CreateCard("AV_244e", 67814, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_244e", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_244e", "CARDTEXT", "XML255")) }),
				CreateCard("AV_259", 67833, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_259", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_259", "CARDTEXT", "XML255+newline-space")) }),
				CreateCard("AV_259e", 81891, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_259e", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_259e", "CARDTEXT", "XML255")) }),
				CreateCard("AV_259e2", 81892, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_259e2", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_259e2", "CARDTEXT", "XML255")) }),
				CreateCard("AV_313", 67757, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_313", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 8), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_313", "CARDTEXT", "XML255+strip-x+newline-space")) }),
				CreateCard("AV_313e", 73425, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_313e", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.WARLOCK), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AT_011e", "CARDTEXT", "XML255")) }),
				CreateCard("AV_315", 67759, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_315", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_315", "CARDTEXT", "XML255+newline-space")) }),
				CreateCard("AV_315e2", 67869, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_315e2", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("ETC_110e", "CARDTEXT", "XML255")) }),
				CreateCard("AV_340", 70261, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_340", "CARDNAME", "XML255")), new Tag(GameTag.COST, 8), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 9), new Tag(GameTag.HEALTH, 7), new Tag(GameTag.CARDRACE, (int)Race.DRAGON), new Tag(GameTag.TRIGGER_VISUAL, 1), new Tag(GameTag.CARDTEXT, "At the end of your turn, deal 2 damage to all enemies. <b>Honorable Kill:</b> Restore 4 Health to your hero.") }),
				CreateCard("AV_402", 70488, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_402", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.DURABILITY, 2), new Tag(GameTag.TRIGGER_VISUAL, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AV_402", "CARDTEXT", "XML255+strip-x+newline-space")) }),
				CreateCard("AV_565", 73459, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("AV_565", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.RUSH, 1), new Tag(GameTag.CARDTEXT, "<b>Rush</b>\n<b>Honorable Kill:</b> Draw a weapon.") }),
				CreateCard("ONY_003", 71228, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("ONY_003", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, "<b>Frenzy</b> and <b>Honorable Kill:</b> Draw a card.") }),
				CreateCard("ONY_010", 71233, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("ONY_010", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("ONY_010", "CARDTEXT", "XML255+strip-x+collapse-ws")) }),
				CreateCard("ONY_014", 71237, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("ONY_014", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, 14), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("ONY_014", "CARDTEXT", "XML255+strip-x+newline-space")) }),
				CreateCard("ONY_014e", 71260, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("ONY_014e", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, 14), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.TAG_ONE_TURN_EFFECT, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("ONY_014e", "CARDTEXT", "XML255")) }),
				CreateCard("ONY_032", 71289, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("ONY_032", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, 2012), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.DISCOVER, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("ONY_032", "CARDTEXT", "XML255+strip-x+newline-space")) }),
				CreateCard("WON_143", 102689, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("WON_143", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDRACE, (int)Race.ALL), new Tag(GameTag.INSPIRE, 1), new Tag(GameTag.OVERKILL, 1), new Tag(GameTag.SPELLBURST, 1), new Tag(GameTag.CARDTEXT, "<b>Inspire, Frenzy, Spellburst, Honorable Kill, Overkill:</b> Summon a random 1-Cost minion.") }),
				// MANATHIRST metadata
				CreateCard("RLK_518", 82689, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("RLK_518", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("RLK_518", "CARDTEXT", "JSON255")), new Tag(GameTag.TAUNT, 1), new Tag(GameTag.MANATHIRST, 8) }),
				CreateCard("RLK_843", 86274, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("RLK_843", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("RLK_843", "CARDTEXT", "XML255")), new Tag(GameTag.MANATHIRST, 8) }),
				CreateCard("RLK_923", 84749, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("RLK_923", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("RLK_923", "CARDTEXT", "XML255")), new Tag(GameTag.MANATHIRST, 4) }),
				CreateCard("RLK_951", 85604, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("RLK_951", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("RLK_951", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.MANATHIRST, 6) }),
				CreateCard("RLK_219", 86559, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("RLK_219", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("RLK_219", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.MANATHIRST, 6) }),
				CreateCard("NX2_051", 94889, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("NX2_051", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("NX2_051", "CARDTEXT", "JSON255")), new Tag(GameTag.RUSH, 1), new Tag(GameTag.MANATHIRST, 6) }),
				CreateCard("RLK_955", 85640, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("RLK_955", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("RLK_955", "CARDTEXT", "JSON255")), new Tag(GameTag.RUSH, 1), new Tag(GameTag.MANATHIRST, 7) }),
				CreateCard("NX2_010", 86507, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("NX2_010", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("NX2_010", "CARDTEXT", "JSON255")), new Tag(GameTag.TAUNT, 1), new Tag(GameTag.MANATHIRST, 11) }),
				CreateCard("NX2_021", 86655, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("NX2_021", "CARDNAME", "XML255")), new Tag(GameTag.COST, 3), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("NX2_021", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.MANATHIRST, 7) }),
				// MANATHIRST enchantments
				CreateCard("RLK_518e", 82690, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("RLK_518", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("RLK_518e", "CARDTEXT", "XML255")) }),
				CreateCard("RLK_923e1", 87293, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("RLK_923e1", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.TAG_ONE_TURN_EFFECT, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("RLK_923e1", "CARDTEXT", "XML255")) }),
				CreateCard("RLK_923e3", 87294, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("RLK_923e3", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.TAG_ONE_TURN_EFFECT, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("RLK_923e3", "CARDTEXT", "XML255")) }),
				CreateCard("RLK_955e", 85641, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("RLK_955", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("RLK_955e", "CARDTEXT", "XML255")) }),
				CreateCard("NX2_010e", 86508, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("NX2_010", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("NX2_010e", "CARDTEXT", "XML255")) }),
				// DREDGE metadata
				CreateCard("TSC_909", 72105, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_909", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDRACE, (int)Race.PIRATE), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_909", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DREDGE, 1) }),
				CreateCard("TSC_911", 72109, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_911", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_911", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DREDGE, 1) }),
				CreateCard("TSC_911e", 72110, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_911", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("AT_014e", "CARDTEXT", "XML255")) }),
				CreateCard("TSC_637", 72508, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_637", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_637", "CARDTEXT", "XML255+strip-x")), new Tag(GameTag.DREDGE, 1) }),
				CreateCard("TSC_916", 72119, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_916", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_916", "CARDTEXT", "XML255")), new Tag(GameTag.COMBO, 1), new Tag(GameTag.DREDGE, 1) }),
				CreateCard("TSC_942", 72592, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_942", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_942", "CARDTEXT", "XML255+strip-x+newline-space")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DREDGE, 1) }),
				CreateCard("TSC_942e", 72593, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_942", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_942e", "CARDTEXT", "XML255")) }),
				CreateCard("TID_714", 75631, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_714", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, "<b>Taunt</b>\n<b>Battlecry:</b> <b>Dredge</b>. Gain Armor equal to its Cost."), new Tag(GameTag.TAUNT, 1), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DREDGE, 1) }),
				CreateCard("NX2_018", 86619, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("NX2_018", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDRACE, (int)Race.UNDEAD), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("NX2_018", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DREDGE, 1) }),
				CreateCard("TID_700", 74988, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_700", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 4), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TID_700", "CARDTEXT", "XML255+strip-x+newline-space")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.DREDGE, 1) }),
				CreateCard("TID_700e", 74989, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_700", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, "Cost is (6).") }),

				// COLOSSAL metadata & roots
				// 1. Colaque (Druid) + Colaque's Shell
				CreateCard("TSC_026", 71712, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_026", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 7),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.DRUID),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.ELITE, 1),
					new Tag(GameTag.ATK, 6),
					new Tag(GameTag.HEALTH, 5),
					new Tag(GameTag.CARDRACE, (int)Race.BEAST),
					new Tag(GameTag.CARDTEXT, "<b>Colossal +1</b>\n<b>Immune</b> while you control Colaque's Shell."),
					new Tag(GameTag.COLOSSAL, 1)
				}, new[] { "TSC_026t" }),
				CreateCard("TSC_026t", 71828, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_026t", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 5),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.DRUID),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.ATK, 0),
					new Tag(GameTag.HEALTH, 8),
					new Tag(GameTag.CARDRACE, (int)Race.BEAST),
					new Tag(GameTag.TAUNT, 1),
					new Tag(GameTag.DEATHRATTLE, 1),
					new Tag(GameTag.COLOSSAL_LIMB, 1),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_026t", "CARDTEXT", "XML255"))
				}),

				// 2. Crabatoa (Rogue) + Claws, Weapon, Enchantment
				CreateCard("TSC_937", 72536, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_937", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 6),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.ROGUE),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.ELITE, 1),
					new Tag(GameTag.ATK, 6),
					new Tag(GameTag.HEALTH, 5),
					new Tag(GameTag.CARDRACE, (int)Race.BEAST),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_937", "CARDTEXT", "XML255")),
					new Tag(GameTag.COLOSSAL, 2)
				}, new[] { "TSC_937t", "TSC_937t3" }),
				CreateCard("TSC_937t", 72537, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_937t", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 2),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.ROGUE),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.ATK, 2),
					new Tag(GameTag.HEALTH, 1),
					new Tag(GameTag.CARDRACE, (int)Race.BEAST),
					new Tag(GameTag.RUSH, 1),
					new Tag(GameTag.DEATHRATTLE, 1),
					new Tag(GameTag.COLOSSAL_LIMB, 1),
					new Tag(GameTag.COLOSSAL_LIMB_ON_LEFT, 1),
					new Tag(GameTag.CARDTEXT, "<b>Rush</b>\n<b>Deathrattle:</b> Equip a 2/1 Claw.")
				}),
				CreateCard("TSC_937t3", 85859, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_937t3", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 2),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.ROGUE),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.ATK, 2),
					new Tag(GameTag.HEALTH, 1),
					new Tag(GameTag.CARDRACE, (int)Race.BEAST),
					new Tag(GameTag.RUSH, 1),
					new Tag(GameTag.DEATHRATTLE, 1),
					new Tag(GameTag.COLOSSAL_LIMB, 1),
					new Tag(GameTag.CARDTEXT, "<b>Rush</b>\n<b>Deathrattle:</b> Equip a 2/1 Claw.")
				}),
				CreateCard("TSC_937t2", 72580, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_937t2", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 1),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.ROGUE),
					new Tag(GameTag.CARDTYPE, (int)CardType.WEAPON),
					new Tag(GameTag.ATK, 2),
					new Tag(GameTag.DURABILITY, 1)
				}),
				CreateCard("TSC_937e", 72538, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_937e", "CARDNAME", "XML255")),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.ROGUE),
					new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_937e", "CARDTEXT", "XML255"))
				}),

				// 3. Hydralodon (Hunter) + Heads
				CreateCard("TSC_950", 72935, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_950", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 7),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.HUNTER),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.ELITE, 1),
					new Tag(GameTag.ATK, 5),
					new Tag(GameTag.HEALTH, 5),
					new Tag(GameTag.CARDRACE, (int)Race.BEAST),
					new Tag(GameTag.BATTLECRY, 1),
					new Tag(GameTag.CARDTEXT, "<b>Colossal +2</b>\n<b>Battlecry:</b> Give your Hydralodon Heads <b>Rush</b>."),
					new Tag(GameTag.COLOSSAL, 2)
				}, new[] { "TSC_950t", "TSC_950t2" }),
				CreateCard("TSC_950t", 72937, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_950t", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 2),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.HUNTER),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.ATK, 3),
					new Tag(GameTag.HEALTH, 1),
					new Tag(GameTag.CARDRACE, (int)Race.BEAST),
					new Tag(GameTag.DEATHRATTLE, 1),
					new Tag(GameTag.COLOSSAL_LIMB, 1),
					new Tag(GameTag.COLOSSAL_LIMB_ON_LEFT, 1),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_950t", "CARDTEXT", "XML255"))
				}),
				CreateCard("TSC_950t2", 85857, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_950t2", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 2),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.HUNTER),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.ATK, 3),
					new Tag(GameTag.HEALTH, 1),
					new Tag(GameTag.CARDRACE, (int)Race.BEAST),
					new Tag(GameTag.DEATHRATTLE, 1),
					new Tag(GameTag.COLOSSAL_LIMB, 1),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_950t2", "CARDTEXT", "XML255"))
				}),

				// 4. The Leviathan (Paladin) + Claw
				CreateCard("TSC_030", 71984, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_030", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 7),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.PALADIN),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.ELITE, 1),
					new Tag(GameTag.ATK, 4),
					new Tag(GameTag.HEALTH, 5),
					new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL),
					new Tag(GameTag.RUSH, 1),
					new Tag(GameTag.DIVINE_SHIELD, 1),
					new Tag(GameTag.DREDGE, 1),
					new Tag(GameTag.CARDTEXT, "<b>Colossal +1</b>\n<b>Rush</b>, <b>Divine Shield</b>\nAfter this attacks, <b>Dredge</b>."),
					new Tag(GameTag.COLOSSAL, 1)
				}, new[] { "TSC_030t2" }),
				CreateCard("TSC_030t2", 71982, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_030t2", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 3),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.PALADIN),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.ATK, 4),
					new Tag(GameTag.HEALTH, 2),
					new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL),
					new Tag(GameTag.RUSH, 1),
					new Tag(GameTag.DIVINE_SHIELD, 1),
					new Tag(GameTag.COLOSSAL_LIMB, 1),
					new Tag(GameTag.CARDTEXT, "<b>Rush</b>, <b>Divine Shield</b>\nAfter this attacks, draw a card.")
				}),

				// 5. Gaia, the Techtonic (Mage) + Drills
				CreateCard("TSC_029", 71841, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_029", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 8),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.MAGE),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.ELITE, 1),
					new Tag(GameTag.ATK, 5),
					new Tag(GameTag.HEALTH, 7),
					new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL),
					new Tag(GameTag.CARDTEXT, "<b>Colossal +2</b>\nAfter a friendly Mech attacks, deal 1 damage to all enemies."),
					new Tag(GameTag.COLOSSAL, 2)
				}, new[] { "TSC_029t", "TSC_029t2" }),
				CreateCard("TSC_029t", 80793, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_029t", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 3),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.MAGE),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.ATK, 2),
					new Tag(GameTag.HEALTH, 3),
					new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL),
					new Tag(GameTag.RUSH, 1),
					new Tag(GameTag.COLOSSAL_LIMB, 1),
					new Tag(GameTag.COLOSSAL_LIMB_ON_LEFT, 1),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_029t", "CARDTEXT", "XML255"))
				}),
				CreateCard("TSC_029t2", 85858, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_029t2", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 3),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.MAGE),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.ATK, 2),
					new Tag(GameTag.HEALTH, 3),
					new Tag(GameTag.CARDRACE, (int)Race.MECHANICAL),
					new Tag(GameTag.RUSH, 1),
					new Tag(GameTag.COLOSSAL_LIMB, 1),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_029t2", "CARDTEXT", "XML255"))
				}),

				// 6. Ozumat (Neutral) + 6 Tentacles
				CreateCard("TID_711", 75580, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_711", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 8),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.ELITE, 1),
					new Tag(GameTag.ATK, 6),
					new Tag(GameTag.HEALTH, 5),
					new Tag(GameTag.CARDRACE, (int)Race.BEAST),
					new Tag(GameTag.DEATHRATTLE, 1),
					new Tag(GameTag.CARDTEXT, "<b>Colossal +6</b>\n<b>Deathrattle:</b> For each of Ozumat's Tentacles, destroy a random enemy minion."),
					new Tag(GameTag.COLOSSAL, 6)
				}, new[] { "TID_711t", "TID_711t2", "TID_711t3", "TID_711t4", "TID_711t5", "TID_711t6" }),
				CreateCard("TID_711t", 75581, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_711t", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.COLOSSAL_LIMB, 1) }),
				CreateCard("TID_711t2", 85862, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_711t2", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.COLOSSAL_LIMB, 1) }),
				CreateCard("TID_711t3", 85863, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_711t3", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.COLOSSAL_LIMB, 1) }),
				CreateCard("TID_711t4", 85864, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_711t4", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.COLOSSAL_LIMB, 1) }),
				CreateCard("TID_711t5", 85865, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_711t5", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.COLOSSAL_LIMB, 1) }),
				CreateCard("TID_711t6", 85866, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_711t6", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.ATK, 1), new Tag(GameTag.HEALTH, 3), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.COLOSSAL_LIMB, 1) }),

				// 7. Neptulon the Tidehunter (Neutral) + Hands
				CreateCard("TID_712", 75583, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_712", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 10),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.ELITE, 1),
					new Tag(GameTag.ATK, 7),
					new Tag(GameTag.HEALTH, 7),
					new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL),
					new Tag(GameTag.RUSH, 1),
					new Tag(GameTag.WINDFURY, 1),
					new Tag(GameTag.CARDTEXT, "<b>Colossal +2</b>, <b>Rush</b>, <b>Windfury</b>\nWhenever Neptulon attacks, if you control any Hands, they attack instead."),
					new Tag(GameTag.COLOSSAL, 2)
				}, new[] { "TID_712t", "TID_712t2" }),
				CreateCard("TID_712t", 75584, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_712t", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 4),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.ATK, 4),
					new Tag(GameTag.HEALTH, 2),
					new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL),
					new Tag(GameTag.COLOSSAL_LIMB, 1),
					new Tag(GameTag.COLOSSAL_LIMB_ON_LEFT, 1),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TID_712t", "CARDTEXT", "XML255"))
				}),
				CreateCard("TID_712t2", 80016, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_712t2", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 4),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.ATK, 4),
					new Tag(GameTag.HEALTH, 2),
					new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL),
					new Tag(GameTag.COLOSSAL_LIMB, 1),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TID_712t2", "CARDTEXT", "XML255"))
				}),

				// 8. Blackwater Behemoth (Priest) + Lure
				CreateCard("TSC_216", 72488, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_216", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 7),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.PRIEST),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.ELITE, 1),
					new Tag(GameTag.ATK, 8),
					new Tag(GameTag.HEALTH, 10),
					new Tag(GameTag.CARDRACE, (int)Race.BEAST),
					new Tag(GameTag.LIFESTEAL, 1),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_216", "CARDTEXT", "XML255")),
					new Tag(GameTag.COLOSSAL, 1)
				}, new[] { "TSC_216t" }),
				CreateCard("TSC_216t", 72489, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_216t", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 2),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.PRIEST),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.ATK, 1),
					new Tag(GameTag.HEALTH, 4),
					new Tag(GameTag.CARDRACE, (int)Race.BEAST),
					new Tag(GameTag.COLOSSAL_LIMB, 1),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_216t", "CARDTEXT", "JSON255+strip-x+collapse-ws"))
				}),

				// 9. Glugg the Gulper (Shaman) + Tails, Enchantment
				CreateCard("TSC_639", 72553, new Tag[] {
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_639", "CARDNAME", "XML255")),
					new Tag(GameTag.COST, 7),
					new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY),
					new Tag(GameTag.CLASS, (int)CardClass.SHAMAN),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.ELITE, 1),
					new Tag(GameTag.ATK, 3),
					new Tag(GameTag.HEALTH, 5),
					new Tag(GameTag.CARDRACE, (int)Race.BEAST),
					new Tag(GameTag.CARDTEXT, "<b>Colossal +3</b>\nAfter a friendly minion dies, gain its original stats."),
					new Tag(GameTag.COLOSSAL, 3)
				}, new[] { "TSC_639t", "TSC_639t2", "TSC_639t3" }),
				CreateCard("TSC_639t", 72554, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_639t", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.TAUNT, 1), new Tag(GameTag.COLOSSAL_LIMB, 1) }),
				CreateCard("TSC_639t2", 85860, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_639t2", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.TAUNT, 1), new Tag(GameTag.COLOSSAL_LIMB, 1) }),
				CreateCard("TSC_639t3", 85861, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_639t3", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.TAUNT, 1), new Tag(GameTag.COLOSSAL_LIMB, 1) }),
				CreateCard("TSC_639e", 72557, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_639e", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_639e", "CARDTEXT", "XML255")) }),
				CreateCard("BAR_309", 62873, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("BAR_309", "CARDNAME", "XML255")), new Tag(GameTag.COST, 0), new Tag(GameTag.CARD_SET, (int)CardSet.THE_BARRENS), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("BAR_309", "CARDTEXT", "XML255")) }),
				CreateCard("BT_233", 57718, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("BT_233", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE), new Tag(GameTag.CLASS, (int)CardClass.WARRIOR), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("BT_233", "CARDTEXT", "XML255")) }),
				CreateCard("BT_235", 57847, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("BT_235", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE), new Tag(GameTag.CLASS, (int)CardClass.DEMONHUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("BT_235", "CARDTEXT", "XML255+underscore-nbsp+collapse-ws")) }),
				CreateCard("BT_514", 59869, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("BT_514", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE), new Tag(GameTag.CLASS, (int)CardClass.DEMONHUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("BT_514", "CARDTEXT", "XML255")) }),
				CreateCard("EDR_476", 114627, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("EDR_476", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EMERALD_DREAM), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.EPIC), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("EDR_476", "CARDTEXT", "XML255")) }),
				CreateCard("TID_001", 76117, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TID_001", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.DRUID), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TID_001", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS1_112", 68299, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS1_112", "CARDNAME", "XML255")), new Tag(GameTag.COST, 5), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS1_112", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS1_130", 68301, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS1_130", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PRIEST), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS1_130", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_032", 68327, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_032", "CARDNAME", "XML255")), new Tag(GameTag.COST, 7), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.MAGE), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_032", "CARDTEXT", "XML255")) }),
				CreateCard("VAN_CS2_089", 68362, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_089", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.PALADIN), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_089", "CARDTEXT", "XML255")) }),
				CreateCard("YOP_027", 61965, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("YOP_027", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag(GameTag.CLASS, (int)CardClass.HUNTER), new Tag(GameTag.CARDTYPE, (int)CardType.SPELL), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("YOP_027", "CARDTEXT", "XML255")) }),
				CreateCard("BAR_069", 62548, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("BAR_069", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.THE_BARRENS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 5), new Tag(GameTag.HEALTH, 10), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("BAR_069", "CARDTEXT", "XML255+newline-space")), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("BAR_745", 63252, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("BAR_745", "CARDNAME", "XML255")), new Tag(GameTag.COST, 2), new Tag(GameTag.CARD_SET, (int)CardSet.THE_BARRENS), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("BAR_745", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.BEAST), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("BAR_750", 63508, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("BAR_750", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.THE_BARRENS), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.RARE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 6), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("BAR_750", "CARDTEXT", "XML255+strip-x+collapse-ws")), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.BATTLECRY, 1), new Tag(GameTag.TAUNT, 1) }),
				CreateCard("CORE_UNG_084", 120523, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("CORE_UNG_084", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CORE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("CORE_UNG_084", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("TSC_963", 74890, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TSC_963", "CARDNAME", "XML255")), new Tag(GameTag.COST, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag(GameTag.CLASS, (int)CardClass.ROGUE), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 1), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("TSC_963", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.PIRATE), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("VAN_CS2_042", 68333, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("VAN_CS2_042", "CARDNAME", "XML255")), new Tag(GameTag.COST, 6), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag(GameTag.CLASS, (int)CardClass.SHAMAN), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.FREE), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 6), new Tag(GameTag.HEALTH, 5), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("VAN_CS2_042", "CARDTEXT", "XML255")), new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("DMF_066", 61620, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("DMF_066", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 3), new Tag(GameTag.HEALTH, 4), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("DMF_066", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),
				CreateCard("RLK_104", 79790, new Tag[] { new Tag(GameTag.CARDNAME, CardTextCatalog.Get("RLK_104", "CARDNAME", "XML255")), new Tag(GameTag.COST, 4), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL), new Tag(GameTag.CARDTYPE, (int)CardType.MINION), new Tag(GameTag.RARITY, (int)Rarity.COMMON), new Tag(GameTag.COLLECTIBLE, 1), new Tag(GameTag.ATK, 2), new Tag(GameTag.HEALTH, 2), new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("RLK_104", "CARDTEXT", "XML255")), new Tag(GameTag.BATTLECRY, 1) }),

			};
		}

		private static Card CreateCard(string cardId, int dbfId, Tag[] tags, string[] appendages = null)
		{
			var card = new Card(cardId, dbfId, tags, new Dictionary<PlayReq, int>(), Array.Empty<string>(), Array.Empty<Tag>());
			if (appendages != null && appendages.Length > 0)
			{
				card.ColossalAppendages.AddRange(appendages);
			}
			return card;
		}

		internal static void AddAll(Dictionary<string, CardDef> cards)
		{
			cards.Add("BT_701", new CardDef());
			CardDef source_CORE_AT_055 = cards["AT_055"];
			cards.Add("CORE_AT_055", new CardDef(source_CORE_AT_055.Entourage, source_CORE_AT_055.PlayReqs, source_CORE_AT_055.Power));
			CardDef source_CORE_AT_062 = cards["AT_062"];
			cards.Add("CORE_AT_062", new CardDef(source_CORE_AT_062.Entourage, source_CORE_AT_062.PlayReqs, source_CORE_AT_062.Power));
			CardDef source_CORE_AT_064 = cards["AT_064"];
			cards.Add("CORE_AT_064", new CardDef(source_CORE_AT_064.Entourage, source_CORE_AT_064.PlayReqs, source_CORE_AT_064.Power));
			CardDef source_CORE_BOT_222 = cards["BOT_222"];
			cards.Add("CORE_BOT_222", new CardDef(source_CORE_BOT_222.Entourage, source_CORE_BOT_222.PlayReqs, source_CORE_BOT_222.Power));
			CardDef source_CORE_BOT_256 = cards["BOT_256"];
			cards.Add("CORE_BOT_256", new CardDef(source_CORE_BOT_256.Entourage, source_CORE_BOT_256.PlayReqs, source_CORE_BOT_256.Power));
			CardDef source_CORE_BOT_451 = cards["BOT_451"];
			cards.Add("CORE_BOT_451", new CardDef(source_CORE_BOT_451.Entourage, source_CORE_BOT_451.PlayReqs, source_CORE_BOT_451.Power));
			CardDef source_CORE_BOT_576 = cards["BOT_576"];
			cards.Add("CORE_BOT_576", new CardDef(source_CORE_BOT_576.Entourage, source_CORE_BOT_576.PlayReqs, source_CORE_BOT_576.Power));
			CardDef source_CORE_BRM_013 = cards["BRM_013"];
			cards.Add("CORE_BRM_013", new CardDef(source_CORE_BRM_013.Entourage, source_CORE_BRM_013.PlayReqs, source_CORE_BRM_013.Power));
			CardDef source_CORE_CFM_344 = cards["CFM_344"];
			cards.Add("CORE_CFM_344", new CardDef(source_CORE_CFM_344.Entourage, source_CORE_CFM_344.PlayReqs, source_CORE_CFM_344.Power));
			CardDef source_CORE_CFM_604 = cards["CFM_604"];
			cards.Add("CORE_CFM_604", new CardDef(source_CORE_CFM_604.Entourage, source_CORE_CFM_604.PlayReqs, source_CORE_CFM_604.Power));
			CardDef source_CORE_CFM_670 = cards["CFM_670"];
			cards.Add("CORE_CFM_670", new CardDef(source_CORE_CFM_670.Entourage, source_CORE_CFM_670.PlayReqs, source_CORE_CFM_670.Power));
			CardDef source_CORE_CFM_753 = cards["CFM_753"];
			cards.Add("CORE_CFM_753", new CardDef(source_CORE_CFM_753.Entourage, source_CORE_CFM_753.PlayReqs, source_CORE_CFM_753.Power));
			CardDef source_CORE_CFM_781 = cards["CFM_781"];
			cards.Add("CORE_CFM_781", new CardDef(source_CORE_CFM_781.Entourage, source_CORE_CFM_781.PlayReqs, source_CORE_CFM_781.Power));
			CardDef source_CORE_CFM_790 = cards["CFM_790"];
			cards.Add("CORE_CFM_790", new CardDef(source_CORE_CFM_790.Entourage, source_CORE_CFM_790.PlayReqs, source_CORE_CFM_790.Power));
			CardDef source_CORE_CS1_112 = cards["CS1_112"];
			cards.Add("CORE_CS1_112", new CardDef(source_CORE_CS1_112.Entourage, source_CORE_CS1_112.PlayReqs, source_CORE_CS1_112.Power));
			CardDef source_CORE_CS1_130 = cards["CS1_130"];
			cards.Add("CORE_CS1_130", new CardDef(source_CORE_CS1_130.Entourage, source_CORE_CS1_130.PlayReqs, source_CORE_CS1_130.Power));
			CardDef source_CORE_CS2_004 = cards["CS2_004"];
			cards.Add("CORE_CS2_004", new CardDef(source_CORE_CS2_004.Entourage, source_CORE_CS2_004.PlayReqs, source_CORE_CS2_004.Power));
			CardDef source_CORE_CS2_009 = cards["CS2_009"];
			cards.Add("CORE_CS2_009", new CardDef(source_CORE_CS2_009.Entourage, source_CORE_CS2_009.PlayReqs, source_CORE_CS2_009.Power));
			CardDef source_CORE_CS2_023 = cards["CS2_023"];
			cards.Add("CORE_CS2_023", new CardDef(source_CORE_CS2_023.Entourage, source_CORE_CS2_023.PlayReqs, source_CORE_CS2_023.Power));
			CardDef source_CORE_CS2_024 = cards["CS2_024"];
			cards.Add("CORE_CS2_024", new CardDef(source_CORE_CS2_024.Entourage, source_CORE_CS2_024.PlayReqs, source_CORE_CS2_024.Power));
			CardDef source_CORE_CS2_028 = cards["CS2_028"];
			cards.Add("CORE_CS2_028", new CardDef(source_CORE_CS2_028.Entourage, source_CORE_CS2_028.PlayReqs, source_CORE_CS2_028.Power));
			CardDef source_CORE_CS2_029 = cards["CS2_029"];
			cards.Add("CORE_CS2_029", new CardDef(source_CORE_CS2_029.Entourage, source_CORE_CS2_029.PlayReqs, source_CORE_CS2_029.Power));
			CardDef source_CORE_CS2_032 = cards["CS2_032"];
			cards.Add("CORE_CS2_032", new CardDef(source_CORE_CS2_032.Entourage, source_CORE_CS2_032.PlayReqs, source_CORE_CS2_032.Power));
			CardDef source_CORE_CS2_042 = cards["CS2_042"];
			cards.Add("CORE_CS2_042", new CardDef(source_CORE_CS2_042.Entourage, source_CORE_CS2_042.PlayReqs, source_CORE_CS2_042.Power));
			CardDef source_CORE_CS2_053 = cards["CS2_053"];
			cards.Add("CORE_CS2_053", new CardDef(source_CORE_CS2_053.Entourage, source_CORE_CS2_053.PlayReqs, source_CORE_CS2_053.Power));
			CardDef source_CORE_CS2_062 = cards["CS2_062"];
			cards.Add("CORE_CS2_062", new CardDef(source_CORE_CS2_062.Entourage, source_CORE_CS2_062.PlayReqs, source_CORE_CS2_062.Power));
			CardDef source_CORE_CS2_072 = cards["CS2_072"];
			cards.Add("CORE_CS2_072", new CardDef(source_CORE_CS2_072.Entourage, source_CORE_CS2_072.PlayReqs, source_CORE_CS2_072.Power));
			CardDef source_CORE_CS2_074 = cards["CS2_074"];
			cards.Add("CORE_CS2_074", new CardDef(source_CORE_CS2_074.Entourage, source_CORE_CS2_074.PlayReqs, source_CORE_CS2_074.Power));
			CardDef source_CORE_CS2_076 = cards["CS2_076"];
			cards.Add("CORE_CS2_076", new CardDef(source_CORE_CS2_076.Entourage, source_CORE_CS2_076.PlayReqs, source_CORE_CS2_076.Power));
			CardDef source_CORE_CS2_093 = cards["CS2_093"];
			cards.Add("CORE_CS2_093", new CardDef(source_CORE_CS2_093.Entourage, source_CORE_CS2_093.PlayReqs, source_CORE_CS2_093.Power));
			CardDef source_CORE_CS2_094 = cards["CS2_094"];
			cards.Add("CORE_CS2_094", new CardDef(source_CORE_CS2_094.Entourage, source_CORE_CS2_094.PlayReqs, source_CORE_CS2_094.Power));
			CardDef source_CORE_CS2_108 = cards["CS2_108"];
			cards.Add("CORE_CS2_108", new CardDef(source_CORE_CS2_108.Entourage, source_CORE_CS2_108.PlayReqs, source_CORE_CS2_108.Power));
			CardDef source_CORE_CS2_122 = cards["CS2_122"];
			cards.Add("CORE_CS2_122", new CardDef(source_CORE_CS2_122.Entourage, source_CORE_CS2_122.PlayReqs, source_CORE_CS2_122.Power));
			CardDef source_CORE_CS2_188 = cards["CS2_188"];
			cards.Add("CORE_CS2_188", new CardDef(source_CORE_CS2_188.Entourage, source_CORE_CS2_188.PlayReqs, source_CORE_CS2_188.Power));
			CardDef source_CORE_CS2_189 = cards["CS2_189"];
			cards.Add("CORE_CS2_189", new CardDef(source_CORE_CS2_189.Entourage, source_CORE_CS2_189.PlayReqs, source_CORE_CS2_189.Power));
			CardDef source_CORE_CS2_222 = cards["CS2_222"];
			cards.Add("CORE_CS2_222", new CardDef(source_CORE_CS2_222.Entourage, source_CORE_CS2_222.PlayReqs, source_CORE_CS2_222.Power));
			CardDef source_CORE_DAL_575 = cards["DAL_575"];
			cards.Add("CORE_DAL_575", new CardDef(source_CORE_DAL_575.Entourage, source_CORE_DAL_575.PlayReqs, source_CORE_DAL_575.Power));
			CardDef source_CORE_DAL_720 = cards["DAL_720"];
			cards.Add("CORE_DAL_720", new CardDef(source_CORE_DAL_720.Entourage, source_CORE_DAL_720.PlayReqs, source_CORE_DAL_720.Power));
			CardDef source_CORE_DS1_184 = cards["DS1_184"];
			cards.Add("CORE_DS1_184", new CardDef(source_CORE_DS1_184.Entourage, source_CORE_DS1_184.PlayReqs, source_CORE_DS1_184.Power));
			CardDef source_CORE_DS1_185 = cards["DS1_185"];
			cards.Add("CORE_DS1_185", new CardDef(source_CORE_DS1_185.Entourage, source_CORE_DS1_185.PlayReqs, source_CORE_DS1_185.Power));
			CardDef source_CORE_EX1_007 = cards["EX1_007"];
			cards.Add("CORE_EX1_007", new CardDef(source_CORE_EX1_007.Entourage, source_CORE_EX1_007.PlayReqs, source_CORE_EX1_007.Power));
			CardDef source_CORE_EX1_011 = cards["EX1_011"];
			cards.Add("CORE_EX1_011", new CardDef(source_CORE_EX1_011.Entourage, source_CORE_EX1_011.PlayReqs, source_CORE_EX1_011.Power));
			CardDef source_CORE_EX1_012 = cards["EX1_012"];
			cards.Add("CORE_EX1_012", new CardDef(source_CORE_EX1_012.Entourage, source_CORE_EX1_012.PlayReqs, source_CORE_EX1_012.Power));
			CardDef source_CORE_EX1_014 = cards["EX1_014"];
			cards.Add("CORE_EX1_014", new CardDef(source_CORE_EX1_014.Entourage, source_CORE_EX1_014.PlayReqs, source_CORE_EX1_014.Power));
			CardDef source_CORE_EX1_043 = cards["EX1_043"];
			cards.Add("CORE_EX1_043", new CardDef(source_CORE_EX1_043.Entourage, source_CORE_EX1_043.PlayReqs, source_CORE_EX1_043.Power));
			CardDef source_CORE_EX1_058 = cards["EX1_058"];
			cards.Add("CORE_EX1_058", new CardDef(source_CORE_EX1_058.Entourage, source_CORE_EX1_058.PlayReqs, source_CORE_EX1_058.Power));
			CardDef source_CORE_EX1_059 = cards["EX1_059"];
			cards.Add("CORE_EX1_059", new CardDef(source_CORE_EX1_059.Entourage, source_CORE_EX1_059.PlayReqs, source_CORE_EX1_059.Power));
			CardDef source_CORE_EX1_082 = cards["EX1_082"];
			cards.Add("CORE_EX1_082", new CardDef(source_CORE_EX1_082.Entourage, source_CORE_EX1_082.PlayReqs, source_CORE_EX1_082.Power));
			CardDef source_CORE_EX1_096 = cards["EX1_096"];
			cards.Add("CORE_EX1_096", new CardDef(source_CORE_EX1_096.Entourage, source_CORE_EX1_096.PlayReqs, source_CORE_EX1_096.Power));
			CardDef source_CORE_EX1_100 = cards["EX1_100"];
			cards.Add("CORE_EX1_100", new CardDef(source_CORE_EX1_100.Entourage, source_CORE_EX1_100.PlayReqs, source_CORE_EX1_100.Power));
			CardDef source_CORE_EX1_103 = cards["EX1_103"];
			cards.Add("CORE_EX1_103", new CardDef(source_CORE_EX1_103.Entourage, source_CORE_EX1_103.PlayReqs, source_CORE_EX1_103.Power));
			CardDef source_CORE_EX1_110 = cards["EX1_110"];
			cards.Add("CORE_EX1_110", new CardDef(source_CORE_EX1_110.Entourage, source_CORE_EX1_110.PlayReqs, source_CORE_EX1_110.Power));
			CardDef source_CORE_EX1_129 = cards["EX1_129"];
			cards.Add("CORE_EX1_129", new CardDef(source_CORE_EX1_129.Entourage, source_CORE_EX1_129.PlayReqs, source_CORE_EX1_129.Power));
			CardDef source_CORE_EX1_131 = cards["EX1_131"];
			cards.Add("CORE_EX1_131", new CardDef(source_CORE_EX1_131.Entourage, source_CORE_EX1_131.PlayReqs, source_CORE_EX1_131.Power));
			CardDef source_CORE_EX1_134 = cards["EX1_134"];
			cards.Add("CORE_EX1_134", new CardDef(source_CORE_EX1_134.Entourage, source_CORE_EX1_134.PlayReqs, source_CORE_EX1_134.Power));
			CardDef source_CORE_EX1_145 = cards["EX1_145"];
			cards.Add("CORE_EX1_145", new CardDef(source_CORE_EX1_145.Entourage, source_CORE_EX1_145.PlayReqs, source_CORE_EX1_145.Power));
			CardDef source_CORE_EX1_154 = cards["EX1_154"];
			cards.Add("CORE_EX1_154", new CardDef(source_CORE_EX1_154.Entourage, source_CORE_EX1_154.PlayReqs, source_CORE_EX1_154.Power));
			CardDef source_CORE_EX1_160 = cards["EX1_160"];
			cards.Add("CORE_EX1_160", new CardDef(source_CORE_EX1_160.Entourage, source_CORE_EX1_160.PlayReqs, source_CORE_EX1_160.Power));
			CardDef source_CORE_EX1_162 = cards["EX1_162"];
			cards.Add("CORE_EX1_162", new CardDef(source_CORE_EX1_162.Entourage, source_CORE_EX1_162.PlayReqs, source_CORE_EX1_162.Power));
			CardDef source_CORE_EX1_169 = cards["EX1_169"];
			cards.Add("CORE_EX1_169", new CardDef(source_CORE_EX1_169.Entourage, source_CORE_EX1_169.PlayReqs, source_CORE_EX1_169.Power));
			CardDef source_CORE_EX1_189 = cards["EX1_189"];
			cards.Add("CORE_EX1_189", new CardDef(source_CORE_EX1_189.Entourage, source_CORE_EX1_189.PlayReqs, source_CORE_EX1_189.Power));
			CardDef source_CORE_EX1_238 = cards["EX1_238"];
			cards.Add("CORE_EX1_238", new CardDef(source_CORE_EX1_238.Entourage, source_CORE_EX1_238.PlayReqs, source_CORE_EX1_238.Power));
			CardDef source_CORE_EX1_246 = cards["EX1_246"];
			cards.Add("CORE_EX1_246", new CardDef(source_CORE_EX1_246.Entourage, source_CORE_EX1_246.PlayReqs, source_CORE_EX1_246.Power));
			CardDef source_CORE_EX1_259 = cards["EX1_259"];
			cards.Add("CORE_EX1_259", new CardDef(source_CORE_EX1_259.Entourage, source_CORE_EX1_259.PlayReqs, source_CORE_EX1_259.Power));
			CardDef source_CORE_EX1_278 = cards["EX1_278"];
			cards.Add("CORE_EX1_278", new CardDef(source_CORE_EX1_278.Entourage, source_CORE_EX1_278.PlayReqs, source_CORE_EX1_278.Power));
			CardDef source_CORE_EX1_287 = cards["EX1_287"];
			cards.Add("CORE_EX1_287", new CardDef(source_CORE_EX1_287.Entourage, source_CORE_EX1_287.PlayReqs, source_CORE_EX1_287.Power));
			CardDef source_CORE_EX1_289 = cards["EX1_289"];
			cards.Add("CORE_EX1_289", new CardDef(source_CORE_EX1_289.Entourage, source_CORE_EX1_289.PlayReqs, source_CORE_EX1_289.Power));
			CardDef source_CORE_EX1_302 = cards["EX1_302"];
			cards.Add("CORE_EX1_302", new CardDef(source_CORE_EX1_302.Entourage, source_CORE_EX1_302.PlayReqs, source_CORE_EX1_302.Power));
			CardDef source_CORE_EX1_309 = cards["EX1_309"];
			cards.Add("CORE_EX1_309", new CardDef(source_CORE_EX1_309.Entourage, source_CORE_EX1_309.PlayReqs, source_CORE_EX1_309.Power));
			CardDef source_CORE_EX1_310 = cards["EX1_310"];
			cards.Add("CORE_EX1_310", new CardDef(source_CORE_EX1_310.Entourage, source_CORE_EX1_310.PlayReqs, source_CORE_EX1_310.Power));
			CardDef source_CORE_EX1_312 = cards["EX1_312"];
			cards.Add("CORE_EX1_312", new CardDef(source_CORE_EX1_312.Entourage, source_CORE_EX1_312.PlayReqs, source_CORE_EX1_312.Power));
			CardDef source_CORE_EX1_319 = cards["EX1_319"];
			cards.Add("CORE_EX1_319", new CardDef(source_CORE_EX1_319.Entourage, source_CORE_EX1_319.PlayReqs, source_CORE_EX1_319.Power));
			CardDef source_CORE_EX1_362 = cards["EX1_362"];
			cards.Add("CORE_EX1_362", new CardDef(source_CORE_EX1_362.Entourage, source_CORE_EX1_362.PlayReqs, source_CORE_EX1_362.Power));
			CardDef source_CORE_EX1_391 = cards["EX1_391"];
			cards.Add("CORE_EX1_391", new CardDef(source_CORE_EX1_391.Entourage, source_CORE_EX1_391.PlayReqs, source_CORE_EX1_391.Power));
			CardDef source_CORE_EX1_414 = cards["EX1_414"];
			cards.Add("CORE_EX1_414", new CardDef(source_CORE_EX1_414.Entourage, source_CORE_EX1_414.PlayReqs, source_CORE_EX1_414.Power));
			CardDef source_CORE_EX1_506 = cards["EX1_506"];
			cards.Add("CORE_EX1_506", new CardDef(source_CORE_EX1_506.Entourage, source_CORE_EX1_506.PlayReqs, source_CORE_EX1_506.Power));
			CardDef source_CORE_EX1_507 = cards["EX1_507"];
			cards.Add("CORE_EX1_507", new CardDef(source_CORE_EX1_507.Entourage, source_CORE_EX1_507.PlayReqs, source_CORE_EX1_507.Power));
			CardDef source_CORE_EX1_509 = cards["EX1_509"];
			cards.Add("CORE_EX1_509", new CardDef(source_CORE_EX1_509.Entourage, source_CORE_EX1_509.PlayReqs, source_CORE_EX1_509.Power));
			CardDef source_CORE_EX1_559 = cards["EX1_559"];
			cards.Add("CORE_EX1_559", new CardDef(source_CORE_EX1_559.Entourage, source_CORE_EX1_559.PlayReqs, source_CORE_EX1_559.Power));
			CardDef source_CORE_EX1_604 = cards["EX1_604"];
			cards.Add("CORE_EX1_604", new CardDef(source_CORE_EX1_604.Entourage, source_CORE_EX1_604.PlayReqs, source_CORE_EX1_604.Power));
			CardDef source_CORE_EX1_606 = cards["EX1_606"];
			cards.Add("CORE_EX1_606", new CardDef(source_CORE_EX1_606.Entourage, source_CORE_EX1_606.PlayReqs, source_CORE_EX1_606.Power));
			CardDef source_CORE_EX1_610 = cards["EX1_610"];
			cards.Add("CORE_EX1_610", new CardDef(source_CORE_EX1_610.Entourage, source_CORE_EX1_610.PlayReqs, source_CORE_EX1_610.Power));
			CardDef source_CORE_EX1_611 = cards["EX1_611"];
			cards.Add("CORE_EX1_611", new CardDef(source_CORE_EX1_611.Entourage, source_CORE_EX1_611.PlayReqs, source_CORE_EX1_611.Power));
			CardDef source_CORE_EX1_619 = cards["EX1_619"];
			cards.Add("CORE_EX1_619", new CardDef(source_CORE_EX1_619.Entourage, source_CORE_EX1_619.PlayReqs, source_CORE_EX1_619.Power));
			CardDef source_CORE_GIL_531 = cards["GIL_531"];
			cards.Add("CORE_GIL_531", new CardDef(source_CORE_GIL_531.Entourage, source_CORE_GIL_531.PlayReqs, source_CORE_GIL_531.Power));
			CardDef source_CORE_GIL_534 = cards["GIL_534"];
			cards.Add("CORE_GIL_534", new CardDef(source_CORE_GIL_534.Entourage, source_CORE_GIL_534.PlayReqs, source_CORE_GIL_534.Power));
			CardDef source_CORE_GIL_577 = cards["GIL_577"];
			cards.Add("CORE_GIL_577", new CardDef(source_CORE_GIL_577.Entourage, source_CORE_GIL_577.PlayReqs, source_CORE_GIL_577.Power));
			CardDef source_CORE_GIL_622 = cards["GIL_622"];
			cards.Add("CORE_GIL_622", new CardDef(source_CORE_GIL_622.Entourage, source_CORE_GIL_622.PlayReqs, source_CORE_GIL_622.Power));
			CardDef source_CORE_GIL_623 = cards["GIL_623"];
			cards.Add("CORE_GIL_623", new CardDef(source_CORE_GIL_623.Entourage, source_CORE_GIL_623.PlayReqs, source_CORE_GIL_623.Power));
			CardDef source_CORE_GIL_836 = cards["GIL_836"];
			cards.Add("CORE_GIL_836", new CardDef(source_CORE_GIL_836.Entourage, source_CORE_GIL_836.PlayReqs, source_CORE_GIL_836.Power));
			CardDef source_CORE_GVG_059 = cards["GVG_059"];
			cards.Add("CORE_GVG_059", new CardDef(source_CORE_GVG_059.Entourage, source_CORE_GVG_059.PlayReqs, source_CORE_GVG_059.Power));
			CardDef source_CORE_GVG_061 = cards["GVG_061"];
			cards.Add("CORE_GVG_061", new CardDef(source_CORE_GVG_061.Entourage, source_CORE_GVG_061.PlayReqs, source_CORE_GVG_061.Power));
			cards.Add("CORE_GVG_085", new CardDef());
			CardDef source_CORE_GVG_103 = cards["GVG_103"];
			cards.Add("CORE_GVG_103", new CardDef(source_CORE_GVG_103.Entourage, source_CORE_GVG_103.PlayReqs, source_CORE_GVG_103.Power));
			CardDef source_CORE_GVG_114 = cards["GVG_114"];
			cards.Add("CORE_GVG_114", new CardDef(source_CORE_GVG_114.Entourage, source_CORE_GVG_114.PlayReqs, source_CORE_GVG_114.Power));
			cards.Add("CORE_ICC_038", new CardDef());
			CardDef source_CORE_ICC_055 = cards["ICC_055"];
			cards.Add("CORE_ICC_055", new CardDef(source_CORE_ICC_055.Entourage, source_CORE_ICC_055.PlayReqs, source_CORE_ICC_055.Power));
			CardDef source_CORE_ICC_210 = cards["ICC_210"];
			cards.Add("CORE_ICC_210", new CardDef(source_CORE_ICC_210.Entourage, source_CORE_ICC_210.PlayReqs, source_CORE_ICC_210.Power));
			CardDef source_CORE_ICC_214 = cards["ICC_214"];
			cards.Add("CORE_ICC_214", new CardDef(source_CORE_ICC_214.Entourage, source_CORE_ICC_214.PlayReqs, source_CORE_ICC_214.Power));
			CardDef source_CORE_ICC_407 = cards["ICC_407"];
			cards.Add("CORE_ICC_407", new CardDef(source_CORE_ICC_407.Entourage, source_CORE_ICC_407.PlayReqs, source_CORE_ICC_407.Power));
			CardDef source_CORE_KAR_057 = cards["KAR_057"];
			cards.Add("CORE_KAR_057", new CardDef(source_CORE_KAR_057.Entourage, source_CORE_KAR_057.PlayReqs, source_CORE_KAR_057.Power));
			CardDef source_CORE_KAR_061 = cards["KAR_061"];
			cards.Add("CORE_KAR_061", new CardDef(source_CORE_KAR_061.Entourage, source_CORE_KAR_061.PlayReqs, source_CORE_KAR_061.Power));
			CardDef source_CORE_KAR_062 = cards["KAR_062"];
			cards.Add("CORE_KAR_062", new CardDef(source_CORE_KAR_062.Entourage, source_CORE_KAR_062.PlayReqs, source_CORE_KAR_062.Power));
			CardDef source_CORE_KAR_069 = cards["KAR_069"];
			cards.Add("CORE_KAR_069", new CardDef(source_CORE_KAR_069.Entourage, source_CORE_KAR_069.PlayReqs, source_CORE_KAR_069.Power));
			CardDef source_CORE_KAR_077 = cards["KAR_077"];
			cards.Add("CORE_KAR_077", new CardDef(source_CORE_KAR_077.Entourage, source_CORE_KAR_077.PlayReqs, source_CORE_KAR_077.Power));
			CardDef source_CORE_LOOT_013 = cards["LOOT_013"];
			cards.Add("CORE_LOOT_013", new CardDef(source_CORE_LOOT_013.Entourage, source_CORE_LOOT_013.PlayReqs, source_CORE_LOOT_013.Power));
			CardDef source_CORE_LOOT_044 = cards["LOOT_044"];
			cards.Add("CORE_LOOT_044", new CardDef(source_CORE_LOOT_044.Entourage, source_CORE_LOOT_044.PlayReqs, source_CORE_LOOT_044.Power));
			CardDef source_CORE_LOOT_309 = cards["LOOT_309"];
			cards.Add("CORE_LOOT_309", new CardDef(source_CORE_LOOT_309.Entourage, source_CORE_LOOT_309.PlayReqs, source_CORE_LOOT_309.Power));
			CardDef source_CORE_LOOT_368 = cards["LOOT_368"];
			cards.Add("CORE_LOOT_368", new CardDef(source_CORE_LOOT_368.Entourage, source_CORE_LOOT_368.PlayReqs, source_CORE_LOOT_368.Power));
			CardDef source_CORE_LOOT_413 = cards["LOOT_413"];
			cards.Add("CORE_LOOT_413", new CardDef(source_CORE_LOOT_413.Entourage, source_CORE_LOOT_413.PlayReqs, source_CORE_LOOT_413.Power));
			CardDef source_CORE_NEW1_018 = cards["NEW1_018"];
			cards.Add("CORE_NEW1_018", new CardDef(source_CORE_NEW1_018.Entourage, source_CORE_NEW1_018.PlayReqs, source_CORE_NEW1_018.Power));
			CardDef source_CORE_NEW1_020 = cards["NEW1_020"];
			cards.Add("CORE_NEW1_020", new CardDef(source_CORE_NEW1_020.Entourage, source_CORE_NEW1_020.PlayReqs, source_CORE_NEW1_020.Power));
			CardDef source_CORE_NEW1_021 = cards["NEW1_021"];
			cards.Add("CORE_NEW1_021", new CardDef(source_CORE_NEW1_021.Entourage, source_CORE_NEW1_021.PlayReqs, source_CORE_NEW1_021.Power));
			CardDef source_CORE_NEW1_022 = cards["NEW1_022"];
			cards.Add("CORE_NEW1_022", new CardDef(source_CORE_NEW1_022.Entourage, source_CORE_NEW1_022.PlayReqs, source_CORE_NEW1_022.Power));
			CardDef source_CORE_NEW1_027 = cards["NEW1_027"];
			cards.Add("CORE_NEW1_027", new CardDef(source_CORE_NEW1_027.Entourage, source_CORE_NEW1_027.PlayReqs, source_CORE_NEW1_027.Power));
			CardDef source_CORE_NEW1_031 = cards["NEW1_031"];
			cards.Add("CORE_NEW1_031", new CardDef(source_CORE_NEW1_031.Entourage, source_CORE_NEW1_031.PlayReqs, source_CORE_NEW1_031.Power));
			CardDef source_CORE_OG_031 = cards["OG_031"];
			cards.Add("CORE_OG_031", new CardDef(source_CORE_OG_031.Entourage, source_CORE_OG_031.PlayReqs, source_CORE_OG_031.Power));
			CardDef source_CORE_OG_044 = cards["OG_044"];
			cards.Add("CORE_OG_044", new CardDef(source_CORE_OG_044.Entourage, source_CORE_OG_044.PlayReqs, source_CORE_OG_044.Power));
			CardDef source_CORE_OG_149 = cards["OG_149"];
			cards.Add("CORE_OG_149", new CardDef(source_CORE_OG_149.Entourage, source_CORE_OG_149.PlayReqs, source_CORE_OG_149.Power));
			CardDef source_CORE_OG_211 = cards["OG_211"];
			cards.Add("CORE_OG_211", new CardDef(source_CORE_OG_211.Entourage, source_CORE_OG_211.PlayReqs, source_CORE_OG_211.Power));
			CardDef source_CORE_OG_218 = cards["OG_218"];
			cards.Add("CORE_OG_218", new CardDef(source_CORE_OG_218.Entourage, source_CORE_OG_218.PlayReqs, source_CORE_OG_218.Power));
			CardDef source_CORE_TRL_111 = cards["TRL_111"];
			cards.Add("CORE_TRL_111", new CardDef(source_CORE_TRL_111.Entourage, source_CORE_TRL_111.PlayReqs, source_CORE_TRL_111.Power));
			CardDef source_CORE_TRL_240 = cards["TRL_240"];
			cards.Add("CORE_TRL_240", new CardDef(source_CORE_TRL_240.Entourage, source_CORE_TRL_240.PlayReqs, source_CORE_TRL_240.Power));
			CardDef source_CORE_TRL_307 = cards["TRL_307"];
			cards.Add("CORE_TRL_307", new CardDef(source_CORE_TRL_307.Entourage, source_CORE_TRL_307.PlayReqs, source_CORE_TRL_307.Power));
			CardDef source_CORE_TRL_900 = cards["TRL_900"];
			cards.Add("CORE_TRL_900", new CardDef(source_CORE_TRL_900.Entourage, source_CORE_TRL_900.PlayReqs, source_CORE_TRL_900.Power));
			CardDef source_CORE_ULD_191 = cards["ULD_191"];
			cards.Add("CORE_ULD_191", new CardDef(source_CORE_ULD_191.Entourage, source_CORE_ULD_191.PlayReqs, source_CORE_ULD_191.Power));
			CardDef source_CORE_ULD_271 = cards["ULD_271"];
			cards.Add("CORE_ULD_271", new CardDef(source_CORE_ULD_271.Entourage, source_CORE_ULD_271.PlayReqs, source_CORE_ULD_271.Power));
			CardDef source_CORE_UNG_205 = cards["UNG_205"];
			cards.Add("CORE_UNG_205", new CardDef(source_CORE_UNG_205.Entourage, source_CORE_UNG_205.PlayReqs, source_CORE_UNG_205.Power));
			CardDef source_CORE_UNG_809 = cards["UNG_809"];
			cards.Add("CORE_UNG_809", new CardDef(source_CORE_UNG_809.Entourage, source_CORE_UNG_809.PlayReqs, source_CORE_UNG_809.Power));
			CardDef source_CORE_UNG_848 = cards["UNG_848"];
			cards.Add("CORE_UNG_848", new CardDef(source_CORE_UNG_848.Entourage, source_CORE_UNG_848.PlayReqs, source_CORE_UNG_848.Power));
			CardDef source_CORE_UNG_912 = cards["UNG_912"];
			cards.Add("CORE_UNG_912", new CardDef(source_CORE_UNG_912.Entourage, source_CORE_UNG_912.PlayReqs, source_CORE_UNG_912.Power));
			CardDef source_CORE_UNG_928 = cards["UNG_928"];
			cards.Add("CORE_UNG_928", new CardDef(source_CORE_UNG_928.Entourage, source_CORE_UNG_928.PlayReqs, source_CORE_UNG_928.Power));
			CardDef source_CORE_UNG_952 = cards["UNG_952"];
			cards.Add("CORE_UNG_952", new CardDef(source_CORE_UNG_952.Entourage, source_CORE_UNG_952.PlayReqs, source_CORE_UNG_952.Power));
			CardDef source_CORE_WON_337 = cards["KAR_091"];
			cards.Add("CORE_WON_337", new CardDef(source_CORE_WON_337.Entourage, source_CORE_WON_337.PlayReqs, source_CORE_WON_337.Power));
			CardDef source_CORE_WON_350 = cards["CFM_940"];
			cards.Add("CORE_WON_350", new CardDef(source_CORE_WON_350.Entourage, source_CORE_WON_350.PlayReqs, source_CORE_WON_350.Power));
			CardDef source_CORE_WON_351 = cards["CFM_325"];
			cards.Add("CORE_WON_351", new CardDef(source_CORE_WON_351.Entourage, source_CORE_WON_351.PlayReqs, source_CORE_WON_351.Power));
			cards.Add("CS3_030", new CardDef());
			CardDef source_Core_UNG_072 = cards["UNG_072"];
			cards.Add("Core_UNG_072", new CardDef(source_Core_UNG_072.Entourage, source_Core_UNG_072.PlayReqs, source_Core_UNG_072.Power));
			cards.Add("DMF_044", new CardDef());
			cards.Add("DMF_059", new CardDef());
			cards.Add("DMF_114", new CardDef());
			cards.Add("EDR_486", new CardDef());
			cards.Add("GDB_452", new CardDef());
			cards.Add("SCH_137", new CardDef());
			cards.Add("SCH_143", new CardDef());
			cards.Add("SCH_145", new CardDef());
			cards.Add("SCH_310", new CardDef());
			cards.Add("SCH_712", new CardDef());
			cards.Add("TIME_045", new CardDef());
			cards.Add("TIME_056", new CardDef());
			cards.Add("TIME_856", new CardDef());
			cards.Add("TLC_248", new CardDef());
			cards.Add("TSC_053", new CardDef());
			cards.Add("TTN_710", new CardDef());
			CardDef source_VAN_CS1_113 = cards["CS1_113"];
			cards.Add("VAN_CS1_113", new CardDef(source_VAN_CS1_113.Entourage, source_VAN_CS1_113.PlayReqs, source_VAN_CS1_113.Power));
			CardDef source_VAN_CS1_129 = cards["CS1_129"];
			cards.Add("VAN_CS1_129", new CardDef(source_VAN_CS1_129.Entourage, source_VAN_CS1_129.PlayReqs, source_VAN_CS1_129.Power));
			CardDef source_VAN_CS2_003 = cards["CS2_003"];
			cards.Add("VAN_CS2_003", new CardDef(source_VAN_CS2_003.Entourage, source_VAN_CS2_003.PlayReqs, source_VAN_CS2_003.Power));
			CardDef source_VAN_CS2_004 = cards["CS2_004"];
			cards.Add("VAN_CS2_004", new CardDef(source_VAN_CS2_004.Entourage, source_VAN_CS2_004.PlayReqs, source_VAN_CS2_004.Power));
			CardDef source_VAN_CS2_005 = cards["CS2_005"];
			cards.Add("VAN_CS2_005", new CardDef(source_VAN_CS2_005.Entourage, source_VAN_CS2_005.PlayReqs, source_VAN_CS2_005.Power));
			CardDef source_VAN_CS2_007 = cards["CS2_007"];
			cards.Add("VAN_CS2_007", new CardDef(source_VAN_CS2_007.Entourage, source_VAN_CS2_007.PlayReqs, source_VAN_CS2_007.Power));
			CardDef source_VAN_CS2_008 = cards["CS2_008"];
			cards.Add("VAN_CS2_008", new CardDef(source_VAN_CS2_008.Entourage, source_VAN_CS2_008.PlayReqs, source_VAN_CS2_008.Power));
			CardDef source_VAN_CS2_011 = cards["CS2_011"];
			cards.Add("VAN_CS2_011", new CardDef(source_VAN_CS2_011.Entourage, source_VAN_CS2_011.PlayReqs, source_VAN_CS2_011.Power));
			CardDef source_VAN_CS2_012 = cards["CS2_012"];
			cards.Add("VAN_CS2_012", new CardDef(source_VAN_CS2_012.Entourage, source_VAN_CS2_012.PlayReqs, source_VAN_CS2_012.Power));
			CardDef source_VAN_CS2_013 = cards["CS2_013"];
			cards.Add("VAN_CS2_013", new CardDef(source_VAN_CS2_013.Entourage, source_VAN_CS2_013.PlayReqs, source_VAN_CS2_013.Power));
			CardDef source_VAN_CS2_022 = cards["CS2_022"];
			cards.Add("VAN_CS2_022", new CardDef(source_VAN_CS2_022.Entourage, source_VAN_CS2_022.PlayReqs, source_VAN_CS2_022.Power));
			CardDef source_VAN_CS2_023 = cards["CS2_023"];
			cards.Add("VAN_CS2_023", new CardDef(source_VAN_CS2_023.Entourage, source_VAN_CS2_023.PlayReqs, source_VAN_CS2_023.Power));
			CardDef source_VAN_CS2_024 = cards["CS2_024"];
			cards.Add("VAN_CS2_024", new CardDef(source_VAN_CS2_024.Entourage, source_VAN_CS2_024.PlayReqs, source_VAN_CS2_024.Power));
			CardDef source_VAN_CS2_025 = cards["CS2_025"];
			cards.Add("VAN_CS2_025", new CardDef(source_VAN_CS2_025.Entourage, source_VAN_CS2_025.PlayReqs, source_VAN_CS2_025.Power));
			CardDef source_VAN_CS2_026 = cards["CS2_026"];
			cards.Add("VAN_CS2_026", new CardDef(source_VAN_CS2_026.Entourage, source_VAN_CS2_026.PlayReqs, source_VAN_CS2_026.Power));
			CardDef source_VAN_CS2_027 = cards["CS2_027"];
			cards.Add("VAN_CS2_027", new CardDef(source_VAN_CS2_027.Entourage, source_VAN_CS2_027.PlayReqs, source_VAN_CS2_027.Power));
			CardDef source_VAN_CS2_028 = cards["CS2_028"];
			cards.Add("VAN_CS2_028", new CardDef(source_VAN_CS2_028.Entourage, source_VAN_CS2_028.PlayReqs, source_VAN_CS2_028.Power));
			CardDef source_VAN_CS2_029 = cards["CS2_029"];
			cards.Add("VAN_CS2_029", new CardDef(source_VAN_CS2_029.Entourage, source_VAN_CS2_029.PlayReqs, source_VAN_CS2_029.Power));
			CardDef source_VAN_CS2_031 = cards["CS2_031"];
			cards.Add("VAN_CS2_031", new CardDef(source_VAN_CS2_031.Entourage, source_VAN_CS2_031.PlayReqs, source_VAN_CS2_031.Power));
			CardDef source_VAN_CS2_037 = cards["CS2_037"];
			cards.Add("VAN_CS2_037", new CardDef(source_VAN_CS2_037.Entourage, source_VAN_CS2_037.PlayReqs, source_VAN_CS2_037.Power));
			CardDef source_VAN_CS2_039 = cards["CS2_039"];
			cards.Add("VAN_CS2_039", new CardDef(source_VAN_CS2_039.Entourage, source_VAN_CS2_039.PlayReqs, source_VAN_CS2_039.Power));
			CardDef source_VAN_CS2_041 = cards["CS2_041"];
			cards.Add("VAN_CS2_041", new CardDef(source_VAN_CS2_041.Entourage, source_VAN_CS2_041.PlayReqs, source_VAN_CS2_041.Power));
			CardDef source_VAN_CS2_045 = cards["CS2_045"];
			cards.Add("VAN_CS2_045", new CardDef(source_VAN_CS2_045.Entourage, source_VAN_CS2_045.PlayReqs, source_VAN_CS2_045.Power));
			CardDef source_VAN_CS2_046 = cards["CS2_046"];
			cards.Add("VAN_CS2_046", new CardDef(source_VAN_CS2_046.Entourage, source_VAN_CS2_046.PlayReqs, source_VAN_CS2_046.Power));
			CardDef source_VAN_CS2_053 = cards["CS2_053"];
			cards.Add("VAN_CS2_053", new CardDef(source_VAN_CS2_053.Entourage, source_VAN_CS2_053.PlayReqs, source_VAN_CS2_053.Power));
			CardDef source_VAN_CS2_057 = cards["CS2_057"];
			cards.Add("VAN_CS2_057", new CardDef(source_VAN_CS2_057.Entourage, source_VAN_CS2_057.PlayReqs, source_VAN_CS2_057.Power));
			CardDef source_VAN_CS2_059 = cards["CS2_059"];
			cards.Add("VAN_CS2_059", new CardDef(source_VAN_CS2_059.Entourage, source_VAN_CS2_059.PlayReqs, source_VAN_CS2_059.Power));
			CardDef source_VAN_CS2_061 = cards["CS2_061"];
			cards.Add("VAN_CS2_061", new CardDef(source_VAN_CS2_061.Entourage, source_VAN_CS2_061.PlayReqs, source_VAN_CS2_061.Power));
			CardDef source_VAN_CS2_062 = cards["CS2_062"];
			cards.Add("VAN_CS2_062", new CardDef(source_VAN_CS2_062.Entourage, source_VAN_CS2_062.PlayReqs, source_VAN_CS2_062.Power));
			CardDef source_VAN_CS2_063 = cards["CS2_063"];
			cards.Add("VAN_CS2_063", new CardDef(source_VAN_CS2_063.Entourage, source_VAN_CS2_063.PlayReqs, source_VAN_CS2_063.Power));
			CardDef source_VAN_CS2_064 = cards["CS2_064"];
			cards.Add("VAN_CS2_064", new CardDef(source_VAN_CS2_064.Entourage, source_VAN_CS2_064.PlayReqs, source_VAN_CS2_064.Power));
			CardDef source_VAN_CS2_072 = cards["CS2_072"];
			cards.Add("VAN_CS2_072", new CardDef(source_VAN_CS2_072.Entourage, source_VAN_CS2_072.PlayReqs, source_VAN_CS2_072.Power));
			CardDef source_VAN_CS2_073 = cards["CS2_073"];
			cards.Add("VAN_CS2_073", new CardDef(source_VAN_CS2_073.Entourage, source_VAN_CS2_073.PlayReqs, source_VAN_CS2_073.Power));
			CardDef source_VAN_CS2_074 = cards["CS2_074"];
			cards.Add("VAN_CS2_074", new CardDef(source_VAN_CS2_074.Entourage, source_VAN_CS2_074.PlayReqs, source_VAN_CS2_074.Power));
			CardDef source_VAN_CS2_075 = cards["CS2_075"];
			cards.Add("VAN_CS2_075", new CardDef(source_VAN_CS2_075.Entourage, source_VAN_CS2_075.PlayReqs, source_VAN_CS2_075.Power));
			CardDef source_VAN_CS2_076 = cards["CS2_076"];
			cards.Add("VAN_CS2_076", new CardDef(source_VAN_CS2_076.Entourage, source_VAN_CS2_076.PlayReqs, source_VAN_CS2_076.Power));
			CardDef source_VAN_CS2_077 = cards["CS2_077"];
			cards.Add("VAN_CS2_077", new CardDef(source_VAN_CS2_077.Entourage, source_VAN_CS2_077.PlayReqs, source_VAN_CS2_077.Power));
			cards.Add("VAN_CS2_080", new CardDef());
			CardDef source_VAN_CS2_084 = cards["CS2_084"];
			cards.Add("VAN_CS2_084", new CardDef(source_VAN_CS2_084.Entourage, source_VAN_CS2_084.PlayReqs, source_VAN_CS2_084.Power));
			CardDef source_VAN_CS2_087 = cards["CS2_087"];
			cards.Add("VAN_CS2_087", new CardDef(source_VAN_CS2_087.Entourage, source_VAN_CS2_087.PlayReqs, source_VAN_CS2_087.Power));
			cards.Add("VAN_CS2_091", new CardDef());
			CardDef source_VAN_CS2_092 = cards["CS2_092"];
			cards.Add("VAN_CS2_092", new CardDef(source_VAN_CS2_092.Entourage, source_VAN_CS2_092.PlayReqs, source_VAN_CS2_092.Power));
			CardDef source_VAN_CS2_093 = cards["CS2_093"];
			cards.Add("VAN_CS2_093", new CardDef(source_VAN_CS2_093.Entourage, source_VAN_CS2_093.PlayReqs, source_VAN_CS2_093.Power));
			CardDef source_VAN_CS2_094 = cards["CS2_094"];
			cards.Add("VAN_CS2_094", new CardDef(source_VAN_CS2_094.Entourage, source_VAN_CS2_094.PlayReqs, source_VAN_CS2_094.Power));
			CardDef source_VAN_CS2_103 = cards["CS2_103"];
			cards.Add("VAN_CS2_103", new CardDef(source_VAN_CS2_103.Entourage, source_VAN_CS2_103.PlayReqs, source_VAN_CS2_103.Power));
			CardDef source_VAN_CS2_104 = cards["CS2_104"];
			cards.Add("VAN_CS2_104", new CardDef(source_VAN_CS2_104.Entourage, source_VAN_CS2_104.PlayReqs, source_VAN_CS2_104.Power));
			CardDef source_VAN_CS2_105 = cards["CS2_105"];
			cards.Add("VAN_CS2_105", new CardDef(source_VAN_CS2_105.Entourage, source_VAN_CS2_105.PlayReqs, source_VAN_CS2_105.Power));
			cards.Add("VAN_CS2_106", new CardDef());
			CardDef source_VAN_CS2_108 = cards["CS2_108"];
			cards.Add("VAN_CS2_108", new CardDef(source_VAN_CS2_108.Entourage, source_VAN_CS2_108.PlayReqs, source_VAN_CS2_108.Power));
			cards.Add("VAN_CS2_112", new CardDef());
			CardDef source_VAN_CS2_114 = cards["CS2_114"];
			cards.Add("VAN_CS2_114", new CardDef(source_VAN_CS2_114.Entourage, source_VAN_CS2_114.PlayReqs, source_VAN_CS2_114.Power));
			CardDef source_VAN_CS2_117 = cards["CS2_117"];
			cards.Add("VAN_CS2_117", new CardDef(source_VAN_CS2_117.Entourage, source_VAN_CS2_117.PlayReqs, source_VAN_CS2_117.Power));
			CardDef source_VAN_CS2_122 = cards["CS2_122"];
			cards.Add("VAN_CS2_122", new CardDef(source_VAN_CS2_122.Entourage, source_VAN_CS2_122.PlayReqs, source_VAN_CS2_122.Power));
			CardDef source_VAN_CS2_141 = cards["CS2_141"];
			cards.Add("VAN_CS2_141", new CardDef(source_VAN_CS2_141.Entourage, source_VAN_CS2_141.PlayReqs, source_VAN_CS2_141.Power));
			cards.Add("VAN_CS2_142", new CardDef());
			CardDef source_VAN_CS2_146 = cards["CS2_146"];
			cards.Add("VAN_CS2_146", new CardDef(source_VAN_CS2_146.Entourage, source_VAN_CS2_146.PlayReqs, source_VAN_CS2_146.Power));
			CardDef source_VAN_CS2_147 = cards["CS2_147"];
			cards.Add("VAN_CS2_147", new CardDef(source_VAN_CS2_147.Entourage, source_VAN_CS2_147.PlayReqs, source_VAN_CS2_147.Power));
			CardDef source_VAN_CS2_150 = cards["CS2_150"];
			cards.Add("VAN_CS2_150", new CardDef(source_VAN_CS2_150.Entourage, source_VAN_CS2_150.PlayReqs, source_VAN_CS2_150.Power));
			CardDef source_VAN_CS2_151 = cards["CS2_151"];
			cards.Add("VAN_CS2_151", new CardDef(source_VAN_CS2_151.Entourage, source_VAN_CS2_151.PlayReqs, source_VAN_CS2_151.Power));
			cards.Add("VAN_CS2_155", new CardDef());
			CardDef source_VAN_CS2_181 = cards["CS2_181"];
			cards.Add("VAN_CS2_181", new CardDef(source_VAN_CS2_181.Entourage, source_VAN_CS2_181.PlayReqs, source_VAN_CS2_181.Power));
			CardDef source_VAN_CS2_188 = cards["CS2_188"];
			cards.Add("VAN_CS2_188", new CardDef(source_VAN_CS2_188.Entourage, source_VAN_CS2_188.PlayReqs, source_VAN_CS2_188.Power));
			CardDef source_VAN_CS2_189 = cards["CS2_189"];
			cards.Add("VAN_CS2_189", new CardDef(source_VAN_CS2_189.Entourage, source_VAN_CS2_189.PlayReqs, source_VAN_CS2_189.Power));
			CardDef source_VAN_CS2_196 = cards["CS2_196"];
			cards.Add("VAN_CS2_196", new CardDef(source_VAN_CS2_196.Entourage, source_VAN_CS2_196.PlayReqs, source_VAN_CS2_196.Power));
			cards.Add("VAN_CS2_197", new CardDef());
			CardDef source_VAN_CS2_203 = cards["CS2_203"];
			cards.Add("VAN_CS2_203", new CardDef(source_VAN_CS2_203.Entourage, source_VAN_CS2_203.PlayReqs, source_VAN_CS2_203.Power));
			CardDef source_VAN_CS2_222 = cards["CS2_222"];
			cards.Add("VAN_CS2_222", new CardDef(source_VAN_CS2_222.Entourage, source_VAN_CS2_222.PlayReqs, source_VAN_CS2_222.Power));
			CardDef source_VAN_CS2_226 = cards["CS2_226"];
			cards.Add("VAN_CS2_226", new CardDef(source_VAN_CS2_226.Entourage, source_VAN_CS2_226.PlayReqs, source_VAN_CS2_226.Power));
			CardDef source_VAN_CS2_227 = cards["CS2_227"];
			cards.Add("VAN_CS2_227", new CardDef(source_VAN_CS2_227.Entourage, source_VAN_CS2_227.PlayReqs, source_VAN_CS2_227.Power));
			CardDef source_VAN_CS2_234 = cards["CS2_234"];
			cards.Add("VAN_CS2_234", new CardDef(source_VAN_CS2_234.Entourage, source_VAN_CS2_234.PlayReqs, source_VAN_CS2_234.Power));
			CardDef source_VAN_CS2_235 = cards["CS2_235"];
			cards.Add("VAN_CS2_235", new CardDef(source_VAN_CS2_235.Entourage, source_VAN_CS2_235.PlayReqs, source_VAN_CS2_235.Power));
			CardDef source_VAN_CS2_236 = cards["CS2_236"];
			cards.Add("VAN_CS2_236", new CardDef(source_VAN_CS2_236.Entourage, source_VAN_CS2_236.PlayReqs, source_VAN_CS2_236.Power));
			CardDef source_VAN_CS2_237 = cards["CS2_237"];
			cards.Add("VAN_CS2_237", new CardDef(source_VAN_CS2_237.Entourage, source_VAN_CS2_237.PlayReqs, source_VAN_CS2_237.Power));
			CardDef source_VAN_DS1_055 = cards["DS1_055"];
			cards.Add("VAN_DS1_055", new CardDef(source_VAN_DS1_055.Entourage, source_VAN_DS1_055.PlayReqs, source_VAN_DS1_055.Power));
			CardDef source_VAN_DS1_070 = cards["DS1_070"];
			cards.Add("VAN_DS1_070", new CardDef(source_VAN_DS1_070.Entourage, source_VAN_DS1_070.PlayReqs, source_VAN_DS1_070.Power));
			CardDef source_VAN_DS1_175 = cards["DS1_175"];
			cards.Add("VAN_DS1_175", new CardDef(source_VAN_DS1_175.Entourage, source_VAN_DS1_175.PlayReqs, source_VAN_DS1_175.Power));
			CardDef source_VAN_DS1_178 = cards["DS1_178"];
			cards.Add("VAN_DS1_178", new CardDef(source_VAN_DS1_178.Entourage, source_VAN_DS1_178.PlayReqs, source_VAN_DS1_178.Power));
			CardDef source_VAN_DS1_183 = cards["DS1_183"];
			cards.Add("VAN_DS1_183", new CardDef(source_VAN_DS1_183.Entourage, source_VAN_DS1_183.PlayReqs, source_VAN_DS1_183.Power));
			CardDef source_VAN_DS1_185 = cards["DS1_185"];
			cards.Add("VAN_DS1_185", new CardDef(source_VAN_DS1_185.Entourage, source_VAN_DS1_185.PlayReqs, source_VAN_DS1_185.Power));
			CardDef source_VAN_DS1_188 = cards["DS1_188"];
			cards.Add("VAN_DS1_188", new CardDef(source_VAN_DS1_188.Entourage, source_VAN_DS1_188.PlayReqs, source_VAN_DS1_188.Power));
			CardDef source_VAN_DS1_233 = cards["DS1_233"];
			cards.Add("VAN_DS1_233", new CardDef(source_VAN_DS1_233.Entourage, source_VAN_DS1_233.PlayReqs, source_VAN_DS1_233.Power));
			CardDef source_VAN_EX1_001 = cards["EX1_001"];
			cards.Add("VAN_EX1_001", new CardDef(source_VAN_EX1_001.Entourage, source_VAN_EX1_001.PlayReqs, source_VAN_EX1_001.Power));
			CardDef source_VAN_EX1_004 = cards["EX1_004"];
			cards.Add("VAN_EX1_004", new CardDef(source_VAN_EX1_004.Entourage, source_VAN_EX1_004.PlayReqs, source_VAN_EX1_004.Power));
			CardDef source_VAN_EX1_006 = cards["EX1_006"];
			cards.Add("VAN_EX1_006", new CardDef(source_VAN_EX1_006.Entourage, source_VAN_EX1_006.PlayReqs, source_VAN_EX1_006.Power));
			CardDef source_VAN_EX1_007 = cards["EX1_007"];
			cards.Add("VAN_EX1_007", new CardDef(source_VAN_EX1_007.Entourage, source_VAN_EX1_007.PlayReqs, source_VAN_EX1_007.Power));
			CardDef source_VAN_EX1_011 = cards["EX1_011"];
			cards.Add("VAN_EX1_011", new CardDef(source_VAN_EX1_011.Entourage, source_VAN_EX1_011.PlayReqs, source_VAN_EX1_011.Power));
			CardDef source_VAN_EX1_012 = cards["EX1_012"];
			cards.Add("VAN_EX1_012", new CardDef(source_VAN_EX1_012.Entourage, source_VAN_EX1_012.PlayReqs, source_VAN_EX1_012.Power));
			CardDef source_VAN_EX1_014 = cards["EX1_014"];
			cards.Add("VAN_EX1_014", new CardDef(source_VAN_EX1_014.Entourage, source_VAN_EX1_014.PlayReqs, source_VAN_EX1_014.Power));
			CardDef source_VAN_EX1_015 = cards["EX1_015"];
			cards.Add("VAN_EX1_015", new CardDef(source_VAN_EX1_015.Entourage, source_VAN_EX1_015.PlayReqs, source_VAN_EX1_015.Power));
			CardDef source_VAN_EX1_016 = cards["EX1_016"];
			cards.Add("VAN_EX1_016", new CardDef(source_VAN_EX1_016.Entourage, source_VAN_EX1_016.PlayReqs, source_VAN_EX1_016.Power));
			CardDef source_VAN_EX1_019 = cards["EX1_019"];
			cards.Add("VAN_EX1_019", new CardDef(source_VAN_EX1_019.Entourage, source_VAN_EX1_019.PlayReqs, source_VAN_EX1_019.Power));
			CardDef source_VAN_EX1_025 = cards["EX1_025"];
			cards.Add("VAN_EX1_025", new CardDef(source_VAN_EX1_025.Entourage, source_VAN_EX1_025.PlayReqs, source_VAN_EX1_025.Power));
			CardDef source_VAN_EX1_029 = cards["EX1_029"];
			cards.Add("VAN_EX1_029", new CardDef(source_VAN_EX1_029.Entourage, source_VAN_EX1_029.PlayReqs, source_VAN_EX1_029.Power));
			cards.Add("VAN_EX1_032", new CardDef());
			CardDef source_VAN_EX1_043 = cards["EX1_043"];
			cards.Add("VAN_EX1_043", new CardDef(source_VAN_EX1_043.Entourage, source_VAN_EX1_043.PlayReqs, source_VAN_EX1_043.Power));
			CardDef source_VAN_EX1_044 = cards["EX1_044"];
			cards.Add("VAN_EX1_044", new CardDef(source_VAN_EX1_044.Entourage, source_VAN_EX1_044.PlayReqs, source_VAN_EX1_044.Power));
			CardDef source_VAN_EX1_046 = cards["EX1_046"];
			cards.Add("VAN_EX1_046", new CardDef(source_VAN_EX1_046.Entourage, source_VAN_EX1_046.PlayReqs, source_VAN_EX1_046.Power));
			CardDef source_VAN_EX1_048 = cards["EX1_048"];
			cards.Add("VAN_EX1_048", new CardDef(source_VAN_EX1_048.Entourage, source_VAN_EX1_048.PlayReqs, source_VAN_EX1_048.Power));
			CardDef source_VAN_EX1_049 = cards["EX1_049"];
			cards.Add("VAN_EX1_049", new CardDef(source_VAN_EX1_049.Entourage, source_VAN_EX1_049.PlayReqs, source_VAN_EX1_049.Power));
			CardDef source_VAN_EX1_050 = cards["EX1_050"];
			cards.Add("VAN_EX1_050", new CardDef(source_VAN_EX1_050.Entourage, source_VAN_EX1_050.PlayReqs, source_VAN_EX1_050.Power));
			CardDef source_VAN_EX1_055 = cards["EX1_055"];
			cards.Add("VAN_EX1_055", new CardDef(source_VAN_EX1_055.Entourage, source_VAN_EX1_055.PlayReqs, source_VAN_EX1_055.Power));
			CardDef source_VAN_EX1_057 = cards["EX1_057"];
			cards.Add("VAN_EX1_057", new CardDef(source_VAN_EX1_057.Entourage, source_VAN_EX1_057.PlayReqs, source_VAN_EX1_057.Power));
			CardDef source_VAN_EX1_058 = cards["EX1_058"];
			cards.Add("VAN_EX1_058", new CardDef(source_VAN_EX1_058.Entourage, source_VAN_EX1_058.PlayReqs, source_VAN_EX1_058.Power));
			CardDef source_VAN_EX1_059 = cards["EX1_059"];
			cards.Add("VAN_EX1_059", new CardDef(source_VAN_EX1_059.Entourage, source_VAN_EX1_059.PlayReqs, source_VAN_EX1_059.Power));
			CardDef source_VAN_EX1_062 = cards["EX1_062"];
			cards.Add("VAN_EX1_062", new CardDef(source_VAN_EX1_062.Entourage, source_VAN_EX1_062.PlayReqs, source_VAN_EX1_062.Power));
			CardDef source_VAN_EX1_066 = cards["EX1_066"];
			cards.Add("VAN_EX1_066", new CardDef(source_VAN_EX1_066.Entourage, source_VAN_EX1_066.PlayReqs, source_VAN_EX1_066.Power));
			cards.Add("VAN_EX1_067", new CardDef());
			CardDef source_VAN_EX1_076 = cards["EX1_076"];
			cards.Add("VAN_EX1_076", new CardDef(source_VAN_EX1_076.Entourage, source_VAN_EX1_076.PlayReqs, source_VAN_EX1_076.Power));
			CardDef source_VAN_EX1_080 = cards["EX1_080"];
			cards.Add("VAN_EX1_080", new CardDef(source_VAN_EX1_080.Entourage, source_VAN_EX1_080.PlayReqs, source_VAN_EX1_080.Power));
			CardDef source_VAN_EX1_082 = cards["EX1_082"];
			cards.Add("VAN_EX1_082", new CardDef(source_VAN_EX1_082.Entourage, source_VAN_EX1_082.PlayReqs, source_VAN_EX1_082.Power));
			CardDef source_VAN_EX1_083 = cards["EX1_083"];
			cards.Add("VAN_EX1_083", new CardDef(source_VAN_EX1_083.Entourage, source_VAN_EX1_083.PlayReqs, source_VAN_EX1_083.Power));
			CardDef source_VAN_EX1_084 = cards["EX1_084"];
			cards.Add("VAN_EX1_084", new CardDef(source_VAN_EX1_084.Entourage, source_VAN_EX1_084.PlayReqs, source_VAN_EX1_084.Power));
			CardDef source_VAN_EX1_089 = cards["EX1_089"];
			cards.Add("VAN_EX1_089", new CardDef(source_VAN_EX1_089.Entourage, source_VAN_EX1_089.PlayReqs, source_VAN_EX1_089.Power));
			CardDef source_VAN_EX1_091 = cards["EX1_091"];
			cards.Add("VAN_EX1_091", new CardDef(source_VAN_EX1_091.Entourage, source_VAN_EX1_091.PlayReqs, source_VAN_EX1_091.Power));
			CardDef source_VAN_EX1_093 = cards["EX1_093"];
			cards.Add("VAN_EX1_093", new CardDef(source_VAN_EX1_093.Entourage, source_VAN_EX1_093.PlayReqs, source_VAN_EX1_093.Power));
			CardDef source_VAN_EX1_095 = cards["EX1_095"];
			cards.Add("VAN_EX1_095", new CardDef(source_VAN_EX1_095.Entourage, source_VAN_EX1_095.PlayReqs, source_VAN_EX1_095.Power));
			CardDef source_VAN_EX1_096 = cards["EX1_096"];
			cards.Add("VAN_EX1_096", new CardDef(source_VAN_EX1_096.Entourage, source_VAN_EX1_096.PlayReqs, source_VAN_EX1_096.Power));
			CardDef source_VAN_EX1_097 = cards["EX1_097"];
			cards.Add("VAN_EX1_097", new CardDef(source_VAN_EX1_097.Entourage, source_VAN_EX1_097.PlayReqs, source_VAN_EX1_097.Power));
			CardDef source_VAN_EX1_100 = cards["EX1_100"];
			cards.Add("VAN_EX1_100", new CardDef(source_VAN_EX1_100.Entourage, source_VAN_EX1_100.PlayReqs, source_VAN_EX1_100.Power));
			CardDef source_VAN_EX1_102 = cards["EX1_102"];
			cards.Add("VAN_EX1_102", new CardDef(source_VAN_EX1_102.Entourage, source_VAN_EX1_102.PlayReqs, source_VAN_EX1_102.Power));
			CardDef source_VAN_EX1_105 = cards["EX1_105"];
			cards.Add("VAN_EX1_105", new CardDef(source_VAN_EX1_105.Entourage, source_VAN_EX1_105.PlayReqs, source_VAN_EX1_105.Power));
			CardDef source_VAN_EX1_116 = cards["EX1_116"];
			cards.Add("VAN_EX1_116", new CardDef(source_VAN_EX1_116.Entourage, source_VAN_EX1_116.PlayReqs, source_VAN_EX1_116.Power));
			CardDef source_VAN_EX1_124 = cards["EX1_124"];
			cards.Add("VAN_EX1_124", new CardDef(source_VAN_EX1_124.Entourage, source_VAN_EX1_124.PlayReqs, source_VAN_EX1_124.Power));
			CardDef source_VAN_EX1_126 = cards["EX1_126"];
			cards.Add("VAN_EX1_126", new CardDef(source_VAN_EX1_126.Entourage, source_VAN_EX1_126.PlayReqs, source_VAN_EX1_126.Power));
			CardDef source_VAN_EX1_128 = cards["EX1_128"];
			cards.Add("VAN_EX1_128", new CardDef(source_VAN_EX1_128.Entourage, source_VAN_EX1_128.PlayReqs, source_VAN_EX1_128.Power));
			CardDef source_VAN_EX1_129 = cards["EX1_129"];
			cards.Add("VAN_EX1_129", new CardDef(source_VAN_EX1_129.Entourage, source_VAN_EX1_129.PlayReqs, source_VAN_EX1_129.Power));
			CardDef source_VAN_EX1_130 = cards["EX1_130"];
			cards.Add("VAN_EX1_130", new CardDef(source_VAN_EX1_130.Entourage, source_VAN_EX1_130.PlayReqs, source_VAN_EX1_130.Power));
			CardDef source_VAN_EX1_131 = cards["EX1_131"];
			cards.Add("VAN_EX1_131", new CardDef(source_VAN_EX1_131.Entourage, source_VAN_EX1_131.PlayReqs, source_VAN_EX1_131.Power));
			CardDef source_VAN_EX1_132 = cards["EX1_132"];
			cards.Add("VAN_EX1_132", new CardDef(source_VAN_EX1_132.Entourage, source_VAN_EX1_132.PlayReqs, source_VAN_EX1_132.Power));
			CardDef source_VAN_EX1_133 = cards["EX1_133"];
			cards.Add("VAN_EX1_133", new CardDef(source_VAN_EX1_133.Entourage, source_VAN_EX1_133.PlayReqs, source_VAN_EX1_133.Power));
			CardDef source_VAN_EX1_136 = cards["EX1_136"];
			cards.Add("VAN_EX1_136", new CardDef(source_VAN_EX1_136.Entourage, source_VAN_EX1_136.PlayReqs, source_VAN_EX1_136.Power));
			CardDef source_VAN_EX1_137 = cards["EX1_137"];
			cards.Add("VAN_EX1_137", new CardDef(source_VAN_EX1_137.Entourage, source_VAN_EX1_137.PlayReqs, source_VAN_EX1_137.Power));
			CardDef source_VAN_EX1_144 = cards["EX1_144"];
			cards.Add("VAN_EX1_144", new CardDef(source_VAN_EX1_144.Entourage, source_VAN_EX1_144.PlayReqs, source_VAN_EX1_144.Power));
			CardDef source_VAN_EX1_154 = cards["EX1_154"];
			cards.Add("VAN_EX1_154", new CardDef(source_VAN_EX1_154.Entourage, source_VAN_EX1_154.PlayReqs, source_VAN_EX1_154.Power));
			CardDef source_VAN_EX1_155 = cards["EX1_155"];
			cards.Add("VAN_EX1_155", new CardDef(source_VAN_EX1_155.Entourage, source_VAN_EX1_155.PlayReqs, source_VAN_EX1_155.Power));
			CardDef source_VAN_EX1_158 = cards["EX1_158"];
			cards.Add("VAN_EX1_158", new CardDef(source_VAN_EX1_158.Entourage, source_VAN_EX1_158.PlayReqs, source_VAN_EX1_158.Power));
			CardDef source_VAN_EX1_160 = cards["EX1_160"];
			cards.Add("VAN_EX1_160", new CardDef(source_VAN_EX1_160.Entourage, source_VAN_EX1_160.PlayReqs, source_VAN_EX1_160.Power));
			CardDef source_VAN_EX1_161 = cards["EX1_161"];
			cards.Add("VAN_EX1_161", new CardDef(source_VAN_EX1_161.Entourage, source_VAN_EX1_161.PlayReqs, source_VAN_EX1_161.Power));
			CardDef source_VAN_EX1_162 = cards["EX1_162"];
			cards.Add("VAN_EX1_162", new CardDef(source_VAN_EX1_162.Entourage, source_VAN_EX1_162.PlayReqs, source_VAN_EX1_162.Power));
			CardDef source_VAN_EX1_164 = cards["EX1_164"];
			cards.Add("VAN_EX1_164", new CardDef(source_VAN_EX1_164.Entourage, source_VAN_EX1_164.PlayReqs, source_VAN_EX1_164.Power));
			CardDef source_VAN_EX1_166 = cards["EX1_166"];
			cards.Add("VAN_EX1_166", new CardDef(source_VAN_EX1_166.Entourage, source_VAN_EX1_166.PlayReqs, source_VAN_EX1_166.Power));
			CardDef source_VAN_EX1_173 = cards["EX1_173"];
			cards.Add("VAN_EX1_173", new CardDef(source_VAN_EX1_173.Entourage, source_VAN_EX1_173.PlayReqs, source_VAN_EX1_173.Power));
			CardDef source_VAN_EX1_178 = cards["EX1_178"];
			cards.Add("VAN_EX1_178", new CardDef(source_VAN_EX1_178.Entourage, source_VAN_EX1_178.PlayReqs, source_VAN_EX1_178.Power));
			CardDef source_VAN_EX1_238 = cards["EX1_238"];
			cards.Add("VAN_EX1_238", new CardDef(source_VAN_EX1_238.Entourage, source_VAN_EX1_238.PlayReqs, source_VAN_EX1_238.Power));
			CardDef source_VAN_EX1_241 = cards["EX1_241"];
			cards.Add("VAN_EX1_241", new CardDef(source_VAN_EX1_241.Entourage, source_VAN_EX1_241.PlayReqs, source_VAN_EX1_241.Power));
			CardDef source_VAN_EX1_244 = cards["EX1_244"];
			cards.Add("VAN_EX1_244", new CardDef(source_VAN_EX1_244.Entourage, source_VAN_EX1_244.PlayReqs, source_VAN_EX1_244.Power));
			CardDef source_VAN_EX1_245 = cards["EX1_245"];
			cards.Add("VAN_EX1_245", new CardDef(source_VAN_EX1_245.Entourage, source_VAN_EX1_245.PlayReqs, source_VAN_EX1_245.Power));
			CardDef source_VAN_EX1_246 = cards["EX1_246"];
			cards.Add("VAN_EX1_246", new CardDef(source_VAN_EX1_246.Entourage, source_VAN_EX1_246.PlayReqs, source_VAN_EX1_246.Power));
			CardDef source_VAN_EX1_249 = cards["EX1_249"];
			cards.Add("VAN_EX1_249", new CardDef(source_VAN_EX1_249.Entourage, source_VAN_EX1_249.PlayReqs, source_VAN_EX1_249.Power));
			CardDef source_VAN_EX1_251 = cards["EX1_251"];
			cards.Add("VAN_EX1_251", new CardDef(source_VAN_EX1_251.Entourage, source_VAN_EX1_251.PlayReqs, source_VAN_EX1_251.Power));
			CardDef source_VAN_EX1_274 = cards["EX1_274"];
			cards.Add("VAN_EX1_274", new CardDef(source_VAN_EX1_274.Entourage, source_VAN_EX1_274.PlayReqs, source_VAN_EX1_274.Power));
			CardDef source_VAN_EX1_275 = cards["EX1_275"];
			cards.Add("VAN_EX1_275", new CardDef(source_VAN_EX1_275.Entourage, source_VAN_EX1_275.PlayReqs, source_VAN_EX1_275.Power));
			CardDef source_VAN_EX1_278 = cards["EX1_278"];
			cards.Add("VAN_EX1_278", new CardDef(source_VAN_EX1_278.Entourage, source_VAN_EX1_278.PlayReqs, source_VAN_EX1_278.Power));
			CardDef source_VAN_EX1_279 = cards["EX1_279"];
			cards.Add("VAN_EX1_279", new CardDef(source_VAN_EX1_279.Entourage, source_VAN_EX1_279.PlayReqs, source_VAN_EX1_279.Power));
			CardDef source_VAN_EX1_283 = cards["EX1_283"];
			cards.Add("VAN_EX1_283", new CardDef(source_VAN_EX1_283.Entourage, source_VAN_EX1_283.PlayReqs, source_VAN_EX1_283.Power));
			CardDef source_VAN_EX1_284 = cards["EX1_284"];
			cards.Add("VAN_EX1_284", new CardDef(source_VAN_EX1_284.Entourage, source_VAN_EX1_284.PlayReqs, source_VAN_EX1_284.Power));
			CardDef source_VAN_EX1_287 = cards["EX1_287"];
			cards.Add("VAN_EX1_287", new CardDef(source_VAN_EX1_287.Entourage, source_VAN_EX1_287.PlayReqs, source_VAN_EX1_287.Power));
			CardDef source_VAN_EX1_295 = cards["EX1_295"];
			cards.Add("VAN_EX1_295", new CardDef(source_VAN_EX1_295.Entourage, source_VAN_EX1_295.PlayReqs, source_VAN_EX1_295.Power));
			CardDef source_VAN_EX1_298 = cards["EX1_298"];
			cards.Add("VAN_EX1_298", new CardDef(source_VAN_EX1_298.Entourage, source_VAN_EX1_298.PlayReqs, source_VAN_EX1_298.Power));
			CardDef source_VAN_EX1_301 = cards["EX1_301"];
			cards.Add("VAN_EX1_301", new CardDef(source_VAN_EX1_301.Entourage, source_VAN_EX1_301.PlayReqs, source_VAN_EX1_301.Power));
			CardDef source_VAN_EX1_302 = cards["EX1_302"];
			cards.Add("VAN_EX1_302", new CardDef(source_VAN_EX1_302.Entourage, source_VAN_EX1_302.PlayReqs, source_VAN_EX1_302.Power));
			CardDef source_VAN_EX1_303 = cards["EX1_303"];
			cards.Add("VAN_EX1_303", new CardDef(source_VAN_EX1_303.Entourage, source_VAN_EX1_303.PlayReqs, source_VAN_EX1_303.Power));
			CardDef source_VAN_EX1_304 = cards["EX1_304"];
			cards.Add("VAN_EX1_304", new CardDef(source_VAN_EX1_304.Entourage, source_VAN_EX1_304.PlayReqs, source_VAN_EX1_304.Power));
			CardDef source_VAN_EX1_306 = cards["EX1_306"];
			cards.Add("VAN_EX1_306", new CardDef(source_VAN_EX1_306.Entourage, source_VAN_EX1_306.PlayReqs, source_VAN_EX1_306.Power));
			CardDef source_VAN_EX1_308 = cards["EX1_308"];
			cards.Add("VAN_EX1_308", new CardDef(source_VAN_EX1_308.Entourage, source_VAN_EX1_308.PlayReqs, source_VAN_EX1_308.Power));
			CardDef source_VAN_EX1_309 = cards["EX1_309"];
			cards.Add("VAN_EX1_309", new CardDef(source_VAN_EX1_309.Entourage, source_VAN_EX1_309.PlayReqs, source_VAN_EX1_309.Power));
			CardDef source_VAN_EX1_310 = cards["EX1_310"];
			cards.Add("VAN_EX1_310", new CardDef(source_VAN_EX1_310.Entourage, source_VAN_EX1_310.PlayReqs, source_VAN_EX1_310.Power));
			CardDef source_VAN_EX1_313 = cards["EX1_313"];
			cards.Add("VAN_EX1_313", new CardDef(source_VAN_EX1_313.Entourage, source_VAN_EX1_313.PlayReqs, source_VAN_EX1_313.Power));
			CardDef source_VAN_EX1_315 = cards["EX1_315"];
			cards.Add("VAN_EX1_315", new CardDef(source_VAN_EX1_315.Entourage, source_VAN_EX1_315.PlayReqs, source_VAN_EX1_315.Power));
			CardDef source_VAN_EX1_316 = cards["EX1_316"];
			cards.Add("VAN_EX1_316", new CardDef(source_VAN_EX1_316.Entourage, source_VAN_EX1_316.PlayReqs, source_VAN_EX1_316.Power));
			CardDef source_VAN_EX1_317 = cards["EX1_317"];
			cards.Add("VAN_EX1_317", new CardDef(source_VAN_EX1_317.Entourage, source_VAN_EX1_317.PlayReqs, source_VAN_EX1_317.Power));
			CardDef source_VAN_EX1_319 = cards["EX1_319"];
			cards.Add("VAN_EX1_319", new CardDef(source_VAN_EX1_319.Entourage, source_VAN_EX1_319.PlayReqs, source_VAN_EX1_319.Power));
			CardDef source_VAN_EX1_320 = cards["EX1_320"];
			cards.Add("VAN_EX1_320", new CardDef(source_VAN_EX1_320.Entourage, source_VAN_EX1_320.PlayReqs, source_VAN_EX1_320.Power));
			CardDef source_VAN_EX1_332 = cards["EX1_332"];
			cards.Add("VAN_EX1_332", new CardDef(source_VAN_EX1_332.Entourage, source_VAN_EX1_332.PlayReqs, source_VAN_EX1_332.Power));
			CardDef source_VAN_EX1_334 = cards["EX1_334"];
			cards.Add("VAN_EX1_334", new CardDef(source_VAN_EX1_334.Entourage, source_VAN_EX1_334.PlayReqs, source_VAN_EX1_334.Power));
			CardDef source_VAN_EX1_335 = cards["EX1_335"];
			cards.Add("VAN_EX1_335", new CardDef(source_VAN_EX1_335.Entourage, source_VAN_EX1_335.PlayReqs, source_VAN_EX1_335.Power));
			CardDef source_VAN_EX1_339 = cards["EX1_339"];
			cards.Add("VAN_EX1_339", new CardDef(source_VAN_EX1_339.Entourage, source_VAN_EX1_339.PlayReqs, source_VAN_EX1_339.Power));
			CardDef source_VAN_EX1_341 = cards["EX1_341"];
			cards.Add("VAN_EX1_341", new CardDef(source_VAN_EX1_341.Entourage, source_VAN_EX1_341.PlayReqs, source_VAN_EX1_341.Power));
			CardDef source_VAN_EX1_345 = cards["EX1_345"];
			cards.Add("VAN_EX1_345", new CardDef(source_VAN_EX1_345.Entourage, source_VAN_EX1_345.PlayReqs, source_VAN_EX1_345.Power));
			CardDef source_VAN_EX1_349 = cards["EX1_349"];
			cards.Add("VAN_EX1_349", new CardDef(source_VAN_EX1_349.Entourage, source_VAN_EX1_349.PlayReqs, source_VAN_EX1_349.Power));
			CardDef source_VAN_EX1_350 = cards["EX1_350"];
			cards.Add("VAN_EX1_350", new CardDef(source_VAN_EX1_350.Entourage, source_VAN_EX1_350.PlayReqs, source_VAN_EX1_350.Power));
			CardDef source_VAN_EX1_354 = cards["EX1_354"];
			cards.Add("VAN_EX1_354", new CardDef(source_VAN_EX1_354.Entourage, source_VAN_EX1_354.PlayReqs, source_VAN_EX1_354.Power));
			CardDef source_VAN_EX1_355 = cards["EX1_355"];
			cards.Add("VAN_EX1_355", new CardDef(source_VAN_EX1_355.Entourage, source_VAN_EX1_355.PlayReqs, source_VAN_EX1_355.Power));
			CardDef source_VAN_EX1_360 = cards["EX1_360"];
			cards.Add("VAN_EX1_360", new CardDef(source_VAN_EX1_360.Entourage, source_VAN_EX1_360.PlayReqs, source_VAN_EX1_360.Power));
			CardDef source_VAN_EX1_362 = cards["EX1_362"];
			cards.Add("VAN_EX1_362", new CardDef(source_VAN_EX1_362.Entourage, source_VAN_EX1_362.PlayReqs, source_VAN_EX1_362.Power));
			CardDef source_VAN_EX1_363 = cards["EX1_363"];
			cards.Add("VAN_EX1_363", new CardDef(source_VAN_EX1_363.Entourage, source_VAN_EX1_363.PlayReqs, source_VAN_EX1_363.Power));
			CardDef source_VAN_EX1_366 = cards["EX1_366"];
			cards.Add("VAN_EX1_366", new CardDef(source_VAN_EX1_366.Entourage, source_VAN_EX1_366.PlayReqs, source_VAN_EX1_366.Power));
			CardDef source_VAN_EX1_371 = cards["EX1_371"];
			cards.Add("VAN_EX1_371", new CardDef(source_VAN_EX1_371.Entourage, source_VAN_EX1_371.PlayReqs, source_VAN_EX1_371.Power));
			CardDef source_VAN_EX1_379 = cards["EX1_379"];
			cards.Add("VAN_EX1_379", new CardDef(source_VAN_EX1_379.Entourage, source_VAN_EX1_379.PlayReqs, source_VAN_EX1_379.Power));
			CardDef source_VAN_EX1_382 = cards["EX1_382"];
			cards.Add("VAN_EX1_382", new CardDef(source_VAN_EX1_382.Entourage, source_VAN_EX1_382.PlayReqs, source_VAN_EX1_382.Power));
			CardDef source_VAN_EX1_383 = cards["EX1_383"];
			cards.Add("VAN_EX1_383", new CardDef(source_VAN_EX1_383.Entourage, source_VAN_EX1_383.PlayReqs, source_VAN_EX1_383.Power));
			CardDef source_VAN_EX1_391 = cards["EX1_391"];
			cards.Add("VAN_EX1_391", new CardDef(source_VAN_EX1_391.Entourage, source_VAN_EX1_391.PlayReqs, source_VAN_EX1_391.Power));
			CardDef source_VAN_EX1_392 = cards["EX1_392"];
			cards.Add("VAN_EX1_392", new CardDef(source_VAN_EX1_392.Entourage, source_VAN_EX1_392.PlayReqs, source_VAN_EX1_392.Power));
			CardDef source_VAN_EX1_398 = cards["EX1_398"];
			cards.Add("VAN_EX1_398", new CardDef(source_VAN_EX1_398.Entourage, source_VAN_EX1_398.PlayReqs, source_VAN_EX1_398.Power));
			CardDef source_VAN_EX1_399 = cards["EX1_399"];
			cards.Add("VAN_EX1_399", new CardDef(source_VAN_EX1_399.Entourage, source_VAN_EX1_399.PlayReqs, source_VAN_EX1_399.Power));
			CardDef source_VAN_EX1_400 = cards["EX1_400"];
			cards.Add("VAN_EX1_400", new CardDef(source_VAN_EX1_400.Entourage, source_VAN_EX1_400.PlayReqs, source_VAN_EX1_400.Power));
			CardDef source_VAN_EX1_402 = cards["EX1_402"];
			cards.Add("VAN_EX1_402", new CardDef(source_VAN_EX1_402.Entourage, source_VAN_EX1_402.PlayReqs, source_VAN_EX1_402.Power));
			CardDef source_VAN_EX1_407 = cards["EX1_407"];
			cards.Add("VAN_EX1_407", new CardDef(source_VAN_EX1_407.Entourage, source_VAN_EX1_407.PlayReqs, source_VAN_EX1_407.Power));
			CardDef source_VAN_EX1_408 = cards["EX1_408"];
			cards.Add("VAN_EX1_408", new CardDef(source_VAN_EX1_408.Entourage, source_VAN_EX1_408.PlayReqs, source_VAN_EX1_408.Power));
			CardDef source_VAN_EX1_409 = cards["EX1_409"];
			cards.Add("VAN_EX1_409", new CardDef(source_VAN_EX1_409.Entourage, source_VAN_EX1_409.PlayReqs, source_VAN_EX1_409.Power));
			CardDef source_VAN_EX1_410 = cards["EX1_410"];
			cards.Add("VAN_EX1_410", new CardDef(source_VAN_EX1_410.Entourage, source_VAN_EX1_410.PlayReqs, source_VAN_EX1_410.Power));
			CardDef source_VAN_EX1_411 = cards["EX1_411"];
			cards.Add("VAN_EX1_411", new CardDef(source_VAN_EX1_411.Entourage, source_VAN_EX1_411.PlayReqs, source_VAN_EX1_411.Power));
			CardDef source_VAN_EX1_506 = cards["EX1_506"];
			cards.Add("VAN_EX1_506", new CardDef(source_VAN_EX1_506.Entourage, source_VAN_EX1_506.PlayReqs, source_VAN_EX1_506.Power));
			CardDef source_VAN_EX1_531 = cards["EX1_531"];
			cards.Add("VAN_EX1_531", new CardDef(source_VAN_EX1_531.Entourage, source_VAN_EX1_531.PlayReqs, source_VAN_EX1_531.Power));
			CardDef source_VAN_EX1_533 = cards["EX1_533"];
			cards.Add("VAN_EX1_533", new CardDef(source_VAN_EX1_533.Entourage, source_VAN_EX1_533.PlayReqs, source_VAN_EX1_533.Power));
			CardDef source_VAN_EX1_534 = cards["EX1_534"];
			cards.Add("VAN_EX1_534", new CardDef(source_VAN_EX1_534.Entourage, source_VAN_EX1_534.PlayReqs, source_VAN_EX1_534.Power));
			CardDef source_VAN_EX1_537 = cards["EX1_537"];
			cards.Add("VAN_EX1_537", new CardDef(source_VAN_EX1_537.Entourage, source_VAN_EX1_537.PlayReqs, source_VAN_EX1_537.Power));
			CardDef source_VAN_EX1_538 = cards["EX1_538"];
			cards.Add("VAN_EX1_538", new CardDef(source_VAN_EX1_538.Entourage, source_VAN_EX1_538.PlayReqs, source_VAN_EX1_538.Power));
			CardDef source_VAN_EX1_539 = cards["EX1_539"];
			cards.Add("VAN_EX1_539", new CardDef(source_VAN_EX1_539.Entourage, source_VAN_EX1_539.PlayReqs, source_VAN_EX1_539.Power));
			CardDef source_VAN_EX1_544 = cards["EX1_544"];
			cards.Add("VAN_EX1_544", new CardDef(source_VAN_EX1_544.Entourage, source_VAN_EX1_544.PlayReqs, source_VAN_EX1_544.Power));
			CardDef source_VAN_EX1_554 = cards["EX1_554"];
			cards.Add("VAN_EX1_554", new CardDef(source_VAN_EX1_554.Entourage, source_VAN_EX1_554.PlayReqs, source_VAN_EX1_554.Power));
			CardDef source_VAN_EX1_556 = cards["EX1_556"];
			cards.Add("VAN_EX1_556", new CardDef(source_VAN_EX1_556.Entourage, source_VAN_EX1_556.PlayReqs, source_VAN_EX1_556.Power));
			CardDef source_VAN_EX1_557 = cards["EX1_557"];
			cards.Add("VAN_EX1_557", new CardDef(source_VAN_EX1_557.Entourage, source_VAN_EX1_557.PlayReqs, source_VAN_EX1_557.Power));
			CardDef source_VAN_EX1_558 = cards["EX1_558"];
			cards.Add("VAN_EX1_558", new CardDef(source_VAN_EX1_558.Entourage, source_VAN_EX1_558.PlayReqs, source_VAN_EX1_558.Power));
			CardDef source_VAN_EX1_559 = cards["EX1_559"];
			cards.Add("VAN_EX1_559", new CardDef(source_VAN_EX1_559.Entourage, source_VAN_EX1_559.PlayReqs, source_VAN_EX1_559.Power));
			CardDef source_VAN_EX1_560 = cards["EX1_560"];
			cards.Add("VAN_EX1_560", new CardDef(source_VAN_EX1_560.Entourage, source_VAN_EX1_560.PlayReqs, source_VAN_EX1_560.Power));
			CardDef source_VAN_EX1_561 = cards["EX1_561"];
			cards.Add("VAN_EX1_561", new CardDef(source_VAN_EX1_561.Entourage, source_VAN_EX1_561.PlayReqs, source_VAN_EX1_561.Power));
			CardDef source_VAN_EX1_562 = cards["EX1_562"];
			cards.Add("VAN_EX1_562", new CardDef(source_VAN_EX1_562.Entourage, source_VAN_EX1_562.PlayReqs, source_VAN_EX1_562.Power));
			cards.Add("VAN_EX1_563", new CardDef());
			CardDef source_VAN_EX1_564 = cards["EX1_564"];
			cards.Add("VAN_EX1_564", new CardDef(source_VAN_EX1_564.Entourage, source_VAN_EX1_564.PlayReqs, source_VAN_EX1_564.Power));
			CardDef source_VAN_EX1_565 = cards["EX1_565"];
			cards.Add("VAN_EX1_565", new CardDef(source_VAN_EX1_565.Entourage, source_VAN_EX1_565.PlayReqs, source_VAN_EX1_565.Power));
			CardDef source_VAN_EX1_570 = cards["EX1_570"];
			cards.Add("VAN_EX1_570", new CardDef(source_VAN_EX1_570.Entourage, source_VAN_EX1_570.PlayReqs, source_VAN_EX1_570.Power));
			CardDef source_VAN_EX1_573 = cards["EX1_573"];
			cards.Add("VAN_EX1_573", new CardDef(source_VAN_EX1_573.Entourage, source_VAN_EX1_573.PlayReqs, source_VAN_EX1_573.Power));
			CardDef source_VAN_EX1_575 = cards["EX1_575"];
			cards.Add("VAN_EX1_575", new CardDef(source_VAN_EX1_575.Entourage, source_VAN_EX1_575.PlayReqs, source_VAN_EX1_575.Power));
			CardDef source_VAN_EX1_577 = cards["EX1_577"];
			cards.Add("VAN_EX1_577", new CardDef(source_VAN_EX1_577.Entourage, source_VAN_EX1_577.PlayReqs, source_VAN_EX1_577.Power));
			CardDef source_VAN_EX1_578 = cards["EX1_578"];
			cards.Add("VAN_EX1_578", new CardDef(source_VAN_EX1_578.Entourage, source_VAN_EX1_578.PlayReqs, source_VAN_EX1_578.Power));
			CardDef source_VAN_EX1_581 = cards["EX1_581"];
			cards.Add("VAN_EX1_581", new CardDef(source_VAN_EX1_581.Entourage, source_VAN_EX1_581.PlayReqs, source_VAN_EX1_581.Power));
			cards.Add("VAN_EX1_582", new CardDef());
			CardDef source_VAN_EX1_583 = cards["EX1_583"];
			cards.Add("VAN_EX1_583", new CardDef(source_VAN_EX1_583.Entourage, source_VAN_EX1_583.PlayReqs, source_VAN_EX1_583.Power));
			CardDef source_VAN_EX1_584 = cards["EX1_584"];
			cards.Add("VAN_EX1_584", new CardDef(source_VAN_EX1_584.Entourage, source_VAN_EX1_584.PlayReqs, source_VAN_EX1_584.Power));
			CardDef source_VAN_EX1_586 = cards["EX1_586"];
			cards.Add("VAN_EX1_586", new CardDef(source_VAN_EX1_586.Entourage, source_VAN_EX1_586.PlayReqs, source_VAN_EX1_586.Power));
			CardDef source_VAN_EX1_587 = cards["EX1_587"];
			cards.Add("VAN_EX1_587", new CardDef(source_VAN_EX1_587.Entourage, source_VAN_EX1_587.PlayReqs, source_VAN_EX1_587.Power));
			CardDef source_VAN_EX1_590 = cards["EX1_590"];
			cards.Add("VAN_EX1_590", new CardDef(source_VAN_EX1_590.Entourage, source_VAN_EX1_590.PlayReqs, source_VAN_EX1_590.Power));
			CardDef source_VAN_EX1_591 = cards["EX1_591"];
			cards.Add("VAN_EX1_591", new CardDef(source_VAN_EX1_591.Entourage, source_VAN_EX1_591.PlayReqs, source_VAN_EX1_591.Power));
			CardDef source_VAN_EX1_593 = cards["EX1_593"];
			cards.Add("VAN_EX1_593", new CardDef(source_VAN_EX1_593.Entourage, source_VAN_EX1_593.PlayReqs, source_VAN_EX1_593.Power));
			CardDef source_VAN_EX1_594 = cards["EX1_594"];
			cards.Add("VAN_EX1_594", new CardDef(source_VAN_EX1_594.Entourage, source_VAN_EX1_594.PlayReqs, source_VAN_EX1_594.Power));
			CardDef source_VAN_EX1_595 = cards["EX1_595"];
			cards.Add("VAN_EX1_595", new CardDef(source_VAN_EX1_595.Entourage, source_VAN_EX1_595.PlayReqs, source_VAN_EX1_595.Power));
			CardDef source_VAN_EX1_596 = cards["EX1_596"];
			cards.Add("VAN_EX1_596", new CardDef(source_VAN_EX1_596.Entourage, source_VAN_EX1_596.PlayReqs, source_VAN_EX1_596.Power));
			CardDef source_VAN_EX1_597 = cards["EX1_597"];
			cards.Add("VAN_EX1_597", new CardDef(source_VAN_EX1_597.Entourage, source_VAN_EX1_597.PlayReqs, source_VAN_EX1_597.Power));
			CardDef source_VAN_EX1_603 = cards["EX1_603"];
			cards.Add("VAN_EX1_603", new CardDef(source_VAN_EX1_603.Entourage, source_VAN_EX1_603.PlayReqs, source_VAN_EX1_603.Power));
			CardDef source_VAN_EX1_604 = cards["EX1_604"];
			cards.Add("VAN_EX1_604", new CardDef(source_VAN_EX1_604.Entourage, source_VAN_EX1_604.PlayReqs, source_VAN_EX1_604.Power));
			CardDef source_VAN_EX1_606 = cards["EX1_606"];
			cards.Add("VAN_EX1_606", new CardDef(source_VAN_EX1_606.Entourage, source_VAN_EX1_606.PlayReqs, source_VAN_EX1_606.Power));
			CardDef source_VAN_EX1_607 = cards["EX1_607"];
			cards.Add("VAN_EX1_607", new CardDef(source_VAN_EX1_607.Entourage, source_VAN_EX1_607.PlayReqs, source_VAN_EX1_607.Power));
			CardDef source_VAN_EX1_610 = cards["EX1_610"];
			cards.Add("VAN_EX1_610", new CardDef(source_VAN_EX1_610.Entourage, source_VAN_EX1_610.PlayReqs, source_VAN_EX1_610.Power));
			CardDef source_VAN_EX1_611 = cards["EX1_611"];
			cards.Add("VAN_EX1_611", new CardDef(source_VAN_EX1_611.Entourage, source_VAN_EX1_611.PlayReqs, source_VAN_EX1_611.Power));
			CardDef source_VAN_EX1_612 = cards["EX1_612"];
			cards.Add("VAN_EX1_612", new CardDef(source_VAN_EX1_612.Entourage, source_VAN_EX1_612.PlayReqs, source_VAN_EX1_612.Power));
			CardDef source_VAN_EX1_616 = cards["EX1_616"];
			cards.Add("VAN_EX1_616", new CardDef(source_VAN_EX1_616.Entourage, source_VAN_EX1_616.PlayReqs, source_VAN_EX1_616.Power));
			CardDef source_VAN_EX1_617 = cards["EX1_617"];
			cards.Add("VAN_EX1_617", new CardDef(source_VAN_EX1_617.Entourage, source_VAN_EX1_617.PlayReqs, source_VAN_EX1_617.Power));
			CardDef source_VAN_EX1_619 = cards["EX1_619"];
			cards.Add("VAN_EX1_619", new CardDef(source_VAN_EX1_619.Entourage, source_VAN_EX1_619.PlayReqs, source_VAN_EX1_619.Power));
			CardDef source_VAN_EX1_621 = cards["EX1_621"];
			cards.Add("VAN_EX1_621", new CardDef(source_VAN_EX1_621.Entourage, source_VAN_EX1_621.PlayReqs, source_VAN_EX1_621.Power));
			CardDef source_VAN_EX1_622 = cards["EX1_622"];
			cards.Add("VAN_EX1_622", new CardDef(source_VAN_EX1_622.Entourage, source_VAN_EX1_622.PlayReqs, source_VAN_EX1_622.Power));
			CardDef source_VAN_EX1_623 = cards["EX1_623"];
			cards.Add("VAN_EX1_623", new CardDef(source_VAN_EX1_623.Entourage, source_VAN_EX1_623.PlayReqs, source_VAN_EX1_623.Power));
			CardDef source_VAN_EX1_624 = cards["EX1_624"];
			cards.Add("VAN_EX1_624", new CardDef(source_VAN_EX1_624.Entourage, source_VAN_EX1_624.PlayReqs, source_VAN_EX1_624.Power));
			CardDef source_VAN_EX1_626 = cards["EX1_626"];
			cards.Add("VAN_EX1_626", new CardDef(source_VAN_EX1_626.Entourage, source_VAN_EX1_626.PlayReqs, source_VAN_EX1_626.Power));
			CardDef source_VAN_NEW1_004 = cards["NEW1_004"];
			cards.Add("VAN_NEW1_004", new CardDef(source_VAN_NEW1_004.Entourage, source_VAN_NEW1_004.PlayReqs, source_VAN_NEW1_004.Power));
			CardDef source_VAN_NEW1_005 = cards["NEW1_005"];
			cards.Add("VAN_NEW1_005", new CardDef(source_VAN_NEW1_005.Entourage, source_VAN_NEW1_005.PlayReqs, source_VAN_NEW1_005.Power));
			CardDef source_VAN_NEW1_007 = cards["NEW1_007"];
			cards.Add("VAN_NEW1_007", new CardDef(source_VAN_NEW1_007.Entourage, source_VAN_NEW1_007.PlayReqs, source_VAN_NEW1_007.Power));
			CardDef source_VAN_NEW1_012 = cards["NEW1_012"];
			cards.Add("VAN_NEW1_012", new CardDef(source_VAN_NEW1_012.Entourage, source_VAN_NEW1_012.PlayReqs, source_VAN_NEW1_012.Power));
			CardDef source_VAN_NEW1_017 = cards["NEW1_017"];
			cards.Add("VAN_NEW1_017", new CardDef(source_VAN_NEW1_017.Entourage, source_VAN_NEW1_017.PlayReqs, source_VAN_NEW1_017.Power));
			CardDef source_VAN_NEW1_018 = cards["NEW1_018"];
			cards.Add("VAN_NEW1_018", new CardDef(source_VAN_NEW1_018.Entourage, source_VAN_NEW1_018.PlayReqs, source_VAN_NEW1_018.Power));
			CardDef source_VAN_NEW1_019 = cards["NEW1_019"];
			cards.Add("VAN_NEW1_019", new CardDef(source_VAN_NEW1_019.Entourage, source_VAN_NEW1_019.PlayReqs, source_VAN_NEW1_019.Power));
			CardDef source_VAN_NEW1_020 = cards["NEW1_020"];
			cards.Add("VAN_NEW1_020", new CardDef(source_VAN_NEW1_020.Entourage, source_VAN_NEW1_020.PlayReqs, source_VAN_NEW1_020.Power));
			CardDef source_VAN_NEW1_021 = cards["NEW1_021"];
			cards.Add("VAN_NEW1_021", new CardDef(source_VAN_NEW1_021.Entourage, source_VAN_NEW1_021.PlayReqs, source_VAN_NEW1_021.Power));
			CardDef source_VAN_NEW1_022 = cards["NEW1_022"];
			cards.Add("VAN_NEW1_022", new CardDef(source_VAN_NEW1_022.Entourage, source_VAN_NEW1_022.PlayReqs, source_VAN_NEW1_022.Power));
			CardDef source_VAN_NEW1_024 = cards["NEW1_024"];
			cards.Add("VAN_NEW1_024", new CardDef(source_VAN_NEW1_024.Entourage, source_VAN_NEW1_024.PlayReqs, source_VAN_NEW1_024.Power));
			CardDef source_VAN_NEW1_025 = cards["NEW1_025"];
			cards.Add("VAN_NEW1_025", new CardDef(source_VAN_NEW1_025.Entourage, source_VAN_NEW1_025.PlayReqs, source_VAN_NEW1_025.Power));
			CardDef source_VAN_NEW1_026 = cards["NEW1_026"];
			cards.Add("VAN_NEW1_026", new CardDef(source_VAN_NEW1_026.Entourage, source_VAN_NEW1_026.PlayReqs, source_VAN_NEW1_026.Power));
			CardDef source_VAN_NEW1_027 = cards["NEW1_027"];
			cards.Add("VAN_NEW1_027", new CardDef(source_VAN_NEW1_027.Entourage, source_VAN_NEW1_027.PlayReqs, source_VAN_NEW1_027.Power));
			CardDef source_VAN_NEW1_029 = cards["NEW1_029"];
			cards.Add("VAN_NEW1_029", new CardDef(source_VAN_NEW1_029.Entourage, source_VAN_NEW1_029.PlayReqs, source_VAN_NEW1_029.Power));
			CardDef source_VAN_NEW1_030 = cards["NEW1_030"];
			cards.Add("VAN_NEW1_030", new CardDef(source_VAN_NEW1_030.Entourage, source_VAN_NEW1_030.PlayReqs, source_VAN_NEW1_030.Power));
			CardDef source_VAN_NEW1_031 = cards["NEW1_031"];
			cards.Add("VAN_NEW1_031", new CardDef(source_VAN_NEW1_031.Entourage, source_VAN_NEW1_031.PlayReqs, source_VAN_NEW1_031.Power));
			CardDef source_VAN_NEW1_036 = cards["NEW1_036"];
			cards.Add("VAN_NEW1_036", new CardDef(source_VAN_NEW1_036.Entourage, source_VAN_NEW1_036.PlayReqs, source_VAN_NEW1_036.Power));
			CardDef source_VAN_NEW1_037 = cards["NEW1_037"];
			cards.Add("VAN_NEW1_037", new CardDef(source_VAN_NEW1_037.Entourage, source_VAN_NEW1_037.PlayReqs, source_VAN_NEW1_037.Power));
			CardDef source_VAN_NEW1_038 = cards["NEW1_038"];
			cards.Add("VAN_NEW1_038", new CardDef(source_VAN_NEW1_038.Entourage, source_VAN_NEW1_038.PlayReqs, source_VAN_NEW1_038.Power));
			CardDef source_VAN_NEW1_040 = cards["NEW1_040"];
			cards.Add("VAN_NEW1_040", new CardDef(source_VAN_NEW1_040.Entourage, source_VAN_NEW1_040.PlayReqs, source_VAN_NEW1_040.Power));
			CardDef source_VAN_NEW1_041 = cards["NEW1_041"];
			cards.Add("VAN_NEW1_041", new CardDef(source_VAN_NEW1_041.Entourage, source_VAN_NEW1_041.PlayReqs, source_VAN_NEW1_041.Power));
			CardDef source_VAN_tt_004 = cards["tt_004"];
			cards.Add("VAN_tt_004", new CardDef(source_VAN_tt_004.Entourage, source_VAN_tt_004.PlayReqs, source_VAN_tt_004.Power));
			CardDef source_VAN_tt_010 = cards["tt_010"];
			cards.Add("VAN_tt_010", new CardDef(source_VAN_tt_010.Entourage, source_VAN_tt_010.PlayReqs, source_VAN_tt_010.Power));
			cards.Add("WC_037", new CardDef());
			CardDef source_WON_003 = cards["AT_041"];
			cards.Add("WON_003", new CardDef(source_WON_003.Entourage, source_WON_003.PlayReqs, source_WON_003.Power));
			CardDef source_WON_009 = cards["OG_313"];
			cards.Add("WON_009", new CardDef(source_WON_009.Entourage, source_WON_009.PlayReqs, source_WON_009.Power));
			CardDef source_WON_010 = cards["OG_188"];
			cards.Add("WON_010", new CardDef(source_WON_010.Entourage, source_WON_010.PlayReqs, source_WON_010.Power));
			CardDef source_WON_011 = cards["GVG_035"];
			cards.Add("WON_011", new CardDef(source_WON_011.Entourage, source_WON_011.PlayReqs, source_WON_011.Power));
			CardDef source_WON_012 = cards["AT_045"];
			cards.Add("WON_012", new CardDef(source_WON_012.Entourage, source_WON_012.PlayReqs, source_WON_012.Power));
			CardDef source_WON_018 = cards["EX1_609"];
			cards.Add("WON_018", new CardDef(source_WON_018.Entourage, source_WON_018.PlayReqs, source_WON_018.Power));
			CardDef source_WON_021 = cards["AT_062"];
			cards.Add("WON_021", new CardDef(source_WON_021.Entourage, source_WON_021.PlayReqs, source_WON_021.Power));
			CardDef source_WON_022 = cards["LOE_105"];
			cards.Add("WON_022", new CardDef(source_WON_022.Entourage, source_WON_022.PlayReqs, source_WON_022.Power));
			CardDef source_WON_023 = cards["AT_061"];
			cards.Add("WON_023", new CardDef(source_WON_023.Entourage, source_WON_023.PlayReqs, source_WON_023.Power));
			CardDef source_WON_024 = cards["AT_063"];
			cards.Add("WON_024", new CardDef(source_WON_024.Entourage, source_WON_024.PlayReqs, source_WON_024.Power));
			CardDef source_WON_025 = cards["AT_063t"];
			cards.Add("WON_025", new CardDef(source_WON_025.Entourage, source_WON_025.PlayReqs, source_WON_025.Power));
			CardDef source_WON_029 = cards["AT_006"];
			cards.Add("WON_029", new CardDef(source_WON_029.Entourage, source_WON_029.PlayReqs, source_WON_029.Power));
			CardDef source_WON_031 = cards["NEW1_012"];
			cards.Add("WON_031", new CardDef(source_WON_031.Entourage, source_WON_031.PlayReqs, source_WON_031.Power));
			CardDef source_WON_035 = cards["GVG_004"];
			cards.Add("WON_035", new CardDef(source_WON_035.Entourage, source_WON_035.PlayReqs, source_WON_035.Power));
			CardDef source_WON_036 = cards["OG_087"];
			cards.Add("WON_036", new CardDef(source_WON_036.Entourage, source_WON_036.PlayReqs, source_WON_036.Power));
			CardDef source_WON_037 = cards["OG_090"];
			cards.Add("WON_037", new CardDef(source_WON_037.Entourage, source_WON_037.PlayReqs, source_WON_037.Power));
			CardDef source_WON_038 = cards["GVG_007"];
			cards.Add("WON_038", new CardDef(source_WON_038.Entourage, source_WON_038.PlayReqs, source_WON_038.Power));
			CardDef source_WON_045 = cards["KAR_057"];
			cards.Add("WON_045", new CardDef(source_WON_045.Entourage, source_WON_045.PlayReqs, source_WON_045.Power));
			CardDef source_WON_046 = cards["CFM_639"];
			cards.Add("WON_046", new CardDef(source_WON_046.Entourage, source_WON_046.PlayReqs, source_WON_046.Power));
			CardDef source_WON_048 = cards["EX1_354"];
			cards.Add("WON_048", new CardDef(source_WON_048.Entourage, source_WON_048.PlayReqs, source_WON_048.Power));
			CardDef source_WON_049 = cards["AT_078"];
			cards.Add("WON_049", new CardDef(source_WON_049.Entourage, source_WON_049.PlayReqs, source_WON_049.Power));
			CardDef source_WON_056 = cards["LOE_006"];
			cards.Add("WON_056", new CardDef(source_WON_056.Entourage, source_WON_056.PlayReqs, source_WON_056.Power));
			CardDef source_WON_057 = cards["KAR_204"];
			cards.Add("WON_057", new CardDef(source_WON_057.Entourage, source_WON_057.PlayReqs, source_WON_057.Power));
			CardDef source_WON_058 = cards["AT_012"];
			cards.Add("WON_058", new CardDef(source_WON_058.Entourage, source_WON_058.PlayReqs, source_WON_058.Power));
			CardDef source_WON_061 = cards["AT_014"];
			cards.Add("WON_061", new CardDef(source_WON_061.Entourage, source_WON_061.PlayReqs, source_WON_061.Power));
			CardDef source_WON_062 = cards["GVG_009"];
			cards.Add("WON_062", new CardDef(source_WON_062.Entourage, source_WON_062.PlayReqs, source_WON_062.Power));
			CardDef source_WON_063 = cards["AT_018"];
			cards.Add("WON_063", new CardDef(source_WON_063.Entourage, source_WON_063.PlayReqs, source_WON_063.Power));
			CardDef source_WON_067 = cards["CFM_691"];
			cards.Add("WON_067", new CardDef(source_WON_067.Entourage, source_WON_067.PlayReqs, source_WON_067.Power));
			CardDef source_WON_070 = cards["CFM_690"];
			cards.Add("WON_070", new CardDef(source_WON_070.Entourage, source_WON_070.PlayReqs, source_WON_070.Power));
			CardDef source_WON_071 = cards["AT_033"];
			cards.Add("WON_071", new CardDef(source_WON_071.Entourage, source_WON_071.PlayReqs, source_WON_071.Power));
			CardDef source_WON_073 = cards["BRM_008"];
			cards.Add("WON_073", new CardDef(source_WON_073.Entourage, source_WON_073.PlayReqs, source_WON_073.Power));
			CardDef source_WON_075 = cards["OG_282"];
			cards.Add("WON_075", new CardDef(source_WON_075.Entourage, source_WON_075.PlayReqs, source_WON_075.Power));
			cards.Add("WON_076", new CardDef(new Power
			{
				DeathrattleTask = new SummonTask("WON_076t", SummonSide.DEATHRATTLE)
			}));
			cards.Add("WON_076t", new CardDef(new Power
			{
				DeathrattleTask = new SummonTask("WON_076", SummonSide.DEATHRATTLE)
			}));
			CardDef source_WON_081 = cards["AT_046"];
			cards.Add("WON_081", new CardDef(source_WON_081.Entourage, source_WON_081.PlayReqs, source_WON_081.Power));
			CardDef source_WON_082 = cards["CFM_707"];
			cards.Add("WON_082", new CardDef(source_WON_082.Entourage, source_WON_082.PlayReqs, source_WON_082.Power));
			CardDef source_WON_083 = cards["KAR_021"];
			cards.Add("WON_083", new CardDef(source_WON_083.Entourage, source_WON_083.PlayReqs, source_WON_083.Power));
			CardDef source_WON_084 = cards["CFM_312"];
			cards.Add("WON_084", new CardDef(source_WON_084.Entourage, source_WON_084.PlayReqs, source_WON_084.Power));
			CardDef source_WON_085 = cards["AT_049"];
			cards.Add("WON_085", new CardDef(source_WON_085.Entourage, source_WON_085.PlayReqs, source_WON_085.Power));
			CardDef source_WON_086 = cards["CFM_310"];
			cards.Add("WON_086", new CardDef(source_WON_086.Entourage, source_WON_086.PlayReqs, source_WON_086.Power));
			CardDef source_WON_093 = cards["AT_024"];
			cards.Add("WON_093", new CardDef(source_WON_093.Entourage, source_WON_093.PlayReqs, source_WON_093.Power));
			CardDef source_WON_095 = cards["GVG_015"];
			cards.Add("WON_095", new CardDef(source_WON_095.Entourage, source_WON_095.PlayReqs, source_WON_095.Power));
			CardDef source_WON_099 = cards["AT_021"];
			cards.Add("WON_099", new CardDef(source_WON_099.Entourage, source_WON_099.PlayReqs, source_WON_099.Power));
			CardDef source_WON_100 = cards["AT_025"];
			cards.Add("WON_100", new CardDef(source_WON_100.Entourage, source_WON_100.PlayReqs, source_WON_100.Power));
			CardDef source_WON_105 = cards["OG_121"];
			cards.Add("WON_105", new CardDef(source_WON_105.Entourage, source_WON_105.PlayReqs, source_WON_105.Power));
			CardDef source_WON_108 = cards["CFM_754"];
			cards.Add("WON_108", new CardDef(source_WON_108.Entourage, source_WON_108.PlayReqs, source_WON_108.Power));
			CardDef source_WON_110 = cards["CFM_752"];
			cards.Add("WON_110", new CardDef(source_WON_110.Entourage, source_WON_110.PlayReqs, source_WON_110.Power));
			CardDef source_WON_111 = cards["OG_301"];
			cards.Add("WON_111", new CardDef(source_WON_111.Entourage, source_WON_111.PlayReqs, source_WON_111.Power));
			CardDef source_WON_114 = cards["GVG_056"];
			cards.Add("WON_114", new CardDef(source_WON_114.Entourage, source_WON_114.PlayReqs, source_WON_114.Power));
			CardDef source_WON_117 = cards["CFM_643"];
			cards.Add("WON_117", new CardDef(source_WON_117.Entourage, source_WON_117.PlayReqs, source_WON_117.Power));
			CardDef source_WON_118 = cards["CFM_715"];
			cards.Add("WON_118", new CardDef(source_WON_118.Entourage, source_WON_118.PlayReqs, source_WON_118.Power));
			CardDef source_WON_124 = cards["OG_284"];
			cards.Add("WON_124", new CardDef(source_WON_124.Entourage, source_WON_124.PlayReqs, source_WON_124.Power));
			CardDef source_WON_125 = cards["OG_283"];
			cards.Add("WON_125", new CardDef(source_WON_125.Entourage, source_WON_125.PlayReqs, source_WON_125.Power));
			CardDef source_WON_127 = cards["OG_162"];
			cards.Add("WON_127", new CardDef(source_WON_127.Entourage, source_WON_127.PlayReqs, source_WON_127.Power));
			CardDef source_WON_128 = cards["FP1_012"];
			cards.Add("WON_128", new CardDef(source_WON_128.Entourage, source_WON_128.PlayReqs, source_WON_128.Power));
			CardDef source_WON_130 = cards["CFM_649"];
			cards.Add("WON_130", new CardDef(source_WON_130.Entourage, source_WON_130.PlayReqs, source_WON_130.Power));
			CardDef source_WON_131 = cards["OG_321"];
			cards.Add("WON_131", new CardDef(source_WON_131.Entourage, source_WON_131.PlayReqs, source_WON_131.Power));
			CardDef source_WON_133 = cards["BRM_028"];
			cards.Add("WON_133", new CardDef(source_WON_133.Entourage, source_WON_133.PlayReqs, source_WON_133.Power));
			CardDef source_WON_134 = cards["OG_131"];
			cards.Add("WON_134", new CardDef(source_WON_134.Entourage, source_WON_134.PlayReqs, source_WON_134.Power));
			CardDef source_WON_135 = cards["OG_280"];
			cards.Add("WON_135", new CardDef(source_WON_135.Entourage, source_WON_135.PlayReqs, source_WON_135.Power));
			CardDef source_WON_136 = cards["CFM_902"];
			cards.Add("WON_136", new CardDef(source_WON_136.Entourage, source_WON_136.PlayReqs, source_WON_136.Power));
			CardDef source_WON_137 = cards["CFM_685"];
			cards.Add("WON_137", new CardDef(source_WON_137.Entourage, source_WON_137.PlayReqs, source_WON_137.Power));
			CardDef source_WON_300 = cards["CFM_816"];
			cards.Add("WON_300", new CardDef(source_WON_300.Entourage, source_WON_300.PlayReqs, source_WON_300.Power));
			CardDef source_WON_303 = cards["CFM_343"];
			cards.Add("WON_303", new CardDef(source_WON_303.Entourage, source_WON_303.PlayReqs, source_WON_303.Power));
			CardDef source_WON_304 = cards["OG_293"];
			cards.Add("WON_304", new CardDef(source_WON_304.Entourage, source_WON_304.PlayReqs, source_WON_304.Power));
			CardDef source_WON_305 = cards["KAR_065"];
			cards.Add("WON_305", new CardDef(source_WON_305.Entourage, source_WON_305.PlayReqs, source_WON_305.Power));
			CardDef source_WON_306 = cards["GVG_073"];
			cards.Add("WON_306", new CardDef(source_WON_306.Entourage, source_WON_306.PlayReqs, source_WON_306.Power));
			CardDef source_WON_307 = cards["CFM_336"];
			cards.Add("WON_307", new CardDef(source_WON_307.Entourage, source_WON_307.PlayReqs, source_WON_307.Power));
			CardDef source_WON_308 = cards["CFM_760"];
			cards.Add("WON_308", new CardDef(source_WON_308.Entourage, source_WON_308.PlayReqs, source_WON_308.Power));
			CardDef source_WON_309 = cards["KAR_077"];
			cards.Add("WON_309", new CardDef(source_WON_309.Entourage, source_WON_309.PlayReqs, source_WON_309.Power));
			CardDef source_WON_310 = cards["OG_310"];
			cards.Add("WON_310", new CardDef(source_WON_310.Entourage, source_WON_310.PlayReqs, source_WON_310.Power));
			CardDef source_WON_311 = cards["LOE_017"];
			cards.Add("WON_311", new CardDef(source_WON_311.Entourage, source_WON_311.PlayReqs, source_WON_311.Power));
			cards.Add("WON_312", new CardDef());
			CardDef source_WON_313 = cards["OG_334"];
			cards.Add("WON_313", new CardDef(source_WON_313.Entourage, source_WON_313.PlayReqs, source_WON_313.Power));
			CardDef source_WON_314 = cards["GVG_011"];
			cards.Add("WON_314", new CardDef(source_WON_314.Entourage, source_WON_314.PlayReqs, source_WON_314.Power));
			CardDef source_WON_315 = cards["OG_234"];
			cards.Add("WON_315", new CardDef(source_WON_315.Entourage, source_WON_315.PlayReqs, source_WON_315.Power));
			CardDef source_WON_316 = cards["AT_028"];
			cards.Add("WON_316", new CardDef(source_WON_316.Entourage, source_WON_316.PlayReqs, source_WON_316.Power));
			CardDef source_WON_317 = cards["OG_330"];
			cards.Add("WON_317", new CardDef(source_WON_317.Entourage, source_WON_317.PlayReqs, source_WON_317.Power));
			CardDef source_WON_320 = cards["AT_048"];
			cards.Add("WON_320", new CardDef(source_WON_320.Entourage, source_WON_320.PlayReqs, source_WON_320.Power));
			CardDef source_WON_321 = cards["AT_050"];
			cards.Add("WON_321", new CardDef(source_WON_321.Entourage, source_WON_321.PlayReqs, source_WON_321.Power));
			CardDef source_WON_322 = cards["OG_302"];
			cards.Add("WON_322", new CardDef(source_WON_322.Entourage, source_WON_322.PlayReqs, source_WON_322.Power));
			CardDef source_WON_323 = cards["EX1_320"];
			cards.Add("WON_323", new CardDef(source_WON_323.Entourage, source_WON_323.PlayReqs, source_WON_323.Power));
			CardDef source_WON_324 = cards["CFM_750"];
			cards.Add("WON_324", new CardDef(source_WON_324.Entourage, source_WON_324.PlayReqs, source_WON_324.Power));
			CardDef source_WON_326 = cards["CFM_631"];
			cards.Add("WON_326", new CardDef(source_WON_326.Entourage, source_WON_326.PlayReqs, source_WON_326.Power));
			CardDef source_WON_328 = cards["AT_090"];
			cards.Add("WON_328", new CardDef(source_WON_328.Entourage, source_WON_328.PlayReqs, source_WON_328.Power));
			CardDef source_WON_329 = cards["BRM_034"];
			cards.Add("WON_329", new CardDef(source_WON_329.Entourage, source_WON_329.PlayReqs, source_WON_329.Power));
			CardDef source_WON_330 = cards["OG_295"];
			cards.Add("WON_330", new CardDef(source_WON_330.Entourage, source_WON_330.PlayReqs, source_WON_330.Power));
			CardDef source_WON_331 = cards["CFM_321"];
			cards.Add("WON_331", new CardDef(source_WON_331.Entourage, source_WON_331.PlayReqs, source_WON_331.Power));
			CardDef source_WON_332 = cards["CFM_852"];
			cards.Add("WON_332", new CardDef(source_WON_332.Entourage, source_WON_332.PlayReqs, source_WON_332.Power));
			CardDef source_WON_333 = cards["OG_311"];
			cards.Add("WON_333", new CardDef(source_WON_333.Entourage, source_WON_333.PlayReqs, source_WON_333.Power));
			CardDef source_WON_335 = cards["FP1_025"];
			cards.Add("WON_335", new CardDef(source_WON_335.Entourage, source_WON_335.PlayReqs, source_WON_335.Power));
			CardDef source_WON_336 = cards["OG_209"];
			cards.Add("WON_336", new CardDef(source_WON_336.Entourage, source_WON_336.PlayReqs, source_WON_336.Power));
			CardDef source_WON_337 = cards["KAR_091"];
			cards.Add("WON_337", new CardDef(source_WON_337.Entourage, source_WON_337.PlayReqs, source_WON_337.Power));
			CardDef source_WON_338 = cards["BRM_016"];
			cards.Add("WON_338", new CardDef(source_WON_338.Entourage, source_WON_338.PlayReqs, source_WON_338.Power));
			CardDef source_WON_339 = cards["CFM_756"];
			cards.Add("WON_339", new CardDef(source_WON_339.Entourage, source_WON_339.PlayReqs, source_WON_339.Power));
			CardDef source_WON_340 = cards["LOE_012"];
			cards.Add("WON_340", new CardDef(source_WON_340.Entourage, source_WON_340.PlayReqs, source_WON_340.Power));
			CardDef source_WON_341 = cards["AT_001"];
			cards.Add("WON_341", new CardDef(source_WON_341.Entourage, source_WON_341.PlayReqs, source_WON_341.Power));
			CardDef source_WON_342 = cards["AT_015"];
			cards.Add("WON_342", new CardDef(source_WON_342.Entourage, source_WON_342.PlayReqs, source_WON_342.Power));
			CardDef source_WON_344 = cards["AT_007"];
			cards.Add("WON_344", new CardDef(source_WON_344.Entourage, source_WON_344.PlayReqs, source_WON_344.Power));
			CardDef source_WON_347 = cards["CFM_334"];
			cards.Add("WON_347", new CardDef(source_WON_347.Entourage, source_WON_347.PlayReqs, source_WON_347.Power));
			CardDef source_WON_350 = cards["CFM_940"];
			cards.Add("WON_350", new CardDef(source_WON_350.Entourage, source_WON_350.PlayReqs, source_WON_350.Power));
			CardDef source_WON_351 = cards["CFM_325"];
			cards.Add("WON_351", new CardDef(source_WON_351.Entourage, source_WON_351.PlayReqs, source_WON_351.Power));
			CardDef source_WON_357 = cards["EX1_007"];
			cards.Add("WON_357", new CardDef(source_WON_357.Entourage, source_WON_357.PlayReqs, source_WON_357.Power));
			cards.Add("WON_365", new CardDef());
			cards.Add("WON_366", new CardDef());
			cards.Add("WW_376", new CardDef());
			cards.Add("YOD_010", new CardDef());
			cards.Add("YOP_031", new CardDef());
			CardDef source_CORE_EX1_154a = cards["EX1_154a"];
			cards.Add("CORE_EX1_154a", new CardDef(source_CORE_EX1_154a.Entourage, source_CORE_EX1_154a.PlayReqs, source_CORE_EX1_154a.Power));
			CardDef source_CORE_EX1_154b = cards["EX1_154b"];
			cards.Add("CORE_EX1_154b", new CardDef(source_CORE_EX1_154b.Entourage, source_CORE_EX1_154b.PlayReqs, source_CORE_EX1_154b.Power));
			CardDef source_CORE_EX1_160a = cards["EX1_160a"];
			cards.Add("CORE_EX1_160a", new CardDef(source_CORE_EX1_160a.Entourage, source_CORE_EX1_160a.PlayReqs, source_CORE_EX1_160a.Power));
			CardDef source_CORE_EX1_160b = cards["EX1_160b"];
			cards.Add("CORE_EX1_160b", new CardDef(source_CORE_EX1_160b.Entourage, source_CORE_EX1_160b.PlayReqs, source_CORE_EX1_160b.Power));
			CardDef source_VAN_EX1_154a = cards["EX1_154a"];
			cards.Add("VAN_EX1_154a", new CardDef(source_VAN_EX1_154a.Entourage, source_VAN_EX1_154a.PlayReqs, source_VAN_EX1_154a.Power));
			CardDef source_VAN_EX1_154b = cards["EX1_154b"];
			cards.Add("VAN_EX1_154b", new CardDef(source_VAN_EX1_154b.Entourage, source_VAN_EX1_154b.PlayReqs, source_VAN_EX1_154b.Power));
			CardDef source_VAN_EX1_155a = cards["EX1_155a"];
			cards.Add("VAN_EX1_155a", new CardDef(source_VAN_EX1_155a.Entourage, source_VAN_EX1_155a.PlayReqs, source_VAN_EX1_155a.Power));
			CardDef source_VAN_EX1_155b = cards["EX1_155b"];
			cards.Add("VAN_EX1_155b", new CardDef(source_VAN_EX1_155b.Entourage, source_VAN_EX1_155b.PlayReqs, source_VAN_EX1_155b.Power));
			CardDef source_VAN_EX1_160a = cards["EX1_160a"];
			cards.Add("VAN_EX1_160a", new CardDef(source_VAN_EX1_160a.Entourage, source_VAN_EX1_160a.PlayReqs, source_VAN_EX1_160a.Power));
			CardDef source_VAN_EX1_160b = cards["EX1_160b"];
			cards.Add("VAN_EX1_160b", new CardDef(source_VAN_EX1_160b.Entourage, source_VAN_EX1_160b.PlayReqs, source_VAN_EX1_160b.Power));
			CardDef source_VAN_EX1_164a = cards["EX1_164a"];
			cards.Add("VAN_EX1_164a", new CardDef(source_VAN_EX1_164a.Entourage, source_VAN_EX1_164a.PlayReqs, source_VAN_EX1_164a.Power));
			CardDef source_VAN_EX1_164b = cards["EX1_164b"];
			cards.Add("VAN_EX1_164b", new CardDef(source_VAN_EX1_164b.Entourage, source_VAN_EX1_164b.PlayReqs, source_VAN_EX1_164b.Power));
			CardDef source_VAN_EX1_166a = cards["EX1_166a"];
			cards.Add("VAN_EX1_166a", new CardDef(source_VAN_EX1_166a.Entourage, source_VAN_EX1_166a.PlayReqs, source_VAN_EX1_166a.Power));
			CardDef source_VAN_EX1_166b = cards["EX1_166b"];
			cards.Add("VAN_EX1_166b", new CardDef(source_VAN_EX1_166b.Entourage, source_VAN_EX1_166b.PlayReqs, source_VAN_EX1_166b.Power));
			CardDef source_VAN_EX1_178a = cards["EX1_178a"];
			cards.Add("VAN_EX1_178a", new CardDef(source_VAN_EX1_178a.Entourage, source_VAN_EX1_178a.PlayReqs, source_VAN_EX1_178a.Power));
			CardDef source_VAN_EX1_178b = cards["EX1_178b"];
			cards.Add("VAN_EX1_178b", new CardDef(source_VAN_EX1_178b.Entourage, source_VAN_EX1_178b.PlayReqs, source_VAN_EX1_178b.Power));
			CardDef source_VAN_EX1_573a = cards["EX1_573a"];
			cards.Add("VAN_EX1_573a", new CardDef(source_VAN_EX1_573a.Entourage, source_VAN_EX1_573a.PlayReqs, source_VAN_EX1_573a.Power));
			CardDef source_VAN_EX1_573b = cards["EX1_573b"];
			cards.Add("VAN_EX1_573b", new CardDef(source_VAN_EX1_573b.Entourage, source_VAN_EX1_573b.PlayReqs, source_VAN_EX1_573b.Power));
			CardDef source_VAN_NEW1_007a = cards["NEW1_007a"];
			cards.Add("VAN_NEW1_007a", new CardDef(source_VAN_NEW1_007a.Entourage, source_VAN_NEW1_007a.PlayReqs, source_VAN_NEW1_007a.Power));
			CardDef source_VAN_NEW1_007b = cards["NEW1_007b"];
			cards.Add("VAN_NEW1_007b", new CardDef(source_VAN_NEW1_007b.Entourage, source_VAN_NEW1_007b.PlayReqs, source_VAN_NEW1_007b.Power));
			cards.Add("CATA_558", new CardDef());
			cards.Add("CORE_NEW1_023", new CardDef());
			cards.Add("EDR_598", new CardDef());
			cards.Add("VAN_NEW1_023", new CardDef());
			CardDef source_LOOT_101 = cards["LOOT_101"];
			cards.Add("CORE_LOOT_101", new CardDef(source_LOOT_101.Entourage, source_LOOT_101.PlayReqs, source_LOOT_101.Power));
			CardDef source_LOOT_373 = cards["LOOT_373"];
			cards.Add("CORE_LOOT_373", new CardDef(source_LOOT_373.Entourage, source_LOOT_373.PlayReqs, source_LOOT_373.Power));
			cards.Add("WON_097", new CardDef(new Power
			{
				PowerTask = new EnqueueTask(13, ComplexTask.DamageRandomTargets(1, EntityType.ALL, 1))
			}));
			cards.Add("WON_098", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DISCARD)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.SELF,
					SingleTask = new SummonTask("WON_098")
				}
			}));
			cards.Add("BAR_025", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.FRENZY)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = ComplexTask.DivineShield(EntityType.SOURCE)
				}
			}));
			cards.Add("BAR_896", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.FRENZY)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new DrawTask()
				}
			}));
			cards.Add("AV_121e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2))
			}));
			cards.Add("AV_121", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new AddEnchantmentTask("AV_121e", EntityType.SOURCE)
				}
			}));
			cards.Add("AV_122", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = ComplexTask.DivineShield(EntityType.MINIONS_NOSOURCE)
				}
			}));
			cards.Add("AV_123e", new CardDef(new Power
			{
				Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0)),
				Trigger = new Trigger(TriggerType.INSPIRE)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = RemoveEnchantmentTask.Task
				}
			}));
			cards.Add("AV_123", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new AddEnchantmentTask("AV_123e", EntityType.CONTROLLER)
				}
			}));
			cards.Add("AV_124", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new SummonTask("AV_211t")
				}
			}));
			cards.Add("AV_131e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(3))
			}));
			cards.Add("AV_131", new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } },
				new Power
				{
					PowerTask = new DamageTask(3, EntityType.TARGET),
					Trigger = new Trigger(TriggerType.HONORABLE_KILL)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = new AddEnchantmentTask("AV_131e", EntityType.SOURCE)
					}
				}));
			cards.Add("AV_132", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new DamageTask(8, EntityType.OP_HERO)
				}
			}));
			cards.Add("AV_209", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = ComplexTask.Create(
						new GetGameTagTask(GameTag.ATK, EntityType.HERO),
						new DamageNumberTask(EntityType.OP_HERO))
				}
			}));
			cards.Add("AV_211t", new CardDef());
			cards.Add("AV_212e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(1))
			}));
			cards.Add("AV_212", new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } },
				new Power
				{
					PowerTask = new DamageTask(2, EntityType.TARGET, true),
					Trigger = new Trigger(TriggerType.HONORABLE_KILL)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = ComplexTask.Create(
							new IncludeTask(EntityType.HAND),
							new FilterStackTask(SelfCondition.IsSpell),
							new AddEnchantmentTask("AV_212e", EntityType.STACK))
					}
				}));
			cards.Add("AV_215", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new SetGameTagTask(GameTag.WINDFURY, 1, EntityType.SOURCE)
				}
			}));
			cards.Add("AV_224", new CardDef(
				new Dictionary<PlayReq, int>
				{
					{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
					{ PlayReq.REQ_MINION_TARGET, 0 }
				},
				new Power
				{
					PowerTask = ComplexTask.Create(
						new DamageTask(3, EntityType.TARGET, true),
						ComplexTask.PutSecretFromDeck),
					Trigger = new Trigger(TriggerType.HONORABLE_KILL)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = ComplexTask.PutSecretFromDeck
					}
				}));
			cards.Add("AV_244e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1),
					new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1))
			}));
			cards.Add("AV_244", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new AddEnchantmentTask("AV_244e", EntityType.SOURCE)
				}
			}));
			cards.Add("AV_259e2", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AddCost(2))
			}));
			cards.Add("AV_259e", new CardDef(new Power
			{
				Aura = new Aura(AuraType.OP_HAND, "AV_259e2")
				{
					Condition = SelfCondition.IsSpell
				},
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = RemoveEnchantmentTask.Task
				}
			}));
			cards.Add("AV_259", new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } },
				new Power
				{
					PowerTask = new DamageTask(3, EntityType.TARGET, true),
					Trigger = new Trigger(TriggerType.HONORABLE_KILL)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = new AddEnchantmentTask("AV_259e", EntityType.OP_CONTROLLER)
					}
				}));
			cards.Add("AV_313e", new CardDef(new Power
			{
				Enchant = Enchants.Enchants.AddAttackScriptTag
			}));
			cards.Add("AV_313", new CardDef(new Power
			{
				PowerTask = new DamageTask(1, EntityType.OP_MINIONS),
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = ComplexTask.Create(
						new GetGameTagTask(GameTag.ATK, EntityType.EVENT_TARGET),
						new AddEnchantmentTask("AV_313e", EntityType.SOURCE, useScriptTag: true))
				}
			}));
			cards.Add("AV_315e2", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetAttackHealth(3))
			}));
			cards.Add("AV_315", new CardDef(
				new Dictionary<PlayReq, int>
				{
					{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
					{ PlayReq.REQ_MINION_TARGET, 0 }
				},
				new Power
				{
					PowerTask = new DamageTask(3, EntityType.TARGET, true),
					Trigger = new Trigger(TriggerType.HONORABLE_KILL)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = ComplexTask.Create(
							new CopyTask(EntityType.EVENT_TARGET, Zone.PLAY,
								addToStack: true, freshCopy: true),
							new AddEnchantmentTask("AV_315e2", EntityType.STACK))
					}
				}));
			cards.Add("AV_340", new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.TURN_END)
					{
						SingleTask = new DamageTask(2, EntityType.ENEMIES)
					},
					new Trigger(TriggerType.HONORABLE_KILL)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = new HealTask(4, EntityType.HERO)
					})
			}));
			cards.Add("AV_402", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = ComplexTask.Create(
						new IncludeTask(EntityType.OP_TOPDECK),
						new CopyTask(EntityType.STACK, Zone.HAND))
				}
			}));
			cards.Add("AV_565", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsWeapon)
				}
			}));
			cards.Add("ONY_003", new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.FRENZY)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = new DrawTask()
					},
					new Trigger(TriggerType.HONORABLE_KILL)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = new DrawTask()
					})
			}));
			cards.Add("ONY_010", new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } },
				new Power
				{
					PowerTask = new DamageTask(2, EntityType.TARGET, true),
					Trigger = new Trigger(TriggerType.HONORABLE_KILL)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = new AddCardTo("ONY_010", EntityType.HAND)
					}
				}));
			cards.Add("ONY_014e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1)),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = RemoveEnchantmentTask.Task
				}
			}));
			cards.Add("ONY_014", new CardDef(new Power
			{
				PowerTask = new DamageTask(1, EntityType.ALLMINIONS, true),
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new AddEnchantmentTask("ONY_014e", EntityType.HERO)
				}
			}));
			cards.Add("ONY_032", new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } },
				new Power
				{
					PowerTask = new DamageTask(3, EntityType.TARGET, true),
					Trigger = new Trigger(TriggerType.HONORABLE_KILL)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = new DiscoverTask(CardType.SPELL, CardClass.ANOTHER_CLASS)
					}
				}));
			cards.Add("WON_143", new CardDef(new Power
			{
				OverkillTask = ComplexTask.SummonRandomMinion(GameTag.COST, 1),
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.INSPIRE)
					{
						SingleTask = ComplexTask.SummonRandomMinion(GameTag.COST, 1)
					},
					new Trigger(TriggerType.FRENZY)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = ComplexTask.SummonRandomMinion(GameTag.COST, 1)
					},
					new Trigger(TriggerType.CAST_SPELL)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						RemoveAfterTriggered = true,
						SingleTask = ComplexTask.Create(
							ComplexTask.SummonRandomMinion(GameTag.COST, 1),
							new SetGameTagTask(GameTag.SPELLBURST, 0, EntityType.SOURCE))
					},
					new Trigger(TriggerType.HONORABLE_KILL)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = ComplexTask.SummonRandomMinion(GameTag.COST, 1)
					})
			}));

			// --- MANATHIRST Foundation & Roots ---
			cards.Add("RLK_518e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2))
			}));
			cards.Add("RLK_518", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.Manathirst(8)),
					new FlagTask(true, ComplexTask.Create(
						new AddEnchantmentTask("RLK_518e", EntityType.SOURCE),
						ComplexTask.DivineShield(EntityType.SOURCE)
					))
				)
			}));

			cards.Add("RLK_843", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.Manathirst(8)),
					new FlagTask(false, new DamageTask(2, EntityType.TARGET)),
					new FlagTask(true, new DamageTask(3, EntityType.TARGET))
				)
			}));

			cards.Add("RLK_923e1", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3))
				{
					IsOneTurnEffect = true
				}
			}));
			cards.Add("RLK_923e3", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Lifesteal)
				{
					IsOneTurnEffect = true
				}
			}));
			cards.Add("RLK_923", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("RLK_923e1", EntityType.HERO),
					new ConditionTask(EntityType.SOURCE, SelfCondition.Manathirst(4)),
					new FlagTask(true, new AddEnchantmentTask("RLK_923e3", EntityType.HERO))
				)
			}));

			cards.Add("RLK_951", new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.Manathirst(6)),
					new FlagTask(true, new SilenceTask(EntityType.TARGET)),
					ComplexTask.Freeze(EntityType.TARGET)
				)
			}));

			cards.Add("RLK_219", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.Manathirst(6)),
					new FlagTask(false, new HealTask(3, EntityType.FRIENDS)),
					new FlagTask(true, new HealTask(6, EntityType.FRIENDS))
				)
			}));

			cards.Add("NX2_051", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.Manathirst(6)),
					new FlagTask(true, new SetGameTagTask(GameTag.REBORN, 1, EntityType.SOURCE))
				)
			}));

			cards.Add("RLK_955e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2))
			}));
			cards.Add("RLK_955", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.Manathirst(7)),
					new FlagTask(true, new AddEnchantmentTask("RLK_955e", EntityType.SOURCE))
				)
			}));

			cards.Add("NX2_010e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(4), Effects.Health_N(4))
			}));
			cards.Add("NX2_010", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.Manathirst(11)),
					new FlagTask(true, ComplexTask.Create(
						new AddEnchantmentTask("NX2_010e", EntityType.SOURCE),
						ComplexTask.Charge(EntityType.SOURCE)
					))
				)
			}));

			cards.Add("NX2_021", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.Manathirst(7)),
					new FlagTask(false, new DamageTask(5, EntityType.HERO)),
					new FlagTask(true, new HealTask(5, EntityType.HERO))
				)
			}));

			// --- DREDGE Foundation & Roots ---
			cards.Add("TSC_909", new CardDef(new Power
			{
				PowerTask = new DredgeTask()
			}));

			cards.Add("TSC_911e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(1))
			}));
			cards.Add("TSC_911", new CardDef(new Power
			{
				PowerTask = new DredgeTask(new AddEnchantmentTask("TSC_911e", EntityType.TARGET))
			}));

			cards.Add("TSC_637", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.TARGET),
					new DredgeTask()
				)
			}));

			cards.Add("TSC_916", new CardDef(new Power
			{
				PowerTask = new DredgeTask(),
				ComboTask = new DredgeTask(new DrawTask(1))
			}));

			cards.Add("TSC_942e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1))
			}));
			cards.Add("TSC_942", new CardDef(new Power
			{
				PowerTask = new DredgeTask(new CustomTask((g, c, s, t, stack) =>
				{
					if (t != null && (t.Card.Type == CardType.MINION || t.Card.Type == CardType.WEAPON))
					{
						Generic.AddEnchantmentBlock(g, Cards.FromId("TSC_942e"), (IPlayable)s, t, 0, 0, 0);
					}
				}))
			}));

			cards.Add("TID_714", new CardDef(new Power
			{
				PowerTask = new DredgeTask(new CustomTask((g, c, s, t, stack) =>
				{
					if (t != null)
					{
						c.Hero.GainArmor((IPlayable)s, t.Cost);
					}
				}))
			}));

			cards.Add("NX2_018", new CardDef(new Power
			{
				PowerTask = new DredgeTask(new CustomTask((g, c, s, t, stack) =>
				{
					if (t != null && t.Card.IsRace(Race.UNDEAD))
					{
						Generic.DamageCharFunc.Invoke((IPlayable)s, c.Opponent.Hero, 5, false);
					}
				}))
			}));

			cards.Add("TID_700e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetCost(6))
			}));
			cards.Add("TID_700", new CardDef(new Power
			{
				PowerTask = new DredgeTask(new AddEnchantmentTask("TID_700e", EntityType.TARGET), opponentDeck: true)
			}));

			// --- COLOSSAL Foundation & Roots ---
			// 1. Colaque & Shell
			cards.Add("TSC_026", new CardDef());
			cards.Add("TSC_026t", new CardDef(new Power
			{
				DeathrattleTask = new ArmorTask(8)
			}));

			// 2. Crabatoa & Claws, Weapon, Enchantment
			cards.Add("TSC_937e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2))
			}));
			cards.Add("TSC_937", new CardDef(new Power
			{
				Aura = new Aura(AuraType.BOARD, "TSC_937e")
				{
					Condition = new SelfCondition(me => me.Card.Id == "TSC_937t" || me.Card.Id == "TSC_937t3")
				}
			}));
			cards.Add("TSC_937t", new CardDef(new Power
			{
				DeathrattleTask = new WeaponTask("TSC_937t2")
			}));
			cards.Add("TSC_937t3", new CardDef(new Power
			{
				DeathrattleTask = new WeaponTask("TSC_937t2")
			}));
			cards.Add("TSC_937t2", new CardDef());

			// 3. Hydralodon & Heads
			cards.Add("TSC_950", new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, stack) =>
				{
					foreach (var m in c.BoardZone.Where(minion => minion.Card.Id == "TSC_950t" || minion.Card.Id == "TSC_950t2"))
					{
						m.IsRush = true;
						m.AttackableByRush = true;
						g.RushMinions.Add(m.Id);
						m.IsExhausted = false;
					}
				})
			}));
			cards.Add("TSC_950t", new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, stack) =>
				{
					if (c.BoardZone.Any(m => m.Card.Id == "TSC_950" && !m.ToBeDestroyed))
					{
						for (int i = 0; i < 2; i++)
						{
							if (!c.BoardZone.IsFull)
							{
								var headCard = Cards.FromId(i == 0 ? "TSC_950t" : "TSC_950t2");
								var headMinion = (Minion)Entity.FromCard(c, headCard);
								Generic.SummonBlock.Invoke(g, headMinion, -1, s);
							}
						}
					}
				})
			}));
			cards.Add("TSC_950t2", new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, stack) =>
				{
					if (c.BoardZone.Any(m => m.Card.Id == "TSC_950" && !m.ToBeDestroyed))
					{
						for (int i = 0; i < 2; i++)
						{
							if (!c.BoardZone.IsFull)
							{
								var headCard = Cards.FromId(i == 0 ? "TSC_950t" : "TSC_950t2");
								var headMinion = (Minion)Entity.FromCard(c, headCard);
								Generic.SummonBlock.Invoke(g, headMinion, -1, s);
							}
						}
					}
				})
			}));

			// 4. The Leviathan & Claw
			cards.Add("TSC_030", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new DredgeTask()
				}
			}));
			cards.Add("TSC_030t2", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new DrawTask(1)
				}
			}));

			// 5. Gaia, the Techtonic & Drills
			cards.Add("TSC_029", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.MINIONS,
					Condition = new SelfCondition(s => s is Minion m && m.Card.IsRace(Race.MECHANICAL)),
					SingleTask = new DamageTask(1, EntityType.ENEMIES)
				}
			}));
			cards.Add("TSC_029t", new CardDef());
			cards.Add("TSC_029t2", new CardDef());

			// 6. Ozumat & Tentacles
			cards.Add("TID_711", new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, stack) =>
				{
					int tentaclesCount = c.BoardZone.Where(m => m.Card.Id.StartsWith("TID_711t") && !m.ToBeDestroyed).ToList().Count;
					for (int i = 0; i < tentaclesCount; i++)
					{
						var validEnemies = c.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable).ToList();
						if (validEnemies.Count == 0) break;
						var victim = validEnemies.Choose(g.Random);
						victim.Destroy();
					}
				})
			}));
			cards.Add("TID_711t", new CardDef());
			cards.Add("TID_711t2", new CardDef());
			cards.Add("TID_711t3", new CardDef());
			cards.Add("TID_711t4", new CardDef());
			cards.Add("TID_711t5", new CardDef());
			cards.Add("TID_711t6", new CardDef());

			// 7. Neptulon the Tidehunter & Hands
			cards.Add("TID_712", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, stack) =>
					{
						var target = g.CurrentEventData?.EventTarget as ICharacter;
						if (target == null) return;
						var hands = c.BoardZone.Where(m => (m.Card.Id == "TID_712t" || m.Card.Id == "TID_712t2") && !m.ToBeDestroyed).ToList();
						if (hands.Count > 0)
						{
							foreach (var hand in hands)
							{
								if (target.ToBeDestroyed || (target.Zone != null && target.Zone.Type != Zone.PLAY))
									break;
								Generic.AttackBlock.Invoke(c, hand, target, true, false);
							}
							if (s is ICharacter neptulonChar)
							{
								neptulonChar.NumAttacksThisTurn++;
								neptulonChar.IsAttacking = false;
							}
						}
					})
				}
			}));
			cards.Add("TID_712t", new CardDef());
			cards.Add("TID_712t2", new CardDef());

			// 8. Blackwater Behemoth & Lure
			cards.Add("TSC_216", new CardDef());
			cards.Add("TSC_216t", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, stack) =>
					{
						var behemoth = c.BoardZone.FirstOrDefault(m => m.Card.Id == "TSC_216" && !m.ToBeDestroyed);
						if (behemoth != null && c.Opponent.BoardZone.Count > 0)
						{
							// A Dormant minion cannot attack: it would die on the board and stay there (Regression:, Thori'belore).
							var enemies = c.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && m[GameTag.DORMANT] == 0).ToList();
							if (enemies.Count > 0)
							{
								var victim = enemies.Choose(g.Random);
								Generic.AttackBlock.Invoke(c.Opponent, victim, behemoth, true, false);
							}
						}
					})
				}
			}));

			// 9. Glugg the Gulper & Tails, Enchantment
			cards.Add("TSC_639e", new CardDef(new Power
			{
				Enchant = Enchants.Enchants.AddAttackHealthScriptTag
			}));
			cards.Add("TSC_639", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.MINIONS,
					SingleTask = new CustomTask((g, c, s, t, stack) =>
					{
						if (s is IPlayable glugg && t != null && t.Id != glugg.Id)
						{
							int origAtk = t.Card.ATK;
							int origHp = t.Card.Health;
							if (origAtk > 0 || origHp > 0)
							{
								Generic.AddEnchantmentBlock(g, Cards.FromId("TSC_639e"), glugg, glugg, origAtk, origHp, 0);
							}
						}
					})
				}
			}));
			cards.Add("TSC_639t", new CardDef());
			cards.Add("TSC_639t2", new CardDef());
			cards.Add("TSC_639t3", new CardDef());

			
			cards.Add("BAR_309", new CardDef(new Power { PowerTask = new HealTask(5, EntityType.HEROES) }));
			cards.Add("BT_233", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power {
				PowerTask = ComplexTask.Create(new DamageTask(2, EntityType.TARGET, true), new ArmorTask(2))
			}));
			cards.Add("BT_235", new CardDef(new Power { PowerTask = new DamageTask(4, EntityType.ALLMINIONS, true) }));
			cards.Add("BT_514", new CardDef(new Power {
				PowerTask = ComplexTask.Create(new DamageTask(1, EntityType.ALLMINIONS, true), new CustomTask((g, c, s, t, st) => g.GraveYard()), new DamageTask(1, EntityType.ALLMINIONS, true))
			}));
			cards.Add("EDR_476", new CardDef(new Power {
				PowerTask = ComplexTask.Create(new DamageTask(4, EntityType.ENEMIES, true), new HealTask(4, EntityType.FRIENDS))
			}));
			cards.Add("TID_001", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 } }, new Power {
				PowerTask = ComplexTask.Create(new DamageTask(1, EntityType.TARGET, true), new CustomTask((g, c, s, t, st) => g.GraveYard()), new DamageTask(1, EntityType.TARGET, true))
			}));
			cards.Add("VAN_CS1_112", new CardDef(new Power {
				PowerTask = ComplexTask.Create(new DamageTask(2, EntityType.ENEMIES, true), new HealTask(2, EntityType.FRIENDS))
			}));
			cards.Add("VAN_CS1_130", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power {
				PowerTask = new DamageTask(2, EntityType.TARGET, true)
			}));
			cards.Add("VAN_CS2_032", new CardDef(new Power { PowerTask = new DamageTask(4, EntityType.OP_MINIONS, true) }));
			cards.Add("VAN_CS2_089", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power {
				PowerTask = new HealTask(6, EntityType.TARGET)
			}));
			cards.Add("YOP_027", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power {
				PowerTask = ComplexTask.Create(new DamageTask(1, EntityType.TARGET, true), new IncludeAdjacentTask(EntityType.TARGET), new DamageTask(2, EntityType.STACK, true))
			}));
			// fixed immediate Battlecries from snapshot 251952.
			cards.Add("BAR_069", new CardDef(new Power { PowerTask = new DamageTask(6, EntityType.SOURCE) }));
			cards.Add("BAR_745", new CardDef(new Power { PowerTask = new DamageTask(3, EntityType.HERO) }));
			cards.Add("BAR_750", new CardDef(new Power { PowerTask = new DamageTask(1, EntityType.OP_MINIONS) }));
			CardDef source_CORE_UNG_084 = cards["UNG_084"];
			cards.Add("CORE_UNG_084", new CardDef(source_CORE_UNG_084.Entourage, source_CORE_UNG_084.PlayReqs, source_CORE_UNG_084.Power));
			cards.Add("TSC_963", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power { PowerTask = new DamageTask(1, EntityType.TARGET) }));
			CardDef source_VAN_CS2_042 = cards["CS2_042"];
			cards.Add("VAN_CS2_042", new CardDef(source_VAN_CS2_042.Entourage, source_VAN_CS2_042.PlayReqs, source_VAN_CS2_042.Power));
			cards.Add("DMF_066", new CardDef(new Power { PowerTask = new DamageTask(4, EntityType.HEROES) }));
			cards.Add("RLK_104", new CardDef(new Power { PowerTask = new DamageTask(2, EntityType.ALLMINIONS_NOSOURCE) }));
			CardDef fireElementalCore = cards["CORE_CS2_042"];
			cards["CORE_CS2_042"] = new CardDef(fireElementalCore.Entourage, fireElementalCore.PlayReqs, new Power { PowerTask = new DamageTask(4, EntityType.TARGET) });
		}
	}
}
