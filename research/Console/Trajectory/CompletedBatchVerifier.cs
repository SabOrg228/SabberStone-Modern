// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace SabberStoneCoreConsole.Trajectory
{
	public sealed class CompletedBatchVerificationResult
	{
		private CompletedBatchVerificationResult(bool succeeded, string errorCode)
		{
			Succeeded = succeeded;
			ErrorCode = errorCode;
		}

		public bool Succeeded { get; }
		public string ErrorCode { get; }

		internal static CompletedBatchVerificationResult Success()
		{
			return new CompletedBatchVerificationResult(true, null);
		}

		internal static CompletedBatchVerificationResult Failure(string errorCode)
		{
			return new CompletedBatchVerificationResult(false, errorCode);
		}
	}

	public static class CompletedBatchVerifier
	{
		private static readonly string[] RequiredFiles =
		{
			"_SUCCESS", "games.jsonl", "manifest.json", "metrics.json", "trajectories.jsonl"
		};
		private static readonly string[] DeclaredHashFiles = { "games.jsonl", "metrics.json", "trajectories.jsonl" };
		private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
		{
			ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
			Formatting = Formatting.None
		};

		public static CompletedBatchVerificationResult ValidateRun(TrajectoryRunResult run)
		{
			try
			{
				if (run == null)
					return CompletedBatchVerificationResult.Failure("run_null");
				ValidateBatchId(run.BatchId);
				ValidateProvenance(run.BatchId, run.EngineCommit, run.DataHash);
				ValidateRows(run.Games, run.Decisions, run.BatchId, run.EngineCommit, run.DataHash, null, null);
				return CompletedBatchVerificationResult.Success();
			}
			catch (VerificationFailureException ex)
			{
				return CompletedBatchVerificationResult.Failure(ex.Code);
			}
			catch (Exception ex)
			{
				return CompletedBatchVerificationResult.Failure("verification_exception:" + ex.GetType().Name);
			}
		}

		public static CompletedBatchVerificationResult VerifyCompletedBatch(
			string completedDirectory,
			string expectedBatchId = null,
			string expectedDataHash = null,
			string expectedEngineCommit = null)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(completedDirectory) || !Directory.Exists(completedDirectory))
					return CompletedBatchVerificationResult.Failure("completed_directory_missing");

				string completed = Path.GetFullPath(completedDirectory);
				RejectReparsePoints(completed);
				HashSet<string> expectedFiles = new HashSet<string>(RequiredFiles, StringComparer.Ordinal);
				foreach (string entry in Directory.EnumerateFileSystemEntries(completed))
				{
					string name = Path.GetFileName(entry);
					if (!expectedFiles.Contains(name) || Directory.Exists(entry))
						throw Fail("undeclared_file");
				}
				foreach (string file in RequiredFiles)
				{
					string path = ResolvePathWithinRoot(completed, file);
					if (!File.Exists(path))
						throw Fail("required_file_missing:" + file);
				}

				string manifestPath = ResolvePathWithinRoot(completed, "manifest.json");
				JObject manifest = ParseObject(File.ReadAllText(manifestPath), "manifest_invalid_json");
				string schemaVersion = RequiredString(manifest, "schema_version", "manifest_schema_missing");
				if (!string.Equals(schemaVersion, "sabberstone.trajectory-batch.v1", StringComparison.Ordinal))
					throw Fail("manifest_schema_mismatch");
				string batchId = RequiredString(manifest, "batch_id", "manifest_batch_id_missing");
				ValidateBatchId(batchId);
				string engineCommit = RequiredString(manifest, "engine_commit", "manifest_engine_commit_missing");
				string dataHash = RequiredString(manifest, "data_hash", "manifest_data_hash_missing");
				if (expectedBatchId != null && !string.Equals(batchId, expectedBatchId, StringComparison.Ordinal))
					throw Fail("batch_id_mismatch");
				if (expectedDataHash != null && !string.Equals(dataHash, expectedDataHash, StringComparison.Ordinal))
					throw Fail("data_hash_mismatch");
				if (expectedEngineCommit != null && !string.Equals(engineCommit, expectedEngineCommit, StringComparison.Ordinal))
					throw Fail("engine_commit_mismatch");
				if (manifest["engine_dirty"] == null || manifest["engine_dirty"].Type != JTokenType.Boolean)
					throw Fail("manifest_engine_dirty_missing");

				string marker = File.ReadAllText(ResolvePathWithinRoot(completed, "_SUCCESS"));
				string expectedMarker = "manifest_sha256=" + HashFile(manifestPath) + "\n";
				if (!string.Equals(marker, expectedMarker, StringComparison.Ordinal))
					throw Fail("success_marker_mismatch");

				JObject declaredHashes = manifest["file_hashes"] as JObject;
				if (declaredHashes == null || !new HashSet<string>(declaredHashes.Properties().Select(property => property.Name), StringComparer.Ordinal)
					.SetEquals(DeclaredHashFiles))
					throw Fail("declared_hashes_mismatch");
				foreach (string file in DeclaredHashFiles)
				{
					JToken declaredToken = declaredHashes[file];
					string declared = declaredToken?.Type == JTokenType.String ? declaredToken.Value<string>() : null;
					if (string.IsNullOrEmpty(declared))
						throw Fail("declared_file_hash_missing:" + file);
					string actual = HashFile(ResolvePathWithinRoot(completed, file));
					if (!string.Equals(declared, actual, StringComparison.Ordinal))
						throw Fail("declared_file_hash_mismatch");
				}

				JObject counts = manifest["record_counts"] as JObject;
				int expectedGames = RequiredCount(counts, "games");
				int expectedDecisions = RequiredCount(counts, "decisions");
				ValidateJsonFile(ResolvePathWithinRoot(completed, "metrics.json"));
				List<TrajectoryGameRow> games = ReadJsonLines<TrajectoryGameRow>(ResolvePathWithinRoot(completed, "games.jsonl"));
				List<TrajectoryDecisionRow> decisions = ReadJsonLines<TrajectoryDecisionRow>(ResolvePathWithinRoot(completed, "trajectories.jsonl"));
				if (games.Count != expectedGames || decisions.Count != expectedDecisions)
					throw Fail("record_count_mismatch");
				ValidateRows(games, decisions, batchId, engineCommit, dataHash, expectedGames, expectedDecisions);
				return CompletedBatchVerificationResult.Success();
			}
			catch (VerificationFailureException ex)
			{
				return CompletedBatchVerificationResult.Failure(ex.Code);
			}
			catch (ArgumentException ex)
			{
				return CompletedBatchVerificationResult.Failure(ex.Message);
			}
			catch (Exception ex)
			{
				return CompletedBatchVerificationResult.Failure("verification_exception:" + ex.GetType().Name);
			}
		}

		public static CompletedBatchVerificationResult ValidateJsonlFile(string path, int expectedLines)
		{
			try
			{
				if (expectedLines < 0 || !File.Exists(path))
					return CompletedBatchVerificationResult.Failure("jsonl_file_missing");
				string[] lines = File.ReadAllLines(path);
				if (lines.Length != expectedLines)
					return CompletedBatchVerificationResult.Failure("jsonl_count_mismatch");
				foreach (string line in lines)
				{
					if (string.IsNullOrWhiteSpace(line))
						return CompletedBatchVerificationResult.Failure("jsonl_empty_line");
					JToken.Parse(line);
				}
				return CompletedBatchVerificationResult.Success();
			}
			catch (JsonException)
			{
				return CompletedBatchVerificationResult.Failure("jsonl_invalid_json");
			}
			catch (Exception ex)
			{
				return CompletedBatchVerificationResult.Failure("verification_exception:" + ex.GetType().Name);
			}
		}

		public static string ResolvePathWithinRoot(string root, params string[] segments)
		{
			if (string.IsNullOrWhiteSpace(root))
				throw new ArgumentException("root_required", nameof(root));

			string fullRoot = Path.GetFullPath(root);
			string candidate = Path.GetFullPath(Path.Combine(new[] { fullRoot }.Concat(segments ?? Array.Empty<string>()).ToArray()));
			if (!IsWithinRoot(fullRoot, candidate))
				throw new ArgumentException("path_outside_output_root");
			RejectReparsePoints(fullRoot);
			RejectReparsePoints(candidate);
			return candidate;
		}

		public static void ValidateBatchId(string value)
		{
			if (string.IsNullOrWhiteSpace(value) || value.Any(character =>
					!(character >= 'A' && character <= 'Z') &&
					!(character >= 'a' && character <= 'z') &&
					!(character >= '0' && character <= '9') && character != '-'))
				throw Fail("invalid_batch_id");
		}

		public static string GetDiagnosticBatchId(string value)
		{
			return IsValidBatchId(value) ? value : "unidentified";
		}

		private static bool IsValidBatchId(string value)
		{
			try
			{
				ValidateBatchId(value);
				return true;
			}
			catch (VerificationFailureException)
			{
				return false;
			}
		}

		private static void ValidateProvenance(string batchId, string engineCommit, string dataHash)
		{
			if (string.IsNullOrWhiteSpace(batchId) || string.IsNullOrWhiteSpace(engineCommit) || string.IsNullOrWhiteSpace(dataHash))
				throw Fail("incomplete_run_provenance");
		}

		private static void ValidateRows(
			IReadOnlyCollection<TrajectoryGameRow> games,
			IReadOnlyCollection<TrajectoryDecisionRow> decisions,
			string batchId,
			string engineCommit,
			string dataHash,
			int? expectedGames,
			int? expectedDecisions)
		{
			if (games == null || decisions == null)
				throw Fail("records_missing");
			if (expectedGames.HasValue && games.Count != expectedGames.Value)
				throw Fail("record_count_mismatch");
			if (expectedDecisions.HasValue && decisions.Count != expectedDecisions.Value)
				throw Fail("record_count_mismatch");

			var gameIds = new HashSet<string>(StringComparer.Ordinal);
			foreach (TrajectoryGameRow game in games)
			{
				if (game == null || !string.Equals(game.SchemaVersion, "sabberstone.trajectory-game.v1", StringComparison.Ordinal) ||
					!string.Equals(game.BatchId, batchId, StringComparison.Ordinal) || string.IsNullOrWhiteSpace(game.GameId) ||
					!gameIds.Add(game.GameId))
					throw Fail("duplicate_game_id");
			}

			var decisionsByGame = decisions.GroupBy(row => row?.GameId, StringComparer.Ordinal).ToList();
			var decisionIdentities = new HashSet<string>(StringComparer.Ordinal);
			foreach (TrajectoryDecisionRow row in decisions)
			{
				if (row == null || !string.Equals(row.SchemaVersion, "sabberstone.trajectory.v1", StringComparison.Ordinal) ||
					!string.Equals(row.BatchId, batchId, StringComparison.Ordinal) ||
					!string.Equals(row.EngineCommit, engineCommit, StringComparison.Ordinal) ||
					!string.Equals(row.DataHash, dataHash, StringComparison.Ordinal) || string.IsNullOrWhiteSpace(row.GameId) ||
					!gameIds.Contains(row.GameId))
					throw Fail("decision_provenance_mismatch");
				if (!decisionIdentities.Add(row.GameId + "\u0000" + row.DecisionIndex.ToString()))
					throw Fail("duplicate_decision_identity");
				if (row.Observation == null || row.Outcome == null || row.Events == null || row.Events.Count != 1 || row.Events[0] == null)
					throw Fail("invalid_decision_shape");
				if (row.LegalActions == null || string.IsNullOrWhiteSpace(row.ChosenActionId) ||
					row.LegalActions.Count(action => action != null && action.ActionId == row.ChosenActionId) != 1)
					throw Fail("chosen_action_not_unique_member");
				if (row.LegalActions.Any(action => action == null || string.IsNullOrWhiteSpace(action.ActionId)) ||
					row.LegalActions.Select(action => action.ActionId).Distinct(StringComparer.Ordinal).Count() != row.LegalActions.Count)
					throw Fail("duplicate_legal_action_id");
			}

			foreach (IGrouping<string, TrajectoryDecisionRow> group in decisionsByGame)
			{
				if (group.Key == null || !gameIds.Contains(group.Key) ||
					!group.Select(row => row.DecisionIndex).SequenceEqual(Enumerable.Range(0, group.Count())))
					throw Fail("non_contiguous_decision_index");
				TrajectoryGameRow game = games.Single(item => item.GameId == group.Key);
				if (game.Decisions != group.Count())
					throw Fail("game_decision_count_mismatch");
			}
			foreach (TrajectoryGameRow game in games)
			{
				if (decisions.Count(row => row.GameId == game.GameId) != game.Decisions)
					throw Fail("game_decision_count_mismatch");
			}
		}

		private static List<T> ReadJsonLines<T>(string path)
		{
			var rows = new List<T>();
			foreach (string line in File.ReadLines(path))
			{
				if (string.IsNullOrWhiteSpace(line))
					throw Fail("jsonl_empty_line");
				try
				{
					rows.Add(JsonConvert.DeserializeObject<T>(line, Json));
				}
				catch (JsonException)
				{
					throw Fail("jsonl_invalid_json");
				}
			}
			return rows;
		}

		private static JObject ParseObject(string text, string errorCode)
		{
			try
			{
				return JObject.Parse(text);
			}
			catch (JsonException)
			{
				throw Fail(errorCode);
			}
		}

		private static void ValidateJsonFile(string path)
		{
			ParseObject(File.ReadAllText(path), "metrics_invalid_json");
		}

		private static string RequiredString(JObject value, string property, string errorCode)
		{
			JToken token = value[property];
			string result = token?.Type == JTokenType.String ? token.Value<string>() : null;
			if (string.IsNullOrWhiteSpace(result))
				throw Fail(errorCode);
			return result;
		}

		private static int RequiredCount(JObject value, string property)
		{
			JToken token = value?[property];
			if (token == null || token.Type != JTokenType.Integer || token.Value<int>() < 0)
				throw Fail("record_counts_missing");
			return token.Value<int>();
		}

		private static string HashFile(string path)
		{
			using (FileStream stream = File.OpenRead(path))
				return BitConverter.ToString(SHA256.HashData(stream)).Replace("-", string.Empty).ToLowerInvariant();
		}

		private static bool IsWithinRoot(string root, string candidate)
		{
			string normalizedRoot = NormalizePath(root);
			for (DirectoryInfo current = new DirectoryInfo(candidate); current != null; current = current.Parent)
			{
				if (string.Equals(NormalizePath(current.FullName), normalizedRoot, StringComparison.OrdinalIgnoreCase))
					return true;
			}
			return false;
		}

		private static string NormalizePath(string path)
		{
			string full = Path.GetFullPath(path);
			string root = Path.GetPathRoot(full);
			if (full.Length > root.Length)
				full = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
			return full;
		}

		private static void RejectReparsePoints(string path)
		{
			string full = Path.GetFullPath(path);
			if (File.Exists(full) && (File.GetAttributes(full) & FileAttributes.ReparsePoint) != 0)
				throw new ArgumentException("path_reparse_point");

			string startPath = Directory.Exists(full) || File.Exists(full) ? full : Path.GetDirectoryName(full);
			for (DirectoryInfo current = startPath == null ? null : new DirectoryInfo(startPath); current != null; current = current.Parent)
			{
				if ((current.Attributes & FileAttributes.ReparsePoint) != 0)
					throw new ArgumentException("path_reparse_point");
			}
		}

		private static VerificationFailureException Fail(string code)
		{
			return new VerificationFailureException(code);
		}

		private sealed class VerificationFailureException : Exception
		{
			public VerificationFailureException(string code)
			{
				Code = code;
			}

			public string Code { get; }
		}
	}
}
