// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Xunit;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCoreTest.CardSets.Undefined
{
	/// <summary>Checks published metadata and legal play for cards using built-in mechanics.</summary>
	public sealed class NativeMetadataTest
	{

		[Fact]
		public void NativeMetadata_CORE_BT_701()
		{
			AssertNativeMetadataAndPlay(
				"CORE_BT_701",
				129347,
				"Spymistress",
				"<b>Stealth</b>",
				CardSet.CORE,
				CardClass.ROGUE,
				Rarity.COMMON,
				1,
				3,
				1,
				Race.INVALID,
				new GameTag[] { GameTag.STEALTH },
				false
			);
		}

		[Fact]
		public void NativeMetadata_CORE_CS2_179()
		{
			AssertNativeMetadataAndPlay(
				"CORE_CS2_179",
				69542,
				"Sen'jin Shieldmasta",
				"<b>Taunt</b>",
				CardSet.CORE,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				4,
				3,
				5,
				Race.INVALID,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_CORE_EX1_010()
		{
			AssertNativeMetadataAndPlay(
				"CORE_EX1_010",
				69654,
				"Worgen Infiltrator",
				"<b>Stealth</b>",
				CardSet.CORE,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				1,
				2,
				1,
				Race.INVALID,
				new GameTag[] { GameTag.STEALTH },
				false
			);
		}

		[Fact]
		public void NativeMetadata_CORE_EX1_028()
		{
			AssertNativeMetadataAndPlay(
				"CORE_EX1_028",
				69658,
				"Stranglethorn Tiger",
				"<b>Stealth</b>",
				CardSet.CORE,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				5,
				5,
				5,
				Race.BEAST,
				new GameTag[] { GameTag.STEALTH },
				false
			);
		}

		[Fact]
		public void NativeMetadata_CORE_GIL_558()
		{
			AssertNativeMetadataAndPlay(
				"CORE_GIL_558",
				129175,
				"Swamp Leech",
				"<b>Lifesteal</b>",
				CardSet.CORE,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				1,
				2,
				1,
				Race.BEAST,
				new GameTag[] { GameTag.LIFESTEAL },
				false
			);
		}

		[Fact]
		public void NativeMetadata_CORE_LOOT_137()
		{
			AssertNativeMetadataAndPlay(
				"CORE_LOOT_137",
				69726,
				"Sleepy Dragon",
				"<b>Taunt</b>",
				CardSet.CORE,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				9,
				6,
				12,
				Race.DRAGON,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_CS3_038()
		{
			AssertNativeMetadataAndPlay(
				"CS3_038",
				72250,
				"Redgill Razorjaw",
				"<b>Rush</b>",
				CardSet.CORE,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				2,
				3,
				1,
				Race.MURLOC,
				new GameTag[] { GameTag.RUSH },
				false
			);
		}

		[Fact]
		public void NativeMetadata_Core_CS2_200()
		{
			AssertNativeMetadataAndPlay(
				"Core_CS2_200",
				112924,
				"Boulderfist Ogre",
				null,
				CardSet.CORE,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				6,
				6,
				7,
				Race.INVALID,
				new GameTag[0],
				false
			);
		}

		[Fact]
		public void NativeMetadata_LOEA10_3()
		{
			AssertNativeMetadataAndPlay(
				"LOEA10_3",
				13879,
				"Murloc Tinyfin",
				null,
				CardSet.LOE,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				0,
				1,
				1,
				Race.MURLOC,
				new GameTag[0],
				false
			);
		}

		[Fact]
		public void NativeMetadata_LOE_010()
		{
			AssertNativeMetadataAndPlay(
				"LOE_010",
				2882,
				"Pit Snake",
				"<b>Poisonous</b>",
				CardSet.LOE,
				CardClass.ROGUE,
				Rarity.COMMON,
				1,
				2,
				1,
				Race.BEAST,
				new GameTag[] { GameTag.POISONOUS },
				false
			);
		}

		[Fact]
		public void NativeMetadata_LOE_022()
		{
			AssertNativeMetadataAndPlay(
				"LOE_022",
				2894,
				"Fierce Monkey",
				"<b>Taunt</b>",
				CardSet.LOE,
				CardClass.WARRIOR,
				Rarity.COMMON,
				3,
				3,
				4,
				Race.BEAST,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS1_042()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS1_042",
				68298,
				"Goldshire Footman",
				"<b>Taunt</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				1,
				1,
				2,
				Race.INVALID,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS1_069()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS1_069",
				69745,
				"Fen Creeper",
				"<b>Taunt</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				5,
				3,
				6,
				Race.INVALID,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_065()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_065",
				68347,
				"Voidwalker",
				"<b>Taunt</b>",
				CardSet.EXPERT1,
				CardClass.WARLOCK,
				Rarity.FREE,
				1,
				1,
				3,
				Race.DEMON,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_118()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_118",
				68379,
				"Magma Rager",
				null,
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				3,
				5,
				1,
				Race.INVALID,
				new GameTag[0],
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_119()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_119",
				68380,
				"Oasis Snapjaw",
				null,
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				4,
				2,
				7,
				Race.BEAST,
				new GameTag[0],
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_120()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_120",
				68381,
				"River Crocolisk",
				null,
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				2,
				2,
				3,
				Race.BEAST,
				new GameTag[0],
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_121()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_121",
				68382,
				"Frostwolf Grunt",
				"<b>Taunt</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				2,
				2,
				2,
				Race.INVALID,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_124()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_124",
				68385,
				"Wolfrider",
				"<b>Charge</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				3,
				3,
				1,
				Race.INVALID,
				new GameTag[] { GameTag.CHARGE },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_125()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_125",
				68386,
				"Ironfur Grizzly",
				"<b>Taunt</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				3,
				3,
				3,
				Race.BEAST,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_127()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_127",
				68387,
				"Silverback Patriarch",
				"<b>Taunt</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				3,
				1,
				4,
				Race.BEAST,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_131()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_131",
				68388,
				"Stormwind Knight",
				"<b>Charge</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				4,
				2,
				5,
				Race.INVALID,
				new GameTag[] { GameTag.CHARGE },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_161()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_161",
				69758,
				"Ravenholdt Assassin",
				"<b>Stealth</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.RARE,
				7,
				7,
				5,
				Race.INVALID,
				new GameTag[] { GameTag.STEALTH },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_162()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_162",
				68394,
				"Lord of the Arena",
				"<b>Taunt</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				6,
				6,
				5,
				Race.INVALID,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_168()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_168",
				68395,
				"Murloc Raider",
				null,
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				1,
				2,
				1,
				Race.MURLOC,
				new GameTag[0],
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_169()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_169",
				69759,
				"Young Dragonhawk",
				"<b>Windfury</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				1,
				1,
				1,
				Race.BEAST,
				new GameTag[] { GameTag.WINDFURY },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_171()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_171",
				68396,
				"Stonetusk Boar",
				"<b>Charge</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				1,
				1,
				1,
				Race.BEAST,
				new GameTag[] { GameTag.CHARGE },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_172()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_172",
				68397,
				"Bloodfen Raptor",
				null,
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				2,
				3,
				2,
				Race.BEAST,
				new GameTag[0],
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_173()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_173",
				68398,
				"Bluegill Warrior",
				"<b>Charge</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				2,
				2,
				1,
				Race.MURLOC,
				new GameTag[] { GameTag.CHARGE },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_179()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_179",
				68399,
				"Sen'jin Shieldmasta",
				"<b>Taunt</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				4,
				3,
				5,
				Race.INVALID,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_182()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_182",
				68400,
				"Chillwind Yeti",
				null,
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				4,
				4,
				5,
				Race.INVALID,
				new GameTag[0],
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_186()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_186",
				68401,
				"War Golem",
				null,
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				7,
				7,
				7,
				Race.INVALID,
				new GameTag[0],
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_187()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_187",
				68402,
				"Booty Bay Bodyguard",
				"<b>Taunt</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				5,
				5,
				4,
				Race.INVALID,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_200()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_200",
				68406,
				"Boulderfist Ogre",
				null,
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				6,
				6,
				7,
				Race.INVALID,
				new GameTag[0],
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_201()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_201",
				68407,
				"Core Hound",
				null,
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				7,
				9,
				5,
				Race.BEAST,
				new GameTag[0],
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_213()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_213",
				68408,
				"Reckless Rocketeer",
				"<b>Charge</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				6,
				5,
				2,
				Race.INVALID,
				new GameTag[] { GameTag.CHARGE },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_231()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_231",
				69765,
				"Wisp",
				null,
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				0,
				1,
				1,
				Race.INVALID,
				new GameTag[0],
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_CS2_232()
		{
			AssertNativeMetadataAndPlay(
				"VAN_CS2_232",
				68413,
				"Ironbark Protector",
				"<b>Taunt</b>",
				CardSet.EXPERT1,
				CardClass.DRUID,
				Rarity.FREE,
				8,
				8,
				8,
				Race.INVALID,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_EX1_008()
		{
			AssertNativeMetadataAndPlay(
				"VAN_EX1_008",
				69810,
				"Argent Squire",
				"<b>Divine Shield</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				1,
				1,
				1,
				Race.INVALID,
				new GameTag[] { GameTag.DIVINE_SHIELD },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_EX1_010()
		{
			AssertNativeMetadataAndPlay(
				"VAN_EX1_010",
				69812,
				"Worgen Infiltrator",
				"<b>Stealth</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				1,
				2,
				1,
				Race.INVALID,
				new GameTag[] { GameTag.STEALTH },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_EX1_017()
		{
			AssertNativeMetadataAndPlay(
				"VAN_EX1_017",
				69816,
				"Jungle Panther",
				"<b>Stealth</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				3,
				4,
				2,
				Race.BEAST,
				new GameTag[] { GameTag.STEALTH },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_EX1_020()
		{
			AssertNativeMetadataAndPlay(
				"VAN_EX1_020",
				69817,
				"Scarlet Crusader",
				"<b>Divine Shield</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				3,
				3,
				1,
				Race.INVALID,
				new GameTag[] { GameTag.DIVINE_SHIELD },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_EX1_021()
		{
			AssertNativeMetadataAndPlay(
				"VAN_EX1_021",
				69818,
				"Thrallmar Farseer",
				"<b>Windfury</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				3,
				2,
				3,
				Race.INVALID,
				new GameTag[] { GameTag.WINDFURY },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_EX1_023()
		{
			AssertNativeMetadataAndPlay(
				"VAN_EX1_023",
				69819,
				"Silvermoon Guardian",
				"<b>Divine Shield</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				4,
				3,
				3,
				Race.INVALID,
				new GameTag[] { GameTag.DIVINE_SHIELD },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_EX1_028()
		{
			AssertNativeMetadataAndPlay(
				"VAN_EX1_028",
				69820,
				"Stranglethorn Tiger",
				"<b>Stealth</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				5,
				5,
				5,
				Race.BEAST,
				new GameTag[] { GameTag.STEALTH },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_EX1_033()
		{
			AssertNativeMetadataAndPlay(
				"VAN_EX1_033",
				69823,
				"Windfury Harpy",
				"<b>Windfury</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				6,
				4,
				5,
				Race.INVALID,
				new GameTag[] { GameTag.WINDFURY },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_EX1_396()
		{
			AssertNativeMetadataAndPlay(
				"VAN_EX1_396",
				69948,
				"Mogu'shan Warden",
				"<b>Taunt</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				4,
				1,
				7,
				Race.INVALID,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_EX1_405()
		{
			AssertNativeMetadataAndPlay(
				"VAN_EX1_405",
				69951,
				"Shieldbearer",
				"<b>Taunt</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				1,
				0,
				4,
				Race.INVALID,
				new GameTag[] { GameTag.TAUNT },
				false
			);
		}

		[Fact]
		public void NativeMetadata_VAN_EX1_543()
		{
			AssertNativeMetadataAndPlay(
				"VAN_EX1_543",
				69968,
				"King Krush",
				"<b>Charge</b>",
				CardSet.EXPERT1,
				CardClass.HUNTER,
				Rarity.LEGENDARY,
				9,
				8,
				8,
				Race.BEAST,
				new GameTag[] { GameTag.CHARGE },
				true
			);
		}

		[Fact]
		public void NativeMetadata_VAN_NEW1_011()
		{
			AssertNativeMetadataAndPlay(
				"VAN_NEW1_011",
				68528,
				"Kor'kron Elite",
				"<b>Charge</b>",
				CardSet.EXPERT1,
				CardClass.WARRIOR,
				Rarity.FREE,
				4,
				4,
				3,
				Race.INVALID,
				new GameTag[] { GameTag.CHARGE },
				false
			);
		}

		private static void AssertNativeMetadataAndPlay(
			string cardId, int dbfId, string name, string text, CardSet set, CardClass cardClass, Rarity rarity,
			int cost, int attack, int health, Race race, GameTag[] mechanics, bool elite)
		{
			Card card = Cards.FromId(cardId);
			Assert.Equal(cardId, card.Id);
			Assert.Equal(dbfId, card.AssetId);
			Assert.Equal(name, card.Name);
			Assert.Equal(text, card.Text);
			Assert.Equal(set, card.Set);
			Assert.Equal(cardClass, card.Class);
			Assert.Equal(rarity, card.Rarity);
			Assert.Equal(CardType.MINION, card.Type);
			Assert.Equal(cost, card.Cost);
			Assert.Equal(attack, card.ATK);
			Assert.Equal(health, card.Health);
			Assert.True(card.Collectible);
			Assert.True(card.Implemented);
			Assert.Equal(elite, card[GameTag.ELITE] == 1);
			Assert.Equal(race, card.GetRawRace());
			GameTag[] nativeTags = { GameTag.RUSH, GameTag.TAUNT, GameTag.DIVINE_SHIELD, GameTag.LIFESTEAL, GameTag.REBORN, GameTag.CHARGE, GameTag.STEALTH, GameTag.WINDFURY, GameTag.POISONOUS };
			foreach (GameTag nativeTag in nativeTags)
				Assert.Equal(mechanics.Contains(nativeTag), card[nativeTag] == 1);

			CardClass heroClass = cardClass == CardClass.NEUTRAL ? CardClass.MAGE : cardClass;
			Game game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = heroClass,
				Player2HeroClass = heroClass,
				FillDecks = true,
				FillDecksPredictably = true,
				Shuffle = false
			});
			game.StartGame();
			game.CurrentPlayer.BaseMana = 10;
			Controller controller = game.CurrentPlayer;
			IPlayable entity = Generic.DrawCard(controller, card);
			entity.Cost = 0;
			Assert.Contains(controller.Options(), option => option.PlayerTaskType == PlayerTaskType.PLAY_CARD && option.Source != null && option.Source.Id == entity.Id);
			Assert.True(game.Process(PlayCardTask.Any(controller, entity)));
			Minion minion = Assert.IsType<Minion>(entity);
			Assert.Contains(minion, controller.BoardZone);
			foreach (GameTag nativeTag in nativeTags)
				Assert.Equal(mechanics.Contains(nativeTag), minion[nativeTag] == 1);
		}
	}
}
