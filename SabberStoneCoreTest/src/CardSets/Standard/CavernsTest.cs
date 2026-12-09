// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class CavernsTest
	{
		[Theory]
		[InlineData("WC_003", "WC_003t", 2)]
		[InlineData("VAC_925", "VAC_926t", 1)]
		public void Sigil_OnlySummonsAtItsOwnersNextTurn(string spellId, string tokenId, int stats)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, spellId);
			Assert.Empty(game.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, minion =>
			{
				Assert.Equal(tokenId, minion.Card.Id);
				Assert.Equal(stats, minion.AttackDamage);
				Assert.Equal(stats, minion.Health);
				Assert.Equal(spellId == "WC_003", minion.HasTaunt);
				Assert.Equal(spellId == "VAC_925", minion.HasCharge);
			});
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, game.Player1.BoardZone.Count);
		}

		[Theory]
		[InlineData("CS2_093", 1)]
		[InlineData("CS2_029", 4)]
		public void DevoutDungeoneer_DrawsSpellsAndDiscountsOnlyHoly(string spellId, int cost)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			var deck = CardPlayTestHelper.Deck(game.Player1, spellId, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "WC_013");
			Assert.Same(deck[0], Assert.Single(game.Player1.HandZone));
			Assert.Equal(cost, deck[0].Cost);
			Assert.Same(game.Player1.DeckZone, deck[1].Zone);
		}

		[Fact]
		public void AgainstAllOdds_DestroysOddAttackOnBothSides()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion friendlyOdd = CardPlayTestHelper.Board(game.Player1, "CS2_179");
			Minion enemyOdd = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			Minion even = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "WC_014");
			Assert.Same(game.Player1.GraveyardZone, friendlyOdd.Zone);
			Assert.Same(game.Player2.GraveyardZone, enemyOdd.Zone);
			Assert.Same(even, Assert.Single(game.Player2.BoardZone));
		}

		[Fact]
		public void PerpetualFlame_RecastsForEachKillAndStopsOnSurvivor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "WC_020");
			Assert.Empty(game.Player2.BoardZone);
			Assert.Same(game.Player2.GraveyardZone, first.Zone);
			Assert.Same(game.Player2.GraveyardZone, second.Zone);
			Assert.Equal(3, game.Player1.OverloadOwed);

			Minion survivor = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "WC_020");
			Assert.Same(survivor, Assert.Single(game.Player2.BoardZone));
			Assert.Equal(2, survivor.Health);
			Assert.Equal(4, game.Player1.OverloadOwed);
		}

		[Fact]
		public void PerpetualFlame_StopsAfterFiftyCastsAgainstASelfResummoningMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(game, "CS3_007");
			FixtureGameBuilder.PlayMinion(game, "CS3_007");
			FixtureGameBuilder.PlayMinion(game, "CS3_007");
			CardPlayTestHelper.EndTurn(game);
			FixtureGameBuilder.PlayMinion(game, "AV_143");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, game.Player1.CurrentSpellPower);
			CardPlayTestHelper.PlayFromHand(game, "WC_020");
			Assert.Equal(50, game.Player1.OverloadOwed);
			Minion survivor = Assert.Single(game.Player2.BoardZone);
			Assert.Equal("AV_143", survivor.Card.Id);
			Assert.Equal(5, survivor.Health);
		}

		[Theory]
		[InlineData(false, 2, 3)]
		[InlineData(true, 3, 4)]
		public void ManAtArms_OnlyBuffsItselfWithEquippedWeapon(bool equipped, int attack, int health)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			if (equipped)
				CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			Minion minion = FixtureGameBuilder.PlayMinion(game, "WC_024");
			Assert.Equal(attack, minion.AttackDamage);
			Assert.Equal(health, minion.Health);
		}

		[Fact]
		public void SelflessSidekick_EquipsTheActualWeaponWithoutDrawingIt()
		{
			Game game = FixtureGameBuilder.NewGame();
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_106", "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "WC_029");
			Assert.Same(deck[0], game.Player1.Hero.Weapon);
			Assert.Same(deck[1], Assert.Single(game.Player1.DeckZone));
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void PartyUp_SummonsFivePrintedAdventurers()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "WC_034");
			Assert.Equal(5, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, minion =>
			{
				Assert.StartsWith("WC_034t", minion.Card.Id);
				Assert.Equal(2, minion.AttackDamage);
				Assert.Equal(2, minion.Health);
			});
		}

		[Fact]
		public void DeviateDreadfang_RequiresNatureSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "WC_036");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Assert.Single(game.Player1.BoardZone);
			CardPlayTestHelper.PlayFromHand(game, "EX1_169");
			Minion viper = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "WC_036t1");
			Assert.Equal(4, viper.AttackDamage);
			Assert.Equal(2, viper.Health);
			Assert.True(viper.IsRush);
		}

		[Fact]
		public void Cryopractor_BuffsAndFreezesTheChosenEnemyMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "VAC_327", target);
			Assert.Equal(7, target.AttackDamage);
			Assert.Equal(8, target.Health);
			Assert.Equal(1, target[GameTag.FROZEN]);
		}

		[Fact]
		public void BeachedWhale_DamagesItselfForTen()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion whale = FixtureGameBuilder.PlayMinion(game, "VAC_934");
			Assert.Equal(10, whale.Damage);
			Assert.Equal(10, whale.Health);
			Assert.True(whale.HasTaunt);
		}

		[Fact]
		public void PowerSpike_HitsTheChosenEnemyAndBuffsAFriendlyMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "VAC_915", game.Player2.Hero);
			Assert.Equal(4, game.Player2.Hero.Damage);
			Assert.Equal(8, ally.AttackDamage);
			Assert.Equal(9, ally.Health);
		}
	}
}
