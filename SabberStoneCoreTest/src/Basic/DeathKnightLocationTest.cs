// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	public sealed class DeathKnightLocationTest
	{
		[Fact]
		public void ConstructQuarterIsRepresentedAsAPlayableLocation()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			IPlayable source = Generic.DrawCard(game.Player1, Cards.FromId("NX2_036"));

			Assert.IsType<Location>(source);
			Assert.Equal(CardType.LOCATION, source.Card.Type);
			Assert.Contains(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && option.Source == source);
		}

		[Fact]
		public void PlayingConstructQuarterUsesAnUntouchableBoardSlot()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Location location = PlayLocation(game);

			Assert.Equal(3, location.Durability);
			Assert.Equal(1, game.Player1.BoardZone.Count);
			Assert.Equal(0, game.Player1.BoardZone.CountExceptUntouchables);
			Assert.False(location.CanAttack);
			Assert.True(location.IsImmune);
			Assert.Empty(game.Player1.BoardZone.GetAll());
			Assert.False(Cards.FromId("CS2_024").TargetingRequirements(game.Player1, location));
			Assert.DoesNotContain(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				(option.Source == location || option.Target == location));
		}

		[Fact]
		public void ActivationDestroysFriendlyMinionSummonsRushTokenAndConsumesDurability()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Location location = PlayLocation(game);
			Minion sacrifice = DeathKnightTestHelper.AddMinion(game.Player1);
			int corpses = game.Player1.Corpses;
			int turn = game.Turn;

			PlayerTask activation = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
				option.Source == location && option.Target == sacrifice);

			Assert.True(game.Process(activation));
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Id == sacrifice.Id);
			Assert.Contains(game.Player1.GraveyardZone, entity => entity.Id == sacrifice.Id);
			Assert.Equal(corpses + 1, game.Player1.Corpses);

			Minion token = game.Player1.BoardZone.Single(minion => minion.Card.Id == "NX2_036t");
			Assert.Equal(4, token.AttackDamage);
			Assert.Equal(5, token.Health);
			Assert.True(token.IsRush);
			Assert.Equal(2, location.Durability);
			// the server clears the cooldown at the start of the owner's next turn (replays).
			Assert.Equal(turn + 2, location.ReadyTurn);
			Assert.DoesNotContain(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && option.Source == location);

			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2);
			Assert.Contains(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				option.Source == token && option.Target == enemy);
			Assert.DoesNotContain(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && option.Source == location);
		}

		[Fact]
		public void LocationDestructionDoesNotCreateACorpse()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Location location = PlayLocation(game);
			int corpses = game.Player1.Corpses;

			location.Destroy();

			Assert.Equal(corpses, game.Player1.Corpses);
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Id == location.Id);
			Assert.Contains(game.Player1.GraveyardZone, entity => entity.Id == location.Id);
		}

		[Fact]
		public void LocationClonePreservesDurabilityAndCooldownState()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Location location = PlayLocation(game);
			Minion sacrifice = DeathKnightTestHelper.AddMinion(game.Player1);
			PlayerTask activation = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && option.Target == sacrifice);
			Assert.True(game.Process(activation));

			Game clone = game.Clone(resetRandomSeed: false);
			Location cloned = clone.Player1.BoardZone.OfType<Location>().Single();
			Assert.NotSame(location, cloned);
			Assert.Equal(location.Durability, cloned.Durability);
			Assert.Equal(location.ReadyTurn, cloned.ReadyTurn);
			cloned.Destroy();
			Assert.Contains(clone.Player1.GraveyardZone, entity => entity.Id == cloned.Id);
			Assert.Contains(game.Player1.BoardZone, minion => minion.Id == location.Id);
		}

		[Fact]
		public void ActivationRejectsOpponentTargetWrongControllerAndOutOfTurn()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Location location = PlayLocation(game);
			Minion friendly = DeathKnightTestHelper.AddMinion(game.Player1);
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2);
			int durability = location.Durability;

			Assert.False(ActivateLocationTask.Any(game.Player1, location, enemy).Process());
			Assert.False(ActivateLocationTask.Any(game.Player2, location, friendly).Process());
			Assert.Equal(durability, location.Durability);
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.False(ActivateLocationTask.Any(game.Player1, location, friendly).Process());
			Assert.Equal(durability, location.Durability);
		}

		[Fact]
		public void CooldownEndsOnTheNextOwnTurn()
		{
			// was CooldownSkipsNextOwnTurnAndReturnsOnFollowingOwnTurn (ReadyTurn = turn + 4). In
			// In 1,426 recorded games, 453 of 458 cooldown resets (excluding reopens) occur two game turns after the
			// activation, at the start of the owner's next turn (5 come after 3: extra turns).
			Game game = DeathKnightTestHelper.CreateGame();
			Location location = PlayLocation(game);
			Minion first = DeathKnightTestHelper.AddMinion(game.Player1);
			PlayerTask activation = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && option.Target == first);
			Assert.True(game.Process(activation));
			Minion second = DeathKnightTestHelper.AddMinion(game.Player1);
			Assert.DoesNotContain(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && option.Source == location);

			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.Equal(game.Player1, game.CurrentPlayer);
			Assert.Contains(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
				option.Source == location && option.Target == second);
		}

		[Fact]
		public void LocationPlayIsRejectedWhenTheBoardHasNoSlot()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			for (int i = 0; i < Game.MAX_MINIONS_ON_BOARD; i++)
				DeathKnightTestHelper.AddMinion(game.Player1);

			IPlayable source = Generic.DrawCard(game.Player1, Cards.FromId("NX2_036"));
			Assert.DoesNotContain(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && option.Source == source);
		}

		[Fact]
		public void ActivationConsumesDurabilityWhenTargetDeathrattleFillsTheBoard()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Location location = PlayLocation(game);
			for (int i = 0; i < Game.MAX_MINIONS_ON_BOARD - 2; i++)
				DeathKnightTestHelper.AddMinion(game.Player1);
			Minion harvestGolem = DeathKnightTestHelper.AddMinion(game.Player1, "EX1_556");
			Assert.Equal(Game.MAX_MINIONS_ON_BOARD, game.Player1.BoardZone.Count);

			int corpses = game.Player1.Corpses;
			int readyTurn = game.Turn;
			PlayerTask activation = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && option.Source == location &&
				option.Target == harvestGolem);

			Assert.True(game.Process(activation));
			Assert.Equal(corpses + 1, game.Player1.Corpses);
			Assert.Equal(2, location.Durability);
			Assert.Equal(readyTurn + 2, location.ReadyTurn); // owner's next turn
			Assert.Equal(Game.MAX_MINIONS_ON_BOARD, game.Player1.BoardZone.Count);
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Id == "NX2_036t");
		}

		[Fact]
		public void LocationPlayRejectsAnOutOfRangeBoardPositionBeforePayment()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			IPlayable source = Generic.DrawCard(game.Player1, Cards.FromId("NX2_036"));
			int mana = game.Player1.RemainingMana;

			Assert.False(game.Process(PlayCardTask.Any(game.Player1, source, null,
				Game.MAX_MINIONS_ON_BOARD + 1)));
			Assert.Contains(game.Player1.HandZone, entity => entity.Id == source.Id);
			Assert.Equal(mana, game.Player1.RemainingMana);
		}

		private static Location PlayLocation(Game game)
		{
			IPlayable source = Generic.DrawCard(game.Player1, Cards.FromId("NX2_036"));
			PlayerTask option = game.Player1.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD && task.Source == source);
			Assert.True(game.Process(option));
			return Assert.IsType<Location>(game.Player1.BoardZone.Single(minion => minion.Card.Id == "NX2_036"));
		}
	}
}
