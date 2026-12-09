// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using System.Security.Cryptography;
using System.Text;
using SabberStoneCoreConsole.Trajectory;

namespace SabberStoneCoreConsole.SemanticJudge
{
	public static class SemanticJudgeContractVersions
	{
		public const string Calibration = "sabberstone.semantic-judge-calibration.v1";
		public const string Identity = "sabberstone.semantic-judge-identity.v1";
		public const string Evidence = "sabberstone.counterfactual-evidence.v1";
		public const string Verdict = "sabberstone.deterministic-verdict.v1";
		public const string ExplainerInput = "sabberstone.explainer-input.v1";
		public const string Explainer = "sabberstone.explainer-response.v1";
	}

	public sealed class SemanticJudgeDecisionIdentity
	{
		public SemanticJudgeDecisionIdentity(string batchId, string gameId, int decisionIndex, string inputSha256, string sourceSha256, string engineCommit, string rulesetId, string dataHash)
		{
			BatchId = batchId;
			GameId = gameId;
			DecisionIndex = decisionIndex;
			InputSha256 = inputSha256;
			SourceSha256 = sourceSha256;
			EngineCommit = engineCommit;
			RulesetId = rulesetId;
			DataHash = dataHash;
		}

		public string SchemaVersion => SemanticJudgeContractVersions.Identity;
		public string BatchId { get; }
		public string GameId { get; }
		public int DecisionIndex { get; }
		public string InputSha256 { get; }
		public string SourceSha256 { get; }
		public string EngineCommit { get; }
		public string RulesetId { get; }
		public string DataHash { get; }

		public string StableKey => string.Join("\u0000", new[]
		{
			BatchId, GameId, DecisionIndex.ToString(System.Globalization.CultureInfo.InvariantCulture), InputSha256, SourceSha256,
			EngineCommit, RulesetId, DataHash
		});

		public bool Matches(SemanticJudgeDecisionIdentity other)
		{
			return other != null && string.Equals(StableKey, other.StableKey, StringComparison.Ordinal);
		}
	}

	public sealed class SemanticJudgePublicState
	{
		public TrajectoryObservation Snapshot { get; set; }
	}

	public sealed class SemanticJudgeActionOutcomeFacts
	{
		public string ActionId { get; set; }
		public string ApplicationStatus { get; set; }
		public string RandomnessStatus { get; set; }
		public bool ImmediateLethal { get; set; }
		public int? OpponentHeroHealthBefore { get; set; }
		public int? OpponentHeroHealthAfter { get; set; }
		public int? OpponentHeroArmorBefore { get; set; }
		public int? OpponentHeroArmorAfter { get; set; }
		public int? DamageToOpponentHero { get; set; }
		public int? FriendlyHeroHealthBefore { get; set; }
		public int? FriendlyHeroHealthAfter { get; set; }
		public int? WinnerPlayerId { get; set; }
		public bool GameOver { get; set; }
	}

	public sealed class CounterfactualEvidence
	{
		public string SchemaVersion { get; set; } = SemanticJudgeContractVersions.Evidence;
		public SemanticJudgeDecisionIdentity Identity { get; set; }
		public string Status { get; set; }
		public string InconclusiveReason { get; set; }
		public string RuleId { get; set; }
		public string ChosenActionId { get; set; }
		public string EvaluatedActionId { get; set; }
		public bool? AlternativeActionWasLegal { get; set; }
		public SemanticJudgePublicState Before { get; set; }
		public SemanticJudgePublicState ChosenAfter { get; set; }
		public SemanticJudgePublicState AlternativeAfter { get; set; }
		public SemanticJudgeActionOutcomeFacts ChosenOutcome { get; set; }
		public SemanticJudgeActionOutcomeFacts AlternativeOutcome { get; set; }
		public IReadOnlyList<string> ReasonCodes { get; set; } = new List<string>();
		public string EvidenceSha256 { get; set; }
	}

	public sealed class DeterministicVerdict
	{
		public string SchemaVersion { get; set; } = SemanticJudgeContractVersions.Verdict;
		public SemanticJudgeDecisionIdentity Identity { get; set; }
		public string RuleId { get; set; }
		public string Verdict { get; set; }
		public IReadOnlyList<string> ReasonCodes { get; set; } = new List<string>();
		public IReadOnlyList<string> EvidenceSha256 { get; set; } = new List<string>();
	}

