// SPDX-License-Identifier: AGPL-3.0-or-later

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
	/// small subsystems. Choose Thrice (VAC_907, WORK_025), Forgetful (WW_418),
	/// a Deathrattle gift (RLK_867), Summoned When Drawn (EDR_260) and a Repeatable Quest (TLC_426).
	/// Every effect goes through Options() -> PLAY_CARD / END_TURN -> Game.Process.
	/// </summary>
	public class SmallTest
	{
		private const string Cat = "VAC_907t1", Bear = "VAC_907t2", Moonkin = "VAC_907t3";
		private const string Attack = "WORK_025a", Health = "WORK_025b";

		private static void PickCard(Game game, string id)
		{
			Controller c = game.CurrentPlayer;
			Assert.NotNull(c.Choice);
			int index = c.Choice.Choices.ToList().FindIndex(e => game.IdEntityDic[e].Card.Id == id);
			Assert.True(index >= 0, $"{id} is not on offer");
			CardPlayTestHelper.Pick(game, index);
		}

		// ---------------- VAC_907 Sleep Under the Stars ----------------

		[Fact]
		public void SleepUnderTheStars_OffersTheSameThreeConstellations_ThreeTimes()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "VAC_907");
			for (int i = 0; i < 3; i++)
			{
				Assert.Equal(new[] { Cat, Bear, Moonkin }.OrderBy(x => x),
					CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(x => x));
				PickCard(game, Bear);
			}
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void SleepUnderTheStars_PickingEachOnce_DrawsTwo_GainsFiveArmor_RefreshesThreeCrystals()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "VAC_907");
			Assert.Equal(8, game.Player1.UsedMana);
			PickCard(game, Cat);
			PickCard(game, Bear);
			PickCard(game, Moonkin);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(5, game.Player1.Hero.Armor);
			Assert.Equal(5, game.Player1.UsedMana);
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id.StartsWith("VAC_907t"));
		}

		[Fact]
		public void SleepUnderTheStars_ThePickMayRepeat()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "VAC_907");
			PickCard(game, Cat);
			PickCard(game, Cat);
			PickCard(game, Cat);
			Assert.Equal(6, game.Player1.HandZone.Count);
			Assert.Equal(0, game.Player1.Hero.Armor);
		}

		[Fact]
		public void SleepUnderTheStars_Refresh_NeverGoesBelowZero()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 8;
			CardPlayTestHelper.PlayFromHand(game, "VAC_907");
			PickCard(game, Moonkin);
			PickCard(game, Moonkin);
			PickCard(game, Moonkin);
			Assert.Equal(0, game.Player1.UsedMana);
			Assert.Equal(8, game.Player1.RemainingMana);
		}

		// ---------------- WORK_025 Number Cruncher ----------------

		[Fact]
		public void NumberCruncher_Stats_Rush_Taunt()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.PlayFromHand(game, "WORK_025");
			Minion m = game.Player1.BoardZone.Single();
			Assert.Equal(2, m.AttackDamage);
			Assert.Equal(1, m.Health);
			Assert.True(m.IsRush);
			Assert.True(m.HasTaunt);
			Assert.True(m.Card.IsRace(Race.BEAST));
		}

		[Fact]
		public void NumberCruncher_ChooseThrice_OffersAttackOrHealth_EachTime()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "WORK_025");
			for (int i = 0; i < 3; i++)
			{
				Assert.Equal(new[] { Attack, Health }.OrderBy(x => x),
					CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(x => x));
				PickCard(game, Attack);
			}
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void NumberCruncher_Picks_AreAppliedToTheCruncher()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "WORK_025");
			Minion m = game.Player1.BoardZone.Single();
			PickCard(game, Attack);
			PickCard(game, Attack);
			PickCard(game, Health);
			Assert.Equal(2 + 4, m.AttackDamage);
			Assert.Equal(1 + 2, m.Health);
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void NumberCruncher_OtherMinionsAreUntouched()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			Minion other = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "WORK_025");
			PickCard(game, Health);
			PickCard(game, Health);
			PickCard(game, Health);
			Assert.Equal(4, other.AttackDamage);
			Assert.Equal(5, other.Health);
		}

		// ---------------- WW_418 Ogre-Gang Outlaw ----------------

		private static Game SeededGame(int seed)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = seed,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = TestUtils.VanillaDeck(),
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			return game;
		}

		[Fact]
		public void OgreGangOutlaw_Stats_AndRush()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion outlaw = FixtureGameBuilder.PlayMinion(game, "WW_418");
			Assert.Equal(4, outlaw.AttackDamage);
			Assert.Equal(4, outlaw.Health);
			Assert.True(outlaw.IsRush);
			Assert.Equal(1, outlaw[GameTag.FORGETFUL]);
		}

		[Fact]
		public void OgreGangOutlaw_SometimesHitsTheWrongEnemy_SometimesTheRightOne()
		{
			int right = 0, wrong = 0;
			for (int seed = 1; seed <= 40; seed++)
			{
				Game game = SeededGame(seed);
				Minion outlaw = CardPlayTestHelper.Board(game.Player1, "WW_418");
				Minion intended = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
				Minion other = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
				CardPlayTestHelper.Attack(game, outlaw, intended);
				if (intended.Damage > 0 && other.Damage == 0) right++;
				else if (other.Damage > 0 && intended.Damage == 0) wrong++;
				else Assert.Fail($"seed {seed}: the attack hit {(intended.Damage > 0 ? "both" : "neither")}");
			}
			Assert.True(right >= 8 && wrong >= 8, $"right {right}, wrong {wrong}");
		}

		// ---------------- RLK_867 Vrykul Necrolyte ----------------

		[Fact]
		public void VrykulNecrolyte_Stats()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion m = FixtureGameBuilder.PlayMinion(game, "RLK_867");
			Assert.Equal(2, m.AttackDamage);
			Assert.Equal(2, m.Health);
			Assert.True(m.Card.IsRace(Race.UNDEAD));
		}

		[Fact]
		public void VrykulNecrolyte_Battlecry_GivesAFriendlyMinionADeathrattle_ZombieWithRush()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion friend = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "RLK_867", friend);
			Assert.True(LocationAndEnchantFixture.HasEnchantment(friend, "RLK_867e"));

			FixtureGameBuilder.Kill(game, friend);

			Minion zombie = game.Player1.BoardZone.Single(m => m.Card.Id == "RLK_018t");
			Assert.Equal(2, zombie.AttackDamage);
			Assert.Equal(2, zombie.Health);
			Assert.True(zombie.IsRush);
		}

		[Fact]
		public void VrykulNecrolyte_EnemyMinion_IsNotATarget()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion friend = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			IPlayable necrolyte = CardPlayTestHelper.Hand(game, "RLK_867");
			Assert.Null(CardPlayTestHelper.PlayOption(game, necrolyte, enemy));
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, necrolyte, friend));
		}

		[Fact]
		public void VrykulNecrolyte_NoOtherMinion_StillPlayable()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion m = FixtureGameBuilder.PlayMinion(game, "RLK_867");
			Assert.True(m.Zone is BoardZone);
			Assert.False(LocationAndEnchantFixture.HasEnchantment(m, "RLK_867e"));
		}

		[Fact]
		public void VrykulNecrolyte_Silenced_LosesTheGiftedDeathrattle()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion friend = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "RLK_867", friend);
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", friend);
			FixtureGameBuilder.Kill(game, friend);
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "RLK_018t");
		}

		// ---------------- EDR_260 Illusory Greenwing ----------------

		[Fact]
		public void IllusoryGreenwing_Stats()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion m = FixtureGameBuilder.PlayMinion(game, "EDR_260");
			Assert.Equal(4, m.AttackDamage);
			Assert.Equal(5, m.Health);
			Assert.True(m.HasTaunt);
			Assert.True(m.Card.IsRace(Race.DRAGON));
		}

		[Fact]
		public void IllusoryGreenwing_Deathrattle_ShufflesTwoIllusionsIntoYourDeck()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion m = FixtureGameBuilder.PlayMinion(game, "EDR_260");
			int deck = game.Player1.DeckZone.Count;
			FixtureGameBuilder.Kill(game, m);
			Assert.Equal(deck + 2, game.Player1.DeckZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "EDR_260t"));
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void Illusion_DrawnAtTheStartOfTheTurn_IsSummonedInsteadOfStayingInHand()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, "EDR_260t");
			CardPlayTestHelper.PassRound(game);
			Minion illusion = game.Player1.BoardZone.Single();
			Assert.Equal("EDR_260t", illusion.Card.Id);
			Assert.Equal(4, illusion.AttackDamage);
			Assert.Equal(5, illusion.Health);
			Assert.True(illusion.HasTaunt);
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "EDR_260t");
			Assert.Equal(1, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void Illusion_DrawnByACard_IsSummoned_TheOtherDrawnCardGoesToHand()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, "EDR_260t");   // the Illusion is on top
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");               // Arcane Intellect: draw 2
			Assert.Equal("EDR_260t", game.Player1.BoardZone.Single().Card.Id);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(MinionPlayFixture.Yeti, game.Player1.HandZone.Single().Card.Id);
		}

		[Fact]
		public void Illusion_FullBoard_StaysInHand()
		{
			Game game = MinionPlayFixture.NewGame();
			for (int i = 0; i < 7; i++)
				CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, "EDR_260t");
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "EDR_260t"));
		}

		[Fact]
		public void Illusion_PlayedFromAnotherZone_IsAPlainTauntMinion()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion illusion = (Minion)CardPlayTestHelper.PlayFromHand(game, "EDR_260t");
			Assert.True(illusion.HasTaunt);
			Assert.Equal(4, illusion.AttackDamage);
			Assert.Equal(5, illusion.Health);
		}

		[Fact]
		public void OtherDrawnMinions_StillStayInHand()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PassRound(game);
			Assert.Empty(game.Player1.BoardZone);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, MinionPlayFixture.Yeti));
		}

		// ---------------- TLC_426 Dive the Golakka Depths ----------------

		private const string Murloc = "CS2_168";       // Murloc Raider 2/1, 1 mana
		private const string Tidehunter = "EX1_506";  // Murloc Tidehunter 2/1, battlecry: a 1/1 Murloc Scout

		private static Spell PlayQuest(Game game)
		{
			var quest = (Spell)CardPlayTestHelper.PlayFromHand(game, "TLC_426");
			Assert.Same(quest, game.Player1.SecretZone.Quest);
			return quest;
		}

		/// <summary>Plays a Murloc Raider and takes it off the board again (room for the next one).</summary>
		private static Minion PlayMurloc(Game game)
		{
			game.Player1.UsedMana = 0;
			Minion m = FixtureGameBuilder.PlayMinion(game, Murloc);
			game.Player1.BoardZone.Remove(m);
			return m;
		}

		[Fact]
		public void DiveTheGolakkaDepths_IsPlayedAsAQuest_InTheQuestSlot()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PALADIN);
			Spell quest = PlayQuest(game);
			Assert.Equal(0, quest.QuestProgress);
			Assert.Equal(6, quest.QuestTotalProgress);
		}

		[Fact]
		public void DiveTheGolakkaDepths_CountsMurlocsYouSummon_NotOtherMinions()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PALADIN);
			Spell quest = PlayQuest(game);
			PlayMurloc(game);
			Assert.Equal(1, quest.QuestProgress);
			FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Yeti);
			Assert.Equal(1, quest.QuestProgress);
			CardPlayTestHelper.Board(game.Player2, Murloc);
			CardPlayTestHelper.EndTurn(game);
			FixtureGameBuilder.PlayMinion(game, Murloc);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, quest.QuestProgress);
		}

		[Fact]
		public void DiveTheGolakkaDepths_SummonedMurlocsCountToo()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PALADIN);
			Spell quest = PlayQuest(game);
			FixtureGameBuilder.PlayMinion(game, Tidehunter);   // itself and the Scout it summons
			Assert.Equal(2, quest.QuestProgress);
		}

		[Fact]
		public void DiveTheGolakkaDepths_SixthMurloc_CompletesTheQuest_ItStaysAndRestarts()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PALADIN);
			Spell quest = PlayQuest(game);
			for (int i = 0; i < 5; i++)
			{
				Minion m = PlayMurloc(game);
				Assert.Equal(2, m.AttackDamage);
			}
			Assert.Equal(5, quest.QuestProgress);
			Minion sixth = PlayMurloc(game);
			Assert.Same(quest, game.Player1.SecretZone.Quest);
			Assert.Equal(0, quest.QuestProgress);
			Assert.Equal(1, quest[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			Assert.Equal(2, sixth.AttackDamage);   // replays: the sixth gets the old bonus (none yet)
			Assert.Equal(1, sixth.Health);
		}

		[Fact]
		public void DiveTheGolakkaDepths_AfterTheFirstCompletion_MurlocsGainPlusOnePlusOne()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PALADIN);
			PlayQuest(game);
			for (int i = 0; i < 6; i++)
				PlayMurloc(game);
			Minion seventh = PlayMurloc(game);
			Assert.Equal(3, seventh.AttackDamage);
			Assert.Equal(2, seventh.Health);
			Assert.True(LocationAndEnchantFixture.HasEnchantment(seventh, "TLC_426e2"));
		}

		[Fact]
		public void DiveTheGolakkaDepths_BonusGrowsEveryRound_TheSixthOfARoundGetsTheOldOne()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PALADIN);
			Spell quest = PlayQuest(game);
			for (int i = 0; i < 11; i++)
				PlayMurloc(game);
			Minion twelfth = PlayMurloc(game);     // completes round two: still +1/+1
			Assert.Equal(3, twelfth.AttackDamage);
			Assert.Equal(2, quest[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			Minion thirteenth = PlayMurloc(game);  // +2/+2
			Assert.Equal(4, thirteenth.AttackDamage);
			Assert.Equal(3, thirteenth.Health);
		}

		[Fact]
		public void DiveTheGolakkaDepths_TidehunterScout_GetsTheBonus()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PALADIN);
			PlayQuest(game);
			for (int i = 0; i < 6; i++)
				PlayMurloc(game);
			game.Player1.UsedMana = 0;
			FixtureGameBuilder.PlayMinion(game, Tidehunter);
			Minion scout = game.Player1.BoardZone.Single(m => m.Card.Id == "EX1_506a");
			Assert.Equal(2, scout.AttackDamage);
			Assert.Equal(2, scout.Health);
		}

		[Fact]
		public void DiveTheGolakkaDepths_OpponentsMurlocs_AreNotBuffed()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PALADIN);
			PlayQuest(game);
			for (int i = 0; i < 6; i++)
				PlayMurloc(game);
			CardPlayTestHelper.EndTurn(game);
			Minion theirs = FixtureGameBuilder.PlayMinion(game, Murloc);
			Assert.Equal(2, theirs.AttackDamage);
		}
	}
}
