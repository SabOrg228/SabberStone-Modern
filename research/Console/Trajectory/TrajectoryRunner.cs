// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneSilverfish.Admission;

namespace SabberStoneCoreConsole.Trajectory
{
	public static class TrajectoryRunner
	{
		private static readonly JsonSerializerSettings CanonicalJson = new JsonSerializerSettings
		{
			ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
			Formatting = Formatting.None
		};

		public static TrajectoryRunResult Run(TrajectoryRunOptions options)
		{
			var result = new TrajectoryRunResult();
			try
			{
				ValidateOptions(options);
				string root = Path.GetFullPath(options.RepositoryRoot);
				BenchmarkDeckManifest deckA = CardAdmissionCatalog.LoadManifest(options.DeckAPath);
				BenchmarkDeckManifest deckB = CardAdmissionCatalog.LoadManifest(options.DeckBPath);
				AdmissionReport admissionA = CardAdmissionCatalog.Admit(deckA, root);
				AdmissionReport admissionB = CardAdmissionCatalog.Admit(deckB, root);
				if (!admissionA.Trusted || !admissionB.Trusted)
					return Failed(result, "admission_failed", string.Join("; ", admissionA.FailureReasons.Concat(admissionB.FailureReasons)));

				result.EngineCommit = ResolveEngineCommit();
				result.EngineDirty = ResolveEngineDirty();
				result.DataHash = ResolveDataHash(root, options.DeckAPath, options.DeckBPath);
				result.BatchId = BuildBatchId(options, deckA, deckB, result.EngineCommit, result.DataHash);

				for (int index = 0; index < options.Batch; index++)
				{
					TrajectoryGameRow game = RunGame(options, deckA, deckB, result, index);
					result.Games.Add(game);
					if (!string.IsNullOrEmpty(game.ErrorCode))
						return Failed(result, game.ErrorCode, game.ErrorCode);
				}

				result.CanonicalTrajectoriesJsonl = SerializeJsonl(result.Decisions);
				result.CanonicalGamesJsonl = SerializeJsonl(result.Games);
				result.MetricsJson = JsonConvert.SerializeObject(new
				{
					batch_id = result.BatchId,
					games = result.Games.Count,
					actions = result.Games.Sum(game => game.Actions),
					decisions = result.Decisions.Count,
					latency_ms = (double?)null,
					latency_reason = "canonical_runner_does_not_persist_wall_clock_telemetry"
				}, CanonicalJson);
				result.Succeeded = true;
				return result;
			}
			catch (Exception ex)
			{
				return Failed(result, "runner_exception", ex.GetType().Name + ": " + ex.Message);
			}
		}

