// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Prepare cards of Escape from Violet Hold.</summary>
	public class SoothsayerPrepareTest
	{
		private const string Silence = "EX1_332";

		[Fact]
		public void Soothsayer_RestoresSixAndSummonsSixCost()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 10;
			Minion soothsayer = CardPlayTestHelper.Board(game.Player1, "JAIL_912");
			FixtureGameBuilder.Kill(game, soothsayer);
			Assert.Equal(26, game.Player1.Hero.Health);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Cost == 6);
		}

		[Fact]
		public void Judgment_SetsAllStatsToTheChosenMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion chosen = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion other = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_326", chosen);
			Assert.Equal(4, other.AttackDamage);
			Assert.Equal(5, other.Health);
			Assert.Contains(other.AppliedEnchantments, e => e.Card.Id == "JAIL_326e");
		}

		[Fact]
		public void Judgment_SilenceRestoresOriginalStats()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion chosen = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion other = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_326", chosen);
			CardPlayTestHelper.PlayFromHand(game, Silence, other);
			Assert.Equal(2, other.AttackDamage);
			Assert.Equal(3, other.Health);
		}

		[Fact]
		public void Judgment_DamagedChosenMinionSetsCurrentHealthAndSurvives()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion chosen = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion other = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			chosen.Damage = 3;
			CardPlayTestHelper.PlayFromHand(game, "JAIL_326", chosen);
			Assert.Same(game.Player1.BoardZone, chosen.Zone);
			Assert.Equal(4, chosen.AttackDamage);
			Assert.Equal(2, chosen.Health);
			Assert.Equal(4, other.AttackDamage);
			Assert.Equal(2, other.Health);
		}

		[Fact]
		public void HijackedSecuritybot_BuffsOtherMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "JAIL_457");
			Assert.Equal(5, friend.AttackDamage);
			Assert.Equal(6, friend.Health);
		}

		[Fact]
		public void Moragg_SummonsADemonAndGivesItTheMoraggDeathrattle()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "EX1_306");
			Minion moragg = CardPlayTestHelper.Board(game.Player1, "JAIL_906");
			FixtureGameBuilder.Kill(game, moragg);
			Minion demon = game.Player1.BoardZone.FirstOrDefault(m => m.Card.Id == "EX1_306");
			Assert.NotNull(demon);
			Assert.Contains(demon.AppliedEnchantments, e => e.Card.Id == "JAIL_906e");
			FixtureGameBuilder.Kill(game, demon);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "JAIL_906");
		}

		[Fact]
		public void SewerSwimmer_TriggersAFriendlyDeathrattle()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion egg = CardPlayTestHelper.Board(game.Player1, "BE_802t");
			CardPlayTestHelper.PlayFromHand(game, "JAIL_395", egg);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id != "BE_802t" && m.Card.Id != "JAIL_395");
		}

		[Fact]
		public void Vanessa_AfterAPlay_GivesADiscountedBattlecryMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "JAIL_407");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			IPlayable added = Assert.Single(game.Player1.HandZone);
			Assert.True(added.Card[GameTag.BATTLECRY] > 0);
			// adds Battlecry minions to the native pool: a 1-Cost roll still costs zero, never -1.
			Assert.Equal(System.Math.Max(0, added.Card.Cost - 2), added.Cost);
		}

		[Fact]
		public void TrasTath_GainsTheStatsOfASummonedDemon()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion tras = FixtureGameBuilder.PlayMinion(game, "JAIL_721");
			int attack = tras.AttackDamage;
			int health = tras.Health;
			Minion demon = FixtureGameBuilder.PlayMinion(game, "EX1_306");
			Assert.Equal(attack + demon.AttackDamage, tras.AttackDamage);
			Assert.Equal(health + demon.Health, tras.Health);
		}

		[Fact]
		public void TrasTath_GainedStatsKeepDamageAndAreRemovedBySilence()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion tras = FixtureGameBuilder.PlayMinion(game, "JAIL_721");
			tras.Damage = 2;
			Minion demon = FixtureGameBuilder.PlayMinion(game, "EX1_306");
			Assert.Equal(3 + demon.AttackDamage, tras.AttackDamage);
			Assert.Equal(1 + demon.Health, tras.Health);
			Assert.Equal(3 + demon.Health, tras.BaseHealth);
			Assert.Contains(tras.AppliedEnchantments, e => e.Card.Id == "JAIL_721e");
			CardPlayTestHelper.PlayFromHand(game, Silence, tras);
			Assert.Equal(3, tras.AttackDamage);
			// Losing a Health buff lowers current Health only down to the new maximum: 4 of 6 -> 3 of 3.
			Assert.Equal(3, tras.Health);
		}
	}
}
