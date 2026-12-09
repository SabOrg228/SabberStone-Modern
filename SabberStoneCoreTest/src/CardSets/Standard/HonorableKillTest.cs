#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
#endregion
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class HonorableKillTest
	{
		[Fact]
		public void AV_121_PublicAttack_TriggersOnlyOnExactLethalDamage()
		{
			Game exactGame = CreateGame();
			Minion exactSource = PlayGnomePrivate(exactGame);
			Minion exactTarget = AddMinion(exactGame.Player2, "Wisp");
			Ready(exactSource);
			AttackFromOptions(exactGame, exactSource, exactTarget);
			Assert.Equal(3, exactSource.AttackDamage);

			Game underGame = CreateGame();
			Minion underSource = PlayGnomePrivate(underGame);
			Minion underTarget = AddMinion(underGame.Player2, "River Crocolisk");
			Ready(underSource);
			AttackFromOptions(underGame, underSource, underTarget);
			Assert.Equal(1, underSource.AttackDamage);

			Game overGame = CreateGame();
			Minion overSource = PlayGnomePrivate(overGame);
			Minion overTarget = AddMinion(overGame.Player2, "Wisp");
			overSource[GameTag.ATK] = 2;
			Ready(overSource);
			AttackFromOptions(overGame, overSource, overTarget);
			Assert.Equal(2, overSource.AttackDamage);
		}

		[Fact]
		public void AV_121_Clone_KeepsHonorableKillStateIndependent()
		{
			Game original = CreateGame();
			Minion originalSource = PlayGnomePrivate(original);
			AddMinion(original.Player2, "Wisp");
			Ready(originalSource);

			Game clone = original.Clone(resetRandomSeed: false);
			Minion cloneSource = clone.Player1.BoardZone.Single(item => item.Card.Id == "AV_121");
			Minion cloneTarget = clone.Player2.BoardZone.Single();
			AttackFromOptions(clone, cloneSource, cloneTarget);

			Assert.Equal(1, originalSource.AttackDamage);
			Assert.Equal(3, cloneSource.AttackDamage);
			Assert.Single(original.Player2.BoardZone);
			Assert.Empty(clone.Player2.BoardZone);
		}

		private static Minion PlayGnomePrivate(Game game)
		{
			IPlayable entity = Generic.DrawCard(game.CurrentPlayer, Cards.FromId("AV_121"));
			PlayerTask play = game.CurrentPlayer.Options().FirstOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				task.Source != null && task.Source.Id == entity.Id);
			Assert.NotNull(play);
			Assert.True(game.Process(play));
			return Assert.IsType<Minion>(entity);
		}

		private static Minion AddMinion(Controller controller, string cardName)
		{
			var minion = (Minion)Entity.FromCard(controller, Cards.FromName(cardName));
			controller.BoardZone.Add(minion);
			return minion;
		}

		private static void Ready(Minion minion)
		{
			minion.IsExhausted = false;
			minion.NumAttacksThisTurn = 0;
		}

		private static void AttackFromOptions(Game game, Minion source, Minion target)
		{
			PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				task.Source != null && task.Source.Id == source.Id &&
				task.Target != null && task.Target.Id == target.Id);
			Assert.NotNull(attack);
			Assert.True(game.Process(attack));
		}

		private static Game CreateGame()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = true,
				FillDecksPredictably = true,
				Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			return game;
		}
	}
}