		private static TrajectoryGameRow RunGame(TrajectoryRunOptions options, BenchmarkDeckManifest deckA, BenchmarkDeckManifest deckB, TrajectoryRunResult result, int index)
		{
			long gameSeed = options.Seed + index / 4;
			bool swapDecks = index % 4 >= 2;
			bool swapPolicies = index % 4 == 1 || index % 4 == 3;
			BenchmarkDeckManifest player1Deck = swapDecks ? deckB : deckA;
			BenchmarkDeckManifest player2Deck = swapDecks ? deckA : deckB;
			string player1PolicyName = swapPolicies ? options.OpponentPolicy : options.Policy;
			string player2PolicyName = swapPolicies ? options.Policy : options.OpponentPolicy;
			string gameId = "g" + index.ToString("D6", CultureInfo.InvariantCulture) + "-" + gameSeed.ToString(CultureInfo.InvariantCulture);
			var gameRow = new TrajectoryGameRow
			{
				BatchId = result.BatchId,
				GameId = gameId,
				Seed = gameSeed,
				DeckAId = player1Deck.DeckId,
				DeckBId = player2Deck.DeckId
			};

			var config = new GameConfig
			{
				StartPlayer = 1,
				Player1Name = "PlayerA",
				Player1HeroClass = ParseClass(player1Deck.HeroClass),
				Player1Deck = BuildDeck(player1Deck),
				Player2Name = "PlayerB",
				Player2HeroClass = ParseClass(player2Deck.HeroClass),
				Player2Deck = BuildDeck(player2Deck),
				FillDecks = false,
				Shuffle = true,
				SkipMulligan = false,
				Logging = false,
				History = false,
				RandomSeed = unchecked((int)gameSeed)
			};

			try
			{
				var game = new Game(config);
				if (!StartWithFullKeep(game))
					return FailGame(gameRow, "process_failed_mulligan");

				IActionPolicy policy1 = Program.CreatePolicy(player1PolicyName, DerivePolicySeed(options.PolicySeed, gameSeed, player1PolicyName), ToLimits(options));
				IActionPolicy policy2 = Program.CreatePolicy(player2PolicyName, DerivePolicySeed(options.PolicySeed, gameSeed, player2PolicyName), ToLimits(options));
				gameRow.Player1PolicyId = policy1.PolicyId;
				gameRow.Player2PolicyId = policy2.PolicyId;

				int actions = 0;
				int decisionIndex = 0;
				var stopwatch = Stopwatch.StartNew();
				// Check elapsed time between actions. An action already in progress runs to completion.
				while (game.State != State.COMPLETE)
				{
					if (actions >= options.MaxActions)
						break;
					if (game.Turn > options.MaxTurns)
						break;
					if (stopwatch.Elapsed.TotalSeconds > options.MaxGameSeconds)
						break;

					Controller controller = game.CurrentPlayer;
					IActionPolicy policy = controller.Id == game.Player1.Id ? policy1 : policy2;
					List<PlayerTask> legalOptions = controller.Options();
					List<TrajectoryAction> legalActions = legalOptions.Select((task, ordinal) => ToAction(task, ordinal)).ToList();
					if (legalActions.Count == 0 || legalActions.Select(action => action.ActionId).Distinct(StringComparer.Ordinal).Count() != legalActions.Count)
						return FailGame(gameRow, "invalid_legal_actions");

					string failure = SelectAction(game, policy, legalOptions, out var decision, out var matched);
					if (failure != null)
						return FailGame(gameRow, failure);

					int perspectiveId = controller.Id;
					var row = new TrajectoryDecisionRow
					{
						EngineCommit = result.EngineCommit,
						EngineDirty = result.EngineDirty,
						RulesetId = deckA.RulesetId,
						DataHash = result.DataHash,
						BatchId = result.BatchId,
						GameId = gameId,
						DecisionIndex = decisionIndex++,
						Seed = gameSeed,
						PolicyId = policy.PolicyId,
						PolicySeed = DerivePolicySeed(options.PolicySeed, gameSeed, policy == policy1 ? player1PolicyName : player2PolicyName),
						Provenance = new TrajectoryProvenance
						{
							EngineCommit = result.EngineCommit,
							EngineDirty = result.EngineDirty,
							RulesetId = deckA.RulesetId,
							DataHash = result.DataHash,
							DeckManifestHashes = new Dictionary<string, string>
							{
								[deckA.DeckId] = HashFile(options.DeckAPath),
								[deckB.DeckId] = HashFile(options.DeckBPath)
							},
							MaxActions = options.MaxActions,
							MaxTurns = options.MaxTurns,
							MaxGameSeconds = options.MaxGameSeconds,
							SearchWidth = options.SearchWidth,
							SearchNodes = options.SearchNodes
						},
						Observation = TrajectoryObservationProjector.Project(PolicyObservationFactory.Create(game, perspectiveId)),
						LegalActions = legalActions,
						ChosenActionId = decision.ActionId,
						LabelProvenance = ToLabelProvenance(policy.PolicyId, decision)
					};

					if (!game.Process(matched))
						return FailGame(gameRow, "process_failed_action");
					row.Events.Add(new TrajectoryEvent
					{
						Observation = TrajectoryObservationProjector.Project(PolicyObservationFactory.Create(game, perspectiveId))
					});
					result.Decisions.Add(row);
					actions++;
				}

				string termination = game.State == State.COMPLETE ? "completed"
					: actions >= options.MaxActions ? "action_limit"
					: game.Turn > options.MaxTurns ? "turn_limit"
					: "game_time_limit";
				TrajectoryOutcome outcome = CreateOutcome(game, termination, game.Player1.Id);
				foreach (TrajectoryDecisionRow row in result.Decisions.Where(row => row.GameId == gameId))
					row.Outcome = CreateOutcome(game, termination, row.Observation.PerspectivePlayerId);

				gameRow.Actions = actions;
				gameRow.Turns = game.Turn;
				gameRow.Decisions = decisionIndex;
				gameRow.Outcome = outcome;
				return gameRow;
			}
			catch (Exception ex)
			{
				return FailGame(gameRow, "engine_exception:" + ex.GetType().Name);
			}
		}

