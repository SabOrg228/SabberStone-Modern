// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace SabberStoneCoreConsole.Trajectory
{
	public static class TrajectoryBatchPublisher
	{
		private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
		private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
		{
			ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
			Formatting = Formatting.Indented
		};

		public static TrajectoryPublishResult Publish(string outputRoot, TrajectoryRunResult run, bool requireCleanTree = true)
		{
			if (string.IsNullOrWhiteSpace(outputRoot))
				throw new ArgumentException("output_root_required", nameof(outputRoot));
			if (run == null)
				throw new ArgumentNullException(nameof(run));

			string root = Path.GetFullPath(outputRoot);
			Directory.CreateDirectory(root);
			Directory.CreateDirectory(ResolvePathWithinRoot(root, "staging"));
			Directory.CreateDirectory(ResolvePathWithinRoot(root, "completed"));
			Directory.CreateDirectory(ResolvePathWithinRoot(root, "quarantine"));
			string staging = null;
			try
			{
				if (!run.Succeeded)
					return Quarantine(root, run, "run_failed", null);
				if (requireCleanTree && run.EngineDirty)
					return new TrajectoryPublishResult { Succeeded = false, ErrorCode = "dirty_tree_refused" };
				string batchId = run.BatchId;

				CompletedBatchVerificationResult validation = CompletedBatchVerifier.ValidateRun(run);
				if (!validation.Succeeded)
					return Quarantine(root, run, validation.ErrorCode, staging);
				string completed = ResolvePathWithinRoot(root, "completed", batchId);
				if (Directory.Exists(completed))
				{
					CompletedBatchVerificationResult existing = CompletedBatchVerifier.VerifyCompletedBatch(
						completed, run.BatchId, run.DataHash, run.EngineCommit);
					if (existing.Succeeded)
						return new TrajectoryPublishResult { Succeeded = true, AlreadyExists = true, CompletedDirectory = completed };
					return new TrajectoryPublishResult { Succeeded = false, ErrorCode = "completed_destination_mismatch", CompletedDirectory = completed };
				}

				staging = ResolvePathWithinRoot(root, "staging", batchId + "-" + Guid.NewGuid().ToString("N"));
				Directory.CreateDirectory(staging);
				WriteFile(staging, "trajectories.jsonl", run.CanonicalTrajectoriesJsonl);
				WriteFile(staging, "games.jsonl", run.CanonicalGamesJsonl);
				WriteFile(staging, "metrics.json", run.MetricsJson ?? "{\"latency_ms\":null,\"latency_reason\":\"unavailable\"}");

				EnsureValidation(CompletedBatchVerifier.ValidateJsonlFile(
					ResolvePathWithinRoot(staging, "trajectories.jsonl"), run.Decisions.Count));
				EnsureValidation(CompletedBatchVerifier.ValidateJsonlFile(
					ResolvePathWithinRoot(staging, "games.jsonl"), run.Games.Count));
				var hashes = new SortedDictionary<string, string>(StringComparer.Ordinal)
				{
					["trajectories.jsonl"] = HashFile(ResolvePathWithinRoot(staging, "trajectories.jsonl")),
					["games.jsonl"] = HashFile(ResolvePathWithinRoot(staging, "games.jsonl")),
					["metrics.json"] = HashFile(ResolvePathWithinRoot(staging, "metrics.json"))
				};
				string manifest = JsonConvert.SerializeObject(new
				{
					schema_version = "sabberstone.trajectory-batch.v1",
					batch_id = run.BatchId,
					engine_commit = run.EngineCommit,
					engine_dirty = run.EngineDirty,
					data_hash = run.DataHash,
					file_hashes = hashes,
					record_counts = new { decisions = run.Decisions.Count, games = run.Games.Count }
				}, Json);
				WriteFile(staging, "manifest.json", manifest);
				Directory.Move(staging, completed);
				staging = null;
				string manifestHash = HashFile(ResolvePathWithinRoot(completed, "manifest.json"));
				WriteFile(completed, "_SUCCESS", "manifest_sha256=" + manifestHash + "\n");
				return new TrajectoryPublishResult { Succeeded = true, CompletedDirectory = completed };
			}
			catch (Exception ex)
			{
				return Quarantine(root, run, "publish_exception:" + ex.GetType().Name, staging);
			}
		}

		public static string ResolvePathWithinRoot(string root, params string[] segments)
		{
			return CompletedBatchVerifier.ResolvePathWithinRoot(root, segments);
		}

		private static TrajectoryPublishResult Quarantine(string root, TrajectoryRunResult run, string errorCode, string staging)
		{
			string runId = CompletedBatchVerifier.GetDiagnosticBatchId(run?.BatchId) + "-" + Guid.NewGuid().ToString("N").Substring(0, 12);
			string quarantine = ResolvePathWithinRoot(root, "quarantine", runId);
			Directory.CreateDirectory(quarantine);
			if (!string.IsNullOrEmpty(staging) && Directory.Exists(staging))
			{
				string diagnostics = ResolvePathWithinRoot(quarantine, "partial-diagnostics");
				Directory.Move(staging, diagnostics);
			}
			string message = run.ErrorMessage ?? errorCode;
			WriteFile(quarantine, "error.json", JsonConvert.SerializeObject(new { error_code = errorCode, message }, Json));
			return new TrajectoryPublishResult { Succeeded = false, ErrorCode = errorCode, QuarantineDirectory = quarantine };
		}

		private static void EnsureValidation(CompletedBatchVerificationResult result)
		{
			if (!result.Succeeded)
				throw new InvalidOperationException(result.ErrorCode);
		}

		private static void WriteFile(string directory, string name, string contents)
		{
			File.WriteAllText(ResolvePathWithinRoot(directory, name), contents ?? string.Empty, Utf8NoBom);
		}

		private static string HashFile(string path)
		{
			using (var stream = File.OpenRead(path))
				return BitConverter.ToString(SHA256.HashData(stream)).Replace("-", string.Empty).ToLowerInvariant();
		}

	}
}
