// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneBasicAI.Policy;

namespace SabberStoneBasicAI.Search
{
	public interface ICandidateEvaluator
	{
		CandidateAdjustment Evaluate(
			PolicyObservation before,
			ActionKey action,
			PolicyObservation after,
			SearchPathContext path);
	}
}