		private static TrajectoryGameRow FailGame(TrajectoryGameRow game, string errorCode)
		{
			game.ErrorCode = errorCode;
			game.Outcome = new TrajectoryOutcome { PerspectiveResult = "incomplete", TerminationReason = errorCode, Completed = false };
			return game;
		}

		internal static bool StartWithFullKeep(Game game)
		{
			game.StartGame();
			if (!game.Process(ChooseTask.Mulligan(game.Player1, new List<int>())) ||
				!game.Process(ChooseTask.Mulligan(game.Player2, new List<int>())))
				return false;
			game.MainReady();
			return true;
		}

		internal static string SelectAction(Game game, IActionPolicy policy, List<PlayerTask> legal,
			out PolicyDecision decision, out PlayerTask matched)
		{
			matched = null;
			decision = null;
			try
			{
				decision = policy.Decide(game);
			}
			catch (Exception ex)
			{
				return "policy_exception:" + ex.GetType().Name;
			}
			if (decision?.Action == null || string.IsNullOrEmpty(decision.ActionId))
				return "policy_no_action";
			foreach (var task in legal)
			{
				if (PolicyDecision.FormatActionId(task) != decision.ActionId)
					continue;
				if (matched != null)
					return "illegal_action";
				matched = task;
			}
			return matched == null ? "illegal_action" : null;
		}

		public static TrajectoryOutcome CreateOutcome(Game game, string terminationReason, int perspectivePlayerId)
		{
			int? winner = game.Player1.PlayState == PlayState.WON ? game.Player1.Id
				: game.Player2.PlayState == PlayState.WON ? game.Player2.Id : (int?)null;
			bool completed = game.State == State.COMPLETE;
			return new TrajectoryOutcome
			{
				WinnerPlayerId = winner,
				PerspectiveResult = !completed ? "incomplete" : !winner.HasValue ? "draw" : winner.Value == perspectivePlayerId ? "win" : "loss",
				TerminationReason = terminationReason,
				Completed = completed
			};
		}

		internal static TrajectoryAction ToAction(PlayerTask task, int ordinal)
		{
			ActionKey key = ActionKey.From(task);
			return new TrajectoryAction
			{
				Ordinal = ordinal, ActionId = key.ToActionId(), Type = key.Type.ToString(), ControllerId = key.ControllerId,
				SourceEntityId = key.SourceEntityId, TargetEntityId = key.TargetEntityId, ChooseOne = key.ChooseOne,
				ZonePosition = key.ZonePosition, SkipPrePhase = key.SkipPrePhase, ChoiceEntityIds = key.ChoiceEntityIds.ToList()
			};
		}

		private static TrajectoryLabelProvenance ToLabelProvenance(string policyId, PolicyDecision decision)
		{
			return new TrajectoryLabelProvenance
			{
				LabelSource = policyId == "random_v1" ? "random_sample" : "heuristic_ranked",
				IsOptimal = false,
				Score = decision.Score,
				Penalty = decision.Penalty,
				EvaluatedNodes = decision.EvaluatedNodes,
				ReasonCodes = decision.ReasonCodes?.OrderBy(code => code, StringComparer.Ordinal).ToList() ?? new List<string>()
			};
		}

		private static List<Card> BuildDeck(BenchmarkDeckManifest manifest)
		{
			return manifest.CardIds.Select(Cards.FromId).ToList();
		}

		private static CardClass ParseClass(string value)
		{
			if (!Enum.TryParse(value, true, out CardClass parsed))
				throw new ArgumentException("unknown_hero_class:" + value);
			return parsed;
		}

		private static SearchLimits ToLimits(TrajectoryRunOptions options)
		{
			return new SearchLimits { MaxActionsPerTurn = 10, MaxWidth = options.SearchWidth, MaxNodes = options.SearchNodes, MaxDecisionMilliseconds = null };
		}

