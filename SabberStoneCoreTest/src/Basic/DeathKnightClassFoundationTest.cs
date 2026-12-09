// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	public class DeathKnightClassFoundationTest
	{
		[Fact]
		public void DeathKnightGameStartsWithLichKingAndGhoulCharge()
		{
			Game game = CreateGame(CardClass.DEATHKNIGHT, CardClass.MAGE);
			game.StartGame();

			Assert.Contains(CardClass.DEATHKNIGHT, Cards.HeroClasses);
			Assert.Equal("HERO_11", game.Player1.Hero.Card.Id);
			Assert.Equal("HERO_11bp", game.Player1.Hero.HeroPower.Card.Id);
			Assert.Equal(2, game.Player1.Hero.HeroPower.Cost);
		}

		[Fact]
		public void GhoulChargeUsesPublicOptionAndSummonsAttackReadyGhoul()
		{
			Game game = CreateGame(CardClass.DEATHKNIGHT, CardClass.MAGE);
			game.StartGame();
			game.Player1.BaseMana = 10;
			int manaBefore = game.Player1.RemainingMana;

			PlayerTask heroPower = game.Player1.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.HERO_POWER);
			Assert.True(game.Process(heroPower));

			Assert.Equal(manaBefore - 2, game.Player1.RemainingMana);
			Assert.True(game.Player1.Hero.HeroPower.IsExhausted);
			Assert.DoesNotContain(game.Player1.Options(), task =>
				task.PlayerTaskType == PlayerTaskType.HERO_POWER);
			Assert.Single(game.Player1.BoardZone);
			var ghoul = game.Player1.BoardZone[0];
			Assert.Equal("HERO_11bpt", ghoul.Card.Id);
			Assert.Equal(1, ghoul.AttackDamage);
			Assert.Equal(1, ghoul.Health);
			Assert.True(ghoul.HasCharge);

			int opponentHealth = game.Player2.Hero.Health;
			PlayerTask attack = game.Player1.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				task.Source?.Id == ghoul.Id &&
				task.Target?.Id == game.Player2.Hero.Id);
			Assert.True(game.Process(attack));
			Assert.Equal(opponentHealth - 1, game.Player2.Hero.Health);

			Game fullBoardGame = CreateGame(CardClass.DEATHKNIGHT, CardClass.MAGE);
			fullBoardGame.StartGame();
			fullBoardGame.Player1.BaseMana = 10;
			for (int i = 0; i < Game.MAX_MINIONS_ON_BOARD; i++)
			{
				var minion = (Minion)Entity.FromCard(
					fullBoardGame.Player1,
					Cards.FromName("Wisp"));
				fullBoardGame.Player1.BoardZone.Add(minion);
			}
			Assert.True(fullBoardGame.Player1.BoardZone.IsFull);
			Assert.DoesNotContain(fullBoardGame.Player1.Options(), task =>
				task.PlayerTaskType == PlayerTaskType.HERO_POWER);
		}

		[Fact]
		public void FrailGhoulDiesAtEndOfOwnersTurn()
		{
			Game game = CreateGame(CardClass.DEATHKNIGHT, CardClass.MAGE);
			game.StartGame();
			game.Player1.BaseMana = 10;
			PlayerTask heroPower = game.Player1.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.HERO_POWER);
			Assert.True(game.Process(heroPower));
			int ghoulId = game.Player1.BoardZone.Single().Id;

			Assert.True(game.Process(EndTurnTask.Any(game.Player1)));

			Assert.Empty(game.Player1.BoardZone);
			Assert.Contains(game.Player1.GraveyardZone, entity => entity.Id == ghoulId);
		}

		[Fact]
		public void GhoulChargeCloneIsIndependent()
		{
			Game game = CreateGame(CardClass.DEATHKNIGHT, CardClass.MAGE);
			game.StartGame();
			game.Player1.BaseMana = 10;
			PlayerTask heroPower = game.Player1.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.HERO_POWER);
			Assert.True(game.Process(heroPower));

			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Single(game.Player1.BoardZone);
			Assert.Single(clone.Player1.BoardZone);
			Assert.True(clone.Process(EndTurnTask.Any(clone.Player1)));
			Assert.Empty(clone.Player1.BoardZone);
			Assert.Single(game.Player1.BoardZone);
			Assert.True(game.Player1.Hero.HeroPower.IsExhausted);
		}

		[Fact]
		public void DeathKnightPoolsContainOnlyDeathKnightAndNeutralCards()
		{
			Assert.True(Cards.Wild.ContainsKey(CardClass.DEATHKNIGHT));
			Assert.True(Cards.Standard.ContainsKey(CardClass.DEATHKNIGHT));

			Assert.Contains(Cards.Wild[CardClass.DEATHKNIGHT],
				card => card.Class == CardClass.NEUTRAL);
			Assert.DoesNotContain(Cards.Wild[CardClass.DEATHKNIGHT], card =>
				!Cards.IsClassOrNeutral(card, CardClass.DEATHKNIGHT));
			Assert.DoesNotContain(Cards.Standard[CardClass.DEATHKNIGHT], card =>
				!Cards.IsClassOrNeutral(card, CardClass.DEATHKNIGHT));
		}

		[Fact]
		public void SeededDeathKnightHeadlessSmokeRemainsPlayable()
		{
			Game game = CreateGame(CardClass.DEATHKNIGHT, CardClass.DEATHKNIGHT, fillDecks: true);
			game.StartGame();

			for (int turn = 0; turn < 12; turn++)
			{
				PlayerTask endTurn = game.CurrentPlayer.Options().Single(task =>
					task.PlayerTaskType == PlayerTaskType.END_TURN);
				Assert.True(game.Process(endTurn));
			}

			Assert.Equal(State.RUNNING, game.State);
			Assert.Equal("HERO_11", game.Player1.Hero.Card.Id);
			Assert.Equal("HERO_11", game.Player2.Hero.Card.Id);
		}

		private static Game CreateGame(CardClass player1, CardClass player2, bool fillDecks = false)
		{
			return new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = player1,
				Player2HeroClass = player2,
				FillDecks = fillDecks,
				FillDecksPredictably = fillDecks,
				Shuffle = false
			});
		}
	}
}
