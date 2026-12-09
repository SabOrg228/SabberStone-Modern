// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCoreConsole.Trajectory;

namespace SabberStoneCoreConsole.SemanticJudge
{
	public sealed class SemanticJudgeEvaluationResult
	{
		private SemanticJudgeEvaluationResult(DeterministicVerdict verdict, string errorCode)
		{
			Verdict = verdict;
			ErrorCode = errorCode;
		}

		public bool Succeeded => Verdict != null && ErrorCode == null;
		public DeterministicVerdict Verdict { get; }
		public string ErrorCode { get; }

		internal static SemanticJudgeEvaluationResult Success(DeterministicVerdict verdict)
		{
			return new SemanticJudgeEvaluationResult(verdict, null);
		}

		internal static SemanticJudgeEvaluationResult Failure(string errorCode)
		{
			return new SemanticJudgeEvaluationResult(null, errorCode);
		}
	}

	public static class SemanticJudgeDeterministicJudge
	{
		public const string RuleId = "EXACT_IMMEDIATE_LETHAL_MISSED";

		private const string Suspicious = "suspicious";
		private const string NotSuspicious = "not_suspicious";
		private const string Inconclusive = "inconclusive";

		public static SemanticJudgeEvaluationResult Evaluate(
			SemanticJudgeDecisionIdentity expectedIdentity,
			IEnumerable<CounterfactualEvidence> evidenceSet)
		{
			if (expectedIdentity == null)
				return SemanticJudgeEvaluationResult.Failure("identity_missing");

			List<CounterfactualEvidence> evidence = evidenceSet?.ToList();
			if (evidence == null || evidence.Count == 0)
				return InconclusiveResult(expectedIdentity, Array.Empty<string>(), "evidence_missing");

			var seenActions = new HashSet<string>(StringComparer.Ordinal);
			var seenHashes = new HashSet<string>(StringComparer.Ordinal);
			var evidenceRefs = new List<CounterfactualEvidence>();
			var uncertaintyReasons = new List<string>();
			var provenMissedLethals = new List<CounterfactualEvidence>();

			foreach (CounterfactualEvidence item in evidence)
			{
				string envelopeError = ValidateEnvelope(expectedIdentity, item, seenActions, seenHashes);
				if (envelopeError != null)
					return SemanticJudgeEvaluationResult.Failure(envelopeError);

				if (!string.IsNullOrWhiteSpace(item.EvidenceSha256))
					evidenceRefs.Add(item);
				else
				{
					uncertaintyReasons.Add("evidence_hash_missing");
					continue;
				}

				if (string.Equals(item.Status, "inconclusive", StringComparison.Ordinal))
				{
					uncertaintyReasons.Add(item.InconclusiveReason);
					continue;
				}

				if (item.AlternativeActionWasLegal != true)
				{
					uncertaintyReasons.Add("alternative_legality_unproven");
					continue;
				}

				OutcomeProof chosen = ProveImmediateLethal(item, item.ChosenActionId, item.ChosenOutcome, item.ChosenAfter);
				OutcomeProof alternative = ProveImmediateLethal(item, item.EvaluatedActionId, item.AlternativeOutcome, item.AlternativeAfter);
				if (chosen == OutcomeProof.Unknown || alternative == OutcomeProof.Unknown)
				{
					uncertaintyReasons.Add("insufficient_exact_lethal_evidence");
					continue;
				}

				if (chosen == OutcomeProof.NotLethal && alternative == OutcomeProof.Lethal)
					provenMissedLethals.Add(item);
			}

			IReadOnlyList<string> orderedEvidenceRefs = evidenceRefs
				.OrderBy(item => item.EvaluatedActionId, StringComparer.Ordinal)
				.ThenBy(item => item.EvidenceSha256, StringComparer.Ordinal)
				.Select(item => item.EvidenceSha256)
				.ToList();

			if (provenMissedLethals.Count > 0)
			{
				return SemanticJudgeEvaluationResult.Success(new DeterministicVerdict
				{
					Identity = expectedIdentity,
					RuleId = RuleId,
					Verdict = Suspicious,
					ReasonCodes = OrderedReasons("alternative_exact_immediate_lethal", "chosen_action_not_immediate_lethal"),
					EvidenceSha256 = orderedEvidenceRefs
				});
			}

			if (uncertaintyReasons.Count > 0)
				return InconclusiveResult(expectedIdentity, orderedEvidenceRefs, uncertaintyReasons.ToArray());

			return SemanticJudgeEvaluationResult.Success(new DeterministicVerdict
			{
				Identity = expectedIdentity,
				RuleId = RuleId,
				Verdict = NotSuspicious,
				ReasonCodes = OrderedReasons("no_exact_immediate_lethal_missed"),
				EvidenceSha256 = orderedEvidenceRefs
			});
		}

