// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class IslandVacationTest
	{
		[Fact]
		public void TTN_466_Minotauren_GainsArmorEqualToCombatDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			game.Player1.BaseMana = 20;
			Minion minotaur = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_466");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			target.AttackDamage = 0;
			target.BaseHealth = 20;
			target.Health = 20;

			CardPlayTestHelper.Attack(game, minotaur, target);

			Assert.Equal(5, game.Player1.Hero.Armor);
		}

		[Fact]
		public void TTN_727_ThorignirDrake_SendsTwoWhelpsBeforeTheDrake()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			game.Player1.BaseMana = 20;
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			target.AttackDamage = 0;
			target.BaseHealth = 30;
			target.Health = 30;
			Minion drake = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_727");

			CardPlayTestHelper.Attack(game, drake, target);

			Assert.Equal(12, target.Damage);
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "TTN_727t"));
		}

		[Fact]
		public void TTN_733_RelentlessWorg_RestoresAfterKillingItsTarget()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			game.Player1.BaseMana = 20;
			Minion worg = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_733");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			target.AttackDamage = 0;
			target.BaseHealth = 1;
			target.Health = 1;
			worg.Damage = 2;

			CardPlayTestHelper.Attack(game, worg, target);

			Assert.Equal(worg.Card.Health, worg.Health);
			Assert.Contains(target, game.Player2.GraveyardZone);
		}

		[Fact]
		public void TTN_835_Thorim_UnlocksPreviousOverloadAndDrawsThatMany()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_168", "CS2_168", "CS2_168");

			CardPlayTestHelper.PlayFromHand(game, "EX1_238", game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			int deckBeforeThorim = game.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "TTN_835");

			Assert.Equal(0, game.Player1.OverloadLocked);
			Assert.Equal(deckBeforeThorim - 1, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void TTN_843_EredarDeceptor_SummonsADemonForEachDrawnCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_168", "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "TTN_843");

			CardPlayTestHelper.PlayFromHand(game, "CS2_023");

			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "TTN_843t1"));
			Assert.All(game.Player1.BoardZone.Where(m => m.Card.Id == "TTN_843t1"), m => Assert.True(m.IsRush));
		}

		[Fact]
		public void TTN_900_StoneheartKing_BuffsEachLaterEarthenByEarlierSummons()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			game.Player1.BaseMana = 20;
			Minion firstKing = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_900");
			FixtureGameBuilder.Kill(game, firstKing);
			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "TTN_900t");

			Minion secondKing = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_900");
			FixtureGameBuilder.Kill(game, secondKing);

			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "TTN_900t" && m.AttackDamage == 4 && m.Health == 4);
		}

		[Fact]
		public void TTN_900_StoneheartKing_CountsCopiedEarthensAsSummoned()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 20;

			Minion firstKing = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_900");
			FixtureGameBuilder.Kill(game, firstKing);
			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "TTN_900t");

			CardPlayTestHelper.PlayFromHand(game, "TTN_940", chooseOne: 1);

			Minion[] copiedEarthens = game.Player1.BoardZone.Where(m => m.Card.Id == "TTN_900t").ToArray();
			Assert.Equal(2, copiedEarthens.Length);
			Assert.Contains(copiedEarthens, m => m.AttackDamage == 4 && m.Health == 4);

			Minion secondKing = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_900");
			FixtureGameBuilder.Kill(game, secondKing);

			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "TTN_900t" && m.AttackDamage == 6 && m.Health == 6);
		}

		[Fact]
		public void TTN_907_AstralSerpent_DrawsTwoAtEndOfATurnItDidNotAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "TTN_907");
			int deckBeforeEnd = game.Player1.DeckZone.Count;

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(deckBeforeEnd - 2, game.Player1.DeckZone.Count);
			Assert.Equal(2, game.Player1.HandZone.Count(p => p.Card.Id == "CS2_168"));
		}

		[Fact]
		public void TTN_940_Freya_SummonsCopiesOfOtherFriendlyMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Board(game.Player1, "CS2_168");
			CardPlayTestHelper.Board(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "TTN_940", chooseOne: 1);

			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "CS2_168"));
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "CS2_182"));
		}

		[Fact]
		public void TTN_940_Freya_DuplicatesTheWholeHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Hand(game, "CS2_168");
			CardPlayTestHelper.Hand(game, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "TTN_940", chooseOne: 2);

			Assert.Equal(2, game.Player1.HandZone.Count(p => p.Card.Id == "CS2_168"));
			Assert.Equal(2, game.Player1.HandZone.Count(p => p.Card.Id == "CS2_182"));
		}

		[Fact]
		public void VAC_301_RazzleDazzler_SummonsOneFiveCostMinionPerSchool()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);

			CardPlayTestHelper.PlayFromHand(game, "VAC_301");

			Minion[] summoned = game.Player1.BoardZone.Where(m => m.Card.Cost == 5).ToArray();
			Assert.Equal(3, summoned.Length);
			Assert.All(summoned, m => Assert.Equal(5, m.Card.Cost));
		}

		[Fact]
		public void VAC_308_SirenSong_AddsTwoUncastSchoolSpells()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);

			CardPlayTestHelper.PlayFromHand(game, "VAC_308");

			IPlayable[] spells = game.Player1.HandZone.Where(p => p.Card.Type == CardType.SPELL).ToArray();
			Assert.Equal(2, spells.Length);
			Assert.All(spells, spell => Assert.True(spell.Card[GameTag.SPELL_SCHOOL] != 0));
		}

		[Fact]
		public void VAC_329_NaturalTalent_AddsARandomNagaAndSpellAtTwoLessCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 20;

			CardPlayTestHelper.PlayFromHand(game, "VAC_329");

			IPlayable[] added = game.Player1.HandZone.ToArray();
			Assert.Equal(2, added.Length);
			Assert.Contains(added, p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.NAGA));
			Assert.Contains(added, p => p.Card.Type == CardType.SPELL);
			Assert.All(added, p => Assert.Equal(System.Math.Max(0, p.Card.Cost - 2), p.Cost));
		}

		[Fact]
		public void VAC_416_DeathRoll_DestroysTheTargetAndDealsItsAttackAsSplitDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			game.Player1.BaseMana = 20;
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			target.BaseHealth = 1;
			target.Health = 1;
			target.AttackDamage = 5;
			Minion other = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			other.BaseHealth = 20;
			other.Health = 20;
			int heroHealth = game.Player2.Hero.Health;

			CardPlayTestHelper.PlayFromHand(game, "VAC_416", target);

			Assert.Contains(target, game.Player2.GraveyardZone);
			Assert.Equal(5, game.Player2.Hero.Damage - (30 - heroHealth) + other.Damage);
		}

		[Fact]
		public void VAC_423_TwilightMedium_SetsTheTopDeckCardToZeroCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Deck(game.Player1, "CS2_168");

			CardPlayTestHelper.PlayFromHand(game, "VAC_423");

			Assert.Equal(0, game.Player1.DeckZone.TopCard.Cost);
		}

		[Fact]
		public void VAC_441_PackageDealer_DoesNotDrawWhenTheCoinFlipFails()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, seed: 251956);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "VAC_441");

			int deckBefore = game.Player1.DeckZone.Count;
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "EX1_154b", target);

			Assert.Equal(1, deckBefore - game.Player1.DeckZone.Count);
		}

		[Fact]
		public void VAC_441_PackageDealer_DrawsTheAdditionalCardWhenTheCoinFlipSucceeds()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, seed: 251953);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "VAC_441");

			int deckBefore = game.Player1.DeckZone.Count;
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "EX1_154b", target);

			Assert.Equal(2, deckBefore - game.Player1.DeckZone.Count);
		}

		[Fact]
		public void VAC_446_AFKay_BuffsOtherMinionsThatDidNotAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 20;
			Minion afk = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_446");
			Minion other = CardPlayTestHelper.Board(game.Player1, "CS2_168");
			int attack = other.AttackDamage;
			int health = other.Health;

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(attack + 2, other.AttackDamage);
			Assert.Equal(health + 2, other.Health);
			Assert.Equal(0, afk.NumAttacksThisTurn);
		}

		[Fact]
		public void VAC_521_BumblingBellhop_SummonsACopyWhenHoldingAnExpensiveSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Hand(game, "CS2_032");

			CardPlayTestHelper.PlayFromHand(game, "VAC_521");

			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "VAC_521"));
		}

		[Fact]
		public void VAC_525_Ryecleaver_GivesBreadOnBattlecryAndDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.PlayFromHand(game, "VAC_525");
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "VAC_525t1");

			game.Player1.Hero.Weapon.Durability = 1;
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "VAC_525t1");
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "VAC_525t2");
		}

		[Fact]
		public void VAC_917_Grillmaster_DrawsLowestOnPlayAndHighestOnDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_168");
			Minion grillmaster = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_917");

			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_168");
			FixtureGameBuilder.Kill(game, grillmaster);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_182");
		}

		[Fact]
		public void VAC_920_ServiceAce_ReducesTheHighestCostCardAfterGainingAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			game.Player1.BaseMana = 20;
			Minion ace = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_920");
			IPlayable expensive = CardPlayTestHelper.Hand(game, "CS2_003");
			int before = expensive.Cost;

			CardPlayTestHelper.PlayFromHand(game, "CS2_087", ace);

			Assert.Equal(before - 1, expensive.Cost);
		}

		[Fact]
		public void VAC_924_WeaponsAttendant_EquipsAWeaponFromDeckWhenAnotherPirateIsControlled()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Board(game.Player1, "VAC_521");
			CardPlayTestHelper.Deck(game.Player1, "CS2_082");

			CardPlayTestHelper.PlayFromHand(game, "VAC_924");

			Assert.NotNull(game.Player1.Hero.Weapon);
			Assert.Equal("CS2_082", game.Player1.Hero.Weapon.Card.Id);
			Assert.Empty(game.Player1.DeckZone);
		}

		[Fact]
		public void VAC_941_AnnounceDarkness_ReplacesNonWarlockCardsAndHeroPower()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 20;
			IPlayable existingWarlock = CardPlayTestHelper.Hand(game, "CS2_065");
			int existingWarlockCost = existingWarlock.Cost;
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_182", "CS2_065");

			CardPlayTestHelper.PlayFromHand(game, "VAC_941");

			IPlayable[] handAndDeck = game.Player1.HandZone.Cast<IPlayable>()
				.Concat(game.Player1.DeckZone.Cast<IPlayable>()).ToArray();
			Assert.Equal(6, handAndDeck.Length);
			Assert.All(handAndDeck, card => Assert.True(Cards.IsClassCard(card.Card, CardClass.WARLOCK)));
			Assert.Contains(existingWarlock, handAndDeck);
			Assert.Equal(existingWarlockCost, existingWarlock.Cost);
			Assert.Contains(handAndDeck, card => card.Card.Id == "CS2_065" && card.Cost == existingWarlockCost);
			Assert.Equal("CS2_056", game.Player1.Hero.HeroPower.Card.Id);
			Assert.All(handAndDeck.Where(card => card != existingWarlock && card.Card.Id != "CS2_065"),
				card => Assert.Equal(System.Math.Max(0, card.Card.Cost - 1), card.Cost));
		}
	}
}
