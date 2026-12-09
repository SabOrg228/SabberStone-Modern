// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// the last three Tourists. VAC_503 Summoner Darkmarrow (Deathrattles trigger twice, a played
	/// Deathrattle minion is destroyed), VAC_336 Maestra (Discover a Hero card from the past, other class), VAC_450
	/// Carefree Cookie (a friendly death summons a random minion that costs (1) more). Public path: Options() ->
	/// Process, exact counts and costs.
	/// </summary>
	public class DarkmarrowTouristTest
	{
		private const string Golem = "EX1_556";       // Harvest Golem 2/3, Deathrattle: summon a 2/1 Damaged Golem
		private const string GolemToken = "skele21";
		private const string Bite = "FP1_021";        // Death's Bite, weapon 4/2, Deathrattle: 1 damage to all minions
		private const string SoulOfTheForest = "EX1_158";
		private const string Treant = "EX1_158t";
		private const string Darkmarrow = "VAC_503";
		private const string Rivendare = "FP1_031";

		private static Game NewGame(CardClass p1 = CardClass.MAGE) => BoardAndWeaponFixture.NewGame(p1);

		private static int Tokens(Controller c, string id) => c.BoardZone.Count(m => m.Card.Id == id);

		// ---------------------------------------------------------------- VAC_503 Summoner Darkmarrow

		[Fact]
		public void Darkmarrow_Stats_AndBaseline_DeathrattleWithoutItTriggersOnce()
		{
			Game g = NewGame();
			Minion golem = CardPlayTestHelper.Board(g.Player1, Golem);
			FixtureGameBuilder.Kill(g, golem);
			Assert.Equal(1, Tokens(g.Player1, GolemToken));

			Minion d = CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			Assert.Equal(4, d.Card.Cost);
			Assert.Equal(4, d.AttackDamage);
			Assert.Equal(4, d.Health);
		}

		[Fact]
		public void Darkmarrow_FriendlyMinionDeathrattleTriggersTwice()
		{
			Game g = NewGame();
			CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			Minion golem = CardPlayTestHelper.Board(g.Player1, Golem);
			FixtureGameBuilder.Kill(g, golem);
			Assert.Equal(2, Tokens(g.Player1, GolemToken));
		}

		[Fact]
		public void Darkmarrow_DoesNotDoubleTheOpponentsDeathrattles()
		{
			Game g = NewGame();
			CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Golem);
			FixtureGameBuilder.Kill(g, enemy);
			Assert.Equal(1, Tokens(g.Player2, GolemToken));
		}

		[Fact]
		public void Darkmarrow_DoublesDeathrattlesGivenByEnchantments()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, SoulOfTheForest);
			FixtureGameBuilder.Kill(g, yeti);
			Assert.Equal(2, Tokens(g.Player1, Treant));
		}

		[Fact]
		public void Darkmarrow_DoublesAWeaponsDeathrattle()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			BoardAndWeaponFixture.PlayWeapon(g, Bite);
			Assert.Equal(5, yeti.Health);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Ooze);
			Assert.Null(g.Player1.Hero.Weapon);
			Assert.Equal(3, yeti.Health);
		}

		[Fact]
		public void Darkmarrow_DoublesALocationsDeathrattle()
		{
			Game g = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			Location cavern = LocationAndEnchantFixture.PlayLocation(g, "SC_019");
			for (int i = 0; i < 3; i++)
			{
				LocationAndEnchantFixture.Activate(g, cavern);
				if (i < 2) CardPlayTestHelper.PassRound(g);
			}
			Assert.True(cavern.Zone is GraveyardZone);
			Assert.Equal(2, Tokens(g.Player1, "SC_006"));
		}

		[Fact]
		public void Darkmarrow_LeavingTheBoard_EndsTheDoubling()
		{
			Game g = NewGame();
			Minion d = CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			FixtureGameBuilder.Kill(g, d);
			Minion golem = CardPlayTestHelper.Board(g.Player1, Golem);
			FixtureGameBuilder.Kill(g, golem);
			Assert.Equal(1, Tokens(g.Player1, GolemToken));
		}

		[Fact]
		public void TwoDarkmarrows_StillTriggerTwice_AndTheSecondOneKeepsTheDoublingAfterTheFirstDies()
		{
			Game g = NewGame();
			Minion first = CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			Minion golem = CardPlayTestHelper.Board(g.Player1, Golem);
			FixtureGameBuilder.Kill(g, golem);
			Assert.Equal(2, Tokens(g.Player1, GolemToken));

			FixtureGameBuilder.Kill(g, first);
			Minion golem2 = CardPlayTestHelper.Board(g.Player1, Golem);
			FixtureGameBuilder.Kill(g, golem2);
			Assert.Equal(4, Tokens(g.Player1, GolemToken));
		}

		[Fact]
		public void BaronRivendare_DoublesMinionDeathrattles_ButNotAWeapons()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(g.Player1, Rivendare);
			Minion golem = CardPlayTestHelper.Board(g.Player1, Golem);
			FixtureGameBuilder.Kill(g, golem);
			Assert.Equal(2, Tokens(g.Player1, GolemToken));

			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			BoardAndWeaponFixture.PlayWeapon(g, Bite);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Ooze);
			Assert.Equal(4, yeti.Health);
		}

		[Fact]
		public void Darkmarrow_PlayedDeathrattleMinion_IsDestroyed_AndItsDeathrattleTriggersTwice()
		{
			Game g = NewGame();
			Minion d = CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			var golem = (Minion)CardPlayTestHelper.PlayFromHand(g, Golem);
			Assert.True(golem.Zone is GraveyardZone);
			Assert.Equal(2, Tokens(g.Player1, GolemToken));
			Assert.Same(d, g.Player1.BoardZone.Single(m => m.Card.Id == Darkmarrow));
		}

		[Fact]
		public void Darkmarrow_PlayedMinionWithoutDeathrattle_Stays()
		{
			Game g = NewGame();
			CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			var yeti = (Minion)CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Yeti);
			Assert.True(yeti.Zone is BoardZone);
			Assert.Equal(0, Tokens(g.Player1, GolemToken));
		}

		[Fact]
		public void Darkmarrow_OpponentsPlayedDeathrattleMinion_Stays()
		{
			Game g = NewGame();
			CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			CardPlayTestHelper.EndTurn(g);
			var golem = (Minion)CardPlayTestHelper.PlayFromHand(g, Golem);
			Assert.True(golem.Zone is BoardZone);
		}

		[Fact]
		public void Darkmarrow_SummonedDeathrattleMinion_IsNotDestroyed()
		{
			Game g = NewGame();
			CardPlayTestHelper.Board(g.Player1, Darkmarrow);
			Minion summoned = CardPlayTestHelper.Board(g.Player1, Golem);
			Assert.True(summoned.Zone is BoardZone, "only a played minion is destroyed");
		}

		// ---------------------------------------------------------------- VAC_336 Maestra, Mask Merchant

		private static readonly string[] Heroes =
		{
			"AV_113", "AV_200", "AV_202", "AV_203", "AV_204", "AV_205", "AV_206", "AV_207", "AV_258", "AV_316",
			"BOT_238", "CORE_EX1_323", "EX1_323", "GIL_504", "ICC_481", "ICC_827", "ICC_828", "ICC_829", "ICC_830", "ICC_831",
			"ICC_832", "ICC_833", "ICC_834", "TOY_829", "TRL_065", "WON_092h", "WW_0700", "YOD_009"
		};

		[Fact]
		public void Maestra_Stats_AndDiscoversThreeDistinctHeroCardsOfOtherClasses_PickGoesToHand()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.PRIEST);
			var maestra = (Minion)CardPlayTestHelper.PlayFromHand(g, "VAC_336");
			Assert.Equal(2, maestra.Card.Cost);
			Assert.Equal(3, maestra.AttackDamage);
			Assert.Equal(2, maestra.Health);

			Card[] offers = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offers.Length);
			Assert.Equal(3, offers.Select(o => o.Id).Distinct().Count());
			Assert.All(offers, o =>
			{
				Assert.Equal(CardType.HERO, o.Type);
				Assert.Contains(o.Id, Heroes);
				Assert.NotEqual(CardClass.ROGUE, o.Class);
			});
			Assert.Equal(0, g.Player1.HandZone.Count);

			IPlayable picked = CardPlayTestHelper.Pick(g, 1);
			Assert.Null(g.Player1.Choice);
			Assert.Single(g.Player1.HandZone);
			Assert.Equal(offers[1].Id, g.Player1.HandZone[0].Card.Id);
			Assert.Same(picked, g.Player1.HandZone[0]);
		}

		[Fact]
		public void Maestra_PoolIsEveryHeroCardOfOtherClasses_NotNarrowed()
		{
			var seen = new HashSet<string>();
			foreach (CardClass own in new[] { CardClass.ROGUE, CardClass.WARLOCK })
			{
				var ownSeen = new HashSet<string>();
				for (int seed = 0; seed < 120; seed++)
				{
					Game g = FixtureGameBuilder.NewGame(own, CardClass.PRIEST, seed);
					CardPlayTestHelper.PlayFromHand(g, "VAC_336");
					foreach (Card o in CardPlayTestHelper.ChoiceCards(g))
					{
						Assert.NotEqual(own, o.Class);
						ownSeen.Add(o.Id);
					}
				}
				string[] expected = Heroes.Where(id => Cards.FromId(id).Class != own).OrderBy(i => i).ToArray();
				Assert.Equal(expected, ownSeen.OrderBy(i => i).ToArray());
				seen.UnionWith(ownSeen);
			}
			Assert.Equal(Heroes.OrderBy(i => i).ToArray(), seen.OrderBy(i => i).ToArray());
		}

		[Fact]
		public void Maestra_ChoiceIsTheSameInStandard()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 5, StartPlayer = 1, FormatType = FormatType.FT_STANDARD,
				Player1HeroClass = CardClass.ROGUE, Player2HeroClass = CardClass.PRIEST,
				Player1Deck = TestUtils.VanillaDeck(), Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false, Shuffle = false, Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, "VAC_336");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), o => Assert.Contains(o.Id, Heroes));
		}

		// ---------------------------------------------------------------- VAC_450 Carefree Cookie

		[Fact]
		public void Cookie_FriendlyMinionDies_SummonsAMinionThatCostsExactlyOneMore_InThePlaceOfTheDeadOne()
		{
			for (int seed = 0; seed < 40; seed++)
			{
				Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.PRIEST, seed);
				Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
				Minion cookie = CardPlayTestHelper.Board(g.Player1, "VAC_450");
				Assert.Equal(3, cookie.Card.Cost);
				Assert.Equal(2, cookie.AttackDamage);
				Assert.Equal(2, cookie.Health);
				FixtureGameBuilder.Kill(g, yeti);

				Assert.Equal(2, g.Player1.BoardZone.Count);
				Minion made = g.Player1.BoardZone[0];
				Assert.Same(cookie, g.Player1.BoardZone[1]);
				Assert.Equal(CardType.MINION, made.Card.Type);
				Assert.Equal(5, made.Card.Cost);
				Assert.Contains(made.Card, Cards.AllWild);
				Assert.Equal(cookie.Id, made[GameTag.DISPLAYED_CREATOR]);
			}
		}

		[Fact]
		public void Cookie_ZeroCostDeath_SummonsAOneCostMinion()
		{
			Game g = NewGame(CardClass.SHAMAN);
			Minion wisp = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.Board(g.Player1, "VAC_450");
			FixtureGameBuilder.Kill(g, wisp);
			Assert.Equal(2, g.Player1.BoardZone.Count);
			Assert.Equal(1, g.Player1.BoardZone[0].Card.Cost);
		}

		[Fact]
		public void Cookie_EnemyMinionDies_NothingHappens()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(g.Player1, "VAC_450");
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.Kill(g, enemy);
			Assert.Equal(1, g.Player1.BoardZone.Count);
			Assert.Equal(0, g.Player2.BoardZone.Count);
		}

		[Fact]
		public void Cookie_ItselfDying_SummonsNothing()
		{
			Game g = NewGame(CardClass.SHAMAN);
			Minion cookie = CardPlayTestHelper.Board(g.Player1, "VAC_450");
			FixtureGameBuilder.Kill(g, cookie);
			Assert.Equal(0, g.Player1.BoardZone.Count);
		}

		[Fact]
		public void Cookie_DeathOnASevenMinionBoard_RefillsTheFreedPlace()
		{
			Game g = NewGame(CardClass.SHAMAN);
			Minion first = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(g.Player1, "VAC_450");
			while (g.Player1.BoardZone.Count < 7)
				CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Wisp);
			FixtureGameBuilder.Kill(g, first);
			Assert.Equal(7, g.Player1.BoardZone.Count);
			Assert.Equal(5, g.Player1.BoardZone[0].Card.Cost);
		}

		[Fact]
		public void Cookie_StandardFormat_SummonsFromTheStandardPool()
		{
			for (int seed = 0; seed < 20; seed++)
			{
				var game = new Game(new GameConfig
				{
					RandomSeed = seed, StartPlayer = 1, FormatType = FormatType.FT_STANDARD,
					Player1HeroClass = CardClass.SHAMAN, Player2HeroClass = CardClass.PRIEST,
					Player1Deck = TestUtils.VanillaDeck(), Player2Deck = TestUtils.VanillaDeck(),
					FillDecks = false, Shuffle = false, Logging = false
				});
				game.StartGame();
				game.Player1.BaseMana = 10;
				CardPlayTestHelper.Clear(game.Player1.HandZone);
				Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
				CardPlayTestHelper.Board(game.Player1, "VAC_450");
				FixtureGameBuilder.Kill(game, yeti);
				Card made = game.Player1.BoardZone[0].Card;
				Assert.Equal(5, made.Cost);
				Assert.Contains(made, Cards.AllStandard);
			}
		}

		// ---------------------------------------------------------------- Regression (Maestra offers Dr. Boom)

		[Fact]
		public void DrBoomMechSuitPower_SwappedOutPowerStopsTriggering_SoEntitiesGrowLinearly()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(g, "BOT_238");
			for (int i = 0; i < 8; i++)
				CardPlayTestHelper.PassRound(g);
			int powers = g.IdEntityDic.Values.OfType<HeroPower>().Count(p => p.Controller == g.Player1);
			Assert.True(powers <= 1 + 8 + 2, "hero powers created: " + powers);
			Assert.NotNull(g.Player1.Hero.HeroPower);
		}

		// ---------------------------------------------------------------- Regression (Maestra offers Rexxar)

		[Fact]
		public void BuildABeast_ZombeastTags_SumExactlyForEveryPartWithoutAnAtkTag()
		{
			Card second = Cards.FromName("Emperor Cobra");
			int checkedParts = 0;
			foreach (Card first in Cards.AllWild.Where(c => c.IsRace(Race.BEAST) && c.Cost <= 5 && c.Power != null))
			{
				Card z = Card.CreateZombeastCard(first, second, true);
				Assert.Equal(first[GameTag.ATK] + second[GameTag.ATK], z[GameTag.ATK]);
				Assert.Equal(first[GameTag.HEALTH] + second[GameTag.HEALTH], z[GameTag.HEALTH]);
				Assert.Equal(first[GameTag.COST] + second[GameTag.COST], z[GameTag.COST]);
				checkedParts++;
			}
			Assert.True(checkedParts > 20, "parts checked: " + checkedParts);
		}
	}
}
