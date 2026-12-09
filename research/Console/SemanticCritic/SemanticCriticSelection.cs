// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SabberStoneCoreConsole.Trajectory;

namespace SabberStoneCoreConsole.SemanticCritic
{
	public sealed class SemanticCriticSelectionEntry
	{
		public string BatchId { get; internal set; }
		public string GameId { get; internal set; }
		public int DecisionIndex { get; internal set; }
		public string InputSha256 { get; internal set; }
		public string SourceSha256 { get; internal set; }

		internal string Identity => GameId + "\u0000" + DecisionIndex;
	}

	public sealed class SemanticCriticSelectionReadResult
	{
		private SemanticCriticSelectionReadResult(IReadOnlyList<SemanticCriticSelectionEntry> entries, string sourceSha256, string errorCode)
		{
			Entries = entries;
			SourceSha256 = sourceSha256;
			ErrorCode = errorCode;
		}

		public bool Succeeded => Entries != null;
		public IReadOnlyList<SemanticCriticSelectionEntry> Entries { get; }
		public string SourceSha256 { get; }
		public string ErrorCode { get; }

		internal static SemanticCriticSelectionReadResult Success(IReadOnlyList<SemanticCriticSelectionEntry> entries, string sourceSha256)
		{
			return new SemanticCriticSelectionReadResult(entries, sourceSha256, null);
		}

		internal static SemanticCriticSelectionReadResult Failure(string errorCode)
		{
			return new SemanticCriticSelectionReadResult(null, null, errorCode);
		}
	}

	public static class SemanticCriticSelectionReader
	{
		private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);
		private static readonly JsonLoadSettings Json = new JsonLoadSettings
		{
			DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
		};

		public static SemanticCriticSelectionReadResult Read(string path, string expectedBatchId)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(path))
					return SemanticCriticSelectionReadResult.Failure("selection_missing");
				if (!File.Exists(path))
					return SemanticCriticSelectionReadResult.Failure("selection_missing");
				CompletedBatchVerifier.ValidateBatchId(expectedBatchId);

				var entries = new List<SemanticCriticSelectionEntry>();
				var identities = new HashSet<string>(StringComparer.Ordinal);
				string sourceSha256 = null;
				using (var stream = File.OpenRead(path))
				using (var reader = new StreamReader(stream, StrictUtf8, detectEncodingFromByteOrderMarks: true))
				{
					int lineNumber = 0;
					string line;
					while ((line = reader.ReadLine()) != null)
					{
						lineNumber++;
						if (string.IsNullOrWhiteSpace(line))
							return SemanticCriticSelectionReadResult.Failure("selection_empty_line");
						JObject value = JObject.Parse(line, Json);
						SemanticCriticSelectionEntry entry = ParseEntry(value, expectedBatchId, lineNumber);
						if (sourceSha256 == null)
							sourceSha256 = entry.SourceSha256;
						else if (!string.Equals(sourceSha256, entry.SourceSha256, StringComparison.Ordinal))
							return SemanticCriticSelectionReadResult.Failure("selection_source_sha256_mismatch");
						if (!identities.Add(entry.Identity))
							return SemanticCriticSelectionReadResult.Failure("selection_duplicate_decision");
						entries.Add(entry);
					}
				}

				if (entries.Count < 1 || entries.Count > 30)
					return SemanticCriticSelectionReadResult.Failure("selection_count_out_of_range");
				return SemanticCriticSelectionReadResult.Success(entries, sourceSha256);
			}
			catch (DecoderFallbackException)
			{
				return SemanticCriticSelectionReadResult.Failure("selection_invalid_utf8");
			}
			catch (JsonException)
			{
				return SemanticCriticSelectionReadResult.Failure("selection_invalid_json");
			}
			catch (ArgumentException ex)
			{
				return SemanticCriticSelectionReadResult.Failure(ex.Message);
			}
			catch (IOException)
			{
				return SemanticCriticSelectionReadResult.Failure("selection_read_failed");
			}
			catch (UnauthorizedAccessException)
			{
				return SemanticCriticSelectionReadResult.Failure("selection_read_failed");
			}
		}

		private static SemanticCriticSelectionEntry ParseEntry(JObject value, string expectedBatchId, int lineNumber)
		{
			if (!string.Equals(RequiredString(value, "schema_version"), "sabberstone.semantic-critic.gold.v1", StringComparison.Ordinal))
				throw new ArgumentException("selection_schema_version_mismatch");
			string batchId = RequiredString(value, "batch_id");
			if (!string.Equals(batchId, expectedBatchId, StringComparison.Ordinal))
				throw new ArgumentException("selection_batch_mismatch");
			string gameId = RequiredString(value, "game_id");
			if (gameId.IndexOf('\u0000') >= 0 || gameId.Length > 256)
				throw new ArgumentException("selection_game_id_invalid");
			int decisionIndex = RequiredNonNegativeInt(value, "decision_index");
			string inputSha256 = RequiredSha256(value, "input_sha256");
			string sourceSha256 = RequiredSha256(value, "source_sha256");
			return new SemanticCriticSelectionEntry
			{
				BatchId = batchId,
				GameId = gameId,
				DecisionIndex = decisionIndex,
				InputSha256 = inputSha256,
				SourceSha256 = sourceSha256
			};
		}

		private static string RequiredString(JObject value, string property)
		{
			string result = value[property]?.Type == JTokenType.String ? value[property].Value<string>() : null;
			if (string.IsNullOrWhiteSpace(result))
				throw new ArgumentException("selection_" + property + "_missing");
			return result;
		}

		private static int RequiredNonNegativeInt(JObject value, string property)
		{
			if (value[property]?.Type != JTokenType.Integer)
				throw new ArgumentException("selection_" + property + "_invalid");
			try
			{
				int result = value[property].Value<int>();
				if (result < 0)
					throw new ArgumentException("selection_" + property + "_invalid");
				return result;
			}
			catch (FormatException)
			{
				throw new ArgumentException("selection_" + property + "_invalid");
			}
			catch (OverflowException)
			{
				throw new ArgumentException("selection_" + property + "_invalid");
			}
		}

		private static string RequiredSha256(JObject value, string property)
		{
			string result = RequiredString(value, property);
			if (result.Length != 64 || result.Any(character =>
				(character < '0' || character > '9') && (character < 'a' || character > 'f')))
				throw new ArgumentException("selection_" + property + "_invalid");
			return result;
		}
	}
}
