// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneBasicAI.Policy;
using SabberStoneCore.Model;

namespace SabberStoneBasicAI.Search
{
	public class DeterministicSearchPolicy : IActionPolicy
	{
		public string PolicyId { get; }
		public long PolicySeed { get; }
		public SearchLimits Limits { get; }
		public ICandidateEvaluator CandidateEvaluator { get; }

		public DeterministicSearchPolicy(long policySeed, SearchLimits limits = null, ICandidateEvaluator candidateEvaluator = null, string policyId = "deterministic-search-v1")
		{
			PolicySeed = policySeed;
			Limits = limits ?? new SearchLimits();
			CandidateEvaluator = candidateEvaluator;
			PolicyId = policyId;
		}

		public PolicyDecision Decide(Game game)
		{
			if (game == null)
			{
				return new PolicyDecision
				{
					PolicyId = PolicyId,
					Error = "game_null",
					TerminationReason = "error"
				};
			}

			var request = new SearchRequest
			{
				Game = game,
				PlayerId = game.CurrentPlayer?.Id ?? 0,
				PolicySeed = PolicySeed,
				Limits = Limits,
				CandidateEvaluator = CandidateEvaluator
			};

			var result = DeterministicBeamSearch.Search(request);
			return new PolicyDecision
			{
				Action = result.BestAction,
				ActionId = result.BestActionKey != null ? result.BestActionKey.ToActionId() : string.Empty,
				PolicyId = PolicyId,
				Score = result.BestScore,
				StateScore = result.StateScore,
				Penalty = result.Penalty,
				EvaluatedNodes = result.EvaluatedNodes,
				TerminationReason = result.TerminationReason,
				ReasonCodes = result.ReasonCodes,
				Error = result.Error
			};
		}
	}
}