	public sealed class ExplainerResponse
	{
		public string SchemaVersion { get; set; } = SemanticJudgeContractVersions.Explainer;
		public SemanticJudgeDecisionIdentity Identity { get; set; }
		public string RuleId { get; set; }
		public string Verdict { get; set; }
		public IReadOnlyList<string> ReasonCodes { get; set; } = new List<string>();
		public IReadOnlyList<string> EvidenceSha256 { get; set; } = new List<string>();
		public string Explanation { get; set; }
		public double Confidence { get; set; }
	}

	public sealed class SemanticJudgeValidationResult
	{
		private SemanticJudgeValidationResult(bool succeeded, string errorCode)
		{
			Succeeded = succeeded;
			ErrorCode = errorCode;
		}

		public bool Succeeded { get; }
		public string ErrorCode { get; }

		internal static SemanticJudgeValidationResult Success() => new SemanticJudgeValidationResult(true, null);
		internal static SemanticJudgeValidationResult Failure(string errorCode) => new SemanticJudgeValidationResult(false, errorCode);
	}

	public static class SemanticJudgeEvidenceSerializer
	{
		private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
		{
			ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
			Formatting = Formatting.None,
			NullValueHandling = NullValueHandling.Include
		};

		public static string Serialize(CounterfactualEvidence evidence)
		{
			return JsonConvert.SerializeObject(evidence, Json);
		}
	}

