// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCoreConsole.SemanticCritic;
using SabberStoneCoreConsole.Trajectory;

namespace SabberStoneCoreConsole.SemanticJudge
{
	public sealed class SemanticJudgeEvidenceBuildResult
	{
		private SemanticJudgeEvidenceBuildResult(
			SemanticJudgeDecisionIdentity identity,
			IReadOnlyList<CounterfactualEvidence> evidence,
			string evidenceSetSha256,
			bool baseStatePreserved,
			string errorCode)
		{
			Identity = identity;
			Evidence = evidence ?? Array.Empty<CounterfactualEvidence>();
			EvidenceSetSha256 = evidenceSetSha256;
			BaseStatePreserved = baseStatePreserved;
			ErrorCode = errorCode;
		}

		public bool Succeeded => Identity != null && ErrorCode == null;
		public string ErrorCode { get; }
		public SemanticJudgeDecisionIdentity Identity { get; }
		public IReadOnlyList<CounterfactualEvidence> Evidence { get; }
		public string EvidenceSetSha256 { get; }
		public bool BaseStatePreserved { get; }

		internal static SemanticJudgeEvidenceBuildResult Success(
			SemanticJudgeDecisionIdentity identity,
			IReadOnlyList<CounterfactualEvidence> evidence,
			string evidenceSetSha256,
			bool baseStatePreserved)
		{
			return new SemanticJudgeEvidenceBuildResult(identity, evidence, evidenceSetSha256, baseStatePreserved, null);
		}

		internal static SemanticJudgeEvidenceBuildResult Failure(string errorCode)
		{
			return new SemanticJudgeEvidenceBuildResult(null, Array.Empty<CounterfactualEvidence>(), null, false, errorCode);
		}
	}

	public static class SemanticJudgeCounterfactualEvidenceBuilder
	{
		private const int MaxAlternatives = 64;

		private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
		{
			ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
			Formatting = Formatting.None
		};

		public static SemanticJudgeEvidenceBuildResult Build(
			string repositoryRoot,
			SemanticCriticBatch batch,
			SemanticCriticBatchDecision decision,
			IEnumerable<string> alternativeActionIds)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(repositoryRoot) || batch == null || decision == null)
					return SemanticJudgeEvidenceBuildResult.Failure("evidence_input_invalid");

				SemanticJudgeStateRestoreResult restored = SemanticJudgeStateRestorer.Restore(repositoryRoot, batch, decision);
				if (!restored.Succeeded)
					return SemanticJudgeEvidenceBuildResult.Failure("restore_failed:" + restored.ErrorCode);

				SemanticJudgeRestoredState state = restored.State;
				if (!state.ExactObservationMatch || !state.ExactLegalActionsMatch || state.Game == null || state.Slice == null)
					return SemanticJudgeEvidenceBuildResult.Failure("restore_not_exact");

				HashSet<string> legalActionIds = new HashSet<string>(state.LegalActionIds ?? Array.Empty<string>(), StringComparer.Ordinal);
				if (string.IsNullOrWhiteSpace(decision.ChosenActionId) || !legalActionIds.Contains(decision.ChosenActionId))
					return SemanticJudgeEvidenceBuildResult.Failure("chosen_action_not_legal");

				List<string> requestedAlternatives = alternativeActionIds == null
					? state.LegalActionIds.Where(actionId => !string.Equals(actionId, decision.ChosenActionId, StringComparison.Ordinal)).Take(MaxAlternatives).ToList()
					: alternativeActionIds.ToList();
				if (requestedAlternatives.Count > MaxAlternatives)
					return SemanticJudgeEvidenceBuildResult.Failure("alternatives_limit_exceeded");
				if (requestedAlternatives.Any(string.IsNullOrWhiteSpace))
					return SemanticJudgeEvidenceBuildResult.Failure("alternative_action_missing");
				if (requestedAlternatives.Count != requestedAlternatives.Distinct(StringComparer.Ordinal).Count())
					return SemanticJudgeEvidenceBuildResult.Failure("duplicate_alternative");
				if (requestedAlternatives.Any(actionId => !legalActionIds.Contains(actionId)))
					return SemanticJudgeEvidenceBuildResult.Failure("alternative_action_not_legal");
				if (requestedAlternatives.Any(actionId => string.Equals(actionId, decision.ChosenActionId, StringComparison.Ordinal)))
					return SemanticJudgeEvidenceBuildResult.Failure("alternative_equals_chosen");

