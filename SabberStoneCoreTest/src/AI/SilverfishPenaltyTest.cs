// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Xunit;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneSilverfish.Adapter;
using SabberStoneSilverfish.Compatibility;
using SabberStoneSilverfish.Oracle;

namespace SabberStoneCoreTest.AI
{
	public class SilverfishPenaltyTest
	{
		private static List<Card> CreateBasicPaladinDeck()
		{
			return new List<Card>
			{
				Cards.FromName("Blessing of Might"),
				Cards.FromName("Blessing of Might"),
				Cards.FromName("Gnomish Inventor"),
				Cards.FromName("Gnomish Inventor"),
				Cards.FromName("Goldshire Footman"),
				Cards.FromName("Goldshire Footman"),
				Cards.FromName("Hammer of Wrath"),
				Cards.FromName("Hammer of Wrath"),
				Cards.FromName("Hand of Protection"),
				Cards.FromName("Hand of Protection"),
				Cards.FromName("Holy Light"),
				Cards.FromName("Holy Light"),
				Cards.FromName("Ironforge Rifleman"),
				Cards.FromName("Ironforge Rifleman"),
				Cards.FromName("Light's Justice"),
				Cards.FromName("Light's Justice"),
				Cards.FromName("Lord of the Arena"),
				Cards.FromName("Lord of the Arena"),
				Cards.FromName("Nightblade"),
				Cards.FromName("Nightblade"),
				Cards.FromName("Raid Leader"),
				Cards.FromName("Raid Leader"),
				Cards.FromName("Stonetusk Boar"),
				Cards.FromName("Stonetusk Boar"),
				Cards.FromName("Stormpike Commando"),
				Cards.FromName("Stormpike Commando"),
				Cards.FromName("Stormwind Champion"),
				Cards.FromName("Stormwind Champion"),
				Cards.FromName("Stormwind Knight"),
				Cards.FromName("Stormwind Knight")
			};
		}

		private static Game CreateTestGame(long seed)
		{
			var config = new GameConfig
			{
				StartPlayer = 1,
				Player1Name = "PlayerA",
				Player2Name = "PlayerB",
				Player1HeroClass = CardClass.PALADIN,
				Player2HeroClass = CardClass.PALADIN,
				Player1Deck = CreateBasicPaladinDeck(),
				Player2Deck = CreateBasicPaladinDeck(),
				FillDecks = false,
				Shuffle = false,
				SkipMulligan = true,
				RandomSeed = (int)seed
			};

			var game = new Game(config);
			game.StartGame();
			return game;
		}

		[Fact]
		public void OracleScoresLegalMinionAttack()
		{
			var obs = new PolicyObservation
			{
				ActivePlayerId = 1,
				PerspectivePlayerId = 1,
				FriendlyHero = new PolicyHeroView { EntityId = 1, Health = 30 },
				OpponentHero = new PolicyHeroView { EntityId = 2, Health = 30 },
				FriendlyBoard = new List<PolicyMinionView>
				{
					new PolicyMinionView { EntityId = 55, CardId = "CS2_173", Attack = 2, Health = 1, CanAttack = true }
				},
				OpponentBoard = new List<PolicyMinionView>()
			};

			var actionKey = new ActionKey
			{
				Type = PlayerTaskType.MINION_ATTACK,
				ControllerId = 1,
				SourceEntityId = 55,
				TargetEntityId = 2
			};

			var oracle = new SilverfishPenaltyOracle();
			var pathCtx = new SearchPathContext
			{
				RolloutIndex = 0,
				ActionPath = new List<ActionKey> { actionKey }
			};

			var adj = oracle.Evaluate(obs, actionKey, obs, pathCtx);
			Assert.NotNull(adj);
			Assert.True(adj.Value >= 0);
			Assert.Null(adj.Error);
		}

