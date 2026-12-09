// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;

namespace SabberStoneBasicAI.Search
{
	public sealed class CandidateAdjustment
	{
		public int Value { get; set; }
		public IReadOnlyList<string> ReasonCodes { get; set; }
		public string Error { get; set; }

		public static CandidateAdjustment None() => new CandidateAdjustment
		{
			Value = 0,
			ReasonCodes = new string[0]
		};
	}
}
