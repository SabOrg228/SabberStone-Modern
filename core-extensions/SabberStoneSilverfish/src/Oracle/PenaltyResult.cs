// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;

namespace SabberStoneSilverfish.Oracle
{
	public sealed class PenaltyResult
	{
		public int Value { get; set; }
		public IReadOnlyList<string> ReasonCodes { get; set; }
		public bool UsedGenericFallback { get; set; }
		public string Error { get; set; }

		public static PenaltyResult GenericFallback(string reason, string error = null) => new PenaltyResult
		{
			Value = 0,
			ReasonCodes = new[] { reason ?? "generic_fallback" },
			UsedGenericFallback = true,
			Error = error
		};

		public static PenaltyResult FromPenalty(int value, IEnumerable<string> reasons = null) => new PenaltyResult
		{
			Value = value,
			ReasonCodes = reasons != null ? new List<string>(reasons) : (IReadOnlyList<string>)new string[0],
			UsedGenericFallback = false,
			Error = null
		};
	}
}