	public static class SemanticJudgeEvidenceHasher
	{
		public static string Compute(CounterfactualEvidence evidence)
		{
			if (evidence == null)
				return null;
			JObject payload = JObject.Parse(SemanticJudgeEvidenceSerializer.Serialize(evidence));
			payload["evidence_sha256"] = JValue.CreateNull();
			return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload.ToString(Formatting.None)))).ToLowerInvariant();
		}
	}

	public static class SemanticJudgeEvidenceValidator
	{
		private static readonly HashSet<string> ForbiddenProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			"opponent_hand", "opponent_deck", "opponent_secret", "secret_id", "power_history", "raw_game", "raw_game_state", "player_task", "controller"
		};

		public static SemanticJudgeValidationResult Validate(SemanticJudgeDecisionIdentity expected, CounterfactualEvidence evidence)
		{
			if (expected == null || evidence == null || evidence.Identity == null || !expected.Matches(evidence.Identity))
				return SemanticJudgeValidationResult.Failure("identity_mismatch");
			if (!string.Equals(evidence.SchemaVersion, SemanticJudgeContractVersions.Evidence, StringComparison.Ordinal))
				return SemanticJudgeValidationResult.Failure("schema_version_mismatch");
			if (!string.Equals(evidence.Status, "complete", StringComparison.Ordinal) && !string.Equals(evidence.Status, "inconclusive", StringComparison.Ordinal))
				return SemanticJudgeValidationResult.Failure("status_invalid");
			if (string.IsNullOrWhiteSpace(evidence.ChosenActionId) || string.IsNullOrWhiteSpace(evidence.EvaluatedActionId))
				return SemanticJudgeValidationResult.Failure("action_identity_missing");
			if (string.Equals(evidence.Status, "inconclusive", StringComparison.Ordinal))
			{
				if (string.IsNullOrWhiteSpace(evidence.InconclusiveReason))
					return SemanticJudgeValidationResult.Failure("inconclusive_reason_missing");
				return ValidateHashAndCanonicalJson(expected, evidence);
			}
			if (evidence.Before?.Snapshot == null || evidence.ChosenAfter?.Snapshot == null || evidence.AlternativeAfter?.Snapshot == null)
				return SemanticJudgeValidationResult.Failure("state_missing");
			if (evidence.ChosenOutcome == null || evidence.AlternativeOutcome == null)
				return SemanticJudgeValidationResult.Failure("outcome_missing");
			if (!string.Equals(evidence.ChosenOutcome.RandomnessStatus, "exact_replay", StringComparison.Ordinal) ||
				!string.Equals(evidence.AlternativeOutcome.RandomnessStatus, "exact_replay", StringComparison.Ordinal))
				return SemanticJudgeValidationResult.Failure("unsupported_rng");
			if (!string.Equals(evidence.ChosenOutcome.ActionId, evidence.ChosenActionId, StringComparison.Ordinal) ||
				!string.Equals(evidence.AlternativeOutcome.ActionId, evidence.EvaluatedActionId, StringComparison.Ordinal))
				return SemanticJudgeValidationResult.Failure("outcome_action_mismatch");
			if (string.Equals(evidence.Status, "complete", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(evidence.InconclusiveReason))
				return SemanticJudgeValidationResult.Failure("inconclusive_reason_on_complete");

			return ValidateHashAndCanonicalJson(expected, evidence);
		}

		public static SemanticJudgeValidationResult ValidateSet(SemanticJudgeDecisionIdentity expected, IEnumerable<CounterfactualEvidence> evidences)
		{
			if (evidences == null)
				return SemanticJudgeValidationResult.Failure("evidence_missing");

			var seenActions = new HashSet<string>(StringComparer.Ordinal);
			var seenHashes = new HashSet<string>(StringComparer.Ordinal);
			foreach (CounterfactualEvidence evidence in evidences)
			{
				SemanticJudgeValidationResult result = Validate(expected, evidence);
				if (!result.Succeeded)
					return result;
				if (!seenActions.Add(evidence.EvaluatedActionId) ||
					(!string.IsNullOrWhiteSpace(evidence.EvidenceSha256) && !seenHashes.Add(evidence.EvidenceSha256)))
					return SemanticJudgeValidationResult.Failure("duplicate_evidence");
			}
			return SemanticJudgeValidationResult.Success();
		}

		private static SemanticJudgeValidationResult ValidateHashAndCanonicalJson(SemanticJudgeDecisionIdentity expected, CounterfactualEvidence evidence)
		{
			if (!string.IsNullOrWhiteSpace(evidence.EvidenceSha256) &&
				!string.Equals(evidence.EvidenceSha256, SemanticJudgeEvidenceHasher.Compute(evidence), StringComparison.Ordinal))
				return SemanticJudgeValidationResult.Failure("evidence_hash_mismatch");
			return ValidateCanonicalJson(expected, SemanticJudgeEvidenceSerializer.Serialize(evidence));
		}

		public static SemanticJudgeValidationResult ValidateCanonicalJson(SemanticJudgeDecisionIdentity expected, string json)
		{
			try
			{
				JObject value = JObject.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
				if (ContainsForbiddenProperty(value))
					return SemanticJudgeValidationResult.Failure("hidden_data_leak");
				if (value["identity"] == null)
					return SemanticJudgeValidationResult.Failure("identity_mismatch");
				SemanticJudgeDecisionIdentity actual = ParseIdentity((JObject)value["identity"]);
				if (expected == null || actual == null || !expected.Matches(actual))
					return SemanticJudgeValidationResult.Failure("identity_mismatch");
				return SemanticJudgeValidationResult.Success();
			}
			catch (JsonException)
			{
				return SemanticJudgeValidationResult.Failure("invalid_json");
			}
		}

		private static SemanticJudgeDecisionIdentity ParseIdentity(JObject value)
		{
			if (value == null || value["batch_id"]?.Type != JTokenType.String || value["game_id"]?.Type != JTokenType.String ||
				value["input_sha256"]?.Type != JTokenType.String || value["source_sha256"]?.Type != JTokenType.String ||
				value["engine_commit"]?.Type != JTokenType.String || value["ruleset_id"]?.Type != JTokenType.String ||
				value["data_hash"]?.Type != JTokenType.String || value["decision_index"]?.Type != JTokenType.Integer)
				return null;
			return new SemanticJudgeDecisionIdentity(
				value["batch_id"].Value<string>(), value["game_id"].Value<string>(), value["decision_index"].Value<int>(),
				value["input_sha256"].Value<string>(), value["source_sha256"].Value<string>(), value["engine_commit"].Value<string>(),
				value["ruleset_id"].Value<string>(), value["data_hash"].Value<string>());
		}

		private static bool ContainsForbiddenProperty(JToken token)
		{
			if (token is JObject obj)
			{
				foreach (JProperty property in obj.Properties())
				{
					if (ForbiddenProperties.Contains(property.Name) || ContainsForbiddenProperty(property.Value))
						return true;
				}
			}
			else if (token is JArray array)
			{
				foreach (JToken item in array)
					if (ContainsForbiddenProperty(item))
						return true;
			}
			return false;
		}
	}
}
