// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Recorded games show that hero counters advance on the player's own turns.
	/// Counters for cards in hand reset when those cards re-enter the hand. A repeated Battlecry uses a SETASIDE copy.
	/// Every effect goes through Options() -> PLAY_CARD / HERO_POWER / ATTACK / CHOOSE -> Game.Process.
	/// </summary>
	public class ImprisonedHorrorCountersTest
	{
		private static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST) => FixtureGameBuilder.NewGame(p1, p2);

		private static void Refill(Game game) => game.CurrentPlayer.UsedMana = 0;

		/// <summary>Hellfire from hand: 3 damage to every character, the current player's hero included.</summary>
		private static void Hellfire(Game game)
		{
			CardPlayTestHelper.PlayFromHand(game, "CS2_062");
			Refill(game);
		}

		private static void Coins(Game game, int n)
		{
			for (int i = 0; i < n; i++)
				CardPlayTestHelper.PlayFromHand(game, "GAME_005");
		}

		// ================================================================ hero counters

		[Fact]
		public void ImprisonedHorror_CostsLessForDamageTakenOnOwnTurns_FromTheStartOfTheGame()
		{
			Game game = NewGame(CardClass.WARLOCK);
			IPlayable horror = CardPlayTestHelper.Hand(game, "TTN_462");
			int cost = horror.Card.Cost;
			CardPlayTestHelper.UseHeroPower(game);  // Life Tap: 2 damage
			Assert.Equal(cost - 2, horror.Cost);

			CardPlayTestHelper.EndTurn(game);
			Hellfire(game);  // the opponent's turn: not counted
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(cost - 2, horror.Cost);

			Hellfire(game);
			Assert.Equal(cost - 5, horror.Cost);
			// A copy taken later knows the whole game.
			Assert.Equal(cost - 5, CardPlayTestHelper.Hand(game, "TTN_462").Cost);
		}

		[Fact]
		public void FleshGiant_CountsEachHealthChangeOnOwnTurns_HealingToo()
		{
			Game game = NewGame(CardClass.PRIEST, CardClass.WARLOCK);
			IPlayable giant = CardPlayTestHelper.Hand(game, "SCH_140");
			int cost = giant.Card.Cost;
			CardPlayTestHelper.PlayFromHand(game, "CS2_007", game.Player1.Hero);  // full health: no change
			Assert.Equal(cost, giant.Cost);
			Hellfire(game);
			Assert.Equal(cost - 1, giant.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_007", game.Player1.Hero);  // healed: a change
			Assert.Equal(cost - 2, giant.Cost);

			CardPlayTestHelper.EndTurn(game);
			Hellfire(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(cost - 2, giant.Cost);
		}

		[Fact]
		public void StoneskinArmorer_DrawsTwo_OnlyWhenArmorChangedThisTurn()
		{
			Game game = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_182", "CS2_120", "CS2_182", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "TTN_469");
			Assert.Empty(game.Player1.HandZone);

			CardPlayTestHelper.UseHeroPower(game);  // Armor Up!
			CardPlayTestHelper.PlayFromHand(game, "TTN_469");
			Assert.Equal(2, game.Player1.HandZone.Count);

			CardPlayTestHelper.PassRound(game);  // a turn draw, armor unchanged this turn
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, "TTN_469");
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void StoneskinArmorer_ArmorLostThisTurn_CountsAsChanged()
		{
			Game game = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_182", "CS2_120", "CS2_182", "CS2_120");
			CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			Assert.True(game.Player1.Hero.Armor > 0);
			Hellfire(game);  // the armor absorbs damage
			CardPlayTestHelper.PlayFromHand(game, "TTN_469");
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Vona_SummonsOurobos_AfterEightDamageOnOwnTurns()
		{
			Game game = NewGame(CardClass.WARLOCK);
			Hellfire(game);
			Hellfire(game);
			CardPlayTestHelper.PlayFromHand(game, "VAC_945");
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "VAC_945t");

			Hellfire(game);  // 9 damage on own turns
			CardPlayTestHelper.PlayFromHand(game, "VAC_945");
			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "VAC_945t");
		}

		[Fact]
		public void Ourobos_Deathrattle_GivesAMinionInHandADeathrattleThatSummonsOurobos()
		{
			Game game = NewGame(CardClass.WARLOCK);
			Minion ourobos = CardPlayTestHelper.Board(game.Player1, "VAC_945t");
			Assert.True(ourobos.HasTaunt);
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			FixtureGameBuilder.Kill(game, ourobos);
			Assert.Contains(yeti.AppliedEnchantments ?? new List<Enchantment>(), e => e.Card.Id == "VAC_945e");

			Refill(game);
			CardPlayTestHelper.Play(game, yeti);
			FixtureGameBuilder.Kill(game, (Minion)yeti);
			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "VAC_945t");
		}

		// ================================================================ while holding: spells

		[Fact]
		public void Handmaiden_DrawsThree_AfterThreeSpellsCastWhileHeld()
		{
			Game game = NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_182", "CS2_120", "CS2_182", "CS2_120");
			Coins(game, 3);  // before it is held: not counted
			IPlayable first = CardPlayTestHelper.Hand(game, "TSC_212");
			Coins(game, 2);
			CardPlayTestHelper.Play(game, first);
			Assert.Empty(game.Player1.HandZone);

			IPlayable second = CardPlayTestHelper.Hand(game, "TSC_212");
			Coins(game, 3);
			CardPlayTestHelper.Play(game, second);
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Handmaiden_ReturnedToHand_StartsAgain_AndTheReturningSpellDoesNotCount()
		{
			// replay turn 11: Shadowstep returned a Handmaiden; TAG_SCRIPT_DATA_NUM_1 stayed 0.
			Game game = NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_182", "CS2_120", "CS2_182", "CS2_120");
			IPlayable maiden = CardPlayTestHelper.Hand(game, "TSC_212");
			Coins(game, 3);
			CardPlayTestHelper.Play(game, maiden);
			Assert.Equal(3, game.Player1.HandZone.Count);
			CardPlayTestHelper.Clear(game.Player1.HandZone);

			CardPlayTestHelper.PlayFromHand(game, "EX1_144", (Minion)maiden);
			Assert.Same(maiden, game.Player1.HandZone.Single());
			Coins(game, 2);
			Refill(game);
			CardPlayTestHelper.Play(game, maiden);
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void TidepoolPupil_DiscoversOneOfTheSpellsCastWhileHeld()
		{
			Game game = NewGame();
			IPlayable pupil = CardPlayTestHelper.Hand(game, "VAC_304");
			CardPlayTestHelper.PlayFromHand(game, "CS2_025");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Refill(game);
			CardPlayTestHelper.Play(game, pupil);
			Card[] options = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(new[] { "CS2_025", "CS2_029", "GAME_005" }, options.Select(c => c.Id).OrderBy(x => x));
			CardPlayTestHelper.Pick(game, 0);
			Assert.Equal(options[0].Id, game.Player1.HandZone.Single().Card.Id);
		}

		[Fact]
		public void TidepoolPupil_OffersFirstThreeCastsIncludingDuplicates()
		{
			Game game = NewGame();
			IPlayable pupil = CardPlayTestHelper.Hand(game, "VAC_304");
			CardPlayTestHelper.PlayFromHand(game, "CS2_025");
			Coins(game, 2);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			CardPlayTestHelper.Play(game, pupil);
			Assert.Equal(new[] { "CS2_025", "GAME_005", "GAME_005" }, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id));
			CardPlayTestHelper.Pick(game, 2);
			Assert.Equal("GAME_005", game.Player1.HandZone.Single().Card.Id);
		}

		[Fact]
		public void TidepoolPupil_WithTwoSpells_DoesNothing()
		{
			Game game = NewGame();
			IPlayable pupil = CardPlayTestHelper.Hand(game, "VAC_304");
			Coins(game, 2);
			CardPlayTestHelper.Play(game, pupil);
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void CardGrader_AfterASpellWhileHeld_DiscoversAndDrawsACardFromTheDeck()
		{
			Game game = NewGame();
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_172", "EX1_015");
			IPlayable grader = CardPlayTestHelper.Hand(game, "TOY_054");
			CardPlayTestHelper.Play(game, grader);
			Assert.Null(game.Player1.Choice);

			IPlayable second = CardPlayTestHelper.Hand(game, "TOY_054");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.Play(game, second);
			int linked = game.IdEntityDic[game.Player1.Choice.Choices[0]][GameTag.LINKED_ENTITY];
			IPlayable original = game.IdEntityDic[linked];
			Assert.Contains(original, deck);
			int drawn = game.Player1.NumCardsDrawnThisTurn;
			CardPlayTestHelper.Pick(game, 0);
			Assert.Same(original, game.Player1.HandZone.Single());
			Assert.Equal(drawn + 1, game.Player1.NumCardsDrawnThisTurn);
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void CommanderSivara_AddsTheFirstThreeSpellsBack()
		{
			Game game = NewGame();
			IPlayable sivara = CardPlayTestHelper.Hand(game, "TSC_087");
			CardPlayTestHelper.PlayFromHand(game, "CS2_025");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.PlayFromHand(game, "CS2_025");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Refill(game);
			CardPlayTestHelper.Play(game, sivara);
			Assert.Equal(new[] { "CS2_025", "CS2_025", "GAME_005" },
				game.Player1.HandZone.Select(p => p.Card.Id).OrderBy(x => x));
		}

		[Fact]
		public void MantleShaper_CostsLessForEachSpellCastWhileHeld()
		{
			Game game = NewGame();
			Coins(game, 1);
			IPlayable shaper = CardPlayTestHelper.Hand(game, "DEEP_004");
			int cost = shaper.Card.Cost;
			Assert.Equal(cost, shaper.Cost);
			Coins(game, 2);
			Assert.Equal(cost - 2, shaper.Cost);
		}

		[Fact]
		public void HeraldOfNature_AfterANatureSpell_BuffsOtherMinions()
		{
			Game game = NewGame(CardClass.DRUID);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable herald = CardPlayTestHelper.Hand(game, "TID_002");
			CardPlayTestHelper.PlayFromHand(game, "CS2_025");  // Arcane: no
			CardPlayTestHelper.Play(game, herald);
			Assert.Equal(yeti.Card.ATK, yeti.AttackDamage);

			IPlayable second = CardPlayTestHelper.Hand(game, "TID_002");
			CardPlayTestHelper.PlayFromHand(game, "CS2_007", game.Player1.Hero);  // Nature
			Refill(game);
			CardPlayTestHelper.Play(game, second);
			Assert.Equal(yeti.Card.ATK + 1, yeti.AttackDamage);
			Assert.Equal(yeti.Card.Health + 1, yeti.Health);
			Assert.Equal(((Minion)second).Card.ATK, ((Minion)second).AttackDamage);
			Assert.Equal(((Minion)herald).Card.ATK + 1, ((Minion)herald).AttackDamage);
		}

		[Fact]
		public void PrimordialOverseer_AfterANatureSpell_GainsAndDraws()
		{
			Game game = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120");
			IPlayable overseer = CardPlayTestHelper.Hand(game, "TIME_213");
			CardPlayTestHelper.PlayFromHand(game, "CS2_007", game.Player1.Hero);
			CardPlayTestHelper.Play(game, overseer);
			var minion = (Minion)overseer;
			Assert.Equal(minion.Card.ATK + 1, minion.AttackDamage);
			Assert.Equal(minion.Card.Health + 1, minion.Health);
			Assert.Single(game.Player1.HandZone);
		}

		// ================================================================ while holding: mana

		[Fact]
		public void FelwoodTreant_NotReady_GivesOneManaThisTurnOnly()
		{
			Game game = NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 5;
			IPlayable treant = CardPlayTestHelper.Hand(game, "CATA_131");
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");  // 2 mana spent while held
			CardPlayTestHelper.Play(game, treant);
			Assert.Equal(5, game.Player1.BaseMana);
			Assert.Equal(5 - 2 - treant.Card.Cost + 1, game.Player1.RemainingMana);
		}

		[Fact]
		public void FelwoodTreant_AfterFourManaWhileHeld_KeepsTheCrystal_ItsOwnCostNotCounted()
		{
			Game game = NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 8;
			IPlayable treant = CardPlayTestHelper.Hand(game, "CATA_131");
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			CardPlayTestHelper.Play(game, treant);
			Assert.Equal(9, game.Player1.BaseMana);
			Assert.Equal(9 - 4 - treant.Card.Cost, game.Player1.RemainingMana);

			IPlayable second = CardPlayTestHelper.Hand(game, "CATA_131");
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");  // 0 mana
			CardPlayTestHelper.Play(game, second);
			Assert.Equal(9, game.Player1.BaseMana);
		}

		[Fact]
		public void Broodwatcher_GivesWhelps_OrSummonsThemAfterEightMana()
		{
			Game game = NewGame(CardClass.DRUID);
			IPlayable first = CardPlayTestHelper.Hand(game, "CATA_132");
			CardPlayTestHelper.Play(game, first);
			Assert.Equal(new[] { "CATA_132t", "CATA_132t" }, game.Player1.HandZone.Select(p => p.Card.Id));
			CardPlayTestHelper.Clear(game.Player1.HandZone);

			IPlayable second = CardPlayTestHelper.Hand(game, "CATA_132");
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			Refill(game);
			CardPlayTestHelper.Play(game, second);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "CATA_132t" && m.HasTaunt));
		}

		[Fact]
		public void Merithra_FillsTheHandWithDragons_CostingOneAfterTwentyFiveMana()
		{
			Game game = NewGame(CardClass.DRUID);
			IPlayable first = CardPlayTestHelper.Hand(game, "CATA_140");
			CardPlayTestHelper.Play(game, first);
			Assert.Equal(game.Player1.HandZone.MaxSize, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.True(p.Card.IsRace(Race.DRAGON)));
			Assert.Contains(game.Player1.HandZone, p => p.Cost != 1);
			CardPlayTestHelper.Clear(game.Player1.HandZone);

			IPlayable second = CardPlayTestHelper.Hand(game, "CATA_140");
			for (int i = 0; i < 7; i++)
			{
				Refill(game);
				CardPlayTestHelper.PlayFromHand(game, "CS2_182");
				if (game.Player1.BoardZone.IsFull)
					FixtureGameBuilder.Kill(game, game.Player1.BoardZone[0]);
			}
			Refill(game);
			if (game.Player1.BoardZone.IsFull)
				FixtureGameBuilder.Kill(game, game.Player1.BoardZone[0]);
			Refill(game);
			Assert.Same(second, game.Player1.HandZone.Single());
			CardPlayTestHelper.Play(game, second);
			// : Tent Trasher's own Dragon discount applies after Merithra's SET(1).
			// DiscountFixture: any self-discounting Dragon costs less after SET(1); WW_825 Fye counts the
			// two Merithras summoned (-2), so it costs 0.
			// Prescient Slitherdrake sees the other Dragons Merithra put in hand.
			Assert.All(game.Player1.HandZone, p => Assert.Equal(
				p.Card.Id is "DMF_528" or "WW_825" or "END_033" ? 0 : 1, p.Cost));
		}

		// ================================================================ while holding: played cards

		[Fact]
		public void EbbAndFlow_GainsArmorOnlyIfAMinionWasPlayedWhileHeld()
		{
			Game game = NewGame(CardClass.DRUID);
			IPlayable first = CardPlayTestHelper.Hand(game, "TIME_702");
			CardPlayTestHelper.Play(game, first, game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(0, game.Player1.Hero.Armor);

			IPlayable second = CardPlayTestHelper.Hand(game, "TIME_702");
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			CardPlayTestHelper.Play(game, second, game.Player2.Hero);
			Assert.Equal(5, game.Player1.Hero.Armor);
		}

		[Fact]
		public void Predation_CostsZeroAfterANagaWhileHeld()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			IPlayable predation = CardPlayTestHelper.Hand(game, "TSC_058");
			Assert.Equal(predation.Card.Cost, predation.Cost);
			CardPlayTestHelper.PlayFromHand(game, "TSC_938");
			Assert.Equal(0, predation.Cost);
			CardPlayTestHelper.Play(game, predation, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void GiftsOfAzshara_DrawsTwiceAfterANagaWhileHeld()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_182", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "TSC_948");
			Assert.Single(game.Player1.HandZone);
			CardPlayTestHelper.Clear(game.Player1.HandZone);

			IPlayable gifts = CardPlayTestHelper.Hand(game, "TSC_948");
			CardPlayTestHelper.PlayFromHand(game, "TSC_938");
			CardPlayTestHelper.Play(game, gifts);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void OasisOutlaws_DiscoversANaga_DiscountedAfterANagaWhileHeld()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "WW_404");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.True(c.IsRace(Race.NAGA)));
			IPlayable plain = CardPlayTestHelper.Pick(game, 0);
			Assert.Equal(plain.Card.Cost, plain.Cost);
			CardPlayTestHelper.Clear(game.Player1.HandZone);

			IPlayable outlaws = CardPlayTestHelper.Hand(game, "WW_404");
			CardPlayTestHelper.PlayFromHand(game, "TSC_938");
			CardPlayTestHelper.Play(game, outlaws);
			IPlayable discounted = CardPlayTestHelper.Pick(game, 0);
			Assert.Equal(System.Math.Max(0, discounted.Card.Cost - 1), discounted.Cost);
		}

		[Fact]
		public void TricksOfTheTrade_DealsThreeAfterAStealthedMinionAttackedWhileHeld()
		{
			Game game = NewGame(CardClass.ROGUE);
			IPlayable tricks = CardPlayTestHelper.Hand(game, "CAP_006");
			Minion worgen = CardPlayTestHelper.Board(game.Player1, "EX1_010");
			CardPlayTestHelper.PlayFromHand(game, "CAP_006", game.Player2.Hero);
			Assert.Equal(29, game.Player2.Hero.Health);

			CardPlayTestHelper.Attack(game, worgen, game.Player2.Hero);
			Assert.False(worgen.HasStealth);
			CardPlayTestHelper.Play(game, tricks, game.Player2.Hero);
			Assert.Equal(29 - 2 - 3, game.Player2.Hero.Health);
		}

		// ================================================================ spell history

		[Fact]
		public void GalacticProjectionOrb_RecastsOneSpellOfEachCost_AtEnemies()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);  // 4: Fireball 6
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");                     // 0
			int health = game.Player2.Hero.Health;
			CardPlayTestHelper.PlayFromHand(game, "TOY_378");
			Assert.Equal(health - 6, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void GreySageParrot_RepeatsTheLastSpellCostingSixOrMore()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "VAN_CS2_032");  // Flamestrike: 4 damage to enemy minions
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Minion yeti = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "DED_515");
			Assert.Equal(yeti.Card.Health - 4, yeti.Health);
		}

		[Fact]
		public void MistahVistah_InThreeTurns_RecastsTheSpellsCastSince()
		{
			Game game = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);  // before: not recast
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "VAC_519");
			CardPlayTestHelper.PlayFromHand(game, "CS2_025");  // Arcane Explosion
			Minion yeti = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(yeti.Card.Health, yeti.Health);
			int health = game.Player2.Hero.Health;
			CardPlayTestHelper.PassRound(game);  // the third own turn start
			Assert.Equal(yeti.Card.Health - 1, yeti.Health);
			Assert.Equal(health, game.Player2.Hero.Health);
			Assert.DoesNotContain(game.Player1.AppliedEnchantments ?? new List<Enchantment>(),
				e => e.Card.Id == "VAC_519t3");
		}

		[Fact]
		public void MeddlesomeServant_DrawsTwoAfterFiveSpellsThisGame()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_182", "CS2_120");
			Coins(game, 4);
			CardPlayTestHelper.PlayFromHand(game, "YOG_518");
			Assert.Empty(game.Player1.HandZone);
			Coins(game, 1);
			CardPlayTestHelper.PlayFromHand(game, "YOG_518");
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		// ================================================================ SI:7 and summons this game

		[Fact]
		public void Si7Assassin_CostsLessPerSi7Card_AndComboDestroysAnEnemyMinion()
		{
			Game game = NewGame(CardClass.ROGUE);
			IPlayable assassin = CardPlayTestHelper.Hand(game, "SW_417");
			int cost = assassin.Card.Cost;
			CardPlayTestHelper.PlayFromHand(game, "EX1_134");
			CardPlayTestHelper.PlayFromHand(game, "CAP_003");
			Assert.Equal(cost - 2, assassin.Cost);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Refill(game);
			CardPlayTestHelper.Play(game, assassin, yeti);
			Assert.True(yeti.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
		}

		[Fact]
		public void Si7Smuggler_SummonsAMinionCostingOnePlusOtherSi7Cards()
		{
			Game game = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "ONY_030");
			Assert.Equal(1, game.Player1.BoardZone.Single(m => m.Card.Id != "ONY_030").Card.Cost);
			CardPlayTestHelper.PlayFromHand(game, "SW_413");
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "ONY_030");
			Minion summoned = game.Player1.BoardZone.Last();
			Assert.Equal(3, summoned.Card.Cost);  // the first Smuggler and the Operative
		}

		[Fact]
		public void Si7Informant_GainsPerOtherSi7Card()
		{
			Game game = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "SW_418");
			CardPlayTestHelper.PlayFromHand(game, "EX1_134");
			Refill(game);
			var informant = (Minion)CardPlayTestHelper.PlayFromHand(game, "SW_411");
			Assert.Equal(informant.Card.ATK + 2, informant.AttackDamage);
			Assert.Equal(informant.Card.Health + 2, informant.Health);
		}

		[Fact]
		public void Si7Supplier_DrawsAfterAttacking()
		{
			Game game = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			Minion supplier = CardPlayTestHelper.Board(game.Player1, "CAP_003");
			Assert.True(supplier.HasStealth);
			CardPlayTestHelper.Attack(game, supplier, game.Player2.Hero);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void Si7Operative_GainsStealthAfterAttackingAMinion_NotAHero()
		{
			Game game = NewGame(CardClass.ROGUE);
			Minion operative = CardPlayTestHelper.Board(game.Player1, "SW_413");
			Minion croc = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			CardPlayTestHelper.Attack(game, operative, croc);  // Rush: a minion on the first turn
			Assert.True(operative.HasStealth);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, operative, game.Player2.Hero);
			Assert.False(operative.HasStealth);
		}

		[Fact]
		public void Si7Skulker_TheNextCardDrawnCostsOneLess()
		{
			Game game = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_182", "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "SW_418");
			CardPlayTestHelper.PassRound(game);
			IPlayable drawn = game.Player1.HandZone.Single();
			Assert.Equal(drawn.Card.Cost - 1, drawn.Cost);
			CardPlayTestHelper.PassRound(game);
			IPlayable next = game.Player1.HandZone.Last();
			Assert.Equal(next.Card.Cost, next.Cost);
		}

		[Fact]
		public void Cultivation_CostsLessPerTreantSummoned_AndBuffs()
		{
			Game game = NewGame(CardClass.DRUID);
			IPlayable cultivation = CardPlayTestHelper.Hand(game, "TTN_954");
			int cost = cultivation.Card.Cost;
			CardPlayTestHelper.PlayFromHand(game, "EX1_571");
			Assert.Equal(cost - 3, cultivation.Cost);
			Refill(game);
			CardPlayTestHelper.Play(game, cultivation);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(m.Card.ATK + 2, m.AttackDamage));
		}

		[Fact]
		public void Gigantotem_CostsLessPerTotemSummoned()
		{
			Game game = NewGame(CardClass.SHAMAN);
			IPlayable totem = CardPlayTestHelper.Hand(game, "REV_838");
			int cost = totem.Card.Cost;
			CardPlayTestHelper.PlayFromHand(game, "EX1_565");
			CardPlayTestHelper.PlayFromHand(game, "EX1_565");
			Assert.Equal(cost - 2, totem.Cost);
		}

		[Fact]
		public void Fye_CostsLessPerDragonSummoned()
		{
			Game game = NewGame(CardClass.DRUID);
			IPlayable fye = CardPlayTestHelper.Hand(game, "WW_825");
			int cost = fye.Card.Cost;
			CardPlayTestHelper.PlayFromHand(game, "NEW1_023");
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			Assert.Equal(cost - 1, fye.Cost);
		}

		// ================================================================ Battlecry memory

		[Fact]
		public void BrilliantMacaw_RepeatsTheLastBattlecry_FromASetasideCopy()
		{
			Game game = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_182", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "EX1_015");  // Novice Engineer: draw
			Assert.Single(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, "DED_509");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Contains(game.Player1.SetasideZone, p => p.Card.Id == "EX1_015");
		}

		[Fact]
		public void BrilliantMacaw_WithoutAnEarlierBattlecry_DoesNothing()
		{
			Game game = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "DED_509");
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void BrilliantMacaw_AfterAMacaw_RepeatsTheBattlecryBeforeIt()
		{
			Game game = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_182", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "EX1_015");
			CardPlayTestHelper.PlayFromHand(game, "DED_509");
			CardPlayTestHelper.PlayFromHand(game, "DED_509");
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void BolnerHammerbeak_AfterABattlecryMinion_RepeatsTheFirstBattlecryOfTheTurn()
		{
			Game game = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_182", "CS2_120", "CS2_182");
			CardPlayTestHelper.Board(game.Player1, "SW_115");
			CardPlayTestHelper.PlayFromHand(game, "EX1_015");  // draw + repeated draw
			Assert.Equal(2, game.Player1.HandZone.Count);
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");  // no Battlecry: no repeat
			Assert.Equal(2, game.Player1.HandZone.Count);
			CardPlayTestHelper.PlayFromHand(game, "CS2_189", game.Player2.Hero);  // its own ping, then the first (a draw)
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(29, game.Player2.Hero.Health);
		}

		// ================================================================ didn't start in the deck

		[Fact]
		public void Steamcleaner_DestroysDeckCardsThatDidNotStartThere_InBothDecks()
		{
			Game game = NewGame();
			int mine = game.Player1.DeckZone.Count, theirs = game.Player2.DeckZone.Count;
			IPlayable added = SabberStoneCore.Model.Entities.Entity.FromCard(game.Player1, Cards.FromId("CS2_182"));
			game.Player1.DeckZone.Add(added);
			IPlayable given = SabberStoneCore.Model.Entities.Entity.FromCard(game.Player2, Cards.FromId("CS2_120"));
			game.Player2.DeckZone.Add(given);
			CardPlayTestHelper.PlayFromHand(game, "CORE_REV_946");
			Assert.Equal(mine, game.Player1.DeckZone.Count);
			Assert.Equal(theirs, game.Player2.DeckZone.Count);
			Assert.Contains(added, game.Player1.GraveyardZone);
			Assert.Contains(given, game.Player2.GraveyardZone);
		}

		[Fact]
		public void PandarenImporter_DiscoversClassSpellsNotInTheStartingDeck()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "SW_065");
			Card[] options = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, options.Length);
			HashSet<string> started = new HashSet<string>(game.Player1.StartingDeckIds.Select(id => game.IdEntityDic[id].Card.Id));
			Assert.All(options, c => Assert.True(c.Type == CardType.SPELL && !started.Contains(c.Id)));
		}

		[Fact]
		public void StoryOfTheWaygate_DiscountsOnlyCardsThatDidNotStartInTheDeck()
		{
			Game game = NewGame();
			IPlayable created = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable fromDeck = game.Player1.DeckZone.TopCard;
			SabberStoneCore.Actions.Generic.Draw(game.Player1, fromDeck);
			CardPlayTestHelper.PlayFromHand(game, "TLC_364");
			Assert.Equal(created.Card.Cost - 1, created.Cost);
			Assert.Equal(fromDeck.Card.Cost, fromDeck.Cost);
		}

		[Fact]
		public void SharpEyedSeeker_DrawsACardThatDidNotStartInTheDeck()
		{
			Game game = NewGame();
			IPlayable added = SabberStoneCore.Model.Entities.Entity.FromCard(game.Player1, Cards.FromId("CS2_182"));
			game.Player1.DeckZone.Add(added, 0);
			CardPlayTestHelper.PlayFromHand(game, "TTN_712");
			Assert.Same(added, game.Player1.HandZone.Single());
			CardPlayTestHelper.PlayFromHand(game, "TTN_712");
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void Dreamwarden_DrawsTheCardAndGains_OnlyIfThereIsOne()
		{
			Game game = NewGame(CardClass.PALADIN);
			var plain = (Minion)CardPlayTestHelper.PlayFromHand(game, "EDR_256");
			Assert.Equal(plain.Card.ATK, plain.AttackDamage);
			IPlayable added = SabberStoneCore.Model.Entities.Entity.FromCard(game.Player1, Cards.FromId("CS2_182"));
			game.Player1.DeckZone.Add(added, 0);
			Refill(game);
			var warden = (Minion)CardPlayTestHelper.PlayFromHand(game, "EDR_256");
			Assert.Same(added, game.Player1.HandZone.Single());
			Assert.Equal(warden.Card.ATK + 2, warden.AttackDamage);
		}

		[Fact]
		public void SmuggledShovel_Deathrattle_DrawsASpellThatDidNotStartInTheDeck()
		{
			Game game = NewGame(CardClass.HUNTER);
			IPlayable minion = SabberStoneCore.Model.Entities.Entity.FromCard(game.Player1, Cards.FromId("CS2_182"));
			game.Player1.DeckZone.Add(minion, 0);
			IPlayable spell = SabberStoneCore.Model.Entities.Entity.FromCard(game.Player1, Cards.FromId("CS2_029"));
			game.Player1.DeckZone.Add(spell, 0);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_380");
			Weapon shovel = game.Player1.Hero.Weapon;
			Assert.Equal("JAIL_380", shovel.Card.Id);
			for (int i = 0; i < shovel.Card[GameTag.DURABILITY]; i++)
			{
				CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
				if (game.Player1.Hero.Weapon == null)
					break;
				CardPlayTestHelper.PassRound(game);
				CardPlayTestHelper.Clear(game.Player1.HandZone);
			}
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Contains(spell, game.Player1.HandZone);
			Assert.Contains(minion, game.Player1.DeckZone);
		}

		// ================================================================ clone

		[Fact]
		public void Counters_SurviveTheClone()
		{
			Game game = NewGame(CardClass.WARLOCK);
			IPlayable horror = CardPlayTestHelper.Hand(game, "TTN_462");
			IPlayable maiden = CardPlayTestHelper.Hand(game, "TSC_212");
			CardPlayTestHelper.UseHeroPower(game);
			Coins(game, 2);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(horror.Cost, clone.IdEntityDic[horror.Id].Cost);
			Assert.Equal(game.Hash(), clone.Hash());

			int held = game.Player1.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(clone, "GAME_005");
			CardPlayTestHelper.Deck(clone.Player1, "CS2_182", "CS2_120", "CS2_182");
			CardPlayTestHelper.Play(clone, clone.IdEntityDic[maiden.Id]);
			Assert.Equal(held - 1 + 3, clone.Player1.HandZone.Count);
			Assert.Equal(held, game.Player1.HandZone.Count);
			Assert.Equal(0, game.Player1.HandZone.Count(p => p.Card.Id == "CS2_182"));
		}
	}
}
