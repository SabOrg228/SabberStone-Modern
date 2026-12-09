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
	public sealed class SemanticJudgeCalibrationEntry
	{
		public int CaseId { get; internal set; }
		public string BatchId { get; internal set; }
		public string GameId { get; internal set; }
		public int DecisionIndex { get; internal set; }
		public string InputSha256 { get; internal set; }
		public string SourceSha256 { get; internal set; }
		public string GoldSha256 { get; internal set; }
	}

	public sealed class SemanticJudgeCalibrationReadResult
	{
		private SemanticJudgeCalibrationReadResult(IReadOnlyList<SemanticJudgeCalibrationEntry> entries, string goldSha256, string sourceSha256, string errorCode)
		{
			Entries = entries;
			GoldSha256 = goldSha256;
			SourceSha256 = sourceSha256;
			ErrorCode = errorCode;
		}

		public bool Succeeded => Entries != null;
		public IReadOnlyList<SemanticJudgeCalibrationEntry> Entries { get; }
		public string GoldSha256 { get; }
		public string SourceSha256 { get; }
		public string ErrorCode { get; }

		internal static SemanticJudgeCalibrationReadResult Success(IReadOnlyList<SemanticJudgeCalibrationEntry> entries, string goldSha256, string sourceSha256)
		{
			return new SemanticJudgeCalibrationReadResult(entries, goldSha256, sourceSha256, null);
		}

		internal static SemanticJudgeCalibrationReadResult Failure(string errorCode)
		{
			return new SemanticJudgeCalibrationReadResult(null, null, null, errorCode);
		}
	}

	public static class SemanticJudgeCalibrationReader
	{
		private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);
		private static readonly int[] ExpectedCaseIds = { 1, 6, 10, 11, 12, 13 };

		public static SemanticJudgeCalibrationReadResult Read(string repositoryRoot, string selectorPath)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(repositoryRoot) || string.IsNullOrWhiteSpace(selectorPath) || !Directory.Exists(repositoryRoot) || !File.Exists(selectorPath))
					return SemanticJudgeCalibrationReadResult.Failure("calibration_missing");
				string root = Path.GetFullPath(repositoryRoot);
				string selector = Path.GetFullPath(selectorPath);
				string relative = Path.GetRelativePath(root, selector);
				if (relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || Path.IsPathRooted(relative))
					return SemanticJudgeCalibrationReadResult.Failure("calibration_outside_root");

				string goldPath = SemanticJudgeGoldReader.GetReferenceLabelsPath(root);
				if (!File.Exists(goldPath))
					return SemanticJudgeCalibrationReadResult.Failure("gold_missing");
				string goldSha256 = HashFile(goldPath);
				var entries = new List<SemanticJudgeCalibrationEntry>();
				var caseIds = new HashSet<int>();
				string sourceSha256 = null;
				string declaredGoldSha256 = null;
				using (var stream = File.OpenRead(selector))
				using (var reader = new StreamReader(stream, StrictUtf8, detectEncodingFromByteOrderMarks: true))
				{
					int lineNumber = 0;
					string line;
					while ((line = reader.ReadLine()) != null)
					{
						lineNumber++;
						if (string.IsNullOrWhiteSpace(line))
							return SemanticJudgeCalibrationReadResult.Failure("calibration_empty_line");
						JObject value = JObject.Parse(line, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
						SemanticJudgeCalibrationEntry entry = ParseEntry(value);
						if (!caseIds.Add(entry.CaseId))
							return SemanticJudgeCalibrationReadResult.Failure("calibration_duplicate_case");
						if (sourceSha256 == null)
							sourceSha256 = entry.SourceSha256;
						else if (!string.Equals(sourceSha256, entry.SourceSha256, StringComparison.Ordinal))
							return SemanticJudgeCalibrationReadResult.Failure("calibration_source_sha256_mismatch");
						if (declaredGoldSha256 == null)
							declaredGoldSha256 = entry.GoldSha256;
						else if (!string.Equals(declaredGoldSha256, entry.GoldSha256, StringComparison.Ordinal))
							return SemanticJudgeCalibrationReadResult.Failure("calibration_gold_sha256_mismatch");
						entries.Add(entry);
					}
				}

				if (!ExpectedCaseIds.SequenceEqual(entries.Select(entry => entry.CaseId)))
					return SemanticJudgeCalibrationReadResult.Failure("calibration_case_set_mismatch");
				if (!string.Equals(goldSha256, declaredGoldSha256, StringComparison.Ordinal))
					return SemanticJudgeCalibrationReadResult.Failure("calibration_gold_hash_mismatch");
				if (!MatchesReferenceLabels(goldPath, entries))
					return SemanticJudgeCalibrationReadResult.Failure("calibration_gold_identity_mismatch");
				return SemanticJudgeCalibrationReadResult.Success(entries, goldSha256, sourceSha256);
			}
			catch (DecoderFallbackException)
			{
				return SemanticJudgeCalibrationReadResult.Failure("calibration_invalid_utf8");
			}
			catch (JsonException)
			{
				return SemanticJudgeCalibrationReadResult.Failure("calibration_invalid_json");
			}
			catch (ArgumentException ex)
			{
				return SemanticJudgeCalibrationReadResult.Failure(ex.Message);
			}
			catch (IOException)
			{
				return SemanticJudgeCalibrationReadResult.Failure("calibration_read_failed");
			}
			catch (UnauthorizedAccessException)
			{
				return SemanticJudgeCalibrationReadResult.Failure("calibration_read_failed");
			}
		}

		private static SemanticJudgeCalibrationEntry ParseEntry(JObject value)
		{
			if (!string.Equals(RequiredString(value, "schema_version"), SemanticJudgeContractVersions.Calibration, StringComparison.Ordinal))
				throw new ArgumentException("calibration_schema_version_mismatch");
			int caseId = RequiredInt(value, "case_id");
			if (!ExpectedCaseIds.Contains(caseId))
				throw new ArgumentException("calibration_case_id_invalid");
			return new SemanticJudgeCalibrationEntry
			{
				CaseId = caseId,
				BatchId = RequiredString(value, "batch_id"),
				GameId = RequiredString(value, "game_id"),
				DecisionIndex = RequiredInt(value, "decision_index"),
				InputSha256 = RequiredSha256(value, "input_sha256"),
				SourceSha256 = RequiredSha256(value, "source_sha256"),
				GoldSha256 = RequiredSha256(value, "gold_sha256")
			};
		}

		private static string RequiredString(JObject value, string property)
		{
			string result = value[property]?.Type == JTokenType.String ? value[property].Value<string>() : null;
			if (string.IsNullOrWhiteSpace(result))
				throw new ArgumentException("calibration_" + property + "_missing");
			return result;
		}

		private static int RequiredInt(JObject value, string property)
		{
			if (value[property]?.Type != JTokenType.Integer)
				throw new ArgumentException("calibration_" + property + "_invalid");
			int result = value[property].Value<int>();
			if (result < 0)
				throw new ArgumentException("calibration_" + property + "_invalid");
			return result;
		}

		private static string RequiredSha256(JObject value, string property)
		{
			string result = RequiredString(value, property);
			if (result.Length != 64 || result.Any(character =>
				(character < '0' || character > '9') && (character < 'a' || character > 'f')))
				throw new ArgumentException("calibration_" + property + "_invalid");
			return result;
		}

		private static bool MatchesReferenceLabels(string goldPath, IReadOnlyList<SemanticJudgeCalibrationEntry> entries)
		{
			var gold = new Dictionary<int, JObject>();
			foreach (string line in File.ReadLines(goldPath, StrictUtf8))
			{
				if (string.IsNullOrWhiteSpace(line))
					return false;
				JObject value = JObject.Parse(line, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
				int caseId = value["case_id"]?.Type == JTokenType.Integer ? value["case_id"].Value<int>() : -1;
				if (caseId < 0 || !gold.TryAdd(caseId, value))
					return false;
			}

			foreach (SemanticJudgeCalibrationEntry entry in entries)
			{
				if (!gold.TryGetValue(entry.CaseId, out JObject value) ||
					!string.Equals(entry.BatchId, value["batch_id"]?.Value<string>(), StringComparison.Ordinal) ||
					!string.Equals(entry.GameId, value["game_id"]?.Value<string>(), StringComparison.Ordinal) ||
					entry.DecisionIndex != value["decision_index"]?.Value<int>() ||
					!string.Equals(entry.InputSha256, value["input_sha256"]?.Value<string>(), StringComparison.Ordinal))
					return false;
			}
			return true;
		}

		private static string HashFile(string path)
		{
			using (FileStream stream = File.OpenRead(path))
				return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
		}
	}
}
