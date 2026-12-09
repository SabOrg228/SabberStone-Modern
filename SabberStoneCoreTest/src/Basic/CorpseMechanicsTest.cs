// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	public class CorpseMechanicsTest
	{
		[Fact]
		public void GhoulChargeDeathAddsOneCorpseToOwner()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.BaseMana = 10;

			PlayerTask heroPower = game.Player1.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.HERO_POWER);
			Assert.True(game.Process(heroPower));
			Assert.Single(game.Player1.BoardZone);

			int corpsesBefore = game.Player1[(GameTag)2186];
			Assert.True(game.Process(EndTurnTask.Any(game.Player1)));

			Assert.Equal(corpsesBefore + 1, game.Player1[(GameTag)2186]);
		}

		[Fact]
		public void ControllerCorpseSpendingIsBoundedAndTracked()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Controller player = game.Player1;

			player.GainCorpses(3);
			Assert.Equal(3, player.Corpses);
			Assert.Equal(0, player.CorpsesSpentThisGame);

			Assert.False(player.TrySpendCorpses(4));
			Assert.Equal(3, player.Corpses);
			Assert.Equal(0, player.CorpsesSpentThisGame);

			Assert.True(player.TrySpendCorpses(2));
			Assert.Equal(1, player.Corpses);
			Assert.Equal(2, player.CorpsesSpentThisGame);
			Assert.Equal(1, player.SpendUpToCorpses(9));
			Assert.Equal(0, player.Corpses);
			Assert.Equal(3, player.CorpsesSpentThisGame);
			Assert.Equal(0, player.SpendUpToCorpses(0));

			Assert.Throws<ArgumentOutOfRangeException>(() => player.GainCorpses(-1));
			Assert.Throws<ArgumentOutOfRangeException>(() => player.TrySpendCorpses(-1));
			Assert.Throws<ArgumentOutOfRangeException>(() => player.SpendUpToCorpses(-1));
			Assert.Equal(0, player.Corpses);
			Assert.Equal(3, player.CorpsesSpentThisGame);
		}

		[Fact]
		public void ControllerCorpseTagsCloneAndRemainIndependent()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.GainCorpses(4);
			Assert.True(game.Player1.TrySpendCorpses(1));

			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(3, clone.Player1.Corpses);
			Assert.Equal(1, clone.Player1.CorpsesSpentThisGame);

			clone.Player1.GainCorpses(2);
			Assert.Equal(5, clone.Player1.Corpses);
			Assert.Equal(3, game.Player1.Corpses);
			Assert.Equal(1, game.Player1.CorpsesSpentThisGame);
		}

		[Fact]
		public void OrdinaryMinionDeathsCreditCurrentControllerWithoutClassGate()
		{
			Game game = DeathKnightTestHelper.CreateGame(CardClass.MAGE, CardClass.HUNTER);
			Minion first = DeathKnightTestHelper.AddMinion(game.Player1);
			Minion second = DeathKnightTestHelper.AddMinion(game.Player2);

			first.Kill();
			second.Kill();

			Assert.Equal(1, game.Player1.Corpses);
			Assert.Equal(1, game.Player2.Corpses);
		}

		[Fact]
		public void ControlledMinionDeathCreditsTheCurrentController()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion minion = DeathKnightTestHelper.AddMinion(game.Player1);
			Controller newController = game.Player2;

			Assert.Equal(TaskState.COMPLETE,
				new ControlTask(EntityType.TARGET).Process(in game, in newController, newController.Hero, minion));
			Assert.Same(newController, minion.Controller);

			minion.Kill();

			Assert.Equal(0, game.Player1.Corpses);
			Assert.Equal(1, game.Player2.Corpses);
		}

		[Fact]
		public void SimultaneousDeathsCreditOneCorpsePerOrdinaryMinion()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion first = DeathKnightTestHelper.AddMinion(game.Player1);
			Minion second = DeathKnightTestHelper.AddMinion(game.Player1);
			first.ToBeDestroyed = true;
			second.ToBeDestroyed = true;

			game.DeathProcessingAndAuraUpdate();

			Assert.Equal(2, game.Player1.Corpses);
			Assert.Equal(2, game.Player1.GraveyardZone.Count);
		}

		[Theory]
		[InlineData("RLK_008t")]
		[InlineData("RLK_061t")]
		[InlineData("RLK_506t")]
		public void RaisedTokensDoNotLeaveCorpses(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion token = DeathKnightTestHelper.AddMinion(game.Player1, cardId);
			Assert.Equal(1, token.Card[GameTag.MINION_DOESNT_CREATE_CORPSE]);

			token.Kill();

			Assert.Equal(0, game.Player1.Corpses);
		}

		[Fact]
		public void SilencedRaisedTokenStillDoesNotLeaveCorpse()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion token = DeathKnightTestHelper.AddMinion(game.Player1, "RLK_008t");
			token.Silence();

			token.Kill();

			Assert.Equal(0, game.Player1.Corpses);
		}

		[Fact]
		public void RebornMinionLeavesOneCorpsePerDeath()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion original = DeathKnightTestHelper.AddMinion(game.Player1, "ULD_205");
			Assert.Equal(1, original[GameTag.REBORN]);

			original.Kill();
			Assert.Equal(1, game.Player1.Corpses);
			Minion reborn = Assert.Single(game.Player1.BoardZone);

			reborn.Kill();

			Assert.Equal(2, game.Player1.Corpses);
			Assert.Equal(2, game.Player1.GraveyardZone.Count);
		}

		[Fact]
		public void TransformAndReturnToHandDoNotCreateDeaths()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion transformed = DeathKnightTestHelper.AddMinion(game.Player1);

			Assert.True(Generic.TransformBlock.Invoke(game.Player1, Cards.FromId("RLK_008t"), transformed));
			Minion raisedToken = Assert.Single(game.Player1.BoardZone);
			raisedToken.Kill();
			Assert.Equal(0, game.Player1.Corpses);

			Minion returned = DeathKnightTestHelper.AddMinion(game.Player1);
			Assert.True(Generic.ReturnToHandBlock.Invoke(game.Player1, returned));
			Assert.Equal(Zone.HAND, returned.Zone.Type);
			Assert.Equal(0, game.Player1.Corpses);
		}

		[Fact]
		public void ActiveFalricDoublesCorpseGainAndSilenceRemovesTheMultiplier()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion falric = DeathKnightTestHelper.AddMinion(game.Player1, "CORE_EDR_003");

			game.Player1.GainCorpses(1);
			Assert.Equal(2, game.Player1.Corpses);

			falric.Silence();
			game.Player1.GainCorpses(1);
			Assert.Equal(3, game.Player1.Corpses);
		}
	}
}
