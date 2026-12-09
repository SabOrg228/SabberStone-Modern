// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// The Ceaseless Expanse counts card events for both players, including burned draws
	/// and cards destroyed outside the board.
	/// </summary>
	public sealed class CeaselessTest
	{
		private const string Expanse = "GDB_142";
		private const string Yeti = "CS2_182";
		private const string Coin = "GAME_005";

		private static Game NewGame()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.DRUID);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.ClearDeck(game.Player2);
			return game;
		}

        [Fact]
        public void ThoriBelore_LethalHealthDebuff_DiesOnceAndRevivesWithoutTheDebuff()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion thori = CardPlayTestHelper.Board(game.Player2, "RLK_604");
            int deaths = game.Player2.NumFriendlyMinionsThatDiedThisGame;
            CardPlayTestHelper.PlayFromHand(game, "MIS_100", thori);
            Assert.True(thori.Untouchable);
            Assert.False(thori.ToBeDestroyed);
            Assert.Equal(thori.Card.Health, thori.Health);
            Assert.Equal(deaths + 1, game.Player2.NumFriendlyMinionsThatDiedThisGame);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
            Assert.False(thori.Untouchable);
            Assert.Equal(thori.Card.ATK, thori.AttackDamage);
            Assert.Equal(thori.Card.Health, thori.Health);
        }

		[Fact]
		public void CeaselessExpanse_DrawsByEitherPlayerReduceItsCost()
		{
			Game game = NewGame();
			IPlayable expanse = CardPlayTestHelper.Hand(game, Expanse);
			CardPlayTestHelper.Deck(game.Player1, Yeti);
			CardPlayTestHelper.Deck(game.Player2, Yeti);
			game.AuraUpdate();
			Assert.Equal(99, expanse.Cost);

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(98, expanse.Cost);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(97, expanse.Cost);
		}

		[Fact]
		public void CeaselessExpanse_BurnedDrawStillReducesItsCost()
		{
			Game game = NewGame();
			IPlayable expanse = CardPlayTestHelper.Hand(game, Expanse);
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(game, Yeti);
			CardPlayTestHelper.Deck(game.Player1, Yeti);
			game.AuraUpdate();
			int initialCost = expanse.Cost;

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Equal(initialCost - 1, expanse.Cost);
		}

		[Fact]
		public void CeaselessExpanse_CardsPlayedByEitherPlayerReduceItsCost()
		{
			Game game = NewGame();
			IPlayable expanse = CardPlayTestHelper.Hand(game, Expanse);
			game.AuraUpdate();
			int initialCost = expanse.Cost;

			CardPlayTestHelper.PlayFromHand(game, Coin);
			Assert.Equal(initialCost - 1, expanse.Cost);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, Coin);
			Assert.Equal(initialCost - 2, expanse.Cost);
		}

		[Fact]
		public void CeaselessExpanse_CounteredSpellDoesNotCountAsPlayed()
		{
			Game game = NewGame();
			IPlayable expanse = CardPlayTestHelper.Hand(game, Expanse);
			game.AuraUpdate();
			int initialCost = expanse.Cost;

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_287");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(initialCost - 1, expanse.Cost);

			CardPlayTestHelper.PlayFromHand(game, Coin);

			Assert.Equal(initialCost - 1, expanse.Cost);
			Assert.Equal(1, game.Player1.GraveyardZone.Count(card => card.Card.Id == Coin));
		}

		[Fact]
		public void CeaselessExpanse_DeckDestructionCountsForBothPlayers()
		{
			Game game = NewGame();
			IPlayable expanse = CardPlayTestHelper.Hand(game, Expanse);
			CardPlayTestHelper.Deck(game.Player1, Yeti, Yeti, Yeti);
			CardPlayTestHelper.Deck(game.Player2, Yeti, Yeti, Yeti);
			game.AuraUpdate();
			int initialCost = expanse.Cost;

			CardPlayTestHelper.PlayFromHand(game, "BAR_913");

			Assert.Equal(initialCost - 7, expanse.Cost);
			Assert.Empty(game.Player1.DeckZone);
			Assert.Empty(game.Player2.DeckZone);
		}

		[Fact]
		public void CeaselessExpanse_BattlecryDestroysOtherMinionsOnBothBoards()
		{
			Game game = NewGame();
			IPlayable expanse = CardPlayTestHelper.Hand(game, Expanse);
			IPlayable future = CardPlayTestHelper.Hand(game, Expanse);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, Yeti);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Yeti);
			game.AuraUpdate();
			int initialCost = future.Cost;
			for (int i = 0; i < 90; i++)
				CardPlayTestHelper.PlayFromHand(game, Coin);

			CardPlayTestHelper.Play(game, expanse);

			Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == Expanse);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Equal(1, game.Player1.GraveyardZone.Count(card => card.Card.Id == Yeti));
			Assert.Equal(1, game.Player2.GraveyardZone.Count(card => card.Card.Id == Yeti));
			Assert.True(friendly.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
			Assert.True(enemy.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
			Assert.Equal(initialCost - 93, future.Cost);
		}

		[Fact]
		public void CeaselessExpanse_WeaponDestroyedAfterPublicHeroAttackReducesItsCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.DRUID);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.ClearDeck(game.Player2);
			IPlayable expanse = CardPlayTestHelper.Hand(game, Expanse);
			game.AuraUpdate();
			int initialCost = expanse.Cost;

			CardPlayTestHelper.UseHeroPower(game);
			Assert.NotNull(game.Player1.Hero.Weapon);
			Assert.Equal(initialCost, expanse.Cost);

			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(1, game.Player1.Hero.Weapon.Durability);
			Assert.Equal(initialCost, expanse.Cost);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal(initialCost - 1, expanse.Cost);
		}

		[Fact]
		public void CeaselessExpanse_ClonePreservesEventCount()
		{
			Game game = NewGame();
			IPlayable expanse = CardPlayTestHelper.Hand(game, Expanse);
			game.AuraUpdate();
			int initialCost = expanse.Cost;
			CardPlayTestHelper.PlayFromHand(game, Coin);

			Game clone = game.Clone(resetRandomSeed: false);
			IPlayable clonedExpanse = clone.Player1.HandZone.Single(card => card.Card.Id == Expanse);

			Assert.Equal(initialCost - 1, expanse.Cost);
			Assert.Equal(expanse.Cost, clonedExpanse.Cost);
		}
	}
}
