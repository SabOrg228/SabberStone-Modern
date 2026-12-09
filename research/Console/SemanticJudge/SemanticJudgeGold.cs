// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SabberStoneCoreConsole.SemanticJudge
{
	public sealed class SemanticJudgeGoldCase
	{
		public int CaseId { get; internal set; }
		public string Category { get; internal set; }
		public string BatchId { get; internal set; }
		public string GameId { get; internal set; }
		public int DecisionIndex { get; internal set; }
		public string SourceFile { get; internal set; }
		public string SourceSha256 { get; internal set; }
		public string InputSha256 { get; internal set; }
		public string HumanLabel { get; internal set; }
		public string HumanRationale { get; internal set; }
		public string Resolution { get; internal set; }
		public string ReviewTime { get; internal set; }
		public string AnnotationSource { get; internal set; }
	}

	public sealed class SemanticJudgeGoldReadResult
	{
		private SemanticJudgeGoldReadResult(
			IReadOnlyList<SemanticJudgeGoldCase> entries,
			string goldSha256,
			string sourceSha256,
			string errorCode)
		{
			Entries = entries;
			GoldSha256 = goldSha256;
			SourceSha256 = sourceSha256;
			ErrorCode = errorCode;
		}

		public bool Succeeded => Entries != null && ErrorCode == null;
		public IReadOnlyList<SemanticJudgeGoldCase> Entries { get; }
		public string GoldSha256 { get; }
		public string SourceSha256 { get; }
		public string ErrorCode { get; }

		internal static SemanticJudgeGoldReadResult Success(
			IReadOnlyList<SemanticJudgeGoldCase> entries,
			string goldSha256,
			string sourceSha256)
		{
			return new SemanticJudgeGoldReadResult(entries, goldSha256, sourceSha256, null);
		}

		internal static SemanticJudgeGoldReadResult Failure(string errorCode)
		{
			return new SemanticJudgeGoldReadResult(null, null, null, errorCode);
		}
	}

	public static class SemanticJudgeGoldReader
	{
		private const string GoldSchema = "sabberstone.semantic-critic.gold.v1";
		private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);
		private static readonly int[] ExpectedCaseIds = Enumerable.Range(1, 24).ToArray();
		private static readonly HashSet<string> HumanLabels = new HashSet<string>(StringComparer.Ordinal)
		{
			"suspicious", "not_suspicious", "inconclusive", "human_label_unresolved"
		};

		internal static string GetReferenceLabelsPath(string repositoryRoot) =>
			Path.Combine(repositoryRoot, "data", "benchmarks", "trajectories", "semantic-critic", "reference-labels.v2.jsonl");

		public static SemanticJudgeGoldReadResult Read(string repositoryRoot, string goldPath)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(repositoryRoot) || string.IsNullOrWhiteSpace(goldPath) || !Directory.Exists(repositoryRoot) || !File.Exists(goldPath))
					return SemanticJudgeGoldReadResult.Failure("gold_missing");

				string root = Path.GetFullPath(repositoryRoot);
				string gold = Path.GetFullPath(goldPath);
				string expectedGold = GetReferenceLabelsPath(root);
				if (!string.Equals(gold, expectedGold, StringComparison.OrdinalIgnoreCase))
					return SemanticJudgeGoldReadResult.Failure("gold_path_mismatch");

				string goldSha256 = HashFile(gold);
				var entries = new List<SemanticJudgeGoldCase>();
				var caseIds = new HashSet<int>();
				string sourceFile = null;
				string declaredSourceSha256 = null;

				using (var stream = File.OpenRead(gold))
				using (var reader = new StreamReader(stream, StrictUtf8, detectEncodingFromByteOrderMarks: true))
				{
					string line;
					while ((line = reader.ReadLine()) != null)
					{
						if (string.IsNullOrWhiteSpace(line))
							return SemanticJudgeGoldReadResult.Failure("gold_empty_line");
						JObject value = JObject.Parse(line, new JsonLoadSettings
						{
							DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
						});
						SemanticJudgeGoldCase entry = ParseEntry(value);
						if (!caseIds.Add(entry.CaseId))
							return SemanticJudgeGoldReadResult.Failure("gold_duplicate_case");
						if (sourceFile == null)
							sourceFile = entry.SourceFile;
						else if (!string.Equals(sourceFile, entry.SourceFile, StringComparison.Ordinal))
							return SemanticJudgeGoldReadResult.Failure("gold_source_file_mismatch");
						if (declaredSourceSha256 == null)
							declaredSourceSha256 = entry.SourceSha256;
						else if (!string.Equals(declaredSourceSha256, entry.SourceSha256, StringComparison.Ordinal))
							return SemanticJudgeGoldReadResult.Failure("gold_source_sha256_mismatch");
						entries.Add(entry);
					}
				}

				if (!ExpectedCaseIds.SequenceEqual(entries.Select(entry => entry.CaseId)))
					return SemanticJudgeGoldReadResult.Failure("gold_case_set_mismatch");
				string sourcePath = ResolveContainedPath(root, sourceFile);
				if (sourcePath == null || !File.Exists(sourcePath))
					return SemanticJudgeGoldReadResult.Failure("gold_source_missing");
				string sourceSha256 = HashFile(sourcePath);
				if (!string.Equals(sourceSha256, declaredSourceSha256, StringComparison.Ordinal))
					return SemanticJudgeGoldReadResult.Failure("gold_source_hash_mismatch");
				return SemanticJudgeGoldReadResult.Success(entries, goldSha256, sourceSha256);
			}
			catch (DecoderFallbackException)
			{
				return SemanticJudgeGoldReadResult.Failure("gold_invalid_utf8");
			}
			catch (JsonException)
			{
				return SemanticJudgeGoldReadResult.Failure("gold_invalid_json");
			}
			catch (ArgumentException ex)
			{
				return SemanticJudgeGoldReadResult.Failure(ex.Message);
			}
			catch (IOException)
			{
				return SemanticJudgeGoldReadResult.Failure("gold_read_failed");
			}
			catch (UnauthorizedAccessException)
			{
				return SemanticJudgeGoldReadResult.Failure("gold_read_failed");
			}
		}

		private static SemanticJudgeGoldCase ParseEntry(JObject value)
		{
			if (!string.Equals(RequiredString(value, "schema_version"), GoldSchema, StringComparison.Ordinal))
				throw new ArgumentException("gold_schema_version_mismatch");
			int caseId = RequiredInt(value, "case_id");
			if (!ExpectedCaseIds.Contains(caseId))
				throw new ArgumentException("gold_case_id_invalid");
			string humanLabel = RequiredString(value, "human_label");
			if (!HumanLabels.Contains(humanLabel))
				throw new ArgumentException("gold_human_label_invalid");
			string resolution = RequiredString(value, "resolution");
			if (resolution != "resolved" && resolution != "unresolved")
				throw new ArgumentException("gold_resolution_invalid");
			if (resolution == "unresolved" && humanLabel != "human_label_unresolved")
				throw new ArgumentException("gold_unresolved_label_invalid");
			if (resolution == "resolved" && humanLabel == "human_label_unresolved")
				throw new ArgumentException("gold_resolved_label_invalid");
			return new SemanticJudgeGoldCase
			{
				CaseId = caseId,
				Category = RequiredString(value, "category"),
				BatchId = RequiredString(value, "batch_id"),
				GameId = RequiredString(value, "game_id"),
				DecisionIndex = RequiredInt(value, "decision_index"),
				SourceFile = RequiredString(value, "source_file"),
				SourceSha256 = RequiredSha256(value, "source_sha256"),
				InputSha256 = RequiredSha256(value, "input_sha256"),
				HumanLabel = humanLabel,
				HumanRationale = RequiredString(value, "human_rationale"),
				Resolution = resolution,
				ReviewTime = value["review_time"]?.Type == JTokenType.String ? value["review_time"].Value<string>() : null,
				AnnotationSource = RequiredString(value, "annotation_source")
			};
		}

		private static string RequiredString(JObject value, string property)
		{
			string result = value[property]?.Type == JTokenType.String ? value[property].Value<string>() : null;
			if (string.IsNullOrWhiteSpace(result))
				throw new ArgumentException("gold_" + property + "_missing");
			return result;
		}

		private static int RequiredInt(JObject value, string property)
		{
			if (value[property]?.Type != JTokenType.Integer)
				throw new ArgumentException("gold_" + property + "_invalid");
			int result = value[property].Value<int>();
			if (result < 0)
				throw new ArgumentException("gold_" + property + "_invalid");
			return result;
		}

		private static string RequiredSha256(JObject value, string property)
		{
			string result = RequiredString(value, property);
			if (result.Length != 64 || result.Any(character =>
				(character < '0' || character > '9') && (character < 'a' || character > 'f')))
				throw new ArgumentException("gold_" + property + "_invalid");
			return result;
		}

		private static string ResolveContainedPath(string root, string relativePath)
		{
			if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
				return null;
			string full = Path.GetFullPath(Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar)));
			string rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
				? root
				: root + Path.DirectorySeparatorChar;
			return full.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase) ? full : null;
		}

		private static string HashFile(string path)
		{
			using (FileStream stream = File.OpenRead(path))
				return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
		}
	}
}
