// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// remaining BE roots. Every effect is driven through
	/// Controller.Options() -> Game.Process(); setup is placed directly.
	/// </summary>
	public sealed class ScionOfInsightTest
	{
		[Fact]
		public void ScionOfInsight_GainsTheKeywordsOfEveryRuneOnThePickedCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion scion = FixtureGameBuilder.PlayMinion(game, "BE_298");

			Card picked = CardPlayTestHelper.ChoiceCards(game)[0];
			CardPlayTestHelper.Pick(game);

			Assert.Equal(picked[GameTag.COST_BLOOD] > 0 ? 1 : 0, scion[GameTag.LIFESTEAL]);
			Assert.Equal(picked[GameTag.COST_FROST] > 0 ? 1 : 0, scion[GameTag.REBORN]);
			Assert.Equal(picked[GameTag.COST_UNHOLY] > 0 ? 1 : 0, scion[GameTag.RUSH]);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == picked.Id);
		}

		[Fact]
		public void Ghuun_StealsSixPlusOnePerBloodRunePlayedAndKeepsItAsHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti); // 5 Health, the lowest enemy
			FixtureGameBuilder.PlayMinion(game, "BE_283");     // 3 Blood Runes, played before G'huun
			Minion ghuun = FixtureGameBuilder.PlayMinion(game, "BE_287");

			Assert.Equal(10, ghuun.Health); // 1 base + 6 + 3 stolen
			Assert.Equal(26, game.Player2.Hero.Health); // 30 - (9 - 5 from the Yeti)
			Assert.DoesNotContain(game.Player2.BoardZone, m => m.Card.Id == BoardAndWeaponFixture.Yeti);
		}

		[Fact]
		public void Archaedas_TransformsTheDiscoveredSpellIntoItsWeaponInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "BE_055");

			Card picked = CardPlayTestHelper.ChoiceCards(game)[0];
			CardPlayTestHelper.Pick(game);

			IPlayable weapon = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "BE_055t");
			Assert.Equal(picked.Cost, weapon.Cost);
		}

		[Fact]
		public void BefuddledSummoner_CopiesARandomEnemyAndTheCopyAttacksTheOriginal()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "BE_196");

			CardPlayTestHelper.EndTurn(game);

			Minion copy = Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, BoardAndWeaponFixture.Yeti));
			Assert.Equal(4, copy.Damage);
			Assert.Equal(4, enemy.Damage);
			Assert.Equal(1, enemy.Health);
			Assert.Equal(1, copy.Health);
		}

		[Fact]
		public void ProtoPandaren_GivesBothPlayersASpellAfterADraw()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Wisp);
			FixtureGameBuilder.PlayMinion(game, "BE_997");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			Assert.Contains(game.Player1.HandZone, p => p.Card.Type == CardType.SPELL);
			Assert.Contains(game.Player2.HandZone, p => p.Card.Type == CardType.SPELL);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == BoardAndWeaponFixture.Wisp);
		}

		[Fact]
		public void Isiset_ConstructsStayFrozenUntilFifteenManaIsSpentOnSpells()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 30;
			FixtureGameBuilder.PlayMinion(game, "BE_259");

			Minion[] constructs = BoardAndWeaponFixture.BoardOf(game.Player1, "BE_254");
			Assert.Equal(2, constructs.Length);
			Assert.All(constructs, m => Assert.True(m.IsFrozen));

			CardPlayTestHelper.PlayFromHand(game, "CS2_032"); // Flamestrike, 7 mana
			Assert.All(constructs, m => Assert.True(m.IsFrozen));

			CardPlayTestHelper.PlayFromHand(game, "CS2_032"); // 14 total
			CardPlayTestHelper.PlayFromHand(game, "CS2_025"); // Arcane Missiles, 15 total

			Assert.All(constructs, m => Assert.False(m.IsFrozen));
		}

		[Fact]
		public void BroodqueenShakar_GivesRushMinionsChargeAfterFiveFriendlyDeaths()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion rush = CardPlayTestHelper.Board(game.Player1, "BE_850");
			game.Player1.NumFriendlyMinionsThatDiedThisTurn = 5;

			FixtureGameBuilder.PlayMinion(game, "BE_565");

			Assert.Equal(1, rush[GameTag.CHARGE]);
		}

		[Fact]
		public void Ravitz_GivesTheLeftMostMinionRushAndTheRightMostImmuneWhileAttacking()
		{
			Game game = FixtureGameBuilder.NewGame();
			// The public play option inserts a minion at position 0, so the last played
			// minion is the left-most one.
			Minion rightMost = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "BE_230");
			Minion leftMost = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Wisp);

			Assert.True(leftMost.IsRush);
			Assert.Equal(1, rightMost[GameTag.IMMUNE_WHILE_ATTACKING]);
			Assert.False(rightMost.IsRush);
		}

		[Fact]
		public void DiscsOfNorgannon_PutsSpellsOnTopAndCanDrawTheBottomCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, "CS2_032");
			CardPlayTestHelper.PlayFromHand(game, "BE_250");

			Assert.Equal("CS2_032", game.Player1.DeckZone.TopCard.Card.Id);
			Assert.Equal(BoardAndWeaponFixture.Yeti, game.Player1.DeckZone[0].Card.Id);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			int bottom = System.Array.FindIndex(choices, c => c.Id == "BE_250t2");
			Assert.True(bottom >= 0);
			CardPlayTestHelper.Pick(game, bottom);

			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == BoardAndWeaponFixture.Yeti);
		}

		[Fact]
		public void PrimalRockfang_GainsTheDeathrattleOfItsLeftNeighbour()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(game.Player1, "EX1_556"); // Harvest Golem
			Minion rockfang = FixtureGameBuilder.PlayMinion(game, "BE_731");

			FixtureGameBuilder.Kill(game, rockfang);

			Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "skele21"));
		}

		[Fact]
		public void PrimalRockfang_DoesNotRecursivelyCopyAnotherRockfang()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(game.Player1, "EX1_556"); // Harvest Golem
			FixtureGameBuilder.PlayMinion(game, "BE_731");
			Minion copiedRockfang = FixtureGameBuilder.PlayMinion(game, "BE_731");
			Game clone = game.Clone(resetRandomSeed: false);

			FixtureGameBuilder.Kill(clone, (Minion)clone.IdEntityDic[copiedRockfang.Id]);
			Assert.Single(BoardAndWeaponFixture.BoardOf(clone.Player1, "skele21"));
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, "skele21"));

			FixtureGameBuilder.Kill(game, copiedRockfang);
			Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "skele21"));
		}

		[Fact]
		public void CuriousGrimlynx_SummonsTheBeastWithOppositeStats()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			FixtureGameBuilder.PlayMinion(game, "BE_850t");

			Minion beast = Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "BE_850"));
			Assert.Equal((5, 2), (beast.AttackDamage, beast.Health));
		}
	}
}
