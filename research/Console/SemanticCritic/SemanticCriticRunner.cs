// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SabberStoneCoreConsole.Trajectory;

namespace SabberStoneCoreConsole.SemanticCritic
{
	public sealed class SemanticCriticRunOptions
	{
		public string InputRoot { get; set; }
		public string BatchId { get; set; }
		public string OutputRoot { get; set; }
		public string ProfilePath { get; set; }
		public string SelectionPath { get; set; }
		public int MaxDecisions { get; set; } = 1;
		public int Trial { get; set; }
	}

	public sealed class SemanticCriticRunnerResponse
	{
		private SemanticCriticRunnerResponse(
			SemanticCriticResponse response,
			string errorCode,
			int? inputTokens = null,
			int? outputTokens = null,
			double? completionLatencyMilliseconds = null,
			double? outputTokensPerSecond = null)
		{
			Response = response;
			ErrorCode = errorCode;
			InputTokens = inputTokens;
			OutputTokens = outputTokens;
			CompletionLatencyMilliseconds = completionLatencyMilliseconds;
			OutputTokensPerSecond = outputTokensPerSecond;
		}

		public bool Succeeded => Response != null;
		public SemanticCriticResponse Response { get; }
		public string ErrorCode { get; }
		public int? InputTokens { get; }
		public int? OutputTokens { get; }
		public double? CompletionLatencyMilliseconds { get; }
		public double? OutputTokensPerSecond { get; }

		public static SemanticCriticRunnerResponse Success(SemanticCriticResponse response)
		{
			return response == null
				? Failure("critic_response_missing")
				: new SemanticCriticRunnerResponse(response, null);
		}

		public static SemanticCriticRunnerResponse Success(
			SemanticCriticResponse response,
			int inputTokens,
			int outputTokens,
			double completionLatencyMilliseconds,
			double outputTokensPerSecond)
		{
			return response == null
				? Failure("critic_response_missing")
				: new SemanticCriticRunnerResponse(response, null, inputTokens, outputTokens, completionLatencyMilliseconds, outputTokensPerSecond);
		}

		public static SemanticCriticRunnerResponse Failure(string errorCode)
		{
			return new SemanticCriticRunnerResponse(null, NormalizeErrorCode(errorCode, "critic_unavailable"));
		}

		private static string NormalizeErrorCode(string value, string fallback)
		{
			if (string.IsNullOrWhiteSpace(value))
				return fallback;
			string normalized = new string(value.Trim().ToLowerInvariant().Select(character =>
				(character >= 'a' && character <= 'z') || (character >= '0' && character <= '9') || character == '_' || character == '-'
					? character
					: '_').ToArray());
			return string.IsNullOrEmpty(normalized) ? fallback : normalized.Substring(0, Math.Min(64, normalized.Length));
		}
	}

	public sealed class SemanticCriticSidecarRow
	{
		public string SchemaVersion { get; set; } = "sabberstone.semantic-critic.v1";
		public string CriticRunId { get; set; }
		public string BatchId { get; set; }
		public string GameId { get; set; }
		public int DecisionIndex { get; set; }
		public string InputSha256 { get; set; }
		public string CriticStatus { get; set; }
		public bool? Suspicious { get; set; }
		public List<string> ReasonCodes { get; set; } = new List<string>();
		public double? Confidence { get; set; }
		public string Rationale { get; set; }
		public string ErrorCode { get; set; }
		public string PromptSha256 { get; set; }
		public string ResponseSchemaSha256 { get; set; }
		public string ProfileSha256 { get; set; }
		public string GenerationContractSha256 { get; set; }
		public int? InputTokens { get; set; }
		public int? OutputTokens { get; set; }
		public double? CompletionLatencyMilliseconds { get; set; }
		public double? OutputTokensPerSecond { get; set; }
	}

