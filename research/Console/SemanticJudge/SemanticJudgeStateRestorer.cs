// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneSilverfish.Admission;
using SabberStoneCoreConsole.SemanticCritic;
using SabberStoneCoreConsole.Trajectory;

namespace SabberStoneCoreConsole.SemanticJudge
{
	public sealed class SemanticJudgeStateRestoreResult
	{
		private SemanticJudgeStateRestoreResult(SemanticJudgeRestoredState state, string errorCode)
		{
			State = state;
			ErrorCode = errorCode;
		}

		public bool Succeeded => State != null;
		public string ErrorCode { get; }
		public SemanticJudgeDecisionIdentity Identity => State?.Identity;
		public bool ExactObservationMatch => State?.ExactObservationMatch == true;
		public bool ExactLegalActionsMatch => State?.ExactLegalActionsMatch == true;
		public string InputSha256 => State?.InputSha256;
		public string EngineStateSha256 => State?.EngineStateSha256;
		public string RandomStateSha256 => State?.RandomStateSha256;
		public string ReplayPrefixSha256 => State?.ReplayPrefixSha256;
		public string RandomnessStatus => State?.RandomnessStatus;
		public int ReplayedDecisionCount => State?.ReplayedDecisionCount ?? 0;
		public IReadOnlyList<string> LegalActionIds => State?.LegalActionIds;

		internal SemanticJudgeRestoredState State { get; }

		internal static SemanticJudgeStateRestoreResult Success(SemanticJudgeRestoredState state)
		{
			return new SemanticJudgeStateRestoreResult(state, null);
		}

		internal static SemanticJudgeStateRestoreResult Failure(string errorCode)
		{
			return new SemanticJudgeStateRestoreResult(null, errorCode);
		}
	}

	internal sealed class SemanticJudgeRestoredState
	{
		public SemanticJudgeDecisionIdentity Identity { get; set; }
		public SemanticCriticBatchDecision Decision { get; set; }
		public SemanticCriticSlice Slice { get; set; }
		public Game Game { get; set; }
		public IReadOnlyList<PlayerTask> LegalOptions { get; set; }
		public IReadOnlyList<string> LegalActionIds { get; set; }
		public bool ExactObservationMatch { get; set; }
		public bool ExactLegalActionsMatch { get; set; }
		public string InputSha256 { get; set; }
		public string EngineStateSha256 { get; set; }
		public string RandomStateSha256 { get; set; }
		public string ReplayPrefixSha256 { get; set; }
		public string RandomnessStatus { get; set; }
		public int ReplayedDecisionCount { get; set; }
	}

	public static class SemanticJudgeStateRestorer
	{
		private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
		{
			ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
			Formatting = Formatting.None
		};

		public static SemanticJudgeStateRestoreResult Restore(string repositoryRoot, SemanticCriticBatch batch, SemanticCriticBatchDecision decision)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(repositoryRoot) || !Directory.Exists(repositoryRoot) || batch == null || decision == null)
					return SemanticJudgeStateRestoreResult.Failure("restore_input_invalid");
				string root = Path.GetFullPath(repositoryRoot);
				if (!string.Equals(root, batch.RepositoryRoot, StringComparison.OrdinalIgnoreCase))
					return SemanticJudgeStateRestoreResult.Failure("restore_repository_mismatch");
				if (!batch.MatchesDecision(decision, SemanticCriticBatchReader.ComputeDecisionFingerprint(decision)))
					return SemanticJudgeStateRestoreResult.Failure("decision_tampered");
				if (decision.DecisionIndex < 0 || decision.Observation == null || string.IsNullOrWhiteSpace(decision.ChosenActionId))
					return SemanticJudgeStateRestoreResult.Failure("restore_decision_invalid");

				SemanticCriticSliceBuildResult slice = SemanticCriticSliceBuilder.Build(root, batch, decision);
				if (!slice.Succeeded)
					return SemanticJudgeStateRestoreResult.Failure("restore_input_invalid:" + slice.ErrorCode);