		[Fact]
		public void OracleScoresLegalCardPlay()
		{
			var game = CreateTestGame(42);
			var obs = PolicyObservationFactory.Create(game, game.CurrentPlayer.Id);
			Assert.NotEmpty(obs.FriendlyHand);

			var handCard = obs.FriendlyHand[0];
			var actionKey = new ActionKey
			{
				Type = PlayerTaskType.PLAY_CARD,
				ControllerId = 1,
				SourceEntityId = handCard.EntityId,
				TargetEntityId = 0
			};

			var oracle = new SilverfishPenaltyOracle();
			var pathCtx = new SearchPathContext
			{
				RolloutIndex = 0,
				ActionPath = new List<ActionKey> { actionKey }
			};

			var adj = oracle.Evaluate(obs, actionKey, obs, pathCtx);
			Assert.NotNull(adj);
			Assert.Null(adj.Error);
		}

		[Fact]
		public void OracleDoesNotExecutePlayfieldSimulation()
		{
			var game = CreateTestGame(42);
			var obsBefore = PolicyObservationFactory.Create(game, game.CurrentPlayer.Id);
			int initialFriendlyHandCount = obsBefore.FriendlyHand.Count;
			int initialCurrentMana = obsBefore.CurrentMana;
			int initialCloneIndex = game.NextCloneIndex;

			var actionKey = new ActionKey
			{
				Type = PlayerTaskType.END_TURN,
				ControllerId = 1,
				SourceEntityId = 0,
				TargetEntityId = 0
			};

			var oracle = new SilverfishPenaltyOracle();
			var pathCtx = new SearchPathContext
			{
				RolloutIndex = 0,
				ActionPath = new List<ActionKey> { actionKey }
			};

			var adj = oracle.Evaluate(obsBefore, actionKey, obsBefore, pathCtx);
			Assert.NotNull(adj);

			// Game and observation remain completely unmutated: no simulation occurred
			Assert.Equal(initialFriendlyHandCount, obsBefore.FriendlyHand.Count);
			Assert.Equal(initialCurrentMana, obsBefore.CurrentMana);
			Assert.Equal(initialCloneIndex, game.NextCloneIndex);
		}

		[Fact]
		public void OracleExceptionReturnsGenericFallback()
		{
			var oracle = new SilverfishPenaltyOracle();

			// Calling EvaluateAction with invalid/null context returns safe GenericFallback
			var res = oracle.EvaluateAction(null, null, null);
			Assert.NotNull(res);
			Assert.True(res.UsedGenericFallback);
			Assert.Equal(0, res.Value);
			Assert.Contains("generic_fallback", res.ReasonCodes);
		}

		[Fact]
		public void PenaltyAboveThresholdDoesNotRemoveLegalAction()
		{
			// Construct a board with Leeroy Jenkins attacking a Whelp
			var oracle = new SilverfishPenaltyOracle();

			var board = new SilverfishBoardView
			{
				ActivePlayerId = 1,
				PerspectivePlayerId = 1,
				Turn = 1,
				Step = 1,
				BaseMana = 5,
				CurrentMana = 5,
				FriendlyHero = new SilverfishHeroView { EntityId = 1, Health = 30 },
				OpponentHero = new SilverfishHeroView { EntityId = 2, Health = 30 },
				FriendlyBoard = new List<SilverfishMinionView>
				{
					new SilverfishMinionView
					{
						EntityId = 10,
						CardId = "EX1_116", // Leeroy Jenkins
						Attack = 6,
						Health = 2,
						MaxHealth = 2,
						CanAttack = true,
						Resolution = SilverfishCardResolver.Resolve("EX1_116")
					}
				},
				OpponentBoard = new List<SilverfishMinionView>
				{
					new SilverfishMinionView
					{
						EntityId = 20,
						CardId = "EX1_116t", // Whelp
						Attack = 1,
						Health = 1,
						MaxHealth = 1,
						Resolution = SilverfishCardResolver.Resolve("EX1_116t")
					}
				},
				FriendlyHand = new List<SilverfishHandCardView>()
			};

			var action = new SilverfishActionView
			{
				ActionKey = new ActionKey
				{
					Type = PlayerTaskType.MINION_ATTACK,
					ControllerId = 1,
					SourceEntityId = 10,
					TargetEntityId = 20
				},
				Type = PlayerTaskType.MINION_ATTACK,
				ControllerId = 1,
				SourceEntityId = 10,
				TargetEntityId = 20,
				SourceCardResolution = SilverfishCardResolver.Resolve("EX1_116"),
				IsValid = true
			};

			var res = oracle.EvaluateAction(board, action, board);
			Assert.NotNull(res);
			// Leeroy attacking Whelp produces 500 penalty in Silverfish PenaltyManager
			Assert.True(res.Value >= 500);
			// Crucial invariant: high penalty does NOT discard the action
			Assert.False(res.UsedGenericFallback);
			Assert.Null(res.Error);
		}