	public sealed class SemanticCriticRunResult
	{
		public bool Succeeded { get; internal set; }
		public bool AlreadyExists { get; internal set; }
		public string ErrorCode { get; internal set; }
		public string BatchId { get; internal set; }
		public string CriticRunId { get; internal set; }
		public string EngineCommit { get; internal set; }
		public string DataHash { get; internal set; }
		public string SourceManifestSha256 { get; internal set; }
		public string SourceTrajectorySha256 { get; internal set; }
		public string ProfileSha256 { get; internal set; }
		public string ModelSha256 { get; internal set; }
		public string RuntimeSha256 { get; internal set; }
		public string ChatTemplateSha256 { get; internal set; }
		public string PromptSha256 { get; internal set; }
		public string ResponseSchemaSha256 { get; internal set; }
		public string GenerationContractSha256 { get; internal set; }
		public int MaxDecisions { get; internal set; }
		public int Trial { get; internal set; }
		public List<string> InputDecisionIds { get; internal set; } = new List<string>();
		public List<SemanticCriticSidecarRow> Rows { get; internal set; } = new List<SemanticCriticSidecarRow>();

		internal string SourceCompletedDirectory { get; set; }
	internal Dictionary<string, string> SourceFileHashes { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
	}

	public static class SemanticCriticRunner
	{
		internal const string RunIdPrefix = "critic-";
		internal const int RunIdHashLength = 20;

		public static SemanticCriticRunResult Run(SemanticCriticRunOptions options)
		{
			if (!TryLoadProfile(options, out SemanticCriticProfile profile, out string profileError))
				return Failure(options, profileError);

			using (var client = new LlamaServerCriticClient(profile))
			{
				return RunCore(options, profile, async (slice, cancellationToken) =>
				{
					SemanticCriticClientResult response = await client.CritiqueAsync(slice, cancellationToken).ConfigureAwait(false);
					return response.Succeeded
						? SemanticCriticRunnerResponse.Success(
							response.Response,
							response.InputTokens.Value,
							response.OutputTokens.Value,
							response.CompletionLatencyMilliseconds.Value,
							response.OutputTokensPerSecond.Value)
						: SemanticCriticRunnerResponse.Failure(response.ErrorCode);
				});
			}
		}

		public static SemanticCriticRunResult Run(
			SemanticCriticRunOptions options,
			Func<SemanticCriticSlice, CancellationToken, Task<SemanticCriticRunnerResponse>> critic)
		{
			if (!TryLoadProfile(options, out SemanticCriticProfile profile, out string profileError))
				return Failure(options, profileError);
			if (critic == null)
				return Failure(options, "critic_delegate_missing");
			return RunCore(options, profile, critic);
		}