		private static long DerivePolicySeed(long baseSeed, long gameSeed, string policyName)
		{
			byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(baseSeed.ToString(CultureInfo.InvariantCulture) + "|" + gameSeed.ToString(CultureInfo.InvariantCulture) + "|" + policyName));
			return BitConverter.ToInt32(bytes, 0);
		}

		private static string BuildBatchId(TrajectoryRunOptions options, BenchmarkDeckManifest deckA, BenchmarkDeckManifest deckB, string engineCommit, string dataHash)
		{
			string input = string.Join("\n", new[]
			{
				"sabberstone.trajectory.v1", engineCommit, dataHash, deckA.RulesetId, deckA.DeckId, deckB.DeckId, HashFile(options.DeckAPath), HashFile(options.DeckBPath), options.Policy, options.OpponentPolicy,
				options.Seed.ToString(CultureInfo.InvariantCulture), options.PolicySeed.ToString(CultureInfo.InvariantCulture), options.Batch.ToString(CultureInfo.InvariantCulture),
				options.MaxActions.ToString(CultureInfo.InvariantCulture), options.MaxTurns.ToString(CultureInfo.InvariantCulture), options.MaxGameSeconds.ToString(CultureInfo.InvariantCulture),
				options.SearchWidth.ToString(CultureInfo.InvariantCulture), options.SearchNodes.ToString(CultureInfo.InvariantCulture)
			});
			return "trajectory-" + ToHex(SHA256.HashData(Encoding.UTF8.GetBytes(input))).Substring(0, 20);
		}

		private static string ResolveDataHash(string root, string deckAPath, string deckBPath)
		{
			return TrajectoryDataFingerprint.Compute(root, deckAPath, deckBPath);
		}

		private static string HashFile(string path)
		{
			using (var stream = File.OpenRead(path))
				return ToHex(SHA256.HashData(stream));
		}

		private static string SerializeJsonl<T>(IEnumerable<T> values)
		{
			return string.Join("\n", values.Select(value => JsonConvert.SerializeObject(value, CanonicalJson)));
		}

		private static string ToHex(byte[] bytes)
		{
			return BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
		}

		private static void ValidateOptions(TrajectoryRunOptions options)
		{
			if (options == null || string.IsNullOrWhiteSpace(options.RepositoryRoot) || !Directory.Exists(options.RepositoryRoot)) throw new ArgumentException("repository_root_required");
			if (string.IsNullOrWhiteSpace(options.DeckAPath) || string.IsNullOrWhiteSpace(options.DeckBPath) || !File.Exists(options.DeckAPath) || !File.Exists(options.DeckBPath)) throw new ArgumentException("deck_manifest_required");
			if (options.Batch <= 0 || options.Batch > 1000 || options.MaxActions <= 0 || options.MaxTurns <= 0 || options.MaxGameSeconds <= 0 || options.SearchWidth <= 0 || options.SearchNodes <= 0) throw new ArgumentException("positive_budgets_required");
			// A batch can hold at most 1000 games in memory.
		}

		private static TrajectoryRunResult Failed(TrajectoryRunResult result, string code, string message)
		{
			result.Succeeded = false;
			result.ErrorCode = code;
			result.ErrorMessage = message;
			return result;
		}

		private static string ResolveEngineCommit()
		{
			var info = new ProcessStartInfo("git", "rev-parse HEAD") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
			using (Process process = Process.Start(info))
			{
				string output = process.StandardOutput.ReadToEnd().Trim();
				process.WaitForExit(5000);
				if (process.ExitCode != 0 || string.IsNullOrEmpty(output)) throw new InvalidOperationException("engine_commit_unavailable");
				return output;
			}
		}

		private static bool ResolveEngineDirty()
		{
			var info = new ProcessStartInfo("git", "status --porcelain") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
			using (Process process = Process.Start(info))
			{
				string output = process.StandardOutput.ReadToEnd();
				process.WaitForExit(5000);
				if (process.ExitCode != 0) throw new InvalidOperationException("engine_dirty_unavailable");
				return !string.IsNullOrWhiteSpace(output);
			}
		}
	}
}