				int perspectivePlayerId = decision.Observation.PerspectivePlayerId;
				TrajectoryObservation before = Project(state.Game, perspectivePlayerId);
				string chosenUnsupportedReason = ClassifyUnsupportedBranch(
					FindAction(decision, decision.ChosenActionId)?.Type,
					FindCardText(state.Slice, decision, decision.ChosenActionId));
				string baseGameHash = state.Game.Hash();
				string baseRandomHash = ProbeRandom(state.Game);
				int baseNextCloneIndex = state.Game.NextCloneIndex;
				var evidence = new List<CounterfactualEvidence>(requestedAlternatives.Count);
				if (requestedAlternatives.Count == 0)
				{
					evidence.Add(CreateInconclusive(
						state.Identity,
						decision.ChosenActionId,
						"__no_alternative__",
						before,
						"no_alternative_actions",
						null));
				}
				else
				{
					try
					{
						foreach (string alternativeActionId in requestedAlternatives)
						{
							string alternativeUnsupportedReason = ClassifyUnsupportedBranch(
								FindAction(decision, alternativeActionId)?.Type,
								FindCardText(state.Slice, decision, alternativeActionId));
							if (chosenUnsupportedReason != null || alternativeUnsupportedReason != null)
							{
								string reason = chosenUnsupportedReason != null
									? "chosen_" + chosenUnsupportedReason
									: alternativeUnsupportedReason;
								evidence.Add(CreateInconclusive(state.Identity, decision.ChosenActionId, alternativeActionId, before, reason));
								continue;
							}

							ActionApplication chosen = Apply(state.Game, decision.ChosenActionId, perspectivePlayerId);
							if (chosen.ErrorCode == "action_not_resolved")
								return SemanticJudgeEvidenceBuildResult.Failure("chosen_action_not_resolved");
							if (chosen.ErrorCode != null)
							{
								evidence.Add(CreateInconclusive(state.Identity, decision.ChosenActionId, alternativeActionId, before, "chosen_" + chosen.ErrorCode));
								continue;
							}
							if (!DeepEquals(before, chosen.Before))
								return SemanticJudgeEvidenceBuildResult.Failure("chosen_clone_before_mismatch");

							ActionApplication alternative = Apply(state.Game, alternativeActionId, perspectivePlayerId);
							if (alternative.ErrorCode == "action_not_resolved")
								return SemanticJudgeEvidenceBuildResult.Failure("alternative_action_not_resolved");
							if (alternative.ErrorCode != null)
							{
								evidence.Add(CreateInconclusive(state.Identity, decision.ChosenActionId, alternativeActionId, before, "alternative_" + alternative.ErrorCode));
								continue;
							}
							if (!DeepEquals(before, alternative.Before))
								return SemanticJudgeEvidenceBuildResult.Failure("alternative_clone_before_mismatch");

							evidence.Add(CreateComplete(state.Identity, decision.ChosenActionId, alternativeActionId, before, chosen.After, alternative.After));
						}
					}
					finally
					{
						state.Game.NextCloneIndex = baseNextCloneIndex;
					}
				}

				bool baseStatePreserved = string.Equals(baseGameHash, state.Game.Hash(), StringComparison.Ordinal) &&
					string.Equals(baseRandomHash, ProbeRandom(state.Game), StringComparison.Ordinal) &&
					state.Game.NextCloneIndex == baseNextCloneIndex;
				if (!baseStatePreserved)
					return SemanticJudgeEvidenceBuildResult.Failure("clone_state_mutated");