				TrajectoryGameRow gameRow = ReadGameRow(batch.CompletedDirectory, decision.GameId);
				if (gameRow == null || !string.Equals(gameRow.BatchId, batch.BatchId, StringComparison.Ordinal) || gameRow.Seed != decision.Seed)
					return SemanticJudgeStateRestoreResult.Failure("game_identity_mismatch");
				Dictionary<string, BenchmarkDeckManifest> manifests = LoadDeckManifests(root, batch.DeckManifestPaths);
				if (!manifests.TryGetValue(gameRow.DeckAId, out BenchmarkDeckManifest deckA) || !manifests.TryGetValue(gameRow.DeckBId, out BenchmarkDeckManifest deckB))
					return SemanticJudgeStateRestoreResult.Failure("deck_manifest_unresolved");
				if (!string.Equals(decision.RulesetId, deckA.RulesetId, StringComparison.Ordinal) || !string.Equals(decision.RulesetId, deckB.RulesetId, StringComparison.Ordinal))
					return SemanticJudgeStateRestoreResult.Failure("ruleset_mismatch");

				Game game = CreateGame(deckA, deckB, decision.Seed);
				if (!game.Process(ChooseTask.Mulligan(game.Player1, new List<int>())) || !game.Process(ChooseTask.Mulligan(game.Player2, new List<int>())))
					return SemanticJudgeStateRestoreResult.Failure("replay_failed_mulligan");
				game.MainReady();

				List<SemanticCriticBatchDecision> prefix = batch.Decisions
					.Where(item => string.Equals(item.GameId, decision.GameId, StringComparison.Ordinal) && item.DecisionIndex < decision.DecisionIndex)
					.OrderBy(item => item.DecisionIndex)
					.ToList();
				if (prefix.Count != decision.DecisionIndex || !prefix.Select(item => item.DecisionIndex).SequenceEqual(Enumerable.Range(0, decision.DecisionIndex)))
					return SemanticJudgeStateRestoreResult.Failure("decision_prefix_missing");

				foreach (SemanticCriticBatchDecision previous in prefix)
				{
					List<PlayerTask> options = game.CurrentPlayer?.Options();
					ActionKey key = ActionKey.FromActionId(previous.ChosenActionId);
					PlayerTask task = key?.Resolve(options);
					if (task == null)
						return SemanticJudgeStateRestoreResult.Failure("replay_action_unresolved");
					if (!game.Process(task))
						return SemanticJudgeStateRestoreResult.Failure("replay_process_failed");
				}

				List<PlayerTask> legalOptions = game.CurrentPlayer?.Options();
				if (legalOptions == null || legalOptions.Count == 0)
					return SemanticJudgeStateRestoreResult.Failure("legal_actions_missing");
				TrajectoryObservation actualObservation = TrajectoryObservationProjector.Project(
					PolicyObservationFactory.Create(game, decision.Observation.PerspectivePlayerId));
				bool observationMatch = DeepEquals(decision.Observation, actualObservation);
				List<TrajectoryAction> actualActions = legalOptions.Select(ToAction).ToList();
				bool legalActionsMatch = decision.LegalActions != null && actualActions.Select(item => item.ActionId).SequenceEqual(decision.LegalActions.Select(item => item.ActionId));
				if (!observationMatch)
					return SemanticJudgeStateRestoreResult.Failure("replay_observation_mismatch");
				if (!legalActionsMatch)
					return SemanticJudgeStateRestoreResult.Failure("replay_legal_actions_mismatch");