		private static string ValidateEnvelope(
			SemanticJudgeDecisionIdentity expectedIdentity,
			CounterfactualEvidence evidence,
			ISet<string> seenActions,
			ISet<string> seenHashes)
		{
			if (evidence == null || evidence.Identity == null || !expectedIdentity.Matches(evidence.Identity))
				return "identity_mismatch";
			if (!string.Equals(evidence.SchemaVersion, SemanticJudgeContractVersions.Evidence, StringComparison.Ordinal))
				return "schema_version_mismatch";
			if (!string.Equals(evidence.Status, "complete", StringComparison.Ordinal) &&
				!string.Equals(evidence.Status, "inconclusive", StringComparison.Ordinal))
				return "status_invalid";
			if (string.IsNullOrWhiteSpace(evidence.ChosenActionId) || string.IsNullOrWhiteSpace(evidence.EvaluatedActionId))
				return "action_identity_missing";
			if (!seenActions.Add(evidence.EvaluatedActionId))
				return "duplicate_evidence";
			if (string.Equals(evidence.Status, "inconclusive", StringComparison.Ordinal) &&
				string.IsNullOrWhiteSpace(evidence.InconclusiveReason))
				return "inconclusive_reason_missing";

			SemanticJudgeValidationResult canonical = SemanticJudgeEvidenceValidator.ValidateCanonicalJson(
				expectedIdentity,
				SemanticJudgeEvidenceSerializer.Serialize(evidence));
			if (!canonical.Succeeded)
				return canonical.ErrorCode;
			if (!string.IsNullOrWhiteSpace(evidence.EvidenceSha256) &&
				!string.Equals(evidence.EvidenceSha256, SemanticJudgeEvidenceHasher.Compute(evidence), StringComparison.Ordinal))
				return "evidence_hash_mismatch";
			if (!string.IsNullOrWhiteSpace(evidence.EvidenceSha256) && !seenHashes.Add(evidence.EvidenceSha256))
				return "duplicate_evidence";
			return null;
		}

		private static OutcomeProof ProveImmediateLethal(
			CounterfactualEvidence evidence,
			string expectedActionId,
			SemanticJudgeActionOutcomeFacts outcome,
			SemanticJudgePublicState afterState)
		{
			TrajectoryObservation before = evidence.Before?.Snapshot;
			TrajectoryObservation after = afterState?.Snapshot;
			if (before?.OpponentHero == null || after?.OpponentHero == null || outcome == null)
				return OutcomeProof.Unknown;
			if (!string.Equals(outcome.ApplicationStatus, "applied", StringComparison.Ordinal) ||
				!string.Equals(outcome.RandomnessStatus, "exact_replay", StringComparison.Ordinal))
				return OutcomeProof.Unknown;
			if (!string.Equals(outcome.ActionId, expectedActionId, StringComparison.Ordinal))
				return OutcomeProof.Unknown;
			if (!outcome.OpponentHeroHealthBefore.HasValue || !outcome.OpponentHeroHealthAfter.HasValue ||
				!outcome.OpponentHeroArmorBefore.HasValue || !outcome.OpponentHeroArmorAfter.HasValue ||
				!outcome.DamageToOpponentHero.HasValue)
				return OutcomeProof.Unknown;
			if (outcome.OpponentHeroHealthBefore.Value != before.OpponentHero.Health ||
				outcome.OpponentHeroArmorBefore.Value != before.OpponentHero.Armor ||
				outcome.OpponentHeroHealthAfter.Value != after.OpponentHero.Health ||
				outcome.OpponentHeroArmorAfter.Value != after.OpponentHero.Armor ||
				outcome.WinnerPlayerId != after.WinnerPlayerId ||
				outcome.GameOver != after.IsGameOver)
				return OutcomeProof.Unknown;

			int beforeEffectiveHealth = EffectiveHealth(before.OpponentHero);
			int afterEffectiveHealth = EffectiveHealth(after.OpponentHero);
			if (beforeEffectiveHealth <= 0 || outcome.DamageToOpponentHero.Value != Math.Max(0, beforeEffectiveHealth - afterEffectiveHealth))
				return OutcomeProof.Unknown;

			bool stateProvesLethal = after.OpponentHero.Health <= 0 &&
				after.IsGameOver &&
				after.WinnerPlayerId == before.PerspectivePlayerId &&
				outcome.GameOver &&
				outcome.WinnerPlayerId == before.PerspectivePlayerId;
			if (stateProvesLethal)
				return outcome.ImmediateLethal ? OutcomeProof.Lethal : OutcomeProof.Unknown;

			if (after.OpponentHero.Health <= 0 || outcome.ImmediateLethal ||
				(outcome.GameOver && outcome.WinnerPlayerId == before.PerspectivePlayerId))
				return OutcomeProof.Unknown;
			return OutcomeProof.NotLethal;
		}

		private static int EffectiveHealth(TrajectoryHero hero)
		{
			return hero.Health + hero.Armor;
		}

		private static SemanticJudgeEvaluationResult InconclusiveResult(
			SemanticJudgeDecisionIdentity identity,
			IReadOnlyList<string> evidenceRefs,
			params string[] reasons)
		{
			return SemanticJudgeEvaluationResult.Success(new DeterministicVerdict
			{
				Identity = identity,
				RuleId = RuleId,
				Verdict = Inconclusive,
				ReasonCodes = OrderedReasons(reasons.Append("insufficient_exact_lethal_evidence").ToArray()),
				EvidenceSha256 = evidenceRefs ?? Array.Empty<string>()
			});
		}

		private static IReadOnlyList<string> OrderedReasons(params string[] reasons)
		{
			return (reasons ?? Array.Empty<string>())
				.Where(reason => !string.IsNullOrWhiteSpace(reason))
				.Distinct(StringComparer.Ordinal)
				.OrderBy(reason => reason, StringComparer.Ordinal)
				.ToList();
		}

		private enum OutcomeProof
		{
			Unknown,
			NotLethal,
			Lethal
		}
	}
}