		private static SemanticCriticRunResult RunCore(
			SemanticCriticRunOptions options,
			SemanticCriticProfile profile,
			Func<SemanticCriticSlice, CancellationToken, Task<SemanticCriticRunnerResponse>> critic)
		{
			var result = new SemanticCriticRunResult
			{
				BatchId = options?.BatchId,
				MaxDecisions = options?.MaxDecisions ?? 0,
				Trial = options?.Trial ?? 0
			};
			try
			{
				ValidateOptions(options);
				string inputRoot = Path.GetFullPath(options.InputRoot);
				string repositoryRoot = FindRepositoryRoot(inputRoot);
				string completedDirectory = CompletedBatchVerifier.ResolvePathWithinRoot(inputRoot, "completed", options.BatchId);
				SemanticCriticBatchReadResult batchRead = SemanticCriticBatchReader.Read(repositoryRoot, completedDirectory, options.BatchId);
				if (!batchRead.Succeeded)
					return Failure(result, "batch_" + NormalizeErrorCode(batchRead.ErrorCode, "read_failed"));

				SemanticCriticSelectionReadResult selection = null;
				Dictionary<string, string> expectedInputHashes = null;
				Dictionary<string, SemanticCriticSlice> selectedSlices = null;
				IReadOnlyList<SemanticCriticBatchDecision> decisions;
				if (!string.IsNullOrWhiteSpace(options.SelectionPath))
				{
					selection = SemanticCriticSelectionReader.Read(options.SelectionPath, options.BatchId);
					if (!selection.Succeeded)
						return Failure(result, NormalizeErrorCode(selection.ErrorCode, "selection_read_failed"));
					string actualSourceSha256 = HashFile(CompletedBatchVerifier.ResolvePathWithinRoot(batchRead.Batch.CompletedDirectory, "trajectories.jsonl"));
					if (!string.Equals(actualSourceSha256, selection.SourceSha256, StringComparison.Ordinal))
						return Failure(result, "selection_source_sha256_mismatch");

					var batchDecisions = batchRead.Batch.Decisions.ToDictionary(DecisionId, decision => decision, StringComparer.Ordinal);
					var selected = new List<SemanticCriticBatchDecision>(selection.Entries.Count);
					expectedInputHashes = new Dictionary<string, string>(StringComparer.Ordinal);
					foreach (SemanticCriticSelectionEntry entry in selection.Entries)
					{
						if (!batchDecisions.TryGetValue(entry.Identity, out SemanticCriticBatchDecision decision))
							return Failure(result, "selection_decision_not_found");
						selected.Add(decision);
						expectedInputHashes.Add(entry.Identity, entry.InputSha256);
					}
					decisions = selected;
					result.MaxDecisions = decisions.Count;
					selectedSlices = new Dictionary<string, SemanticCriticSlice>(StringComparer.Ordinal);
					foreach (SemanticCriticBatchDecision decision in decisions)
					{
						SemanticCriticSliceBuildResult selectedSlice = SemanticCriticSliceBuilder.Build(repositoryRoot, batchRead.Batch, decision);
						if (!selectedSlice.Succeeded)
							return Failure(result, "selection_slice_" + NormalizeErrorCode(selectedSlice.ErrorCode, "invalid"));
						if (!string.Equals(selectedSlice.Slice.InputSha256, expectedInputHashes[DecisionId(decision)], StringComparison.Ordinal))
							return Failure(result, "selection_input_sha256_mismatch");
						selectedSlices.Add(DecisionId(decision), selectedSlice.Slice);
					}
				}
				else
				{
					decisions = batchRead.Batch.Decisions.Take(options.MaxDecisions).ToList();
				}
				if (decisions.Count == 0)
					return Failure(result, "batch_decisions_missing");

				PopulateMetadata(result, options, profile, batchRead.Batch, decisions);
				if (SemanticCriticPublisher.OutputRootOverlapsInput(options.OutputRoot, result))
					return Failure(result, "output_root_overlaps_input");
				if (SemanticCriticPublisher.IsCompletedRun(options.OutputRoot, result))
				{
					result.Succeeded = true;
					result.AlreadyExists = true;
					return result;
				}

				int consecutiveFailures = 0;
				bool circuitOpen = false;
				foreach (SemanticCriticBatchDecision decision in decisions)
				{
					SemanticCriticSidecarRow baseRow = CreateBaseRow(result, decision);
					if (circuitOpen)
					{
						baseRow.CriticStatus = "unavailable";
						baseRow.ErrorCode = "circuit_open";
						result.Rows.Add(baseRow);
						continue;
					}

					SemanticCriticSliceBuildResult sliceResult;
					if (selectedSlices != null && selectedSlices.TryGetValue(DecisionId(decision), out SemanticCriticSlice selectedSlice))
						sliceResult = SemanticCriticSliceBuildResult.Success(selectedSlice);
					else
						sliceResult = SemanticCriticSliceBuilder.Build(repositoryRoot, batchRead.Batch, decision);
					if (!sliceResult.Succeeded)
					{
						if (string.Equals(sliceResult.ErrorCode, "insufficient_context", StringComparison.Ordinal))
						{
							baseRow.CriticStatus = "inconclusive";
							baseRow.ReasonCodes.Add("INSUFFICIENT_CONTEXT");
						}
						else
						{
							baseRow.CriticStatus = "unavailable";
							baseRow.ErrorCode = NormalizeErrorCode(sliceResult.ErrorCode, "slice_invalid");
						}
						consecutiveFailures = 0;
						result.Rows.Add(baseRow);
						continue;
					}

					baseRow.InputSha256 = sliceResult.Slice.InputSha256;
					SemanticCriticRunnerResponse response;
					try
					{
						response = critic(sliceResult.Slice, CancellationToken.None)?.GetAwaiter().GetResult();
					}
					catch (OperationCanceledException)
					{
						response = SemanticCriticRunnerResponse.Failure("request_cancelled");
					}
					catch (Exception)
					{
						response = SemanticCriticRunnerResponse.Failure("critic_exception");
					}

					if (response?.Succeeded == true)
					{
						ApplyResponse(baseRow, response);
						consecutiveFailures = 0;
					}
					else
					{
						if (IsPreflightFailure(response?.ErrorCode))
							return Failure(result, response.ErrorCode);
						baseRow.CriticStatus = "unavailable";
						baseRow.ErrorCode = NormalizeErrorCode(response?.ErrorCode, "critic_unavailable");
						consecutiveFailures++;
						if (consecutiveFailures >= 3)
							circuitOpen = true;
					}
					result.Rows.Add(baseRow);
				}

				if (!SourceFilesMatch(result.SourceCompletedDirectory, result.SourceFileHashes))
					return Failure(result, "source_mutated");
				result.Succeeded = true;
				return result;
			}
			catch (ArgumentException ex)
			{
				return Failure(result, NormalizeErrorCode(ex.Message, "input_invalid"));
			}
			catch (Exception)
			{
				return Failure(result, "critic_runner_failed");
			}
		}

