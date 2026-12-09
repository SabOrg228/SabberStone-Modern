#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as published by
// the Free Software Foundation, either version 3 of the License.
#endregion
using System;
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Exact-build metadata for vanilla/core native-keyword minions absent from this engine snapshot.</summary>
	public static class ClassicNativeCardsGen
	{

		internal static Card[] GetCardMetadata()
		{
			return new[]
			{
				CreateCard("CORE_BT_701", 129347, "Spymistress", "<b>Stealth</b>",
					CardSet.CORE, CardClass.ROGUE, Rarity.COMMON,
					1, 3, 1, Race.INVALID,
					new GameTag[] { GameTag.STEALTH }, false),
				CreateCard("CORE_CS2_179", 69542, "Sen'jin Shieldmasta", "<b>Taunt</b>",
					CardSet.CORE, CardClass.NEUTRAL, Rarity.COMMON,
					4, 3, 5, Race.INVALID,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("CORE_EX1_010", 69654, "Worgen Infiltrator", "<b>Stealth</b>",
					CardSet.CORE, CardClass.NEUTRAL, Rarity.COMMON,
					1, 2, 1, Race.INVALID,
					new GameTag[] { GameTag.STEALTH }, false),
				CreateCard("CORE_EX1_028", 69658, "Stranglethorn Tiger", "<b>Stealth</b>",
					CardSet.CORE, CardClass.NEUTRAL, Rarity.COMMON,
					5, 5, 5, Race.BEAST,
					new GameTag[] { GameTag.STEALTH }, false),
				CreateCard("CORE_GIL_558", 129175, "Swamp Leech", "<b>Lifesteal</b>",
					CardSet.CORE, CardClass.NEUTRAL, Rarity.COMMON,
					1, 2, 1, Race.BEAST,
					new GameTag[] { GameTag.LIFESTEAL }, false),
				CreateCard("CORE_LOOT_137", 69726, "Sleepy Dragon", "<b>Taunt</b>",
					CardSet.CORE, CardClass.NEUTRAL, Rarity.COMMON,
					9, 6, 12, Race.DRAGON,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("CS3_038", 72250, "Redgill Razorjaw", "<b>Rush</b>",
					CardSet.CORE, CardClass.NEUTRAL, Rarity.COMMON,
					2, 3, 1, Race.MURLOC,
					new GameTag[] { GameTag.RUSH }, false),
				CreateCard("Core_CS2_200", 112924, "Boulderfist Ogre", null,
					CardSet.CORE, CardClass.NEUTRAL, Rarity.COMMON,
					6, 6, 7, Race.INVALID,
					new GameTag[] {  }, false),
				CreateCard("VAN_CS1_042", 68298, "Goldshire Footman", "<b>Taunt</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					1, 1, 2, Race.INVALID,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("VAN_CS1_069", 69745, "Fen Creeper", "<b>Taunt</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					5, 3, 6, Race.INVALID,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("VAN_CS2_065", 68347, "Voidwalker", "<b>Taunt</b>",
					CardSet.EXPERT1, CardClass.WARLOCK, Rarity.FREE,
					1, 1, 3, Race.DEMON,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("VAN_CS2_118", 68379, "Magma Rager", null,
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					3, 5, 1, Race.INVALID,
					new GameTag[] {  }, false),
				CreateCard("VAN_CS2_119", 68380, "Oasis Snapjaw", null,
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					4, 2, 7, Race.BEAST,
					new GameTag[] {  }, false),
				CreateCard("VAN_CS2_120", 68381, "River Crocolisk", null,
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					2, 2, 3, Race.BEAST,
					new GameTag[] {  }, false),
				CreateCard("VAN_CS2_121", 68382, "Frostwolf Grunt", "<b>Taunt</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					2, 2, 2, Race.INVALID,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("VAN_CS2_124", 68385, "Wolfrider", "<b>Charge</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					3, 3, 1, Race.INVALID,
					new GameTag[] { GameTag.CHARGE }, false),
				CreateCard("VAN_CS2_125", 68386, "Ironfur Grizzly", "<b>Taunt</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					3, 3, 3, Race.BEAST,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("VAN_CS2_127", 68387, "Silverback Patriarch", "<b>Taunt</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					3, 1, 4, Race.BEAST,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("VAN_CS2_131", 68388, "Stormwind Knight", "<b>Charge</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					4, 2, 5, Race.INVALID,
					new GameTag[] { GameTag.CHARGE }, false),
				CreateCard("VAN_CS2_161", 69758, "Ravenholdt Assassin", "<b>Stealth</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.RARE,
					7, 7, 5, Race.INVALID,
					new GameTag[] { GameTag.STEALTH }, false),
				CreateCard("VAN_CS2_162", 68394, "Lord of the Arena", "<b>Taunt</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					6, 6, 5, Race.INVALID,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("VAN_CS2_168", 68395, "Murloc Raider", null,
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					1, 2, 1, Race.MURLOC,
					new GameTag[] {  }, false),
				CreateCard("VAN_CS2_169", 69759, "Young Dragonhawk", "<b>Windfury</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					1, 1, 1, Race.BEAST,
					new GameTag[] { GameTag.WINDFURY }, false),
				CreateCard("VAN_CS2_171", 68396, "Stonetusk Boar", "<b>Charge</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					1, 1, 1, Race.BEAST,
					new GameTag[] { GameTag.CHARGE }, false),
				CreateCard("VAN_CS2_172", 68397, "Bloodfen Raptor", null,
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					2, 3, 2, Race.BEAST,
					new GameTag[] {  }, false),
				CreateCard("VAN_CS2_173", 68398, "Bluegill Warrior", "<b>Charge</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					2, 2, 1, Race.MURLOC,
					new GameTag[] { GameTag.CHARGE }, false),
				CreateCard("VAN_CS2_179", 68399, "Sen'jin Shieldmasta", "<b>Taunt</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					4, 3, 5, Race.INVALID,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("VAN_CS2_182", 68400, "Chillwind Yeti", null,
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					4, 4, 5, Race.INVALID,
					new GameTag[] {  }, false),
				CreateCard("VAN_CS2_186", 68401, "War Golem", null,
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					7, 7, 7, Race.INVALID,
					new GameTag[] {  }, false),
				CreateCard("VAN_CS2_187", 68402, "Booty Bay Bodyguard", "<b>Taunt</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					5, 5, 4, Race.INVALID,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("VAN_CS2_200", 68406, "Boulderfist Ogre", null,
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					6, 6, 7, Race.INVALID,
					new GameTag[] {  }, false),
				CreateCard("VAN_CS2_201", 68407, "Core Hound", null,
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					7, 9, 5, Race.BEAST,
					new GameTag[] {  }, false),
				CreateCard("VAN_CS2_213", 68408, "Reckless Rocketeer", "<b>Charge</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.FREE,
					6, 5, 2, Race.INVALID,
					new GameTag[] { GameTag.CHARGE }, false),
				CreateCard("VAN_CS2_231", 69765, "Wisp", null,
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					0, 1, 1, Race.INVALID,
					new GameTag[] {  }, false),
				CreateCard("VAN_CS2_232", 68413, "Ironbark Protector", "<b>Taunt</b>",
					CardSet.EXPERT1, CardClass.DRUID, Rarity.FREE,
					8, 8, 8, Race.INVALID,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("VAN_EX1_008", 69810, "Argent Squire", "<b>Divine Shield</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					1, 1, 1, Race.INVALID,
					new GameTag[] { GameTag.DIVINE_SHIELD }, false),
				CreateCard("VAN_EX1_010", 69812, "Worgen Infiltrator", "<b>Stealth</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					1, 2, 1, Race.INVALID,
					new GameTag[] { GameTag.STEALTH }, false),
				CreateCard("VAN_EX1_017", 69816, "Jungle Panther", "<b>Stealth</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					3, 4, 2, Race.BEAST,
					new GameTag[] { GameTag.STEALTH }, false),
				CreateCard("VAN_EX1_020", 69817, "Scarlet Crusader", "<b>Divine Shield</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					3, 3, 1, Race.INVALID,
					new GameTag[] { GameTag.DIVINE_SHIELD }, false),
				CreateCard("VAN_EX1_021", 69818, "Thrallmar Farseer", "<b>Windfury</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					3, 2, 3, Race.INVALID,
					new GameTag[] { GameTag.WINDFURY }, false),
				CreateCard("VAN_EX1_023", 69819, "Silvermoon Guardian", "<b>Divine Shield</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					4, 3, 3, Race.INVALID,
					new GameTag[] { GameTag.DIVINE_SHIELD }, false),
				CreateCard("VAN_EX1_028", 69820, "Stranglethorn Tiger", "<b>Stealth</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					5, 5, 5, Race.BEAST,
					new GameTag[] { GameTag.STEALTH }, false),
				CreateCard("VAN_EX1_033", 69823, "Windfury Harpy", "<b>Windfury</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					6, 4, 5, Race.INVALID,
					new GameTag[] { GameTag.WINDFURY }, false),
				CreateCard("VAN_EX1_396", 69948, "Mogu'shan Warden", "<b>Taunt</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					4, 1, 7, Race.INVALID,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("VAN_EX1_405", 69951, "Shieldbearer", "<b>Taunt</b>",
					CardSet.EXPERT1, CardClass.NEUTRAL, Rarity.COMMON,
					1, 0, 4, Race.INVALID,
					new GameTag[] { GameTag.TAUNT }, false),
				CreateCard("VAN_EX1_543", 69968, "King Krush", "<b>Charge</b>",
					CardSet.EXPERT1, CardClass.HUNTER, Rarity.LEGENDARY,
					9, 8, 8, Race.BEAST,
					new GameTag[] { GameTag.CHARGE }, true),
				CreateCard("VAN_NEW1_011", 68528, "Kor'kron Elite", "<b>Charge</b>",
					CardSet.EXPERT1, CardClass.WARRIOR, Rarity.FREE,
					4, 4, 3, Race.INVALID,
					new GameTag[] { GameTag.CHARGE }, false),
			};
		}

		private static Card CreateCard(
			string cardId, int dbfId, string name, string text, CardSet set, CardClass cardClass, Rarity rarity,
			int cost, int attack, int health, Race race, GameTag[] mechanics, bool elite)
		{
			var tags = new List<Tag>
			{
				new Tag(GameTag.CARDNAME, name),
				new Tag(GameTag.HEALTH, health),
				new Tag(GameTag.ATK, attack),
				new Tag(GameTag.COST, cost),
				new Tag(GameTag.CARD_SET, (int)set),
				new Tag(GameTag.CLASS, (int)cardClass),
				new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
				new Tag(GameTag.RARITY, (int)rarity),
				new Tag(GameTag.COLLECTIBLE, 1)
			};
			if (text != null)
				tags.Add(new Tag(GameTag.CARDTEXT, text));
			if (race != Race.INVALID)
				tags.Add(new Tag(GameTag.CARDRACE, (int)race));
			if (elite)
				tags.Add(new Tag(GameTag.ELITE, 1));
			foreach (GameTag mechanic in mechanics)
				tags.Add(new Tag(mechanic, 1));

			return new Card(cardId, dbfId, tags.ToArray(), new Dictionary<PlayReq, int>(), Array.Empty<string>(), Array.Empty<Tag>());
		}

		internal static void AddAll(Dictionary<string, CardDef> cards)
		{
			cards.Add("CORE_BT_701", new CardDef());
			cards.Add("CORE_CS2_179", new CardDef());
			cards.Add("CORE_EX1_010", new CardDef());
			cards.Add("CORE_EX1_028", new CardDef());
			cards.Add("CORE_GIL_558", new CardDef());
			cards.Add("CORE_LOOT_137", new CardDef());
			cards.Add("CS3_038", new CardDef());
			cards.Add("Core_CS2_200", new CardDef());
			cards.Add("VAN_CS1_042", new CardDef());
			cards.Add("VAN_CS1_069", new CardDef());
			cards.Add("VAN_CS2_065", new CardDef());
			cards.Add("VAN_CS2_118", new CardDef());
			cards.Add("VAN_CS2_119", new CardDef());
			cards.Add("VAN_CS2_120", new CardDef());
			cards.Add("VAN_CS2_121", new CardDef());
			cards.Add("VAN_CS2_124", new CardDef());
			cards.Add("VAN_CS2_125", new CardDef());
			cards.Add("VAN_CS2_127", new CardDef());
			cards.Add("VAN_CS2_131", new CardDef());
			cards.Add("VAN_CS2_161", new CardDef());
			cards.Add("VAN_CS2_162", new CardDef());
			cards.Add("VAN_CS2_168", new CardDef());
			cards.Add("VAN_CS2_169", new CardDef());
			cards.Add("VAN_CS2_171", new CardDef());
			cards.Add("VAN_CS2_172", new CardDef());
			cards.Add("VAN_CS2_173", new CardDef());
			cards.Add("VAN_CS2_179", new CardDef());
			cards.Add("VAN_CS2_182", new CardDef());
			cards.Add("VAN_CS2_186", new CardDef());
			cards.Add("VAN_CS2_187", new CardDef());
			cards.Add("VAN_CS2_200", new CardDef());
			cards.Add("VAN_CS2_201", new CardDef());
			cards.Add("VAN_CS2_213", new CardDef());
			cards.Add("VAN_CS2_231", new CardDef());
			cards.Add("VAN_CS2_232", new CardDef());
			cards.Add("VAN_EX1_008", new CardDef());
			cards.Add("VAN_EX1_010", new CardDef());
			cards.Add("VAN_EX1_017", new CardDef());
			cards.Add("VAN_EX1_020", new CardDef());
			cards.Add("VAN_EX1_021", new CardDef());
			cards.Add("VAN_EX1_023", new CardDef());
			cards.Add("VAN_EX1_028", new CardDef());
			cards.Add("VAN_EX1_033", new CardDef());
			cards.Add("VAN_EX1_396", new CardDef());
			cards.Add("VAN_EX1_405", new CardDef());
			cards.Add("VAN_EX1_543", new CardDef());
			cards.Add("VAN_NEW1_011", new CardDef());
		}
	}
}
