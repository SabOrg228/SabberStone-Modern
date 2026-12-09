// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneCore.Model;
using SabberStoneSilverfish.Oracle;

namespace SabberStoneSilverfish.Policy
{
	/// <summary>
	/// SabberStone-authoritative beam search whose candidate ranking is adjusted by the
	/// local Silverfish penalty oracle. SabberStone alone produces legal actions and
	/// state transitions; Silverfish only adds ranking penalties.
	/// </summary>
	public sealed class SilverfishHeuristicPolicy : IActionPolicy
	{
		public const string DefaultPolicyId = "silverfish-local-v1";

		private readonly DeterministicSearchPolicy _inner;

		public string PolicyId => _inner.PolicyId;

		public SilverfishHeuristicPolicy(long policySeed, SearchLimits limits = null, string policyId = DefaultPolicyId)
		{
			_inner = new DeterministicSearchPolicy(policySeed, limits, new SilverfishPenaltyOracle(), policyId);
		}

		public PolicyDecision Decide(Game game)
		{
			return _inner.Decide(game);
		}
	}
}