		private static bool TryLoadProfile(SemanticCriticRunOptions options, out SemanticCriticProfile profile, out string errorCode)
		{
			profile = null;
			errorCode = null;
			if (options == null || string.IsNullOrWhiteSpace(options.ProfilePath))
			{
				errorCode = "profile_missing";
				return false;
			}
			SemanticCriticProfileLoadResult loaded = SemanticCriticProfile.Load(options.ProfilePath);
			if (!loaded.Succeeded)
			{
				errorCode = loaded.ErrorCode;
				return false;
			}
			profile = loaded.Profile;
			return true;
		}

		private static void ValidateOptions(SemanticCriticRunOptions options)
		{
			if (options == null || string.IsNullOrWhiteSpace(options.InputRoot) || string.IsNullOrWhiteSpace(options.BatchId) ||
				string.IsNullOrWhiteSpace(options.OutputRoot) || string.IsNullOrWhiteSpace(options.ProfilePath))
				throw new ArgumentException("input_options_missing");
			if (options.MaxDecisions < 1 || options.MaxDecisions > 30)
				throw new ArgumentException("max_decisions_out_of_range");
			if (options.Trial < 0)
				throw new ArgumentException("trial_out_of_range");
			try
			{
				CompletedBatchVerifier.ValidateBatchId(options.BatchId);
			}
			catch (Exception)
			{
				throw new ArgumentException("invalid_batch_id");
			}
		}

		private static void PopulateMetadata(
			SemanticCriticRunResult result,
			SemanticCriticRunOptions options,
			SemanticCriticProfile profile,
			SemanticCriticBatch batch,
			IReadOnlyList<SemanticCriticBatchDecision> decisions)
		{
			result.EngineCommit = batch.EngineCommit;
			result.DataHash = batch.DataHash;
			result.SourceCompletedDirectory = batch.CompletedDirectory;
			result.SourceManifestSha256 = HashFile(CompletedBatchVerifier.ResolvePathWithinRoot(batch.CompletedDirectory, "manifest.json"));
			result.SourceTrajectorySha256 = HashFile(CompletedBatchVerifier.ResolvePathWithinRoot(batch.CompletedDirectory, "trajectories.jsonl"));
			foreach (string file in new[] { "_SUCCESS", "games.jsonl", "manifest.json", "metrics.json", "trajectories.jsonl" })
				result.SourceFileHashes[file] = HashFile(CompletedBatchVerifier.ResolvePathWithinRoot(batch.CompletedDirectory, file));
			result.ProfileSha256 = HashFile(options.ProfilePath);
			result.ModelSha256 = profile.ModelSha256;
			result.RuntimeSha256 = profile.RuntimeSha256;
			result.ChatTemplateSha256 = profile.ChatTemplateSha256;
			result.PromptSha256 = profile.PromptSha256;
			result.ResponseSchemaSha256 = profile.ResponseSchemaSha256;
			result.GenerationContractSha256 = LlamaServerCriticClient.GenerationContractSha256;
			result.InputDecisionIds = decisions.Select(decision => DecisionId(decision)).ToList();
			string identity = string.Join("\n", new[]
			{
				"sabberstone.semantic-critic.v1", result.SourceManifestSha256, result.BatchId,
				string.Join("\n", result.InputDecisionIds), result.ModelSha256, result.RuntimeSha256,
				result.ChatTemplateSha256 ?? string.Empty, result.PromptSha256, result.ResponseSchemaSha256,
				result.GenerationContractSha256, result.ProfileSha256, result.DataHash,
				result.MaxDecisions.ToString(System.Globalization.CultureInfo.InvariantCulture),
				options.Trial.ToString(System.Globalization.CultureInfo.InvariantCulture)
			});
			result.CriticRunId = RunIdPrefix + ToHex(SHA256.HashData(Encoding.UTF8.GetBytes(identity))).Substring(0, RunIdHashLength);
		}

