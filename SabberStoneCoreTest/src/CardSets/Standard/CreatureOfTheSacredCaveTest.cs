// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Tests the card effects through legal game actions.</summary>
	public class CreatureOfTheSacredCaveTest
	{
		[Fact]
		public void CreatureOfTheSacredCave_RecastsTheHolySpellAtItselfAtEndOfTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion creature = FixtureGameBuilder.PlayMinion(game, "TLC_430");
			CardPlayTestHelper.PlayFromHand(game, "CS1_130", creature);
			Assert.Equal(3, creature.Damage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(6, creature.Damage);
		}

		[Fact]
		public void CreatureOfTheSacredCave_TracksHolySpellAutoCastFromNightshadeBud()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, "TLC_430");
			game.Player1.UsedMana = 0;
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Deck(game.Player1, "CS1_112");
			CardPlayTestHelper.PlayFromHand(game, "REV_311", chooseOne: 1);
			CardPlayTestHelper.Pick(game);
			Assert.Equal(2, enemy.Damage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, enemy.Damage);
		}

		[Fact]
		public void ThreshridersBlessing_BuffsAndAddsDeathrattleSummon()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TLC_477", target);
			Assert.Equal(8, target.AttackDamage);
			Assert.Equal(9, target.Health);
			FixtureGameBuilder.Kill(game, target);
			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(4, summoned.Card.Cost);
		}

		[Fact]
		public void Vyranoth_WithLowStartingMinionCostDoesNotBuffTheDeck()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST,
				Enumerable.Repeat(Cards.FromId(BoardAndWeaponFixture.Yeti), 10).ToList());
			IPlayable deckMinion = game.Player1.DeckZone.First(p => p.Card.Id == BoardAndWeaponFixture.Yeti);
			int attack = deckMinion[GameTag.ATK];
			int health = deckMinion[GameTag.HEALTH];
			FixtureGameBuilder.PlayMinion(game, "CATA_213");
			Assert.Equal(attack, deckMinion[GameTag.ATK]);
			Assert.Equal(health, deckMinion[GameTag.HEALTH]);
		}

		[Fact]
		public void Vyranoth_WithExactlyOneHundredStartingMinionCostSplitsExactlyOneHundredStats()
		{
			var deck = Enumerable.Repeat(Cards.FromId(BoardAndWeaponFixture.Yeti), 25)
				.Concat(Enumerable.Repeat(Cards.FromId(BoardAndWeaponFixture.Frostbolt), 5)).ToList();
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST, deck);
			int attackBefore = game.Player1.DeckZone.Where(p => p.Card.Type == CardType.MINION)
				.Sum(p => p[GameTag.ATK]);
			int healthBefore = game.Player1.DeckZone.Where(p => p.Card.Type == CardType.MINION)
				.Sum(p => p[GameTag.HEALTH]);
			FixtureGameBuilder.PlayMinion(game, "CATA_213");
			int attackAfter = game.Player1.DeckZone.Where(p => p.Card.Type == CardType.MINION)
				.Sum(p => p[GameTag.ATK]);
			int healthAfter = game.Player1.DeckZone.Where(p => p.Card.Type == CardType.MINION)
				.Sum(p => p[GameTag.HEALTH]);
			Assert.Equal(100, (attackAfter - attackBefore) + (healthAfter - healthBefore));
		}

		[Fact]
		public void Vyranoth_StartingMinionCostSurvivesDeckTransformAndClone()
		{
			var deck = Enumerable.Repeat(Cards.FromId(BoardAndWeaponFixture.Yeti), 25)
				.Concat(Enumerable.Repeat(Cards.FromId(BoardAndWeaponFixture.Frostbolt), 5)).ToList();
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST, deck);
			Assert.Equal(100, game.Player1.StartingMinionCost);
			CardPlayTestHelper.PlayFromHand(game, "DRG_062");
			Assert.Equal(100, game.Player1.StartingMinionCost);
			Game clone = game.Clone();
			Assert.Equal(100, clone.Player1.StartingMinionCost);
			Assert.Equal(game.Hash(), clone.Hash());
		}

		[Fact]
		public void Schism_ShatterBuffsAndSummonsACopy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_306", target);
			Assert.Equal(6, target.AttackDamage);
			Assert.Equal(8, target.Health);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, BoardAndWeaponFixture.Yeti));
		}

		[Fact]
		public void Chromatus_SummonsFourHeadsAndStartsWithAllFourKeywords()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion chromatus = FixtureGameBuilder.PlayMinion(game, "CATA_432");
			Assert.Equal(5, game.Player1.BoardZone.Count);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "CATA_432t1");
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "CATA_432t2");
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "CATA_432t3");
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "CATA_432t4");
			Assert.True(chromatus.HasTaunt);
			Assert.True(chromatus.HasDivineShield);
			Assert.True(chromatus.HasLifeSteal);
		}

		[Fact]
		public void Chromatus_HeadDeathrattlesRemoveOnlyTheirKeyword()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion first = FixtureGameBuilder.PlayMinion(game, "CATA_432");
			foreach (string id in new[] { "CATA_432t1", "CATA_432t2" })
				FixtureGameBuilder.Kill(game, Assert.Single(game.Player1.BoardZone, m => m.Card.Id == id));
			game.Player1.UsedMana = 0;
			Minion elusive = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CATA_432t3");
			Minion elemental = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_042", elusive);
			FixtureGameBuilder.Kill(game, elemental);
			Minion firstHead = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CATA_432t4");
			game.Player1.UsedMana = 0;
			Minion second = FixtureGameBuilder.PlayMinion(game, "CATA_432");
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Minion secondHead = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CATA_432t1");
			FixtureGameBuilder.Kill(game, firstHead);
			Assert.False(first.HasDivineShield);
			Assert.True(second.HasDivineShield);
			Assert.True(second.HasTaunt);
			bool firstTauntBeforeSecondHeadDeath = first.HasTaunt;
			Assert.False(firstTauntBeforeSecondHeadDeath);
			FixtureGameBuilder.Kill(game, secondHead);
			Assert.False(second.HasTaunt);
			Assert.Equal(firstTauntBeforeSecondHeadDeath, first.HasTaunt);
		}

		[Fact]
		public void RitualOfSubjugation_WhenColossalFillsBoard_SummonsOnlyAvailableHeads()
		{
			// The full native Legendary pool determines this roll. Chromatus must leave
			// only three free slots for its Colossal heads.
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 265956);
			CardPlayTestHelper.PlayFromHand(game, "BE_085");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "BE_085t"));

			FixtureGameBuilder.PlayMinion(game, "BE_090");
			CardPlayTestHelper.Pick(game, 1); // Ritual of Subjugation
			int lastId = game.IdEntityDic.Values.OfType<IPlayable>().Max(p => p.Id);
			game.SetRandomSeed(8809);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);

			Minion summoned = Assert.Single(game.Player1.BoardZone, m =>
				m.Id > lastId && m.Card.Id == "CATA_432");
			Assert.Equal(Rarity.LEGENDARY, summoned.Card.Rarity);
			foreach (string headId in new[] { "CATA_432t1", "CATA_432t2", "CATA_432t3" })
				Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == headId);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CATA_432" && p.Cost == 1);
		}

		[Fact]
		public void ChowDown_SummonsFiveHungryDrakesWithoutCorpses()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(game, "CATA_465");
			Assert.Equal(5, CardPlayTestHelper.Count(game.Player1.BoardZone, "CATA_465t"));
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal(5, m.AttackDamage);
				Assert.Equal(4, m.Health);
				Assert.Equal(0, m[GameTag.RUSH]);
			});
		}

		[Fact]
		public void BronzeRedeemer_AtEndOfTurnSummonsAnEqualStatDragon()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "CATA_478");
			CardPlayTestHelper.EndTurn(game);
			Minion dragon = Assert.Single(game.Player1.BoardZone, m => m.Card.Id != "CATA_478");
			Assert.True(dragon.Card.IsRace(Race.DRAGON));
			Assert.Equal(3, dragon.AttackDamage);
			Assert.Equal(3, dragon.Health);
		}

		[Fact]
		public void SheepMask_SetsStatsAndAddsAnAreaDeathrattle()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion other = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "DINO_429", target);
			Assert.Equal(1, target.AttackDamage);
			Assert.Equal(1, target.Health);
			FixtureGameBuilder.Kill(game, target);
			Assert.Equal(2, other.Damage);
			Assert.Equal(2, friendly.Damage);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void GoldpetalDrake_BattlecryImbuesAndDeathrattleImbuesAgain()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "EDR_451");
			Assert.Equal(1, game.Player1[GameTag.IMBUE_COUNT]);
			Minion drake = game.Player1.BoardZone.Single();
			FixtureGameBuilder.Kill(game, drake);
			Assert.Equal(2, game.Player1[GameTag.IMBUE_COUNT]);
		}

		[Fact]
		public void SleepParalysis_ChooseOneSummonsTwoTauntDemonsThatCannotAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(game, "EDR_490", chooseOne: 1);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal(3, m.Card.Cost);
				Assert.Equal(6, m.Health);
				Assert.True(m.HasTaunt);
				Assert.True(m.IsExhausted);
			});

			CardPlayTestHelper.PassRound(game);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.True(m.CantAttack);
				Assert.DoesNotContain(game.CurrentPlayer.Options(), option =>
					option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(option.Source, m));
			});
		}

		[Fact]
		public void Eventuality_DealsTwoAndImbuesTheHeroPower()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "END_000", game.Player2.Hero);
			Assert.Equal(2, game.Player2.Hero.Damage);
			Assert.Equal(1, game.Player1[GameTag.IMBUE_COUNT]);
		}

		[Fact]
		public void SmokeBomb_OffersOnlyComboBattlecryOrStealthMinionsWithDarkGift()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "FIR_920");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.NotEmpty(choices);
			Assert.All(choices, c => Assert.Equal(CardType.MINION, c.Type));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(1, picked[GameTag.HAS_DARK_GIFT]);
		}

		[Theory]
		[InlineData(false, 5)]
		[InlineData(true, 9)]
		public void FlamesOfTheFirelord_AppliesSpellDamageToFourOrEight(bool holdingEightCostCard, int expectedDamage)
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "CS2_142");
			if (holdingEightCostCard) CardPlayTestHelper.Hand(game, "CATA_432");
			CardPlayTestHelper.PlayFromHand(game, "FIR_923");
			Assert.Equal(expectedDamage, enemy.Damage);
		}

		[Fact]
		public void EmberscarredWhelp_DiscoversAFiveCostCardAndGainsNextTurnMana()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 7;
			game.Player1.UsedMana = 0;
			game.Player1.TemporaryMana = 0;
			FixtureGameBuilder.PlayMinion(game, "FIR_927");
			Assert.NotEmpty(CardPlayTestHelper.ChoiceCards(game));
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.Equal(5, c.Cost));
			CardPlayTestHelper.Pick(game);
			FixtureGameBuilder.Kill(game, game.Player1.BoardZone.Single(m => m.Card.Id == "FIR_927"));
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(8, game.Player1.BaseMana);
			Assert.Equal(1, game.Player1.TemporaryMana);
			Assert.Equal(9, game.Player1.RemainingMana);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(9, game.Player1.BaseMana);
			Assert.Equal(0, game.Player1.TemporaryMana);
			Assert.Equal(9, game.Player1.RemainingMana);
		}

		[Fact]
		public void MagmaHound_RushAttackSplitsItsAttackAmongAllEnemies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion dormant = CardPlayTestHelper.Board(game.Player2, "TIME_063");
			Minion hound = FixtureGameBuilder.PlayMinion(game, "FIR_953");
			CardPlayTestHelper.Attack(game, hound, enemy);
			Assert.Equal(10, enemy.Damage + game.Player2.Hero.Damage);
			Assert.Equal(0, dormant.Damage);
		}

		[Fact]
		public void Tankgineer_DeathrattleSummonsASevenSevenDivineShieldTank()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion tankgineer = FixtureGameBuilder.PlayMinion(game, "TIME_017");
			FixtureGameBuilder.Kill(game, tankgineer);
			Minion tank = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("GVG_079", tank.Card.Id);
			Assert.Equal(7, tank.AttackDamage);
			Assert.Equal(7, tank.Health);
			Assert.True(tank.HasDivineShield);
		}
	}
}
