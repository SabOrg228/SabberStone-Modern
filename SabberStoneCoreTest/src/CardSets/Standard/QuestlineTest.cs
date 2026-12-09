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
	/// Questline. On the threshold the stage goes aside, the next stage enters the quest slot with no
	/// progress, then the reward resolves from the finished stage (replays of SW_091).
	/// </summary>
	public class QuestlineTest
	{
		private static Spell Quest(Game game) => game.Player1.SecretZone.Quest;

		private static Spell PlayQuestline(Game game, string id)
		{
			IPlayable quest = CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Same(quest, Quest(game));
			return (Spell)quest;
		}

		private static void Refresh(Game game)
		{
			game.Player1.UsedMana = 0;
			game.Player1.OverloadLocked = 0;
			game.Player1.OverloadOwed = 0;
		}

		// ---------------- subsystem ----------------

		[Fact]
		public void Questline_StartsInTheOpeningHand()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.WARLOCK,
				Player1Deck = TestUtils.VanillaDeck().Concat(new[] { Cards.FromId("SW_091") }).ToList(),
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = true,
				Logging = false
			});
			game.StartGame();
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "SW_091");
		}

		[Fact]
		public void Questline_SecondQuestCannotBePlayed()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			PlayQuestline(game, "SW_091");
			IPlayable second = CardPlayTestHelper.Hand(game, "SW_091");
			Assert.Null(CardPlayTestHelper.PlayOption(game, second));
		}

		// ---------------- SW_091 The Demon Seed ----------------

		[Fact]
		public void DemonSeed_TwelveDamageOnYourTurn_NextStage_AndLifestealThreeToEnemyHero()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			Spell seed = PlayQuestline(game, "SW_091");
			LocationAndEnchantFixture.DealToOwnHero(game, 6);
			Assert.Equal(6, seed.QuestProgress);
			Refresh(game);
			LocationAndEnchantFixture.DealToOwnHero(game, 6);

			Assert.True(seed.Zone is SetasideZone);
			Spell next = Quest(game);
			Assert.Equal("SW_091t", next.Card.Id);
			Assert.Equal(0, next.QuestProgress);
			Assert.Equal(3, game.Player2.Hero.Damage);
			Assert.Equal(9, game.Player1.Hero.Damage);
		}

		[Fact]
		public void DemonSeed_DamageOnTheEnemyTurn_DoesNotCount()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			Spell seed = PlayQuestline(game, "SW_091");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			Assert.Equal(0, seed.QuestProgress);
		}

		[Fact]
		public void DemonSeed_ThirdStage_RewardsBlightbornTamsin()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			PlayQuestline(game, "SW_091");
			for (int stage = 0; stage < 3; stage++)
			{
				game.Player1.Hero.Damage = 0;
				Refresh(game);
				LocationAndEnchantFixture.DealToOwnHero(game, 6);
				Refresh(game);
				LocationAndEnchantFixture.DealToOwnHero(game, 6);
			}
			Assert.Null(Quest(game));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "SW_091t4"));
		}

		[Fact]
		public void BlightbornTamsin_DamageYouTakeOnYourTurn_HitsTheOpponentInstead()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.PlayMinion(game, "SW_091t4");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Equal(6, game.Player2.Hero.Damage);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			Assert.Equal(6, game.Player1.Hero.Damage);
		}

		// ---------------- SW_031 Command the Elements ----------------

		[Fact]
		public void CommandTheElements_ThreeOverloadCards_UnlocksOverloadedMana()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.SHAMAN);
			PlayQuestline(game, "SW_031");
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.PlayFromHand(game, "EX1_238", game.Player2.Hero);
			Assert.Equal(0, game.Player1.OverloadOwed);
			Assert.Equal(0, game.Player1.OverloadLocked);
			Assert.Equal("SW_031t", Quest(game).Card.Id);
		}

		[Fact]
		public void CommandTheElements_SecondStage_SummonsATauntElemental_ThirdGivesBrukan()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.SHAMAN);
			PlayQuestline(game, "SW_031");
			for (int i = 0; i < 6; i++)
				CardPlayTestHelper.PlayFromHand(game, "EX1_238", game.Player2.Hero);
			Minion elemental = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("SW_031t8", elemental.Card.Id);
			Assert.True(elemental.HasTaunt);
			Assert.Equal("SW_031t2", Quest(game).Card.Id);
			Refresh(game);
			for (int i = 0; i < 2; i++)
				CardPlayTestHelper.PlayFromHand(game, "EX1_238", game.Player2.Hero);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "SW_031t7"));
		}

		[Fact]
		public void StormcallerBrukan_YourSpellsCastTwice()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(game, "SW_031t7");
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		// ---------------- SW_039 Final Showdown ----------------

		[Fact]
		public void FinalShowdown_FourDrawsInOneTurn_DrawnCardsCostOneLess()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEMONHUNTER);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti);
			PlayQuestline(game, "SW_039");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Equal("SW_039t", Quest(game).Card.Id);
			List<IPlayable> drawn = deck.Where(p => p.Zone is HandZone).ToList();
			Assert.Equal(4, drawn.Count);
			Assert.All(drawn, p => Assert.Equal(3, p.Cost));
			Assert.Equal(4, deck[0].Cost);
		}

		[Fact]
		public void FinalShowdown_ProgressResetsAtTheEndOfTheTurn()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti);
			Spell quest = PlayQuestline(game, "SW_039");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Equal(2, quest.QuestProgress);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(1, quest.QuestProgress);
		}

		[Fact]
		public void DemonslayerKurtrus_CardsYouDrawCostTwoLess()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEMONHUNTER);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "SW_039t3_t");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.All(deck, p => Assert.Equal(2, p.Cost));
		}

		// ---------------- SW_052 Find the Imposter ----------------

		private static readonly string[] Gizmos = { "SW_052t4", "SW_052t5", "SW_052t6", "SW_052t7", "SW_052t8_t" };

		[Fact]
		public void FindTheImposter_TwoSi7Cards_AddASpyGizmo()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.ROGUE);
			PlayQuestline(game, "SW_052");
			FixtureGameBuilder.PlayMinion(game, "EX1_134");
			FixtureGameBuilder.PlayMinion(game, "EX1_134");   // copies count (SW_418 SI:7 Skulker is not in the engine)
			IPlayable gizmo = Assert.Single(game.Player1.HandZone);
			Assert.Contains(gizmo.Card.Id, Gizmos);
			Assert.Equal("SW_052t", Quest(game).Card.Id);
		}

		[Fact]
		public void FindTheImposter_NonSi7Card_DoesNotCount()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.ROGUE);
			Spell quest = PlayQuestline(game, "SW_052");
			FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Raider);
			Assert.Equal(0, quest.QuestProgress);
		}

		[Fact]
		public void SpymasterScabbs_AddsOneOfEachSpyGizmo()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.ROGUE);
			FixtureGameBuilder.PlayMinion(game, "SW_052t3");
			Assert.Equal(Gizmos.OrderBy(i => i), game.Player1.HandZone.Select(p => p.Card.Id).OrderBy(i => i));
		}

		[Fact]
		public void SpyGizmos_DoWhatTheySay()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.ROGUE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion mine = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Croc);

			CardPlayTestHelper.PlayFromHand(game, "SW_052t6", mine);
			Assert.Equal(4, mine.AttackDamage);
			Assert.True(mine.HasStealth);

			CardPlayTestHelper.PlayFromHand(game, "SW_052t4", enemy);
			Assert.True(enemy.Zone is HandZone);
			Assert.Same(game.Player2, enemy.Controller);

			Minion mole = FixtureGameBuilder.PlayMinion(game, "SW_052t8_t");
			Assert.True(mole.HasStealth);
		}

		[Fact]
		public void FizzflashDistractor_ReturnedMinionCantBePlayedNextTurn()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.ROGUE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "SW_052t4", enemy);
			CardPlayTestHelper.EndTurn(game);
			Assert.Null(CardPlayTestHelper.PlayOption(game, enemy));
			CardPlayTestHelper.PassRound(game);
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, enemy));
		}

		// ---------------- SW_313 Rise to the Occasion ----------------

		[Fact]
		public void RiseToTheOccasion_ThreeDifferentOneCostCards_EquipsLightsJustice()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PALADIN);
			PlayQuestline(game, "SW_313");
			FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Raider);
			FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Raider);
			Assert.Equal(1, Quest(game).QuestProgress);
			FixtureGameBuilder.PlayMinion(game, "EX1_029");
			CardPlayTestHelper.PlayFromHand(game, "CS2_005");   // Claw, a 1-Cost spell (Moonfire costs 0 in 251952)
			Weapon weapon = game.Player1.Hero.Weapon;
			Assert.NotNull(weapon);
			Assert.Equal("CS2_091", weapon.Card.Id);
			Assert.Equal(1, weapon.AttackDamage);
			Assert.Equal(4, weapon.Durability);
			Assert.Equal("SW_313t", Quest(game).Card.Id);
		}

		[Fact]
		public void RiseToTheOccasion_SecondStage_UpgradesTheHeroPower()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PALADIN);
			PlayQuestline(game, "SW_313");
			for (int stage = 0; stage < 2; stage++)
				foreach (string id in new[] { MinionPlayFixture.Raider, "EX1_029", "CS2_146" })
					FixtureGameBuilder.PlayMinion(game, id);
			Assert.Equal("AT_132_PALADIN", game.Player1.Hero.HeroPower.Card.Id);
			Assert.Equal("SW_313t2", Quest(game).Card.Id);
		}

		[Fact]
		public void LightbornCariel_SilverHandRecruitsHavePlusTwoPlusTwo()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PALADIN);
			Minion old = CardPlayTestHelper.Board(game.Player1, "CS2_101t");
			FixtureGameBuilder.PlayMinion(game, "SW_313t4");
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(3, old.AttackDamage);
			Assert.Equal(3, old.Health);
			Minion recruit = game.Player1.BoardZone.Last(m => m.Card.Id == "CS2_101t");
			Assert.Equal(3, recruit.AttackDamage);
			Assert.Equal(3, recruit.Health);
		}

		// ---------------- SW_433 Seek Guidance ----------------

		[Fact]
		public void SeekGuidance_TwoThreeAndFourCost_DiscoversACardFromYourDeck()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PRIEST);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.CoreHound, MinionPlayFixture.Dragon);
			PlayQuestline(game, "SW_433");
			FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Croc);
			FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Croc);
			Assert.Equal(1, Quest(game).QuestProgress);
			FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Mech);
			Refresh(game);
			FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Yeti);
			Assert.Equal("SW_433t", Quest(game).Card.Id);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(new[] { MinionPlayFixture.Yeti, MinionPlayFixture.CoreHound, MinionPlayFixture.Dragon }.OrderBy(i => i), choices.Select(c => c.Id).OrderBy(i => i));
			CardPlayTestHelper.Pick(game, choices.ToList().FindIndex(c => c.Id == MinionPlayFixture.CoreHound));
			Assert.True(deck[1].Zone is HandZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void Xyrella_ShufflesThePurifiedShard_WhichDestroysTheEnemyHero()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion xyrella = FixtureGameBuilder.PlayMinion(game, "SW_433t3");
			Assert.True(xyrella.HasTaunt);
			IPlayable shard = Assert.Single(game.Player1.DeckZone);
			Assert.Equal("SW_433t3a", shard.Card.Id);
			Refresh(game);
			CardPlayTestHelper.PlayFromHand(game, "SW_433t3a");
			Assert.True(game.Player2.Hero.ToBeDestroyed || game.Player2.Hero.IsDead || game.State == State.COMPLETE);
		}

		// ---------------- SW_028 Raid the Docks ----------------

		[Fact]
		public void RaidTheDocks_ThreePirates_DrawsAWeapon()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARRIOR);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_106", MinionPlayFixture.Yeti, MinionPlayFixture.Yeti);
			PlayQuestline(game, "SW_028");
			for (int i = 0; i < 3; i++)
				FixtureGameBuilder.PlayMinion(game, "CS2_146");
			Assert.True(deck[0].Zone is HandZone);
			Assert.Equal("SW_028t", Quest(game).Card.Id);
		}

		[Fact]
		public void RaidTheDocks_SecondStage_DealsTwoToARandomEnemyTwice()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.ClearDeck(game.Player1);
			PlayQuestline(game, "SW_028");
			for (int i = 0; i < 6; i++)
			{
				Refresh(game);
				FixtureGameBuilder.PlayMinion(game, "CS2_146");
			}
			Assert.Equal(4, game.Player2.Hero.Damage);
			Assert.Equal("SW_028t2", Quest(game).Card.Id);
		}

		[Fact]
		public void CapnRokara_SummonsTheJuggernaut_WhichFiresAtStartOfYourTurn()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "SW_028t5");
			Minion juggernaut = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "SW_028t6");
			Assert.True(juggernaut.Untouchable);
			CardPlayTestHelper.PassRound(game);
			Assert.NotNull(game.Player1.Hero.Weapon);
			Assert.Equal(CardClass.WARRIOR, game.Player1.Hero.Weapon.Card.Class);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.IsRace(Race.PIRATE) && m.Card.Id != "SW_028t5");
			Assert.Equal(4, game.Player2.Hero.Damage);
		}
	}
}
