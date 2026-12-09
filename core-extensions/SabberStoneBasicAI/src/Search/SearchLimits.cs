// SPDX-License-Identifier: AGPL-3.0-or-later

namespace SabberStoneBasicAI.Search
{
	public sealed class SearchLimits
	{
		public int MaxActionsPerTurn { get; set; } = 10;
		public int MaxWidth { get; set; } = 32;
		public int MaxNodes { get; set; } = 5000;
		public int? MaxDecisionMilliseconds { get; set; } = null;
	}
}