		private static SemanticCriticSidecarRow CreateBaseRow(SemanticCriticRunResult result, SemanticCriticBatchDecision decision)
		{
			return new SemanticCriticSidecarRow
			{
				CriticRunId = result.CriticRunId,
				BatchId = result.BatchId,
				GameId = decision.GameId,
				DecisionIndex = decision.DecisionIndex,
				PromptSha256 = result.PromptSha256,
				ResponseSchemaSha256 = result.ResponseSchemaSha256,
				ProfileSha256 = result.ProfileSha256,
				GenerationContractSha256 = result.GenerationContractSha256
			};
		}

		private static void ApplyResponse(SemanticCriticSidecarRow row, SemanticCriticRunnerResponse runnerResponse)
		{
			SemanticCriticResponse response = runnerResponse.Response;
			row.InputTokens = runnerResponse.InputTokens;
			row.OutputTokens = runnerResponse.OutputTokens;
			row.CompletionLatencyMilliseconds = runnerResponse.CompletionLatencyMilliseconds;
			row.OutputTokensPerSecond = runnerResponse.OutputTokensPerSecond;
			row.ReasonCodes = response.ReasonCodes?.ToList() ?? new List<string>();
			row.Rationale = response.Rationale;
			if (string.Equals(response.Verdict, "inconclusive", StringComparison.Ordinal))
			{
				row.CriticStatus = "inconclusive";
				return;
			}
			row.CriticStatus = "completed";
			row.Suspicious = string.Equals(response.Verdict, "suspicious", StringComparison.Ordinal);
			row.Confidence = response.Confidence;
		}

		private static string FindRepositoryRoot(string inputRoot)
		{
			for (DirectoryInfo directory = new DirectoryInfo(inputRoot); directory != null; directory = directory.Parent)
			{
				if (File.Exists(Path.Combine(directory.FullName, "SabberStone.sln")))
					return directory.FullName;
			}
			throw new ArgumentException("repository_root_missing");
		}

		private static bool SourceFilesMatch(string directory, IReadOnlyDictionary<string, string> expected)
		{
			try
			{
				return expected.All(pair => string.Equals(
					HashFile(CompletedBatchVerifier.ResolvePathWithinRoot(directory, pair.Key)), pair.Value, StringComparison.Ordinal));
			}
			catch (IOException)
			{
				return false;
			}
			catch (UnauthorizedAccessException)
			{
				return false;
			}
		}

		private static SemanticCriticRunResult Failure(SemanticCriticRunOptions options, string errorCode)
		{
			return Failure(new SemanticCriticRunResult
			{
				BatchId = options?.BatchId,
				MaxDecisions = options?.MaxDecisions ?? 0,
				Trial = options?.Trial ?? 0
			}, errorCode);
		}

		private static SemanticCriticRunResult Failure(SemanticCriticRunResult result, string errorCode)
		{
			result.Succeeded = false;
			result.AlreadyExists = false;
			result.ErrorCode = NormalizeErrorCode(errorCode, "critic_runner_failed");
			return result;
		}

		private static string DecisionId(SemanticCriticBatchDecision decision)
		{
			return decision.GameId + "\u0000" + decision.DecisionIndex;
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

		private static bool IsPreflightFailure(string errorCode)
		{
			return !string.IsNullOrWhiteSpace(errorCode) &&
				(errorCode.StartsWith("profile_", StringComparison.Ordinal) || errorCode.StartsWith("preflight_", StringComparison.Ordinal));
		}

		internal static string HashFile(string path)
		{
			using (FileStream stream = File.OpenRead(path))
				return ToHex(SHA256.HashData(stream));
		}

		internal static string ToHex(byte[] bytes)
		{
			return Convert.ToHexString(bytes).ToLowerInvariant();
		}
	}
}