		[Fact]
		public void UnknownCardReturnsGenericFallback()
		{
			var oracle = new SilverfishPenaltyOracle();

			var board = new SilverfishBoardView
			{
				ActivePlayerId = 1,
				PerspectivePlayerId = 1,
				FriendlyHero = new SilverfishHeroView { EntityId = 1, Health = 30 },
				OpponentHero = new SilverfishHeroView { EntityId = 2, Health = 30 },
				FriendlyBoard = new List<SilverfishMinionView>(),
				OpponentBoard = new List<SilverfishMinionView>(),
				FriendlyHand = new List<SilverfishHandCardView>()
			};

			var action = new SilverfishActionView
			{
				ActionKey = new ActionKey
				{
					Type = PlayerTaskType.PLAY_CARD,
					ControllerId = 1,
					SourceEntityId = 999,
					TargetEntityId = 0
				},
				Type = PlayerTaskType.PLAY_CARD,
				ControllerId = 1,
				SourceEntityId = 999,
				TargetEntityId = 0,
				SourceCardResolution = SilverfishCardResolver.Resolve("CUSTOM_UNKNOWN_999"),
				IsValid = true
			};

			var res = oracle.EvaluateAction(board, action, board);
			Assert.NotNull(res);
			Assert.True(res.UsedGenericFallback);
			Assert.Equal(0, res.Value);
			Assert.Contains("unmapped_card", res.ReasonCodes);
		}

		[Fact]
		public async Task OracleIsNotCalledConcurrentlyInPrototypeMode()
		{
			var oracle = new SilverfishPenaltyOracle();
			var game = CreateTestGame(42);
			var obs = PolicyObservationFactory.Create(game, game.CurrentPlayer.Id);

			var actionKey = new ActionKey
			{
				Type = PlayerTaskType.END_TURN,
				ControllerId = 1,
				SourceEntityId = 0,
				TargetEntityId = 0
			};

			var pathCtx = new SearchPathContext
			{
				RolloutIndex = 0,
				ActionPath = new List<ActionKey> { actionKey }
			};

			// Run 20 concurrent evaluations on the oracle to verify prototype singleton lock safety
			var tasks = Enumerable.Range(0, 20).Select(_ => Task.Run(() =>
			{
				var adj = oracle.Evaluate(obs, actionKey, obs, pathCtx);
				Assert.NotNull(adj);
				Assert.Null(adj.Error);
			})).ToArray();

			await Task.WhenAll(tasks);
		}

		[Fact]
		public void OracleImplementsBasicAiCandidateEvaluatorWithoutReverseProjectReference()
		{
			// 1. SilverfishPenaltyOracle implements ICandidateEvaluator
			Assert.True(typeof(ICandidateEvaluator).IsAssignableFrom(typeof(SilverfishPenaltyOracle)));

			// 2. SabberStoneBasicAI does NOT have a reference to SabberStoneSilverfish
			var basicAiAssembly = typeof(ICandidateEvaluator).Assembly;
			var referencedAssemblies = basicAiAssembly.GetReferencedAssemblies();
			Assert.DoesNotContain(referencedAssemblies, a => a.Name == "SabberStoneSilverfish");

			// 3. Oracle evaluates candidate adjustment without exceptions
			var oracle = new SilverfishPenaltyOracle();
			var game = CreateTestGame(42);
			var obs = PolicyObservationFactory.Create(game, game.CurrentPlayer.Id);
			var actionKey = new ActionKey
			{
				Type = PlayerTaskType.END_TURN,
				ControllerId = 1,
				SourceEntityId = 0,
				TargetEntityId = 0
			};

			var pathCtx = new SearchPathContext
			{
				RolloutIndex = 0,
				ActionPath = new List<ActionKey> { actionKey }
			};

			var adj = ((ICandidateEvaluator)oracle).Evaluate(obs, actionKey, obs, pathCtx);
			Assert.NotNull(adj);
		}
	}
}