				SemanticJudgeValidationResult validation = SemanticJudgeEvidenceValidator.ValidateSet(state.Identity, evidence);
				if (!validation.Succeeded)
					return SemanticJudgeEvidenceBuildResult.Failure("evidence_invalid:" + validation.ErrorCode);
				return SemanticJudgeEvidenceBuildResult.Success(
					state.Identity,
					evidence,
					ComputeEvidenceSetSha256(evidence),
					baseStatePreserved);
			}
			catch (ArgumentException ex)
			{
				return SemanticJudgeEvidenceBuildResult.Failure(ex.Message);
			}
			catch (IOException)
			{
				return SemanticJudgeEvidenceBuildResult.Failure("evidence_read_failed");
			}
			catch (UnauthorizedAccessException)
			{
				return SemanticJudgeEvidenceBuildResult.Failure("evidence_read_failed");
			}
			catch (Exception ex)
			{
				return SemanticJudgeEvidenceBuildResult.Failure("evidence_exception:" + ex.GetType().Name);
			}
		}

		public static string ClassifyUnsupportedBranch(string actionType, string sourceCardText)
		{
			if (string.Equals(actionType, "CHOOSE", StringComparison.OrdinalIgnoreCase))
				return "unsupported_choice";

			string text = (sourceCardText ?? string.Empty).ToLowerInvariant();
			if (text.Contains("random") || text.Contains("randomly") || text.Contains("discover") || text.Contains("adapt"))
				return "unsupported_rng";
			if (text.Contains("choose one") || text.Contains("choose a"))
				return "unsupported_choice";
			if (text.Contains("opponent's hand") || text.Contains("opponent’s hand") || text.Contains("opponent's deck") ||
				text.Contains("opponent’s deck") || text.Contains("draw a card") || text.Contains("draw ") || text.Contains("secret"))
				return "hidden_information";
			return null;
		}

		private static CounterfactualEvidence CreateComplete(
			SemanticJudgeDecisionIdentity identity,
			string chosenActionId,
			string alternativeActionId,
			TrajectoryObservation before,
			TrajectoryObservation chosenAfter,
			TrajectoryObservation alternativeAfter)
		{
			var evidence = new CounterfactualEvidence
			{
				Identity = identity,
				Status = "complete",
				RuleId = "replayed_outcome_facts",
				ChosenActionId = chosenActionId,
				EvaluatedActionId = alternativeActionId,
				AlternativeActionWasLegal = true,
				Before = PublicState(before),
				ChosenAfter = PublicState(chosenAfter),
				AlternativeAfter = PublicState(alternativeAfter),
				ChosenOutcome = ToOutcome(chosenActionId, before, chosenAfter),
				AlternativeOutcome = ToOutcome(alternativeActionId, before, alternativeAfter),
				ReasonCodes = new[] { "chosen_exact_replay", "alternative_exact_replay" }
			};
			evidence.EvidenceSha256 = SemanticJudgeEvidenceHasher.Compute(evidence);
			return evidence;
		}

		private static CounterfactualEvidence CreateInconclusive(
			SemanticJudgeDecisionIdentity identity,
			string chosenActionId,
			string alternativeActionId,
			TrajectoryObservation before,
			string reason,
			bool? alternativeActionWasLegal = true)
		{
			var evidence = new CounterfactualEvidence
			{
				Identity = identity,
				Status = "inconclusive",
				InconclusiveReason = reason,
				ChosenActionId = chosenActionId,
				EvaluatedActionId = alternativeActionId,
				AlternativeActionWasLegal = alternativeActionWasLegal,
				Before = PublicState(before),
				ReasonCodes = new[] { reason }
			};
			evidence.EvidenceSha256 = SemanticJudgeEvidenceHasher.Compute(evidence);
			return evidence;
		}

		private static SemanticJudgePublicState PublicState(TrajectoryObservation snapshot)
		{
			return new SemanticJudgePublicState { Snapshot = snapshot };
		}

		private static SemanticJudgeActionOutcomeFacts ToOutcome(string actionId, TrajectoryObservation before, TrajectoryObservation after)
		{
			int beforeEffectiveHealth = EffectiveHealth(before?.OpponentHero);
			int afterEffectiveHealth = EffectiveHealth(after?.OpponentHero);
			int damage = Math.Max(0, beforeEffectiveHealth - afterEffectiveHealth);
			bool immediateLethal = before?.OpponentHero != null && after?.OpponentHero != null &&
				beforeEffectiveHealth > 0 && after.OpponentHero.Health <= 0 && after.IsGameOver &&
				after.WinnerPlayerId == before.PerspectivePlayerId;
			return new SemanticJudgeActionOutcomeFacts
			{
				ActionId = actionId,
				ApplicationStatus = "applied",
				RandomnessStatus = "exact_replay",
				ImmediateLethal = immediateLethal,
				OpponentHeroHealthBefore = before?.OpponentHero?.Health,
				OpponentHeroHealthAfter = after?.OpponentHero?.Health,
				OpponentHeroArmorBefore = before?.OpponentHero?.Armor,
				OpponentHeroArmorAfter = after?.OpponentHero?.Armor,
				DamageToOpponentHero = damage,
				FriendlyHeroHealthBefore = before?.FriendlyHero?.Health,
				FriendlyHeroHealthAfter = after?.FriendlyHero?.Health,
				WinnerPlayerId = after?.WinnerPlayerId,
				GameOver = after?.IsGameOver == true
			};
		}

		private static int EffectiveHealth(TrajectoryHero hero)
		{
			return hero == null ? 0 : hero.Health + hero.Armor;
		}

		private static ActionApplication Apply(Game baseGame, string actionId, int perspectivePlayerId)
		{
			Game clone = baseGame.Clone(logging: false, resetRandomSeed: false, history: false);
			List<PlayerTask> options = clone.CurrentPlayer?.Options();
			ActionKey key = ActionKey.FromActionId(actionId);
			PlayerTask task = key?.Resolve(options);
			if (task == null)
				return ActionApplication.Failure("action_not_resolved");

			TrajectoryObservation before = Project(clone, perspectivePlayerId);
			bool randomHappened = false;
			EventHandler<bool> randomHandler = (sender, happened) => randomHappened |= happened;
			clone.RandomHappenedEvent += randomHandler;
			try
			{
				bool processed = clone.Process(task);
				if (randomHappened)
					return ActionApplication.Failure("unsupported_rng");
				if (!processed)
					return ActionApplication.Failure("process_failed");
				return ActionApplication.Success(before, Project(clone, perspectivePlayerId));
			}
			finally
			{
				clone.RandomHappenedEvent -= randomHandler;
			}
		}

		private static TrajectoryObservation Project(Game game, int perspectivePlayerId)
		{
			return TrajectoryObservationProjector.Project(PolicyObservationFactory.Create(game, perspectivePlayerId));
		}

		private static TrajectoryAction FindAction(SemanticCriticBatchDecision decision, string actionId)
		{
			return decision.LegalActions?.SingleOrDefault(action => string.Equals(action.ActionId, actionId, StringComparison.Ordinal));
		}

		private static string FindCardText(SemanticCriticSlice slice, SemanticCriticBatchDecision decision, string actionId)
		{
			TrajectoryAction action = FindAction(decision, actionId);
			if (action == null || slice?.CardContext == null)
				return null;

			string cardId = null;
			if (string.Equals(action.Type, "HERO_POWER", StringComparison.OrdinalIgnoreCase))
				cardId = decision.Observation?.FriendlyHero?.HeroPowerCardId;
			else if (action.SourceEntityId > 0)
				cardId = (decision.Observation?.FriendlyHand ?? new List<TrajectoryCard>())
					.Where(card => card.EntityId == action.SourceEntityId)
					.Select(card => card.CardId)
					.FirstOrDefault() ??
					(decision.Observation?.FriendlyBoard ?? new List<TrajectoryMinion>())
					.Where(card => card.EntityId == action.SourceEntityId)
					.Select(card => card.CardId)
					.FirstOrDefault() ??
					(decision.Observation?.OpponentBoard ?? new List<TrajectoryMinion>())
					.Where(card => card.EntityId == action.SourceEntityId)
					.Select(card => card.CardId)
					.FirstOrDefault();
			return slice.CardContext.FirstOrDefault(card => string.Equals(card.CardId, cardId, StringComparison.Ordinal))?.Text;
		}

		private static string ComputeEvidenceSetSha256(IEnumerable<CounterfactualEvidence> evidence)
		{
			string value = string.Join("\n", evidence
				.OrderBy(item => item.EvaluatedActionId, StringComparer.Ordinal)
				.Select(item => item.EvaluatedActionId + "|" + item.EvidenceSha256));
			return HashText(value);
		}

		private static bool DeepEquals(TrajectoryObservation expected, TrajectoryObservation actual)
		{
			JToken expectedJson = JToken.Parse(JsonConvert.SerializeObject(expected, Json));
			JToken actualJson = JToken.Parse(JsonConvert.SerializeObject(actual, Json));
			return JToken.DeepEquals(expectedJson, actualJson);
		}

		private static string ProbeRandom(Game game)
		{
			var random = game.Random.Clone();
			var values = new long[8];
			for (int index = 0; index < values.Length; index++)
				values[index] = random.NextLong();
			return HashText(string.Join(",", values.Select(value => value.ToString(CultureInfo.InvariantCulture))));
		}

		private static string HashText(string value)
		{
			return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value ?? string.Empty))).ToLowerInvariant();
		}

		private sealed class ActionApplication
		{
			private ActionApplication(TrajectoryObservation before, TrajectoryObservation after, string errorCode)
			{
				Before = before;
				After = after;
				ErrorCode = errorCode;
			}

			public TrajectoryObservation Before { get; }
			public TrajectoryObservation After { get; }
			public string ErrorCode { get; }

			public static ActionApplication Success(TrajectoryObservation before, TrajectoryObservation after)
			{
				return new ActionApplication(before, after, null);
			}

			public static ActionApplication Failure(string errorCode)
			{
				return new ActionApplication(null, null, errorCode);
			}
		}
	}
}
