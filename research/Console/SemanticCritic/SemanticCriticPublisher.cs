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
	public sealed class SemanticCriticPublishResult
	{
		public bool Succeeded { get; internal set; }
		public bool AlreadyExists { get; internal set; }
		public string ErrorCode { get; internal set; }
		public string CompletedDirectory { get; internal set; }
		public string QuarantineDirectory { get; internal set; }
	}

	public static class SemanticCriticPublisher
	{
		private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
		private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
		{
			ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
			Formatting = Formatting.Indented
		};
		private static readonly JsonSerializerSettings CompactJson = new JsonSerializerSettings
		{
			ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
			Formatting = Formatting.None
		};

		public static SemanticCriticPublishResult Publish(string outputRoot, SemanticCriticRunResult run)
		{
			if (run == null)
				return Failure("run_null");
			string root;
			try
			{
				if (string.IsNullOrWhiteSpace(outputRoot))
					return Failure("output_root_required");
				root = Path.GetFullPath(outputRoot);
				if (run.Succeeded && PathsOverlap(root, run.SourceCompletedDirectory))
					return Failure("output_root_overlaps_input");
				Directory.CreateDirectory(root);
			}
			catch (ArgumentException)
			{
				return Failure("output_root_invalid");
			}

			if (!run.Succeeded)
				return Quarantine(root, run, "run_failed", null);

			string staging = null;
			List<FileStream> sourceLeases = null;
			try
			{
				ValidateRun(run);
				sourceLeases = OpenSourceLeases(run);
				if (!SourceSnapshotMatches(run))
					return Quarantine(root, run, "source_mutated", null);
				string batchRoot = ResolvePathWithinRoot(root, run.BatchId);
				Directory.CreateDirectory(batchRoot);
				Directory.CreateDirectory(ResolvePathWithinRoot(batchRoot, "staging"));
				Directory.CreateDirectory(ResolvePathWithinRoot(batchRoot, "completed"));
				Directory.CreateDirectory(ResolvePathWithinRoot(batchRoot, "quarantine"));
				string completed = ResolvePathWithinRoot(batchRoot, "completed", run.CriticRunId);
				if (Directory.Exists(completed))
				{
					if (IsCompletedRun(outputRoot, run))
						return new SemanticCriticPublishResult { Succeeded = true, AlreadyExists = true, CompletedDirectory = completed };
					bool hasMarker = File.Exists(ResolvePathWithinRoot(completed, "_SUCCESS"));
					if (IsCompletedContent(outputRoot, run, requireMarker: false))
					{
						try
						{
							WriteSuccessMarker(completed);
							if (IsCompletedRun(outputRoot, run))
								return new SemanticCriticPublishResult { Succeeded = true, AlreadyExists = true, CompletedDirectory = completed };
						}
						catch (Exception)
						{
							if (hasMarker)
								return new SemanticCriticPublishResult { Succeeded = false, ErrorCode = "marker_write_failed", CompletedDirectory = completed };
						}
					}
					else if (hasMarker)
					{
						return new SemanticCriticPublishResult { Succeeded = false, ErrorCode = "completed_destination_mismatch", CompletedDirectory = completed };
					}

					SemanticCriticPublishResult quarantined = Quarantine(root, run, "markerless_completed_quarantined", completed);
					if (string.IsNullOrWhiteSpace(quarantined.QuarantineDirectory))
					{
						return new SemanticCriticPublishResult { Succeeded = false, ErrorCode = "completed_destination_mismatch", CompletedDirectory = completed };
					}
				}

				staging = ResolvePathWithinRoot(batchRoot, "staging", run.CriticRunId + "-" + Guid.NewGuid().ToString("N"));
				Directory.CreateDirectory(staging);
				WriteFile(staging, "critic.jsonl", SerializeRows(run.Rows));
				WriteFile(staging, "metrics.json", SerializeMetrics(run));
				EnsureJsonLines(ResolvePathWithinRoot(staging, "critic.jsonl"), run.Rows.Count);
				var fileHashes = new SortedDictionary<string, string>(StringComparer.Ordinal)
				{
					["critic.jsonl"] = SemanticCriticRunner.HashFile(ResolvePathWithinRoot(staging, "critic.jsonl")),
					["metrics.json"] = SemanticCriticRunner.HashFile(ResolvePathWithinRoot(staging, "metrics.json"))
				};
				WriteFile(staging, "manifest.json", SerializeManifest(run, fileHashes));
				if (!SourceSnapshotMatches(run))
					return Quarantine(root, run, "source_mutated", staging);
				Directory.Move(staging, completed);
				staging = null;
				if (!SourceSnapshotMatches(run))
					return Quarantine(root, run, "source_mutated", completed);
				WriteSuccessMarker(completed);
				if (!SourceSnapshotMatches(run))
					return Quarantine(root, run, "source_mutated", completed);
				return new SemanticCriticPublishResult { Succeeded = true, CompletedDirectory = completed };
			}
			catch (IOException ex) when (string.Equals(ex.Message, "source_mutated", StringComparison.Ordinal))
			{
				return Quarantine(root, run, "source_mutated", staging);
			}
			catch (ArgumentException ex)
			{
				return Quarantine(root, run, NormalizeErrorCode(ex.Message, "output_invalid"), staging);
			}
			catch (Exception)
			{
				return Quarantine(root, run, "publish_failed", staging);
			}
			finally
			{
				DisposeSourceLeases(sourceLeases);
			}
		}

		public static string ResolvePathWithinRoot(string root, params string[] segments)
		{
			return CompletedBatchVerifier.ResolvePathWithinRoot(root, segments);
		}

		internal static bool OutputRootOverlapsInput(string outputRoot, SemanticCriticRunResult run)
		{
			try
			{
				return run != null && PathsOverlap(Path.GetFullPath(outputRoot), run.SourceCompletedDirectory);
			}
			catch (ArgumentException)
			{
				return true;
			}
		}

		internal static bool IsCompletedRun(string outputRoot, SemanticCriticRunResult run)
		{
			return IsCompletedContent(outputRoot, run, requireMarker: true);
		}

		private static bool IsCompletedContent(string outputRoot, SemanticCriticRunResult run, bool requireMarker)
		{
			try
			{
				if (run == null || !IsSafeRunId(run.CriticRunId))
					return false;
				CompletedBatchVerifier.ValidateBatchId(run.BatchId);
				string root = Path.GetFullPath(outputRoot);
				string completed = ResolvePathWithinRoot(ResolvePathWithinRoot(root, run.BatchId), "completed", run.CriticRunId);
				if (!Directory.Exists(completed))
					return false;
				string manifestPath = ResolvePathWithinRoot(completed, "manifest.json");
				string markerPath = ResolvePathWithinRoot(completed, "_SUCCESS");
				if (!File.Exists(manifestPath) || (requireMarker && !File.Exists(markerPath)))
					return false;
				JObject manifest = JObject.Parse(File.ReadAllText(manifestPath));
				if (!StringEquals(manifest, "schema_version", "sabberstone.semantic-critic.v1") ||
					!StringEquals(manifest, "critic_run_id", run.CriticRunId) ||
					!StringEquals(manifest, "batch_id", run.BatchId) ||
					!StringEquals(manifest, "source_manifest_sha256", run.SourceManifestSha256) ||
					!StringEquals(manifest, "data_hash", run.DataHash) ||
					!StringEquals(manifest, "engine_commit", run.EngineCommit) ||
					!StringEquals(manifest, "profile_sha256", run.ProfileSha256) ||
					!StringEquals(manifest, "prompt_sha256", run.PromptSha256) ||
					!StringEquals(manifest, "response_schema_sha256", run.ResponseSchemaSha256) ||
					!StringEquals(manifest, "generation_contract_sha256", run.GenerationContractSha256) ||
					!StringEquals(manifest, "model_sha256", run.ModelSha256) ||
					!StringEquals(manifest, "runtime_sha256", run.RuntimeSha256) ||
					!OptionalStringEquals(manifest, "chat_template_sha256", run.ChatTemplateSha256) ||
					manifest["trial"]?.Value<int>() != run.Trial || manifest["max_decisions"]?.Value<int>() != run.MaxDecisions)
					return false;
				JArray ids = manifest["input_decision_ids"] as JArray;
				if (ids == null || !ids.Values<string>().SequenceEqual(run.InputDecisionIds, StringComparer.Ordinal))
					return false;
				JObject hashes = manifest["file_hashes"] as JObject;
				if (hashes == null || !HashMatches(hashes, completed, "critic.jsonl") || !HashMatches(hashes, completed, "metrics.json"))
					return false;
				if (run.Rows != null && run.Rows.Count > 0 &&
					(!string.Equals(hashes["critic.jsonl"]?.Value<string>(), HashContent(SerializeRows(run.Rows)), StringComparison.Ordinal) ||
					 !string.Equals(hashes["metrics.json"]?.Value<string>(), HashContent(SerializeMetrics(run)), StringComparison.Ordinal)))
					return false;
				int rowCount = CountJsonLines(ResolvePathWithinRoot(completed, "critic.jsonl"));
				if (!requireMarker)
					return rowCount == run.InputDecisionIds.Count;
				string marker = File.ReadAllText(markerPath);
				return string.Equals(marker, "manifest_sha256=" + SemanticCriticRunner.HashFile(manifestPath) + "\n", StringComparison.Ordinal) &&
					rowCount == run.InputDecisionIds.Count;
			}
			catch (Exception)
			{
				return false;
			}
		}

		private static void ValidateRun(SemanticCriticRunResult run)
		{
			CompletedBatchVerifier.ValidateBatchId(run.BatchId);
			if (!IsSafeRunId(run.CriticRunId))
				throw new ArgumentException("critic_run_id_invalid");
			if (string.IsNullOrWhiteSpace(run.SourceCompletedDirectory) || run.SourceFileHashes == null || run.SourceFileHashes.Count != 5)
				throw new ArgumentException("source_snapshot_missing");
			if (run.Rows == null || run.InputDecisionIds == null || run.Rows.Count != run.InputDecisionIds.Count)
				throw new ArgumentException("row_count_mismatch");
			for (int index = 0; index < run.Rows.Count; index++)
			{
				SemanticCriticSidecarRow row = run.Rows[index];
				if (row == null || !string.Equals(row.CriticRunId, run.CriticRunId, StringComparison.Ordinal) ||
					!string.Equals(row.BatchId, run.BatchId, StringComparison.Ordinal) ||
					!string.Equals(row.GameId + "\u0000" + row.DecisionIndex, run.InputDecisionIds[index], StringComparison.Ordinal) ||
					!new[] { "completed", "inconclusive", "unavailable" }.Contains(row.CriticStatus, StringComparer.Ordinal))
					throw new ArgumentException("row_identity_invalid");
			}
		}

		private static bool SourceSnapshotMatches(SemanticCriticRunResult run)
		{
			try
			{
				return run?.SourceFileHashes != null && run.SourceFileHashes.Count == 5 && run.SourceFileHashes.All(pair =>
					string.Equals(
						SemanticCriticRunner.HashFile(CompletedBatchVerifier.ResolvePathWithinRoot(run.SourceCompletedDirectory, pair.Key)),
						pair.Value,
						StringComparison.Ordinal));
			}
			catch (Exception)
			{
				return false;
			}
		}

		private static List<FileStream> OpenSourceLeases(SemanticCriticRunResult run)
		{
			var leases = new List<FileStream>();
			try
			{
				foreach (string file in run.SourceFileHashes.Keys)
					leases.Add(new FileStream(
						CompletedBatchVerifier.ResolvePathWithinRoot(run.SourceCompletedDirectory, file),
						FileMode.Open, FileAccess.Read, FileShare.Read));
				return leases;
			}
			catch (Exception)
			{
				DisposeSourceLeases(leases);
				throw new IOException("source_mutated");
			}
		}

		private static void DisposeSourceLeases(IEnumerable<FileStream> leases)
		{
			if (leases == null)
				return;
			foreach (FileStream lease in leases)
				lease.Dispose();
		}

		private static string SerializeRows(IEnumerable<SemanticCriticSidecarRow> rows)
		{
			return string.Join("\n", rows.Select(row => JsonConvert.SerializeObject(row, CompactJson)));
		}

		private static string SerializeMetrics(SemanticCriticRunResult run)
		{
			List<SemanticCriticSidecarRow> measured = run.Rows.Where(row =>
				row.InputTokens.HasValue && row.OutputTokens.HasValue && row.CompletionLatencyMilliseconds.HasValue && row.OutputTokensPerSecond.HasValue).ToList();
			double totalLatencyMilliseconds = measured.Sum(row => row.CompletionLatencyMilliseconds.Value);
			return JsonConvert.SerializeObject(new
			{
				schema_version = "sabberstone.semantic-critic-metrics.v1",
				critic_run_id = run.CriticRunId,
				batch_id = run.BatchId,
				requested = run.Rows.Count,
				completed = run.Rows.Count(row => row.CriticStatus == "completed"),
				inconclusive = run.Rows.Count(row => row.CriticStatus == "inconclusive"),
				unavailable = run.Rows.Count(row => row.CriticStatus == "unavailable"),
				circuit_open = run.Rows.Count(row => row.ErrorCode == "circuit_open"),
				measured_requests = measured.Count,
				input_tokens_total = measured.Sum(row => row.InputTokens.Value),
				input_tokens_max = measured.Count == 0 ? (int?)null : measured.Max(row => row.InputTokens.Value),
				output_tokens_total = measured.Sum(row => row.OutputTokens.Value),
				output_tokens_max = measured.Count == 0 ? (int?)null : measured.Max(row => row.OutputTokens.Value),
				completion_latency_ms_p50 = Percentile(measured.Select(row => row.CompletionLatencyMilliseconds.Value), 50),
				completion_latency_ms_p95 = Percentile(measured.Select(row => row.CompletionLatencyMilliseconds.Value), 95),
				completion_latency_ms_p99 = Percentile(measured.Select(row => row.CompletionLatencyMilliseconds.Value), 99),
				throughput_tokens_per_second = totalLatencyMilliseconds <= 0 ? (double?)null : measured.Sum(row => row.OutputTokens.Value) * 1000.0 / totalLatencyMilliseconds,
				server_output_tokens_per_second_p50 = Percentile(measured.Select(row => row.OutputTokensPerSecond.Value), 50)
			}, Json);
		}

		private static double? Percentile(IEnumerable<double> values, double percentile)
		{
			List<double> sorted = values.OrderBy(value => value).ToList();
			if (sorted.Count == 0)
				return null;
			double rank = (sorted.Count - 1) * percentile / 100.0;
			int lower = (int)Math.Floor(rank);
			int upper = (int)Math.Ceiling(rank);
			return lower == upper ? sorted[lower] : sorted[lower] + (sorted[upper] - sorted[lower]) * (rank - lower);
		}

		private static string SerializeManifest(SemanticCriticRunResult run, IReadOnlyDictionary<string, string> fileHashes)
		{
			return JsonConvert.SerializeObject(new
			{
				schema_version = "sabberstone.semantic-critic.v1",
				critic_run_id = run.CriticRunId,
				batch_id = run.BatchId,
				engine_commit = run.EngineCommit,
				data_hash = run.DataHash,
				source_manifest_sha256 = run.SourceManifestSha256,
				model_sha256 = run.ModelSha256,
				runtime_sha256 = run.RuntimeSha256,
				chat_template_sha256 = run.ChatTemplateSha256,
				prompt_sha256 = run.PromptSha256,
				response_schema_sha256 = run.ResponseSchemaSha256,
				generation_contract_sha256 = run.GenerationContractSha256,
				profile_sha256 = run.ProfileSha256,
				max_decisions = run.MaxDecisions,
				trial = run.Trial,
				input_decision_ids = run.InputDecisionIds,
				file_hashes = fileHashes,
				record_counts = new { decisions = run.Rows.Count }
			}, Json);
		}

		private static SemanticCriticPublishResult Quarantine(string root, SemanticCriticRunResult run, string errorCode, string staging)
		{
			try
			{
				string batchId = "unidentified";
				try
				{
					CompletedBatchVerifier.ValidateBatchId(run?.BatchId);
					batchId = run.BatchId;
				}
				catch (Exception)
				{
				}
				string batchRoot = ResolvePathWithinRoot(root, batchId);
				string quarantine = ResolvePathWithinRoot(batchRoot, "quarantine", (run?.CriticRunId ?? "unidentified") + "-" + Guid.NewGuid().ToString("N").Substring(0, 12));
				Directory.CreateDirectory(quarantine);
				if (!string.IsNullOrEmpty(staging) && Directory.Exists(staging))
					Directory.Move(staging, ResolvePathWithinRoot(quarantine, "partial"));
				WriteFile(quarantine, "error.json", JsonConvert.SerializeObject(new { error_code = NormalizeErrorCode(errorCode, "publish_failed") }, Json));
				return new SemanticCriticPublishResult { Succeeded = false, ErrorCode = NormalizeErrorCode(errorCode, "publish_failed"), QuarantineDirectory = quarantine };
			}
			catch (Exception)
			{
				return Failure("publish_failed");
			}
		}

		private static void EnsureJsonLines(string path, int expectedLines)
		{
			if (CountJsonLines(path) != expectedLines)
				throw new InvalidDataException("jsonl_count_mismatch");
		}

		private static int CountJsonLines(string path)
		{
			int count = 0;
			foreach (string line in File.ReadLines(path))
			{
				if (string.IsNullOrWhiteSpace(line))
					throw new InvalidDataException("jsonl_empty_line");
				JToken.Parse(line);
				count++;
			}
			return count;
		}

		private static bool HashMatches(JObject hashes, string directory, string file)
		{
			string declared = hashes[file]?.Value<string>();
			return !string.IsNullOrWhiteSpace(declared) && string.Equals(declared, SemanticCriticRunner.HashFile(ResolvePathWithinRoot(directory, file)), StringComparison.Ordinal);
		}

		private static bool StringEquals(JObject value, string property, string expected)
		{
			return value[property]?.Type == JTokenType.String && string.Equals(value[property].Value<string>(), expected, StringComparison.Ordinal);
		}

		private static bool OptionalStringEquals(JObject value, string property, string expected)
		{
			if (expected == null)
				return value[property] == null || value[property].Type == JTokenType.Null;
			return StringEquals(value, property, expected);
		}

		private static string HashContent(string value)
		{
			return SemanticCriticRunner.ToHex(SHA256.HashData(Utf8NoBom.GetBytes(value ?? string.Empty)));
		}

		private static bool IsSafeRunId(string value)
		{
			string prefix = SemanticCriticRunner.RunIdPrefix;
			return value != null && value.Length == prefix.Length + SemanticCriticRunner.RunIdHashLength &&
				value.StartsWith(prefix, StringComparison.Ordinal) &&
				value.Substring(prefix.Length).All(character => (character >= '0' && character <= '9') || (character >= 'a' && character <= 'f'));
		}

		private static void WriteFile(string directory, string name, string contents)
		{
			File.WriteAllText(ResolvePathWithinRoot(directory, name), contents ?? string.Empty, Utf8NoBom);
		}

		private static void WriteSuccessMarker(string completed)
		{
			string manifestPath = ResolvePathWithinRoot(completed, "manifest.json");
			WriteFile(completed, "_SUCCESS", "manifest_sha256=" + SemanticCriticRunner.HashFile(manifestPath) + "\n");
		}

		private static bool PathsOverlap(string first, string second)
		{
			if (string.IsNullOrWhiteSpace(first) || string.IsNullOrWhiteSpace(second))
				return false;
			string normalizedFirst = NormalizeDirectory(first);
			string normalizedSecond = NormalizeDirectory(second);
			return string.Equals(normalizedFirst, normalizedSecond, StringComparison.OrdinalIgnoreCase) ||
				normalizedFirst.StartsWith(normalizedSecond + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
				normalizedSecond.StartsWith(normalizedFirst + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
		}

		private static string NormalizeDirectory(string path)
		{
			string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
			return full.Length == 0 ? Path.GetPathRoot(Path.GetFullPath(path)) : full;
		}

		private static SemanticCriticPublishResult Failure(string errorCode)
		{
			return new SemanticCriticPublishResult { Succeeded = false, ErrorCode = NormalizeErrorCode(errorCode, "publish_failed") };
		}

		private static string NormalizeErrorCode(string value, string fallback)
		{
			if (string.IsNullOrWhiteSpace(value))
				return fallback;
			string normalized = new string(value.Trim().ToLowerInvariant().Select(character =>
				(character >= 'a' && character <= 'z') || (character >= '0' && character <= '9') || character == '_' || character == '-'
					? character
					: '_').ToArray());
			return string.IsNullOrEmpty(normalized) ? fallback : normalized.Substring(0, Math.Min(96, normalized.Length));
		}
	}
}
