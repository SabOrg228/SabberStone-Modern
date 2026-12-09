// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class AlteracTest
	{
		[Theory]
		[InlineData("CS2_120", true)]
		[InlineData("CS2_182", false)]
		public void DrekThar_ComparesEveryMinionAndSummonsOne(string other, bool summoned)
		{
			var game = CardPlayTestHelper.NewGame();
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_231", other, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "AV_100");
			Assert.Equal(summoned ? 2 : 1, game.Player1.BoardZone.Count);
			Assert.Equal(summoned ? 2 : 3, game.Player1.DeckZone.Count);
			Assert.Contains(deck[2], game.Player1.DeckZone);
			if (summoned)
				Assert.Contains(game.Player1.BoardZone.Single(m => m.Card.Id != "AV_100"), deck);
		}

		[Fact]
		public void Herald_DrawsFrostFromBelowTheTop()
		{
			var game = CardPlayTestHelper.NewGame();
			var cards = CardPlayTestHelper.Deck(game.Player1, "CS2_024", "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "AV_101");
			Assert.Same(cards[0], Assert.Single(game.Player1.HandZone));
			Assert.Same(cards[1], game.Player1.DeckZone.TopCard);
		}

		[Fact]
		public void IceRevenant_GainsTwoStatsOnlyForFriendlyFrost()
		{
			var game = CardPlayTestHelper.NewGame();
			var revenant = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_127");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(6, revenant.AttackDamage);
			Assert.Equal(7, revenant.Health);
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Equal(6, revenant.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
			Assert.Equal(7, revenant.Health);
		}

		[Fact]
		public void FrozenMammoth_StaysFrozenThroughTurnsUntilFriendlyFireSpell()
		{
			var game = CardPlayTestHelper.NewGame();
			var mammoth = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_128");
			Assert.True(mammoth.IsFrozen);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PassRound(game);
			Assert.True(mammoth.IsFrozen);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Assert.False(mammoth.IsFrozen);
			Assert.Contains(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && option.Source == mammoth);
		}

		[Fact]
		public void BloodGuard_BuffsAllFriendlyMinionsIncludingItself()
		{
			var game = CardPlayTestHelper.NewGame();
			var guard = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_129");
			var friend = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", guard);
			Assert.Equal(5, guard.AttackDamage);
			Assert.Equal(4, guard.Health);
			Assert.Equal(2, friend.AttackDamage);
			Assert.Equal(1, enemy.AttackDamage);
		}

		[Fact]
		public void Ivus_ConvertsEachPointOfRemainingManaToOneDistinctKeywordOrStatBuff()
		{
			var game = CardPlayTestHelper.NewGame();
			game.Player1.BaseMana = 7;
			game.Player1.TemporaryMana = 2;
			var ivus = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_142t");
			Assert.Equal(0, game.Player1.RemainingMana);
			Assert.Equal(0, game.Player1.TemporaryMana);
			Assert.Equal(9, game.Player1.TotalManaSpentThisGame);
			Assert.Equal(ivus.AttackDamage, ivus.Health);
			int keywords = (ivus.HasTaunt ? 1 : 0) + (ivus.HasDivineShield ? 1 : 0) + (ivus.AttackableByRush ? 1 : 0);
			Assert.Equal(1 + 2 * (8 - keywords), ivus.AttackDamage);
		}

		[Theory]
		[InlineData(true, 4)]
		[InlineData(false, 1)]
		public void ColdtoothYeti_GainsThreeAttackWithCombo(bool combo, int attack)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			if (combo)
				CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			var yeti = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_201");
			Assert.Equal(attack, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
		}

		[Fact]
		public void RamCommander_AddsTwoPlayableBattleRams()
		{
			var game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "AV_219");
			var rams = game.Player1.HandZone.ToArray();
			Assert.Equal(2, rams.Length);
			Assert.All(rams, ram => Assert.Equal("AV_219t", ram.Card.Id));
			CardPlayTestHelper.Play(game, rams[0]);
			var played = (Minion)rams[0];
			Assert.Equal(1, played.AttackDamage);
			Assert.Equal(1, played.Health);
			Assert.True(played.AttackableByRush);
		}

		[Theory]
		[InlineData("CS2_200", 2)]
		[InlineData("CS2_182", 5)]
		public void Vanndar_ReducesOnlyMinionsWhenEveryMinionCostsMore(string other, int expected)
		{
			var game = CardPlayTestHelper.NewGame();
			var deck = CardPlayTestHelper.Deck(game.Player1, other, "CS2_226", "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "AV_223");
			Assert.Equal(expected, deck[1].Cost);
			Assert.Equal(4, deck[2].Cost);
		}

		[Fact]
		public void Gankster_AttacksAfterOpponentsMinionIsPlayed()
		{
			var game = CardPlayTestHelper.NewGame();
			var gankster = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_238");
			Assert.True(gankster.HasStealth);
			CardPlayTestHelper.EndTurn(game);
			var yeti = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			Assert.Equal(1, yeti.Health);
			Assert.Contains(gankster, game.Player1.GraveyardZone);
		}

		[Fact]
		public void SnowballFight_BouncesToAnotherMinionUntilOneDies()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			var first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			var last = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			var spell = CardPlayTestHelper.Hand(game, "AV_250");
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, game.Player2.Hero));
			CardPlayTestHelper.Play(game, spell, first);
			Assert.Equal(4, first.Health);
			Assert.True(first.IsFrozen);
			Assert.Contains(last, game.Player1.GraveyardZone);
		}

		[Fact]
		public void CheatySnobold_DamagesFrozenEnemiesIncludingTheHero()
		{
			var game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "AV_251");
			var hero = game.Player2.Hero;
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", hero);
			Assert.True(hero.IsFrozen);
			Assert.Equal(24, hero.Health);
		}

		[Fact]
		public void CheatySnobold_ResolvesOneFreezeHitBeforeCombatDeaths()
		{
			var game = FixtureGameBuilder.NewGame();
			Minion elemental = CardPlayTestHelper.Board(game.Player1, "CS2_033");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "AV_251");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, elemental, target);

			Assert.Same(game.Player1.GraveyardZone, elemental.Zone);
			Assert.Same(game.Player2.BoardZone, target.Zone);
			Assert.True(target.IsFrozen);
			Assert.Equal(1, target.Health);

			var otherGame = FixtureGameBuilder.NewGame();
			Minion otherElemental = CardPlayTestHelper.Board(otherGame.Player1, "CS2_033");
			Minion lethal = CardPlayTestHelper.Board(otherGame.Player2, "CORE_SCH_605");
			CardPlayTestHelper.PlayFromHand(otherGame, "AV_251");
			CardPlayTestHelper.PassRound(otherGame);
			CardPlayTestHelper.Attack(otherGame, otherElemental, lethal);
			Assert.Same(otherGame.Player2.GraveyardZone, lethal.Zone);
		}

		[Fact]
		public void ReflectoEngineer_SwapsOnlyMinionsInBothHands()
		{
			var game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			var friend = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
			var enemy = (Minion)CardPlayTestHelper.Hand(game, "CS2_187", game.Player2);
			var board = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			var spell = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "AV_256");
			Assert.Equal(5, friend.AttackDamage);
			Assert.Equal(4, friend.Health);
			Assert.Equal(4, enemy.AttackDamage);
			Assert.Equal(5, enemy.Health);
			Assert.Equal(4, board.AttackDamage);
			Assert.Equal(5, board.Health);
			Assert.Equal(4, spell.Cost);
		}

		[Fact]
		public void FlagRunner_GainsOneAttackPerFriendlyDeath()
		{
			var game = CardPlayTestHelper.NewGame();
			var runner = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_261");
			var friend1 = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			var friend2 = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "EX1_400");
			Assert.All(new[] { friend1, friend2 }, minion => Assert.Contains(minion, game.Player1.GraveyardZone));
			Assert.Contains(enemy, game.Player2.GraveyardZone);
			Assert.Equal(3, runner.AttackDamage);
			Assert.Equal(5, runner.Health);
		}

		[Theory]
		[InlineData("CS2_064", 3, 8)]
		[InlineData("CS2_065", 2, 6)]
		public void WardenOfChains_RequiresDemonOfSufficientCost(string id, int attack, int health)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Hand(game, id);
			var warden = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_262");
			Assert.True(warden.HasTaunt);
			Assert.Equal(attack, warden.AttackDamage);
			Assert.Equal(health, warden.Health);
		}

		[Fact]
		public void SigilOfReckoning_SummonsOnNextFriendlyTurnWithoutBattlecry()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			var demon = CardPlayTestHelper.Hand(game, "CS2_064");
			CardPlayTestHelper.PlayFromHand(game, "AV_264");
			Assert.Contains(demon, game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(demon, game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Same(demon, Assert.Single(game.Player1.BoardZone));
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void Caria_TransformsIntoSixSixCopyWithoutMovingDeckDemon()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			var deck = CardPlayTestHelper.Deck(game.Player1, "EX1_301", "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "AV_267");
			var transformed = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(deck[0].Card.Id, transformed.Card.Id);
			Assert.Equal(6, transformed.AttackDamage);
			Assert.Equal(6, transformed.Health);
			Assert.True(transformed.HasTaunt);
			Assert.Contains(deck[0], game.Player1.DeckZone);
		}

		[Fact]
		public void Caria_InheritsTheDeckCopysCostDiscount()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			var demon = CardPlayTestHelper.Deck(game.Player1, "CS2_064", "CS2_029")[0];
			CardPlayTestHelper.PlayFromHand(game, "AV_223");
			Assert.Equal(3, demon.Cost);
			CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.PlayFromHand(game, "AV_267");

			var copy = game.Player1.BoardZone.Single(minion => minion.Card.Id == "CS2_064");
			Assert.Equal(3, copy.Cost);
			Assert.Equal(6, copy.AttackDamage);
			Assert.Equal(6, copy.Health);
			Assert.NotEqual(demon.Id, copy.Id);
			Assert.Contains(demon, game.Player1.DeckZone);
		}

		[Fact]
		public void SeedsOfDestruction_ShufflesFourRiftsAndDrawReplacesTheRift()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			var vanilla = CardPlayTestHelper.Deck(game.Player1, "CS2_231")[0];
			CardPlayTestHelper.PlayFromHand(game, "AV_277");
			var rifts = game.Player1.DeckZone.Where(card => card.Card.Id == "AV_316t4").ToArray();
			Assert.Equal(4, rifts.Length);
			foreach (var card in rifts.Skip(1))
				game.Player1.DeckZone.Remove(card);
			game.Player1.DeckZone.Remove(rifts[0]);
			game.Player1.DeckZone.Add(rifts[0]);
			CardPlayTestHelper.PassRound(game);
			var imp = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("AV_316t", imp.Card.Id);
			Assert.Equal(3, imp.AttackDamage);
			Assert.Equal(3, imp.Health);
			Assert.Same(vanilla, Assert.Single(game.Player1.HandZone));
			Assert.Contains(rifts[0], game.Player1.GraveyardZone);
		}

		[Theory]
		[InlineData("BT_035", 3)]
		[InlineData("CS2_024", 2)]
		public void FelfireInTheHole_DamageDependsOnDrawnSchool(string id, int damage)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			var deck = CardPlayTestHelper.Deck(game.Player1, id, "CS2_182");
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			var friend = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "AV_281");
			Assert.Same(deck[0], Assert.Single(game.Player1.HandZone));
			Assert.Equal(5 - damage, enemy.Health);
			Assert.Equal(30 - damage, game.Player2.Hero.Health);
			Assert.Equal(5, friend.Health);
		}

		[Fact]
		public void Balinda_SwapsFirstCostWithAttackAndSecondCostWithHealth()
		{
			var game = CardPlayTestHelper.NewGame();
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_024", "CS2_231");
			var balinda = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_284");
			var drawn = game.Player1.HandZone.ToArray();
			Assert.Equal(2, drawn.Length);
			Assert.Contains(deck[0], drawn);
			Assert.Contains(deck[1], drawn);
			Assert.Equal(drawn[0].Card.Cost, balinda.AttackDamage);
			Assert.Equal(drawn[1].Card.Cost, balinda.Health);
			Assert.All(drawn, spell => Assert.Equal(5, spell.Cost));
			Assert.Same(deck[2], game.Player1.DeckZone.TopCard);
		}

		[Fact]
		public void FrostsaberMatriarch_CountsFriendlyBeastsSummonedBeforeItWasDrawn()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "CS2_171");
			CardPlayTestHelper.PlayFromHand(game, "CS2_171");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_171");
			CardPlayTestHelper.EndTurn(game);
			var matriarch = CardPlayTestHelper.Hand(game, "AV_291");
			Assert.Equal(5, matriarch.Cost);
			CardPlayTestHelper.Play(game, matriarch);
			Assert.Equal(5, game.Player1.RemainingMana);
			Assert.True(((Minion)matriarch).HasTaunt);
		}

		[Fact]
		public void ClawfuryAdept_BuffsOtherFriendlyCharactersForOneTurn()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			var friend = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			var adept = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_294");
			Assert.Equal(2, adept.AttackDamage);
			Assert.Equal(5, friend.AttackDamage);
			Assert.Equal(1, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, friend.AttackDamage);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void PrideSeeker_DiscountsTheNextChooseOneCardOnly()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			var first = CardPlayTestHelper.Hand(game, "EX1_160");
			CardPlayTestHelper.PlayFromHand(game, "AV_296");
			Assert.Equal(0, first.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.Equal(0, first.Cost);
			var second = CardPlayTestHelper.Deck(game.Player1, "CS2_231", "EX1_160")[1];
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Contains(second, game.Player1.HandZone);
			Assert.Equal(0, second.Cost);
			CardPlayTestHelper.Play(game, first, chooseOne: 1);
			Assert.Equal(2, second.Cost);
		}
	}
}
