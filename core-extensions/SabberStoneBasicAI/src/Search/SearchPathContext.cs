// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;

namespace SabberStoneBasicAI.Search
{
	public sealed class SearchPathContext
	{
		public IReadOnlyList<ActionKey> ActionPath { get; set; }
		public int Depth => ActionPath?.Count ?? 0;
		public int RolloutIndex { get; set; }
	}
}
