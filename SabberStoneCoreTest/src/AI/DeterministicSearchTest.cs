// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Score;
using SabberStoneBasicAI.Search;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCoreTest.AI
{
	public class DeterministicSearchTest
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
				Player1HeroClass = CardClass.PALADIN,
				Player1Deck = CreateBasicPaladinDeck(),
				Player2Name = "PlayerB",
				Player2HeroClass = CardClass.PALADIN,
				Player2Deck = CreateBasicPaladinDeck(),
				FillDecks = false,
				Shuffle = true,
				SkipMulligan = false,
				Logging = false,
				History = false,
				RandomSeed = seed
			};

			var game = new Game(config);
			game.StartGame();
			game.Process(ChooseTask.Mulligan(game.Player1, new List<int>()));
			game.Process(ChooseTask.Mulligan(game.Player2, new List<int>()));
			game.MainReady();
			return game;
		}

		[Fact]
		public void SearchUsesStablePolicyRolloutSeedInsteadOfLiveEngineRng()
		{
			var game = CreateTestGame(100);
			var cloneRng = game.Random.Clone();
			int expectedNext = cloneRng.Next(1000000);

			var request = new SearchRequest
			{
				Game = game,
				PlayerId = game.CurrentPlayer.Id,
				PolicySeed = 42,
				Limits = new SearchLimits { MaxNodes = 10, MaxWidth = 4, MaxActionsPerTurn = 2 }
			};

			var result = DeterministicBeamSearch.Search(request);
			Assert.NotNull(result);

			// Engine RNG must NOT have been advanced or altered by search
			int actualNext = game.Random.Next(1000000);
			Assert.Equal(expectedNext, actualNext);
		}

		[Fact]
		public void SameObservationPolicySeedAndLimitsProduceSameFirstAction()
		{
			var game1 = CreateTestGame(42);
			var game2 = CreateTestGame(42);

			var req1 = new SearchRequest
			{
				Game = game1,
				PlayerId = game1.CurrentPlayer.Id,
				PolicySeed = 999,
				Limits = new SearchLimits { MaxNodes = 50, MaxWidth = 8, MaxActionsPerTurn = 3 }
			};

			var req2 = new SearchRequest
			{
				Game = game2,
				PlayerId = game2.CurrentPlayer.Id,
				PolicySeed = 999,
				Limits = new SearchLimits { MaxNodes = 50, MaxWidth = 8, MaxActionsPerTurn = 3 }
			};

			var res1 = DeterministicBeamSearch.Search(req1);
			var res2 = DeterministicBeamSearch.Search(req2);

			Assert.NotNull(res1.BestActionKey);
			Assert.NotNull(res2.BestActionKey);
			Assert.Equal(res1.BestActionKey.ToActionId(), res2.BestActionKey.ToActionId());
			Assert.Equal(res1.BestScore, res2.BestScore);
			Assert.Equal(res1.TerminationReason, res2.TerminationReason);
		}

		[Fact]
		public void DifferentEngineRngStatesWithSameObservationChooseSameAction()
		{
			var game1 = CreateTestGame(42);
			var game2 = CreateTestGame(42);

			// Advance engine RNG in game2 multiple times
			for (int i = 0; i < 50; i++)
			{
				game2.Random.Next(100);
			}

			// Observations are identical, but live engine RNG states differ
			var req1 = new SearchRequest
			{
				Game = game1,
				PlayerId = game1.CurrentPlayer.Id,
				PolicySeed = 777,
				Limits = new SearchLimits { MaxNodes = 50, MaxWidth = 8, MaxActionsPerTurn = 3 }
			};

			var req2 = new SearchRequest
			{
				Game = game2,
				PlayerId = game2.CurrentPlayer.Id,
				PolicySeed = 777,
				Limits = new SearchLimits { MaxNodes = 50, MaxWidth = 8, MaxActionsPerTurn = 3 }
			};

			var res1 = DeterministicBeamSearch.Search(req1);
			var res2 = DeterministicBeamSearch.Search(req2);

			Assert.Equal(res1.BestActionKey.ToActionId(), res2.BestActionKey.ToActionId());
			Assert.Equal(res1.BestScore, res2.BestScore);
		}

		[Fact]
		public void SearchRestoresRootNextCloneIndexAndGameplayState()
		{
			var game = CreateTestGame(42);
			int optionCount = game.CurrentPlayer.Options().Count;
			int savedCloneIndex = game.NextCloneIndex;
			string savedHash = game.Hash();

			var request = new SearchRequest
			{
				Game = game,
				PlayerId = game.CurrentPlayer.Id,
				PolicySeed = 42,
				Limits = new SearchLimits { MaxNodes = 20, MaxWidth = 4, MaxActionsPerTurn = 2 }
			};

			DeterministicBeamSearch.Search(request);

			Assert.Equal(savedCloneIndex, game.NextCloneIndex);
			Assert.Equal(savedHash, game.Hash());
			Assert.Equal(optionCount, game.CurrentPlayer.Options().Count);
		}

		[Fact]
		public void SearchDoesNotConsumeLiveEngineRngState()
		{
			var game = CreateTestGame(42);
			game.SetRandomSeed(12345);
			int expectedNext = game.Clone(resetRandomSeed: false).Random.Next(100000);

			var request = new SearchRequest
			{
				Game = game,
				PlayerId = game.CurrentPlayer.Id,
				PolicySeed = 999,
				Limits = new SearchLimits { MaxNodes = 30, MaxWidth = 4, MaxActionsPerTurn = 2 }
			};

			DeterministicBeamSearch.Search(request);

			int actualNext = game.Random.Next(100000);
			Assert.Equal(expectedNext, actualNext);
		}

		[Fact]
		public void SearchReturnsRootLegalAction()
		{
			var game = CreateTestGame(42);
			var options = game.CurrentPlayer.Options();

			var request = new SearchRequest
			{
				Game = game,
				PlayerId = game.CurrentPlayer.Id,
				PolicySeed = 42,
				Limits = new SearchLimits { MaxNodes = 50, MaxWidth = 8, MaxActionsPerTurn = 3 }
			};

			var result = DeterministicBeamSearch.Search(request);
			Assert.NotNull(result.BestAction);

			var optionIds = options.Select(PolicyDecision.FormatActionId).ToList();
			Assert.Contains(PolicyDecision.FormatActionId(result.BestAction), optionIds);
		}

		[Fact]
		public void BudgetExhaustionReturnsControlledResult()
		{
			var game = CreateTestGame(42);
			game.Player1.BaseMana = 10;

			var request = new SearchRequest
			{
				Game = game,
				PlayerId = game.CurrentPlayer.Id,
				PolicySeed = 42,
				Limits = new SearchLimits { MaxNodes = 2, MaxWidth = 8, MaxActionsPerTurn = 5 }
			};

			var result = DeterministicBeamSearch.Search(request);
			Assert.NotNull(result);
			Assert.Equal("node_budget", result.TerminationReason);
			Assert.NotNull(result.BestAction);
		}

		[Fact]
		public void EmptyOptionsReturnsControlledResult()
		{
			var game = CreateTestGame(42);
			// Concede player to complete the game and empty options
			game.Process(ConcedeTask.Any(game.Player1));

			var request = new SearchRequest
			{
				Game = game,
				PlayerId = game.Player1.Id,
				PolicySeed = 42
			};

			var result = DeterministicBeamSearch.Search(request);
			Assert.NotNull(result);
			Assert.Equal("empty_options", result.TerminationReason);
			Assert.Null(result.BestAction);
		}

		[Fact]
		public void ChoiceTaskPickRoundTripsDistinctChoices()
		{
			var game = CreateTestGame(42);
			var pickTask = ChooseTask.Pick(game.Player1, 105);

			var key = ActionKey.From(pickTask);
			Assert.Equal(PlayerTaskType.CHOOSE, key.Type);
			Assert.Equal(game.Player1.Id, key.ControllerId);
			Assert.Single(key.ChoiceEntityIds);
			Assert.Equal(105, key.ChoiceEntityIds[0]);

			var resolved = key.Resolve(new List<PlayerTask> { pickTask });
			Assert.Same(pickTask, resolved);

			string actionId = key.ToActionId();
			var fromId = ActionKey.FromActionId(actionId);
			Assert.Equal(key, fromId);
		}

		[Fact]
		public void MulliganChoiceRoundTripsSelectedEntityIds()
		{
			var game = CreateTestGame(42);
			var mulliganTask = ChooseTask.Mulligan(game.Player1, new List<int> { 25, 10, 18 });

			var key = ActionKey.From(mulliganTask);
			Assert.Equal(PlayerTaskType.CHOOSE, key.Type);
			Assert.Equal(game.Player1.Id, key.ControllerId);
			// Must be sorted
			Assert.Equal(new[] { 10, 18, 25 }, key.ChoiceEntityIds);

			var resolved = key.Resolve(new List<PlayerTask> { mulliganTask });
			Assert.Same(mulliganTask, resolved);

			string actionId = key.ToActionId();
			var fromId = ActionKey.FromActionId(actionId);
			Assert.Equal(key, fromId);
		}

		[Fact]
		public void ChoiceUsesSabberStoneOnlySelectorAndRequestsRecalculation()
		{
			var config = new GameConfig
			{
				StartPlayer = 1,
				Player1Name = "PlayerA",
				Player1HeroClass = CardClass.PALADIN,
				Player1Deck = CreateBasicPaladinDeck(),
				Player2Name = "PlayerB",
				Player2HeroClass = CardClass.PALADIN,
				Player2Deck = CreateBasicPaladinDeck(),
				FillDecks = false,
				Shuffle = true,
				SkipMulligan = false,
				Logging = false,
				History = false,
				RandomSeed = 42
			};

			var game = new Game(config);
			game.StartGame();
			// Now game is in Mulligan phase, Choice is active for Player1
			Assert.NotNull(game.CurrentPlayer.Choice);

			var request = new SearchRequest
			{
				Game = game,
				PlayerId = game.CurrentPlayer.Id,
				PolicySeed = 42
			};

			var result = DeterministicBeamSearch.Search(request);
			Assert.NotNull(result);
			Assert.Equal("choice_recalculation", result.TerminationReason);
			Assert.NotNull(result.BestAction);
			Assert.IsType<ChooseTask>(result.BestAction);
		}

		[Fact]
		public void ActionKeyRoundTripsAllSupportedTaskTypes()
		{
			var game = CreateTestGame(42);
			var p1 = game.Player1;

			var card = p1.HandZone.First();
			var target = game.Player2.Hero;

			var tasks = new List<PlayerTask>
			{
				PlayCardTask.Any(p1, card, target, 1, 0, false),
				HeroPowerTask.Any(p1, target, 0, true),
				HeroAttackTask.Any(p1, target, true),
				EndTurnTask.Any(p1),
				ConcedeTask.Any(p1),
				ChooseTask.Pick(p1, 55)
			};

			foreach (var task in tasks)
			{
				var key = ActionKey.From(task);
				Assert.NotNull(key);
				var resolved = key.Resolve(tasks);
				Assert.Same(task, resolved);

				string actionId = key.ToActionId();
				var fromId = ActionKey.FromActionId(actionId);
				Assert.Equal(key, fromId);
			}
		}

		[Fact]
		public void ActionIdIsCanonicalAcrossProcesses()
		{
			var key = new ActionKey
			{
				Type = PlayerTaskType.PLAY_CARD,
				ControllerId = 1,
				SourceEntityId = 12,
				TargetEntityId = 34,
				ChooseOne = 1,
				ZonePosition = 2,
				SkipPrePhase = false,
				ChoiceEntityIds = new List<int>()
			};

			string id = key.ToActionId();
			Assert.Equal("v1|PLAY_CARD|1|12|34|1|2|false|", id);

			var chooseKey = new ActionKey
			{
				Type = PlayerTaskType.CHOOSE,
				ControllerId = 2,
				SourceEntityId = 0,
				TargetEntityId = 0,
				ChooseOne = 0,
				ZonePosition = 0,
				SkipPrePhase = false,
				ChoiceEntityIds = new List<int> { 8, 3, 15 } // unsorted in input
			};

			string chooseId = chooseKey.ToActionId();
			Assert.Equal("v1|CHOOSE|2|0|0|0|0|false|3,8,15", chooseId);
		}

		[Fact]
		public void TerminalStateScoreRespectsPerspectivePlayerIdEvenIfOpponentIsActive()
		{
			// Scenario: EndTurnTask passes active turn to player 2, but player 1 won
			var winObs = new PolicyObservation
			{
				ActivePlayerId = 2,
				PerspectivePlayerId = 1,
				IsGameOver = true,
				WinnerPlayerId = 1
			};
			Assert.Equal(VisibleStateScore.WinScore, VisibleStateScore.Calculate(winObs));

			// Scenario: Player 1 lost
			var lossObs = new PolicyObservation
			{
				ActivePlayerId = 2,
				PerspectivePlayerId = 1,
				IsGameOver = true,
				WinnerPlayerId = 2
			};
			Assert.Equal(VisibleStateScore.LossScore, VisibleStateScore.Calculate(lossObs));

			// Scenario: Tie game
			var tieObs = new PolicyObservation
			{
				ActivePlayerId = 2,
				PerspectivePlayerId = 1,
				IsGameOver = true,
				WinnerPlayerId = null
			};
			Assert.Equal(0, VisibleStateScore.Calculate(tieObs));
		}

		[Fact]
		public void FromActionIdReturnsNullOnCorruptedOrMalformedString()
		{
			Assert.Null(ActionKey.FromActionId(null));
			Assert.Null(ActionKey.FromActionId(string.Empty));
			Assert.Null(ActionKey.FromActionId("v2|PLAY_CARD|1|12|34|1|2|false|"));
			Assert.Null(ActionKey.FromActionId("v1|UNKNOWN_TYPE|1|12|34|1|2|false|"));
			Assert.Null(ActionKey.FromActionId("v1|PLAY_CARD|not_a_number|12|34|1|2|false|"));
			Assert.Null(ActionKey.FromActionId("v1|PLAY_CARD|1|12|34|1|2|false|bad,tokens"));
			Assert.Null(ActionKey.FromActionId("too|few|parts"));
		}

		[Fact]
		public void EvaluatorExceptionIsIsolatedAndFailsOpen()
		{
			var game = CreateTestGame(42);
			var throwingEvaluator = new ThrowingCandidateEvaluator();

			var request = new SearchRequest
			{
				Game = game,
				PlayerId = game.CurrentPlayer.Id,
				PolicySeed = 42,
				Limits = new SearchLimits { MaxNodes = 10, MaxWidth = 2, MaxActionsPerTurn = 1 },
				CandidateEvaluator = throwingEvaluator
			};

			// Must not throw unhandled exception
			var result = DeterministicBeamSearch.Search(request);
			Assert.NotNull(result);
			Assert.NotNull(result.BestAction);
			Assert.Contains("oracle_evaluation_error", result.ReasonCodes);
		}

		[Fact]
		public void CandidateEvaluatorErrorIsPreservedWhileSearchFailsOpen()
		{
			var game = CreateTestGame(42);
			var request = new SearchRequest
			{
				Game = game,
				PlayerId = game.CurrentPlayer.Id,
				PolicySeed = 42,
				Limits = new SearchLimits { MaxNodes = 10, MaxWidth = 2, MaxActionsPerTurn = 1 },
				CandidateEvaluator = new ErrorReturningCandidateEvaluator()
			};

			var result = DeterministicBeamSearch.Search(request);

			Assert.NotNull(result.BestAction);
			Assert.Contains("candidate_evaluator_error", result.ReasonCodes);
			Assert.Equal("oracle_error_provenance", result.Error);
		}

		[Fact]
		public void EngineSimulationExceptionIsControlledFailureAndNotPrunedSilently()
		{
			var game = CreateTestGame(42);
			var request = new SearchRequest
			{
				Game = game,
				PlayerId = game.CurrentPlayer.Id,
				PolicySeed = 42,
				Limits = new SearchLimits { MaxNodes = 10, MaxWidth = 2, MaxActionsPerTurn = 1 },
				SimulationExecutor = (child, task) => throw new InvalidOperationException("engine_simulation_failure")
			};

			var result = DeterministicBeamSearch.Search(request);

			Assert.Null(result.BestAction);
			Assert.Equal("simulation_error", result.TerminationReason);
			Assert.Contains("engine_simulation_failure", result.Error);
			Assert.Contains("simulation_error", result.ReasonCodes);
		}

		[Fact]
		public void PolicyObservationFactoryCorrectlyIdentifiesTiedGameFromGameState()
		{
			var game = CreateTestGame(42);

			// Simulate mutual hero destruction / tied game: both players LOST
			game.Player1.PlayState = PlayState.LOST;
			game.Player2.PlayState = PlayState.LOST;
			game.State = State.COMPLETE;

			var obs = PolicyObservationFactory.Create(game, game.Player1.Id);
			Assert.NotNull(obs);
			Assert.True(obs.IsGameOver);
			Assert.Null(obs.WinnerPlayerId); // Must NOT be Player1 or Player2
			Assert.Equal(0, VisibleStateScore.Calculate(obs)); // Must be tie score (0), not WinScore (+100000)

			// Decisive win for Player1
			game.Player1.PlayState = PlayState.WON;
			game.Player2.PlayState = PlayState.LOST;
			var winObs = PolicyObservationFactory.Create(game, game.Player1.Id);
			Assert.Equal(game.Player1.Id, winObs.WinnerPlayerId);
			Assert.Equal(VisibleStateScore.WinScore, VisibleStateScore.Calculate(winObs));

			// Decisive loss for Player1
			game.Player1.PlayState = PlayState.LOST;
			game.Player2.PlayState = PlayState.WON;
			var lossObs = PolicyObservationFactory.Create(game, game.Player1.Id);
			Assert.Equal(game.Player2.Id, lossObs.WinnerPlayerId);
			Assert.Equal(VisibleStateScore.LossScore, VisibleStateScore.Calculate(lossObs));
		}

		private sealed class ThrowingCandidateEvaluator : ICandidateEvaluator
		{
			public CandidateAdjustment Evaluate(PolicyObservation before, ActionKey actionKey, PolicyObservation after, SearchPathContext context)
			{
				throw new InvalidOperationException("Simulated oracle evaluation failure");
			}
		}

		private sealed class ErrorReturningCandidateEvaluator : ICandidateEvaluator
		{
			public CandidateAdjustment Evaluate(PolicyObservation before, ActionKey actionKey, PolicyObservation after, SearchPathContext context)
			{
				return new CandidateAdjustment
				{
					Value = 0,
					ReasonCodes = new[] { "candidate_evaluator_error" },
					Error = "oracle_error_provenance"
				};
			}
		}
	}
}
