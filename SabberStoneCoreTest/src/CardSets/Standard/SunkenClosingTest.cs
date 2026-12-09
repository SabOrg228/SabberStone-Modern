// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class SunkenClosingTest
	{
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void BlackscaleBrute_SummonsItsRushNagaWithAnEquippedWeapon(bool equipped)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			if (equipped)
				CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			Minion brute = FixtureGameBuilder.PlayMinion(game, "TSC_917");
			Assert.True(brute.HasTaunt);
			if (!equipped)
			{
				Assert.Same(brute, Assert.Single(game.Player1.BoardZone));
				return;
			}
			Minion naga = Assert.Single(game.Player1.BoardZone, m => m != brute);
			Assert.Equal("TSC_917t", naga.Card.Id);
			Assert.Equal(5, naga.AttackDamage);
			Assert.Equal(6, naga.Health);
			Assert.True(naga.IsRush);
		}

		[Theory]
		[InlineData("TSC_924", true, 4)]
		[InlineData("TSC_955", false, 0)]
		[InlineData("TSC_956", false, 4)]
		public void CurseSources_GiveOneCurseAndApplyTheirOwnDamage(string source, bool allMinions, int damage)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion opponent = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, source, source == "TSC_956" ? opponent : null);
			IPlayable curse = Assert.Single(game.Player2.HandZone);
			Assert.Equal("TSC_955t", curse.Card.Id);
			Assert.Equal(allMinions ? 4 : 0, friend.Damage);
			Assert.Equal(damage, opponent.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, game.Player2.Hero.Damage);
		}

		[Fact]
		public void ForgedInFlame_DestroysTheWeaponAndDrawsItsCurrentAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable forged = CardPlayTestHelper.Hand(game, "TSC_939");
			Assert.Null(CardPlayTestHelper.PlayOption(game, forged));
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_231", "CS2_182", "CS2_231", "CS2_182", "CS2_231");
			var weapon = (Weapon)CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			CardPlayTestHelper.PlayFromHand(game, "CS2_074");
			Assert.Equal(5, weapon.AttackDamage);
			CardPlayTestHelper.Play(game, forged);
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Same(game.Player1.GraveyardZone, weapon.Zone);
			Assert.Same(deck[0], Assert.Single(game.Player1.DeckZone));
			Assert.Equal(5, game.Player1.HandZone.Count);
			Assert.All(deck.Skip(1), card => Assert.Same(game.Player1.HandZone, card.Zone));
		}

		[Fact]
		public void LadyAshvane_BuffsPhysicalWeaponsInHandDeckAndPlay()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			var held = (Weapon)CardPlayTestHelper.Hand(game, "CS2_106");
			var deck = (Weapon)Assert.Single(CardPlayTestHelper.Deck(game.Player1, "CS2_106"));
			var equipped = (Weapon)CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			FixtureGameBuilder.PlayMinion(game, "TSC_943");
			Assert.All(new[] { held, deck, equipped }, weapon =>
			{
				Assert.Equal(4, weapon.AttackDamage);
				Assert.Equal(3, weapon.Durability);
			});
		}

		[Fact]
		public void FiresOfZinAzshari_ReplacesEveryDeckCardWithALargeMinionCostingFive()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_106", "CS2_024");
			CardPlayTestHelper.PlayFromHand(game, "TSC_944");
			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.All(game.Player1.DeckZone, card =>
			{
				Assert.IsType<Minion>(card);
				Assert.InRange(card.Card.Cost, 5, int.MaxValue);
				Assert.Equal(5, card.Cost);
			});
		}

		[Fact]
		public void AzsharanAndSunkenSaber_PutTheTokenOnTheBottomAndSummonADeckBeast()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_182");
			var azsharan = FixtureGameBuilder.PlayMinion(game, "TSC_945");
			FixtureGameBuilder.Kill(game, azsharan);
			var sunken = (Minion)game.Player1.DeckZone[0];
			Assert.Equal("TSC_945t", sunken.Card.Id);
			Assert.Same(deck[1], game.Player1.DeckZone.TopCard);
			CardPlayTestHelper.PlayFromHand(game, "TSC_916");
			var dredge = game.Player1.Options().OfType<ChooseTask>()
				.Single(option => game.IdEntityDic[option.Choices.Single()].Card.Id == "TSC_945t");
			Assert.True(game.Process(dredge));
			Assert.Contains(sunken, game.Player1.HandZone);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, sunken);
			FixtureGameBuilder.Kill(game, sunken);
			Assert.Same(deck[0], Assert.Single(game.Player1.BoardZone));
		}

		[Theory]
		[InlineData(false, 2)]
		[InlineData(true, 3)]
		public void NagasPride_BuffsLionfishOnlyAfterTheNagaWasPlayedWhileHeld(bool playedWhileHeld, int stats)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			if (!playedWhileHeld)
				FixtureGameBuilder.PlayMinion(game, "TID_074");
			IPlayable pride = CardPlayTestHelper.Hand(game, "TSC_947");
			if (playedWhileHeld)
				FixtureGameBuilder.PlayMinion(game, "TID_074");
			CardPlayTestHelper.Play(game, pride);
			Minion[] lionfish = game.Player1.BoardZone.Where(m => m.Card.Id == "TSC_947t").ToArray();
			Assert.Equal(2, lionfish.Length);
			Assert.All(lionfish, minion =>
			{
				Assert.Equal(stats, minion.AttackDamage);
				Assert.Equal(stats, minion.Health);
			});
		}

		[Fact]
		public void HolyMakiRoll_HealsTwoAndCreatesOnlyATemporaryCopy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			game.Player1.Hero.Damage = 6;
			CardPlayTestHelper.PlayFromHand(game, "TSC_952", game.Player1.Hero);
			Assert.Equal(4, game.Player1.Hero.Damage);
			IPlayable repeat = Assert.Single(game.Player1.HandZone);
			Assert.Equal("TSC_952", repeat.Card.Id);
			Assert.Equal(1, repeat.Cost);
			CardPlayTestHelper.Play(game, repeat, game.Player1.Hero);
			Assert.Equal(2, game.Player1.Hero.Damage);
			Assert.Equal(2, game.Player1.UsedMana);
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void ChumBucket_BuffsOnlyHeldMurlocsOncePlusOncePerControlledMurloc()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "CS2_168");
			CardPlayTestHelper.Board(game.Player1, "CS2_168");
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "CS2_168");
			var murloc = (Minion)CardPlayTestHelper.Hand(game, "CS2_168");
			var nonMurloc = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "TSC_957");
			Assert.Equal(5, murloc.AttackDamage);
			Assert.Equal(4, murloc.Health);
			Assert.Equal(4, nonMurloc.AttackDamage);
			Assert.Equal(5, nonMurloc.Health);
		}
	}
}