				string trajectoryHash = HashFile(Path.Combine(batch.CompletedDirectory, "trajectories.jsonl"));
				var state = new SemanticJudgeRestoredState
				{
					Identity = new SemanticJudgeDecisionIdentity(batch.BatchId, decision.GameId, decision.DecisionIndex, slice.Slice.InputSha256, trajectoryHash, decision.EngineCommit, decision.RulesetId, decision.DataHash),
					Decision = decision,
					Slice = slice.Slice,
					Game = game,
					LegalOptions = legalOptions,
					LegalActionIds = actualActions.Select(item => item.ActionId).ToList(),
					ExactObservationMatch = observationMatch,
					ExactLegalActionsMatch = legalActionsMatch,
					InputSha256 = slice.Slice.InputSha256,
					EngineStateSha256 = HashText(game.Hash()),
					RandomStateSha256 = ProbeRandom(game),
					ReplayPrefixSha256 = HashText(string.Join("\n", prefix.Select(item => item.DecisionIndex.ToString(CultureInfo.InvariantCulture) + "|" + item.ChosenActionId))),
					RandomnessStatus = "replay_exact",
					ReplayedDecisionCount = prefix.Count
				};
				return SemanticJudgeStateRestoreResult.Success(state);
			}
			catch (ArgumentException ex)
			{
				return SemanticJudgeStateRestoreResult.Failure(ex.Message);
			}
			catch (IOException)
			{
				return SemanticJudgeStateRestoreResult.Failure("restore_read_failed");
			}
			catch (UnauthorizedAccessException)
			{
				return SemanticJudgeStateRestoreResult.Failure("restore_read_failed");
			}
			catch (Exception ex)
			{
				return SemanticJudgeStateRestoreResult.Failure("restore_exception:" + ex.GetType().Name);
			}
		}

		private static Game CreateGame(BenchmarkDeckManifest deckA, BenchmarkDeckManifest deckB, long seed)
		{
			if (!Enum.TryParse(deckA.HeroClass, true, out CardClass heroA) || !Enum.TryParse(deckB.HeroClass, true, out CardClass heroB))
				throw new ArgumentException("hero_class_invalid");
			var config = new GameConfig
			{
				StartPlayer = 1,
				Player1Name = "PlayerA",
				Player1HeroClass = heroA,
				Player1Deck = deckA.CardIds.Select(Cards.FromId).ToList(),
				Player2Name = "PlayerB",
				Player2HeroClass = heroB,
				Player2Deck = deckB.CardIds.Select(Cards.FromId).ToList(),
				FillDecks = false,
				Shuffle = true,
				SkipMulligan = false,
				Logging = false,
				History = false,
				RandomSeed = seed
			};
			var game = new Game(config);
			game.StartGame();
			return game;
		}

		private static Dictionary<string, BenchmarkDeckManifest> LoadDeckManifests(string root, IReadOnlyList<string> paths)
		{
			var result = new Dictionary<string, BenchmarkDeckManifest>(StringComparer.Ordinal);
			foreach (string path in paths ?? Array.Empty<string>())
			{
				BenchmarkDeckManifest manifest = CardAdmissionCatalog.LoadManifest(path);
				AdmissionReport admission = CardAdmissionCatalog.Admit(manifest, root);
				if (!admission.Trusted)
					throw new ArgumentException("deck_admission_failed:" + string.Join(";", admission.FailureReasons));
				if (manifest == null || string.IsNullOrWhiteSpace(manifest.DeckId) || result.ContainsKey(manifest.DeckId))
					throw new ArgumentException("deck_manifest_invalid");
				result.Add(manifest.DeckId, manifest);
			}
			return result;
		}

		private static TrajectoryGameRow ReadGameRow(string completedDirectory, string gameId)
		{
			string path = Path.Combine(completedDirectory, "games.jsonl");
			foreach (string line in File.ReadLines(path))
			{
				TrajectoryGameRow row = JsonConvert.DeserializeObject<TrajectoryGameRow>(line, Json);
				if (row != null && string.Equals(row.GameId, gameId, StringComparison.Ordinal))
					return row;
			}
			return null;
		}

		private static TrajectoryAction ToAction(PlayerTask task)
		{
			ActionKey key = ActionKey.From(task);
			return new TrajectoryAction
			{
				Ordinal = 0,
				ActionId = key.ToActionId(),
				Type = key.Type.ToString(),
				ControllerId = key.ControllerId,
				SourceEntityId = key.SourceEntityId,
				TargetEntityId = key.TargetEntityId,
				ChooseOne = key.ChooseOne,
				ZonePosition = key.ZonePosition,
				SkipPrePhase = key.SkipPrePhase,
				ChoiceEntityIds = key.ChoiceEntityIds.ToList()
			};
		}

		private static bool DeepEquals(TrajectoryObservation expected, TrajectoryObservation actual)
		{
			JToken expectedJson = JToken.Parse(JsonConvert.SerializeObject(expected, Json));
			JToken actualJson = JToken.Parse(JsonConvert.SerializeObject(actual, Json));
			return JToken.DeepEquals(expectedJson, actualJson);
		}

		private static string ProbeRandom(Game game)
		{
			var random = game.Random.Clone();
			var values = new long[8];
			for (int index = 0; index < values.Length; index++)
				values[index] = random.NextLong();
			return HashText(string.Join(",", values.Select(value => value.ToString(CultureInfo.InvariantCulture))));
		}

		private static string HashFile(string path)
		{
			using (FileStream stream = File.OpenRead(path))
				return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
		}

		private static string HashText(string value)
		{
			return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value ?? string.Empty))).ToLowerInvariant();
		}
	}
}
