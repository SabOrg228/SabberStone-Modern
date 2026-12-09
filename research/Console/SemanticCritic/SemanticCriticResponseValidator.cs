// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SabberStoneCoreConsole.SemanticCritic
{
	public static class SemanticCriticResponseValidator
	{
		private const string SchemaVersion = "sabberstone.semantic-critic-response.v1";
		private static readonly HashSet<string> ExactFields = new HashSet<string>(StringComparer.Ordinal)
		{
			"schema_version", "batch_id", "game_id", "decision_index", "input_sha256", "verdict", "reason_codes", "confidence", "rationale"
		};
		private static readonly HashSet<string> Verdicts = new HashSet<string>(StringComparer.Ordinal)
		{
			"suspicious", "not_suspicious", "inconclusive"
		};
		private static readonly HashSet<string> ReasonCodes = new HashSet<string>(StringComparer.Ordinal)
		{
			"OBSERVATION_ACTION_MISMATCH", "EFFECT_DIRECTION_MISMATCH", "MISSED_IMMEDIATE_PUBLIC_LETHAL",
			"UNEXPLAINED_SELF_TARGET", "UNEXPLAINED_TARGET_CHOICE", "INSUFFICIENT_CONTEXT"
		};

		public static SemanticCriticResponseValidationResult Validate(string responseJson, SemanticCriticResponseIdentity expected)
		{
			if (expected == null)
				return SemanticCriticResponseValidationResult.Failure("response_expected_identity_missing");
			if (string.IsNullOrWhiteSpace(responseJson))
				return SemanticCriticResponseValidationResult.Failure("response_invalid_json");
			try
			{
				JObject value = JObject.Parse(responseJson, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
				HashSet<string> actualFields = new HashSet<string>(value.Properties().Select(property => property.Name), StringComparer.Ordinal);
				if (actualFields.Except(ExactFields).Any())
					return SemanticCriticResponseValidationResult.Failure("response_extra_field");
				if (ExactFields.Except(actualFields).Any())
					return SemanticCriticResponseValidationResult.Failure("response_missing_field");
				if (!StringEquals(value, "schema_version", SchemaVersion))
					return SemanticCriticResponseValidationResult.Failure("response_schema_version_mismatch");
				if (!StringEquals(value, "batch_id", expected.BatchId))
					return SemanticCriticResponseValidationResult.Failure("response_batch_id_mismatch");
				if (!StringEquals(value, "game_id", expected.GameId))
					return SemanticCriticResponseValidationResult.Failure("response_game_id_mismatch");
				if (value["decision_index"]?.Type != JTokenType.Integer || value["decision_index"].Value<int>() != expected.DecisionIndex)
					return SemanticCriticResponseValidationResult.Failure("response_decision_index_mismatch");
				if (!StringEquals(value, "input_sha256", expected.InputSha256))
					return SemanticCriticResponseValidationResult.Failure("response_input_sha256_mismatch");

				string verdict = value["verdict"]?.Type == JTokenType.String ? value["verdict"].Value<string>() : null;
				if (!Verdicts.Contains(verdict ?? string.Empty))
					return SemanticCriticResponseValidationResult.Failure("response_unknown_verdict");
				if (!(value["reason_codes"] is JArray reasonsToken))
					return SemanticCriticResponseValidationResult.Failure("response_invalid_reason_codes");
				List<string> reasons = reasonsToken.Select(token => token.Type == JTokenType.String ? token.Value<string>() : null).ToList();
				if (reasons.Any(reason => !ReasonCodes.Contains(reason ?? string.Empty)))
					return SemanticCriticResponseValidationResult.Failure("response_unknown_reason_code");
				if (reasons.Distinct(StringComparer.Ordinal).Count() != reasons.Count)
					return SemanticCriticResponseValidationResult.Failure("response_duplicate_reason_code");
				if (!HasValidReasonCombination(verdict, reasons))
					return SemanticCriticResponseValidationResult.Failure("response_invalid_reason_combination");
				if (value["confidence"]?.Type != JTokenType.Integer && value["confidence"]?.Type != JTokenType.Float)
					return SemanticCriticResponseValidationResult.Failure("response_invalid_confidence");
				double confidence = value["confidence"].Value<double>();
				if (double.IsNaN(confidence) || double.IsInfinity(confidence) || confidence < 0 || confidence > 1)
					return SemanticCriticResponseValidationResult.Failure("response_invalid_confidence");
				string rationale = value["rationale"]?.Type == JTokenType.String ? value["rationale"].Value<string>() : null;
				if (string.IsNullOrWhiteSpace(rationale) || rationale.Length > 240 || rationale.IndexOfAny(new[] { '\r', '\n' }) >= 0)
					return SemanticCriticResponseValidationResult.Failure("response_invalid_rationale");
				return SemanticCriticResponseValidationResult.Success(new SemanticCriticResponse(verdict, reasons, confidence, rationale));
			}
			catch (JsonException)
			{
				return SemanticCriticResponseValidationResult.Failure("response_invalid_json");
			}
		}

		private static bool StringEquals(JObject value, string property, string expected)
		{
			return value[property]?.Type == JTokenType.String && string.Equals(value[property].Value<string>(), expected, StringComparison.Ordinal);
		}

		private static bool HasValidReasonCombination(string verdict, IReadOnlyCollection<string> reasons)
		{
			if (verdict == "suspicious")
				return reasons.Count >= 1 && reasons.Count <= 3 && !reasons.Contains("INSUFFICIENT_CONTEXT");
			if (verdict == "not_suspicious")
				return reasons.Count == 0;
			return reasons.Count == 1 && reasons.Contains("INSUFFICIENT_CONTEXT");
		}
	}
}
