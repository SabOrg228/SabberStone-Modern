// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SabberStoneCoreConsole.SemanticJudge
{
	public sealed class SemanticJudgeExplainerEvidence
	{
		internal SemanticJudgeExplainerEvidence(CounterfactualEvidence source)
		{
			EvidenceSha256 = source.EvidenceSha256;
			Status = source.Status;
			ChosenActionId = source.ChosenActionId;
			EvaluatedActionId = source.EvaluatedActionId;
			AlternativeActionWasLegal = source.AlternativeActionWasLegal;

			ChosenApplicationStatus = source.ChosenOutcome?.ApplicationStatus;
			AlternativeApplicationStatus = source.AlternativeOutcome?.ApplicationStatus;
			ChosenRandomnessStatus = source.ChosenOutcome?.RandomnessStatus;
			AlternativeRandomnessStatus = source.AlternativeOutcome?.RandomnessStatus;
			ChosenImmediateLethal = source.Status == "complete" ? source.ChosenOutcome?.ImmediateLethal : null;
			AlternativeImmediateLethal = source.Status == "complete" ? source.AlternativeOutcome?.ImmediateLethal : null;
			ChosenOpponentHeroHealthBefore = source.ChosenOutcome?.OpponentHeroHealthBefore;
			ChosenOpponentHeroHealthAfter = source.ChosenOutcome?.OpponentHeroHealthAfter;
			ChosenOpponentHeroArmorBefore = source.ChosenOutcome?.OpponentHeroArmorBefore;
			ChosenOpponentHeroArmorAfter = source.ChosenOutcome?.OpponentHeroArmorAfter;
			ChosenDamageToOpponentHero = source.ChosenOutcome?.DamageToOpponentHero;
			AlternativeOpponentHeroHealthBefore = source.AlternativeOutcome?.OpponentHeroHealthBefore;
			AlternativeOpponentHeroHealthAfter = source.AlternativeOutcome?.OpponentHeroHealthAfter;
			AlternativeOpponentHeroArmorBefore = source.AlternativeOutcome?.OpponentHeroArmorBefore;
			AlternativeOpponentHeroArmorAfter = source.AlternativeOutcome?.OpponentHeroArmorAfter;
			AlternativeDamageToOpponentHero = source.AlternativeOutcome?.DamageToOpponentHero;
			ChosenFriendlyHeroHealthBefore = source.ChosenOutcome?.FriendlyHeroHealthBefore;
			ChosenFriendlyHeroHealthAfter = source.ChosenOutcome?.FriendlyHeroHealthAfter;
			AlternativeFriendlyHeroHealthBefore = source.AlternativeOutcome?.FriendlyHeroHealthBefore;
			AlternativeFriendlyHeroHealthAfter = source.AlternativeOutcome?.FriendlyHeroHealthAfter;
			ChosenWinnerPlayerId = source.ChosenOutcome?.WinnerPlayerId;
			AlternativeWinnerPlayerId = source.AlternativeOutcome?.WinnerPlayerId;
			ChosenGameOver = source.Status == "complete" ? source.ChosenOutcome?.GameOver : null;
			AlternativeGameOver = source.Status == "complete" ? source.AlternativeOutcome?.GameOver : null;
		}

		public string EvidenceSha256 { get; }
		public string Status { get; }
		public string ChosenActionId { get; }
		public string EvaluatedActionId { get; }
		public bool? AlternativeActionWasLegal { get; }
		public string ChosenApplicationStatus { get; }
		public string AlternativeApplicationStatus { get; }
		public string ChosenRandomnessStatus { get; }
		public string AlternativeRandomnessStatus { get; }
		public bool? ChosenImmediateLethal { get; }
		public bool? AlternativeImmediateLethal { get; }
		public int? ChosenOpponentHeroHealthBefore { get; }
		public int? ChosenOpponentHeroHealthAfter { get; }
		public int? ChosenOpponentHeroArmorBefore { get; }
		public int? ChosenOpponentHeroArmorAfter { get; }
		public int? ChosenDamageToOpponentHero { get; }
		public int? AlternativeOpponentHeroHealthBefore { get; }
		public int? AlternativeOpponentHeroHealthAfter { get; }
		public int? AlternativeOpponentHeroArmorBefore { get; }
		public int? AlternativeOpponentHeroArmorAfter { get; }
		public int? AlternativeDamageToOpponentHero { get; }
		public int? ChosenFriendlyHeroHealthBefore { get; }
		public int? ChosenFriendlyHeroHealthAfter { get; }
		public int? AlternativeFriendlyHeroHealthBefore { get; }
		public int? AlternativeFriendlyHeroHealthAfter { get; }
		public int? ChosenWinnerPlayerId { get; }
		public int? AlternativeWinnerPlayerId { get; }
		public bool? ChosenGameOver { get; }
		public bool? AlternativeGameOver { get; }

		public IReadOnlyList<string> ActionIds => new[] { ChosenActionId, EvaluatedActionId }
			.Where(value => !string.IsNullOrWhiteSpace(value))
			.Distinct(StringComparer.Ordinal)
			.ToList();

		internal IEnumerable<int> NumericFacts
		{
			get
			{
				return new int?[]
				{
					ChosenOpponentHeroHealthBefore, ChosenOpponentHeroHealthAfter,
					ChosenOpponentHeroArmorBefore, ChosenOpponentHeroArmorAfter,
					ChosenDamageToOpponentHero, AlternativeOpponentHeroHealthBefore,
					AlternativeOpponentHeroHealthAfter, AlternativeOpponentHeroArmorBefore,
					AlternativeOpponentHeroArmorAfter, AlternativeDamageToOpponentHero,
					ChosenFriendlyHeroHealthBefore, ChosenFriendlyHeroHealthAfter,
					AlternativeFriendlyHeroHealthBefore, AlternativeFriendlyHeroHealthAfter,
					ChosenWinnerPlayerId, AlternativeWinnerPlayerId
				}
				.Where(value => value.HasValue)
				.Select(value => value.Value);
			}
		}
	}

	public sealed class SemanticJudgeExplainerPrompt
	{
		internal SemanticJudgeExplainerPrompt(
			SemanticJudgeDecisionIdentity identity,
			DeterministicVerdict verdict,
			IReadOnlyList<SemanticJudgeExplainerEvidence> evidence,
			string canonicalJson)
		{
			Identity = identity;
			Verdict = verdict;
			Evidence = evidence;
			CanonicalJson = canonicalJson;
		}

		public SemanticJudgeDecisionIdentity Identity { get; }
		public DeterministicVerdict Verdict { get; }
		public IReadOnlyList<SemanticJudgeExplainerEvidence> Evidence { get; }
		public string CanonicalJson { get; }
	}

	public sealed class SemanticJudgeExplainerPromptBuildResult
	{
		private SemanticJudgeExplainerPromptBuildResult(SemanticJudgeExplainerPrompt prompt, string errorCode)
		{
			Prompt = prompt;
			ErrorCode = errorCode;
		}

		public bool Succeeded => Prompt != null;
		public SemanticJudgeExplainerPrompt Prompt { get; }
		public string ErrorCode { get; }

		internal static SemanticJudgeExplainerPromptBuildResult Success(SemanticJudgeExplainerPrompt prompt)
		{
			return new SemanticJudgeExplainerPromptBuildResult(prompt, null);
		}

		internal static SemanticJudgeExplainerPromptBuildResult Failure(string errorCode)
		{
			return new SemanticJudgeExplainerPromptBuildResult(null, errorCode);
		}
	}

	public static class SemanticJudgeExplainerPromptBuilder
	{
		private const string Instructions = "Explain the deterministic judge result only. Copy identity, rule_id, verdict, and reason_codes exactly; never choose or change them. Use [[evidence:<sha256>]] after every factual claim containing a number, lethal result, or action identity. Use only the public evidence objects supplied here and do not infer hidden state.";

		private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
		{
			ContractResolver = new Newtonsoft.Json.Serialization.DefaultContractResolver
			{
				NamingStrategy = new Newtonsoft.Json.Serialization.SnakeCaseNamingStrategy()
			},
			Formatting = Formatting.None,
			NullValueHandling = NullValueHandling.Include
		};

		public static SemanticJudgeExplainerPromptBuildResult Build(
			DeterministicVerdict verdict,
			IEnumerable<CounterfactualEvidence> evidenceSet)
		{
			if (verdict == null)
				return SemanticJudgeExplainerPromptBuildResult.Failure("verdict_missing");
			if (verdict.Identity == null)
				return SemanticJudgeExplainerPromptBuildResult.Failure("verdict_identity_missing");
			if (!string.Equals(verdict.SchemaVersion, SemanticJudgeContractVersions.Verdict, StringComparison.Ordinal))
				return SemanticJudgeExplainerPromptBuildResult.Failure("verdict_schema_version_mismatch");
			if (string.IsNullOrWhiteSpace(verdict.RuleId))
				return SemanticJudgeExplainerPromptBuildResult.Failure("verdict_rule_id_missing");
			if (!new[] { "suspicious", "not_suspicious", "inconclusive" }.Contains(verdict.Verdict, StringComparer.Ordinal))
				return SemanticJudgeExplainerPromptBuildResult.Failure("verdict_value_invalid");
			if (verdict.ReasonCodes == null || verdict.ReasonCodes.Any(string.IsNullOrWhiteSpace) ||
				verdict.ReasonCodes.Distinct(StringComparer.Ordinal).Count() != verdict.ReasonCodes.Count)
				return SemanticJudgeExplainerPromptBuildResult.Failure("verdict_reason_codes_invalid");

			if (evidenceSet == null)
				return SemanticJudgeExplainerPromptBuildResult.Failure("evidence_missing");
			List<CounterfactualEvidence> evidence;
			try
			{
				evidence = evidenceSet.ToList();
			}
			catch (Exception)
			{
				return SemanticJudgeExplainerPromptBuildResult.Failure("evidence_read_failed");
			}
			if (evidence.Count == 0)
				return SemanticJudgeExplainerPromptBuildResult.Failure("evidence_missing");

			SemanticJudgeValidationResult validation = SemanticJudgeEvidenceValidator.ValidateSet(verdict.Identity, evidence);
			if (!validation.Succeeded)
				return SemanticJudgeExplainerPromptBuildResult.Failure(validation.ErrorCode);
			if (evidence.Any(item => !IsSha256(item.EvidenceSha256)))
				return SemanticJudgeExplainerPromptBuildResult.Failure("evidence_hash_missing");
			if (evidence.Select(item => item.EvidenceSha256).Distinct(StringComparer.Ordinal).Count() != evidence.Count)
				return SemanticJudgeExplainerPromptBuildResult.Failure("duplicate_evidence");
			if ((verdict.EvidenceSha256 ?? Array.Empty<string>()).Any(hash =>
				!IsSha256(hash) || !evidence.Any(item => string.Equals(item.EvidenceSha256, hash, StringComparison.Ordinal))))
				return SemanticJudgeExplainerPromptBuildResult.Failure("verdict_evidence_reference_invalid");

			IReadOnlyList<SemanticJudgeExplainerEvidence> publicEvidence = evidence
				.OrderBy(item => item.EvidenceSha256, StringComparer.Ordinal)
				.Select(item => new SemanticJudgeExplainerEvidence(item))
				.ToList();
			if (publicEvidence.Any(item => item.ActionIds.Any(action => !IsSafeText(action, 256))))
				return SemanticJudgeExplainerPromptBuildResult.Failure("action_identity_invalid");

			var promptPayload = new ExplainerPromptPayload
			{
				SchemaVersion = SemanticJudgeContractVersions.ExplainerInput,
				Identity = verdict.Identity,
				Judge = new ExplainerJudgeFacts(verdict),
				Evidence = publicEvidence,
				Instructions = Instructions
			};
			string canonicalJson = JsonConvert.SerializeObject(promptPayload, Json);
			return SemanticJudgeExplainerPromptBuildResult.Success(new SemanticJudgeExplainerPrompt(
				verdict.Identity,
				verdict,
				publicEvidence,
				canonicalJson));
		}

		private static bool IsSha256(string value)
		{
			return value?.Length == 64 && value.All(character =>
				(character >= '0' && character <= '9') || (character >= 'a' && character <= 'f')) == true;
		}

		private static bool IsSafeText(string value, int maximumLength)
		{
			return !string.IsNullOrWhiteSpace(value) && value.Length <= maximumLength && value.All(character => !char.IsControl(character));
		}

		private sealed class ExplainerPromptPayload
		{
			public string SchemaVersion { get; set; }
			public SemanticJudgeDecisionIdentity Identity { get; set; }
			public ExplainerJudgeFacts Judge { get; set; }
			public IReadOnlyList<SemanticJudgeExplainerEvidence> Evidence { get; set; }
			public string Instructions { get; set; }
		}

		private sealed class ExplainerJudgeFacts
		{
			public ExplainerJudgeFacts(DeterministicVerdict verdict)
			{
				RuleId = verdict.RuleId;
				Verdict = verdict.Verdict;
				ReasonCodes = verdict.ReasonCodes.ToList();
				EvidenceSha256 = (verdict.EvidenceSha256 ?? Array.Empty<string>()).OrderBy(value => value, StringComparer.Ordinal).ToList();
			}

			public string RuleId { get; }
			public string Verdict { get; }
			public IReadOnlyList<string> ReasonCodes { get; }
			public IReadOnlyList<string> EvidenceSha256 { get; }
		}
	}

	public sealed class SemanticJudgeExplainerResponseValidationResult
	{
		private SemanticJudgeExplainerResponseValidationResult(ExplainerResponse response, string errorCode)
		{
			Response = response;
			ErrorCode = errorCode;
		}

		public bool Succeeded => Response != null;
		public ExplainerResponse Response { get; }
		public string ErrorCode { get; }

		internal static SemanticJudgeExplainerResponseValidationResult Success(ExplainerResponse response)
		{
			return new SemanticJudgeExplainerResponseValidationResult(response, null);
		}

		internal static SemanticJudgeExplainerResponseValidationResult Failure(string errorCode)
		{
			return new SemanticJudgeExplainerResponseValidationResult(null, errorCode);
		}
	}

	public static class SemanticJudgeExplainerResponseSerializer
	{
		private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
		{
			ContractResolver = new Newtonsoft.Json.Serialization.DefaultContractResolver
			{
				NamingStrategy = new Newtonsoft.Json.Serialization.SnakeCaseNamingStrategy()
			},
			Formatting = Formatting.None,
			NullValueHandling = NullValueHandling.Include
		};

		public static string Serialize(ExplainerResponse response)
		{
			return JsonConvert.SerializeObject(response, Json);
		}
	}

	public static class SemanticJudgeExplainerResponseValidator
	{
		private static readonly HashSet<string> ExactFields = new HashSet<string>(StringComparer.Ordinal)
		{
			"schema_version", "identity", "rule_id", "verdict", "reason_codes", "evidence_sha256", "explanation", "confidence"
		};
		private static readonly HashSet<string> IdentityFields = new HashSet<string>(StringComparer.Ordinal)
		{
			"schema_version", "batch_id", "game_id", "decision_index", "input_sha256", "source_sha256", "engine_commit", "ruleset_id", "data_hash", "stable_key"
		};
		private static readonly Regex Citation = new Regex(@"\[\[evidence:([0-9a-f]{64})\]\]", RegexOptions.Compiled | RegexOptions.CultureInvariant);
		private static readonly Regex Number = new Regex(@"(?<![A-Za-z])\d+(?:\.\d+)?(?![A-Za-z])", RegexOptions.Compiled | RegexOptions.CultureInvariant);
		private static readonly Regex ExplicitAction = new Regex(@"\baction(?:_id|\s+id)?\s*[:=]\s*([^\s.,;!?]+)", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
		private static readonly Regex FactualClaim = new Regex(@"\b(lethal|damage|health|armor|game\s*[- ]?over|winner|legal|applied|exact\s+replay|random)\b", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
		private static readonly Regex LethalClaim = new Regex(@"\b(lethal|game\s*[- ]?over|killed)\b", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
		private static readonly Regex NegativeClaim = new Regex(@"\b(no|not|never|without|did\s+not|didn't|failed\s+to)\b", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
		private static readonly Regex HiddenClaim = new Regex(@"\b(opponent(?:'s)?\s+(?:hand|deck|secret)|power\s+history|raw\s+game|controller)\b", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

		public static SemanticJudgeExplainerResponseValidationResult Validate(
			string responseJson,
			SemanticJudgeExplainerPrompt prompt)
		{
			if (prompt == null || prompt.Identity == null || prompt.Verdict == null)
				return SemanticJudgeExplainerResponseValidationResult.Failure("explainer_prompt_missing");
			if (string.IsNullOrWhiteSpace(responseJson))
				return SemanticJudgeExplainerResponseValidationResult.Failure("response_invalid_json");

			try
			{
				JObject value = JObject.Parse(responseJson, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
				HashSet<string> actualFields = new HashSet<string>(value.Properties().Select(property => property.Name), StringComparer.Ordinal);
				if (actualFields.Except(ExactFields).Any())
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_extra_field");
				if (ExactFields.Except(actualFields).Any())
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_missing_field");
				if (!StringEquals(value, "schema_version", SemanticJudgeContractVersions.Explainer))
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_schema_version_mismatch");

				SemanticJudgeDecisionIdentity identity = ParseIdentity(value["identity"] as JObject);
				if (identity == null || !prompt.Identity.Matches(identity))
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_identity_mismatch");
				if (!StringEquals(value, "rule_id", prompt.Verdict.RuleId))
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_rule_id_mismatch");
				if (!StringEquals(value, "verdict", prompt.Verdict.Verdict))
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_verdict_mismatch");

				if (!TryReadStringArray(value["reason_codes"], out List<string> reasonCodes) ||
					!reasonCodes.SequenceEqual(prompt.Verdict.ReasonCodes ?? Array.Empty<string>(), StringComparer.Ordinal))
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_reason_codes_mismatch");
				if (!TryReadStringArray(value["evidence_sha256"], out List<string> evidenceReferences))
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_invalid_evidence_references");
				if (evidenceReferences.Any(hash => !IsSha256(hash)) ||
					evidenceReferences.Distinct(StringComparer.Ordinal).Count() != evidenceReferences.Count)
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_invalid_evidence_references");

				string explanation = value["explanation"]?.Type == JTokenType.String ? value["explanation"].Value<string>() : null;
				if (!IsSafeExplanation(explanation))
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_invalid_explanation");
				if (value["confidence"]?.Type != JTokenType.Integer && value["confidence"]?.Type != JTokenType.Float)
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_invalid_confidence");
				double confidence = value["confidence"].Value<double>();
				if (double.IsNaN(confidence) || double.IsInfinity(confidence) || confidence < 0 || confidence > 1)
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_invalid_confidence");

				Dictionary<string, SemanticJudgeExplainerEvidence> facts = prompt.Evidence.ToDictionary(item => item.EvidenceSha256, StringComparer.Ordinal);
				if (evidenceReferences.Any(hash => !facts.ContainsKey(hash)))
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_evidence_reference_unknown");
				List<string> citations = Citation.Matches(explanation).Cast<Match>().Select(match => match.Groups[1].Value).ToList();
				if (explanation.IndexOf("[[evidence:", StringComparison.OrdinalIgnoreCase) >= 0 &&
					Citation.Replace(explanation, string.Empty).IndexOf("[[evidence:", StringComparison.OrdinalIgnoreCase) >= 0)
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_invalid_evidence_reference");
				if (citations.Distinct(StringComparer.Ordinal).Count() != citations.Count)
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_duplicate_evidence_reference");
				if (!evidenceReferences.OrderBy(valueItem => valueItem, StringComparer.Ordinal).SequenceEqual(
					citations.Distinct(StringComparer.Ordinal).OrderBy(valueItem => valueItem, StringComparer.Ordinal), StringComparer.Ordinal))
					return SemanticJudgeExplainerResponseValidationResult.Failure("response_evidence_reference_mismatch");

				string factError = ValidateEvidenceClaims(explanation, citations.Select(hash => facts[hash]).ToList());
				if (factError != null)
					return SemanticJudgeExplainerResponseValidationResult.Failure(factError);

				return SemanticJudgeExplainerResponseValidationResult.Success(new ExplainerResponse
				{
					Identity = identity,
					RuleId = prompt.Verdict.RuleId,
					Verdict = prompt.Verdict.Verdict,
					ReasonCodes = reasonCodes,
					EvidenceSha256 = evidenceReferences.OrderBy(hash => hash, StringComparer.Ordinal).ToList(),
					Explanation = explanation,
					Confidence = confidence
				});
			}
			catch (JsonException)
			{
				return SemanticJudgeExplainerResponseValidationResult.Failure("response_invalid_json");
			}
		}

		private static string ValidateEvidenceClaims(string explanation, IReadOnlyList<SemanticJudgeExplainerEvidence> citedFacts)
		{
			string withoutCitations = Citation.Replace(explanation, string.Empty);
			if (HiddenClaim.IsMatch(withoutCitations))
				return "response_hidden_data_claim";
			if (citedFacts.Count == 0 && (FactualClaim.IsMatch(withoutCitations) || Number.IsMatch(withoutCitations) || ExplicitAction.IsMatch(withoutCitations)))
				return "response_fact_reference_missing";

			foreach (Match action in ExplicitAction.Matches(withoutCitations))
			{
				string actionId = action.Groups[1].Value.Trim('`', '"', '\'');
				if (!citedFacts.Any(fact => fact.ActionIds.Contains(actionId, StringComparer.Ordinal)))
					return "response_action_not_in_evidence";
			}

			foreach (SemanticJudgeExplainerEvidence fact in citedFacts)
			{
				foreach (string actionId in fact.ActionIds)
				{
					if (withoutCitations.IndexOf(actionId, StringComparison.Ordinal) >= 0 &&
						!citedFacts.Any(candidate => candidate.ActionIds.Contains(actionId, StringComparer.Ordinal)))
						return "response_action_not_in_evidence";
				}
			}

			string actionText = withoutCitations;
			foreach (string actionId in citedFacts.SelectMany(fact => fact.ActionIds).Distinct(StringComparer.Ordinal))
				actionText = actionText.Replace(actionId, string.Empty, StringComparison.Ordinal);
			List<decimal> numbers = Number.Matches(actionText).Cast<Match>()
				.Select(match => decimal.Parse(match.Value, CultureInfo.InvariantCulture))
				.ToList();
			HashSet<decimal> knownNumbers = citedFacts
				.SelectMany(fact => fact.NumericFacts)
				.Select(value => (decimal)value)
				.ToHashSet();
			if (numbers.Any(number => !knownNumbers.Contains(number)))
				return "response_number_not_in_evidence";

			if (FactualClaim.IsMatch(withoutCitations) && citedFacts.Count == 0)
				return "response_fact_reference_missing";
			if (LethalClaim.IsMatch(withoutCitations))
			{
				string lethalError = ValidateBooleanClaim(
					withoutCitations,
					citedFacts,
					fact => fact.ChosenImmediateLethal,
					fact => fact.AlternativeImmediateLethal,
					"response_lethal_claim_not_supported");
				if (lethalError != null)
					return lethalError;
			}
			if (Regex.IsMatch(withoutCitations, @"\bwinner\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
			{
				bool negative = NegativeClaim.IsMatch(withoutCitations);
				bool supported = negative
					? citedFacts.All(fact => !fact.ChosenWinnerPlayerId.HasValue && !fact.AlternativeWinnerPlayerId.HasValue)
					: citedFacts.Any(fact => fact.ChosenWinnerPlayerId.HasValue || fact.AlternativeWinnerPlayerId.HasValue);
				if (!supported)
					return "response_winner_claim_not_supported";
			}
			return null;
		}

		private static string ValidateBooleanClaim(
			string text,
			IReadOnlyList<SemanticJudgeExplainerEvidence> facts,
			Func<SemanticJudgeExplainerEvidence, bool?> chosen,
			Func<SemanticJudgeExplainerEvidence, bool?> alternative,
			string errorCode)
		{
			bool negative = NegativeClaim.IsMatch(text);
			IEnumerable<bool?> values = text.IndexOf("chosen", StringComparison.OrdinalIgnoreCase) >= 0 ||
				text.IndexOf("selected", StringComparison.OrdinalIgnoreCase) >= 0
				? facts.Select(chosen)
				: text.IndexOf("alternative", StringComparison.OrdinalIgnoreCase) >= 0 ||
					text.IndexOf("evaluated", StringComparison.OrdinalIgnoreCase) >= 0
					? facts.Select(alternative)
					: facts.SelectMany(fact => new[] { chosen(fact), alternative(fact) });
			List<bool?> known = values.ToList();
			if (known.Count == 0 || known.Any(value => !value.HasValue))
				return errorCode;
			return negative
				? known.Any(value => value.Value) ? errorCode : null
				: known.Any(value => value.Value) ? null : errorCode;
		}

		private static bool IsSafeExplanation(string value)
		{
			return !string.IsNullOrWhiteSpace(value) && value.Length <= 512 && value.All(character => character >= ' ' && character != '\u007f');
		}

		private static SemanticJudgeDecisionIdentity ParseIdentity(JObject value)
		{
			if (value == null)
				return null;
			HashSet<string> actualFields = new HashSet<string>(value.Properties().Select(property => property.Name), StringComparer.Ordinal);
			if (!actualFields.SetEquals(IdentityFields) ||
				!StringEquals(value, "schema_version", SemanticJudgeContractVersions.Identity) ||
				value["batch_id"]?.Type != JTokenType.String || value["game_id"]?.Type != JTokenType.String ||
				value["decision_index"]?.Type != JTokenType.Integer || value["input_sha256"]?.Type != JTokenType.String ||
				value["source_sha256"]?.Type != JTokenType.String || value["engine_commit"]?.Type != JTokenType.String ||
				value["ruleset_id"]?.Type != JTokenType.String || value["data_hash"]?.Type != JTokenType.String)
				return null;
			SemanticJudgeDecisionIdentity identity = new SemanticJudgeDecisionIdentity(
				value["batch_id"].Value<string>(), value["game_id"].Value<string>(), value["decision_index"].Value<int>(),
				value["input_sha256"].Value<string>(), value["source_sha256"].Value<string>(), value["engine_commit"].Value<string>(),
				value["ruleset_id"].Value<string>(), value["data_hash"].Value<string>());
			return value["stable_key"]?.Type == JTokenType.String &&
				string.Equals(value["stable_key"].Value<string>(), identity.StableKey, StringComparison.Ordinal)
				? identity
				: null;
		}

		private static bool TryReadStringArray(JToken value, out List<string> result)
		{
			result = null;
			if (!(value is JArray array))
				return false;
			List<string> values = array.Select(item => item.Type == JTokenType.String ? item.Value<string>() : null).ToList();
			if (values.Any(string.IsNullOrWhiteSpace))
				return false;
			result = values;
			return true;
		}

		private static bool StringEquals(JObject value, string property, string expected)
		{
			return value[property]?.Type == JTokenType.String && string.Equals(value[property].Value<string>(), expected, StringComparison.Ordinal);
		}

		private static bool IsSha256(string value)
		{
			return value?.Length == 64 && value.All(character =>
				(character >= '0' && character <= '9') || (character >= 'a' && character <= 'f')) == true;
		}
	}

	public sealed class SemanticJudgeExplainerResult
	{
		private SemanticJudgeExplainerResult(DeterministicVerdict judgeVerdict, ExplainerResponse response, string errorCode)
		{
			JudgeVerdict = judgeVerdict;
			Response = response;
			ErrorCode = errorCode;
		}

		public bool Succeeded => Response != null;
		public DeterministicVerdict JudgeVerdict { get; }
		public ExplainerResponse Response { get; }
		public string ErrorCode { get; }

		internal static SemanticJudgeExplainerResult Success(DeterministicVerdict judgeVerdict, ExplainerResponse response)
		{
			return new SemanticJudgeExplainerResult(judgeVerdict, response, null);
		}

		internal static SemanticJudgeExplainerResult Failure(DeterministicVerdict judgeVerdict, string errorCode)
		{
			return new SemanticJudgeExplainerResult(judgeVerdict, null, errorCode);
		}
	}

	public static class SemanticJudgeExplainer
	{
		public static async Task<SemanticJudgeExplainerResult> ExplainAsync(
			SemanticJudgeExplainerPrompt prompt,
			Func<SemanticJudgeExplainerPrompt, CancellationToken, Task<string>> completion,
			CancellationToken cancellationToken)
		{
			if (prompt == null || prompt.Verdict == null)
				return SemanticJudgeExplainerResult.Failure(null, "explainer_prompt_missing");
			if (completion == null)
				return SemanticJudgeExplainerResult.Failure(prompt.Verdict, "explainer_transport_missing");
			if (cancellationToken.IsCancellationRequested)
				return SemanticJudgeExplainerResult.Failure(prompt.Verdict, "explainer_cancelled");

			try
			{
				string responseJson = await completion(prompt, cancellationToken).ConfigureAwait(false);
				SemanticJudgeExplainerResponseValidationResult validation = SemanticJudgeExplainerResponseValidator.Validate(responseJson, prompt);
				return validation.Succeeded
					? SemanticJudgeExplainerResult.Success(prompt.Verdict, validation.Response)
					: SemanticJudgeExplainerResult.Failure(prompt.Verdict, validation.ErrorCode);
			}
			catch (OperationCanceledException)
			{
				return SemanticJudgeExplainerResult.Failure(prompt.Verdict, "explainer_cancelled");
			}
			catch (Exception)
			{
				return SemanticJudgeExplainerResult.Failure(prompt.Verdict, "explainer_unavailable");
			}
		}
	}
}
