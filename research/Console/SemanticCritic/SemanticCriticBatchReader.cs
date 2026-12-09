// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using SabberStoneCoreConsole.Trajectory;

namespace SabberStoneCoreConsole.SemanticCritic
{
	public static class SemanticCriticBatchReader
	{
		private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
		{
			ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() }
		};

		public static SemanticCriticBatchReadResult Read(string repositoryRoot, string completedDirectory, string expectedBatchId, string expectedDataHash = null)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(repositoryRoot) || !Directory.Exists(repositoryRoot) || string.IsNullOrWhiteSpace(completedDirectory))
					return SemanticCriticBatchReadResult.Failure("input_path_invalid");
				CompletedBatchVerifier.ValidateBatchId(expectedBatchId);
				string root = Path.GetFullPath(repositoryRoot);
				string completed = ResolveCompletedDirectory(root, completedDirectory);
				JObject manifest = JObject.Parse(File.ReadAllText(Path.Combine(completed, "manifest.json")));
				string manifestDataHash = RequiredString(manifest, "data_hash");
				string manifestEngineCommit = RequiredString(manifest, "engine_commit");
				if (expectedDataHash != null && !string.Equals(expectedDataHash, manifestDataHash, StringComparison.Ordinal))
					return SemanticCriticBatchReadResult.Failure("data_hash_mismatch");

				CompletedBatchVerificationResult verification = CompletedBatchVerifier.VerifyCompletedBatch(completed, expectedBatchId, manifestDataHash, manifestEngineCommit);
				if (!verification.Succeeded)
					return SemanticCriticBatchReadResult.Failure("batch_verification_failed:" + verification.ErrorCode);

				string trajectoryPath = Path.Combine(completed, "trajectories.jsonl");
				byte[] trajectoryBytes = File.ReadAllBytes(trajectoryPath);
				string declaredTrajectoryHash = manifest["file_hashes"]?["trajectories.jsonl"]?.Value<string>();
				if (!string.Equals(ToHex(SHA256.HashData(trajectoryBytes)), declaredTrajectoryHash, StringComparison.Ordinal))
					return SemanticCriticBatchReadResult.Failure("source_snapshot_hash_mismatch");
				List<TrajectoryDecisionRow> rows = Encoding.UTF8.GetString(trajectoryBytes).Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
					.Select(line => JsonConvert.DeserializeObject<TrajectoryDecisionRow>(line, Json)).ToList();
				verification = CompletedBatchVerifier.VerifyCompletedBatch(completed, expectedBatchId, manifestDataHash, manifestEngineCommit);
				if (!verification.Succeeded)
					return SemanticCriticBatchReadResult.Failure("batch_verification_failed:" + verification.ErrorCode);
				if (rows.Count == 0)
					return SemanticCriticBatchReadResult.Failure("batch_decisions_missing");
				Dictionary<string, string> deckHashes = RequireSharedDeckHashes(rows, manifestDataHash, manifestEngineCommit, expectedBatchId);
				IReadOnlyList<string> manifests = ResolveDeckManifests(root, deckHashes);
				string computedDataHash = TrajectoryDataFingerprint.Compute(root, manifests.ToArray());
				if (!string.Equals(computedDataHash, manifestDataHash, StringComparison.Ordinal))
					return SemanticCriticBatchReadResult.Failure("data_hash_mismatch");

				var decisions = rows.Select(ToDecision).ToList();
				var fingerprints = decisions.ToDictionary(row => row.GameId + "\u0000" + row.DecisionIndex, ComputeDecisionFingerprint, StringComparer.Ordinal);
				return SemanticCriticBatchReadResult.Success(new SemanticCriticBatch(root, completed, expectedBatchId, manifestEngineCommit, manifestDataHash, manifests, decisions, fingerprints));
			}
			catch (ArgumentException ex)
			{
				return SemanticCriticBatchReadResult.Failure(ex.Message);
			}
			catch (JsonException)
			{
				return SemanticCriticBatchReadResult.Failure("batch_json_invalid");
			}
			catch (IOException)
			{
				return SemanticCriticBatchReadResult.Failure("batch_read_failed");
			}
			catch (UnauthorizedAccessException)
			{
				return SemanticCriticBatchReadResult.Failure("batch_read_failed");
			}
		}

		private static string ResolveCompletedDirectory(string root, string completedDirectory)
		{
			string completed = Path.GetFullPath(completedDirectory);
			string relative = Path.GetRelativePath(root, completed);
			if (relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || Path.IsPathRooted(relative))
				throw new ArgumentException("input_path_outside_root");
			return CompletedBatchVerifier.ResolvePathWithinRoot(root, relative);
		}

		private static Dictionary<string, string> RequireSharedDeckHashes(IEnumerable<TrajectoryDecisionRow> rows, string dataHash, string engineCommit, string batchId)
		{
			Dictionary<string, string> expected = null;
			foreach (TrajectoryDecisionRow row in rows)
			{
				if (row?.Provenance == null || !string.Equals(row.DataHash, dataHash, StringComparison.Ordinal) ||
					!string.Equals(row.EngineCommit, engineCommit, StringComparison.Ordinal) || !string.Equals(row.BatchId, batchId, StringComparison.Ordinal) ||
					!string.Equals(row.Provenance.DataHash, dataHash, StringComparison.Ordinal) || !string.Equals(row.Provenance.EngineCommit, engineCommit, StringComparison.Ordinal) ||
					row.Provenance.DeckManifestHashes == null || row.Provenance.DeckManifestHashes.Count == 0)
					throw new ArgumentException("decision_provenance_mismatch");
				Dictionary<string, string> current = row.Provenance.DeckManifestHashes.OrderBy(pair => pair.Key, StringComparer.Ordinal)
					.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
				if (current.Any(pair => string.IsNullOrWhiteSpace(pair.Key) || !IsSha256(pair.Value)))
					throw new ArgumentException("deck_manifest_hash_invalid");
				if (expected == null)
					expected = current;
				else if (expected.Count != current.Count || expected.Any(pair => !current.TryGetValue(pair.Key, out string value) || !string.Equals(pair.Value, value, StringComparison.Ordinal)))
					throw new ArgumentException("deck_manifest_hash_mismatch");
			}
			return expected;
		}

		private static IReadOnlyList<string> ResolveDeckManifests(string root, IReadOnlyDictionary<string, string> expected)
		{
			string directory = CompletedBatchVerifier.ResolvePathWithinRoot(root, "data", "benchmarks", "trajectories");
			if (!Directory.Exists(directory))
				throw new ArgumentException("deck_manifest_directory_missing");
			var matches = new Dictionary<string, List<string>>(StringComparer.Ordinal);
			foreach (string path in Directory.EnumerateFiles(directory, "*.json", SearchOption.TopDirectoryOnly))
			{
				string safePath = CompletedBatchVerifier.ResolvePathWithinRoot(root, "data", "benchmarks", "trajectories", Path.GetFileName(path));
				JObject manifest = JObject.Parse(File.ReadAllText(safePath));
				string deckId = manifest["deck_id"]?.Type == JTokenType.String ? manifest["deck_id"].Value<string>() : null;
				if (deckId == null || !expected.TryGetValue(deckId, out string expectedHash) || !string.Equals(HashFile(safePath), expectedHash, StringComparison.Ordinal))
					continue;
				if (!matches.TryGetValue(deckId, out List<string> paths))
					matches.Add(deckId, paths = new List<string>());
				paths.Add(safePath);
			}

			var resolved = new List<string>();
			foreach (string deckId in expected.Keys.OrderBy(value => value, StringComparer.Ordinal))
			{
				if (!matches.TryGetValue(deckId, out List<string> paths) || paths.Count != 1)
					throw new ArgumentException("deck_manifest_unresolved");
				resolved.Add(paths[0]);
			}
			return resolved;
		}

		private static SemanticCriticBatchDecision ToDecision(TrajectoryDecisionRow row)
		{
			return new SemanticCriticBatchDecision
			{
				EngineCommit = row.EngineCommit,
				RulesetId = row.RulesetId,
				DataHash = row.DataHash,
				BatchId = row.BatchId,
				GameId = row.GameId,
				DecisionIndex = row.DecisionIndex,
				Seed = row.Seed,
				Observation = row.Observation,
				LegalActions = row.LegalActions,
				ChosenActionId = row.ChosenActionId,
				LabelProvenance = row.LabelProvenance,
				Events = row.Events
			};
		}

		private static string RequiredString(JObject value, string property)
		{
			string result = value[property]?.Type == JTokenType.String ? value[property].Value<string>() : null;
			if (string.IsNullOrWhiteSpace(result))
				throw new ArgumentException("manifest_" + property + "_missing");
			return result;
		}

		private static bool IsSha256(string value)
		{
			return value?.Length == 64 && value.All(character => (character >= '0' && character <= '9') || (character >= 'a' && character <= 'f')) == true;
		}

		private static string HashFile(string path)
		{
			using (FileStream stream = File.OpenRead(path))
				return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
		}

		internal static string ComputeDecisionFingerprint(SemanticCriticBatchDecision decision)
		{
			string json = JsonConvert.SerializeObject(decision, Formatting.None, Json);
			return ToHex(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
		}

		private static string ToHex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
	}
}
