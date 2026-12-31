// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Model;
using SabberStoneBasicAI.Policy;

namespace SabberStoneBasicAI.Search
{
	public sealed class SearchNode
	{
		public Game Game { get; set; }
		public ActionKey ActionKey { get; set; }
		public List<ActionKey> ActionPath { get; set; }
		public PolicyObservation Observation { get; set; }
		public int StateScore { get; set; }
		public int ChoiceValue { get; set; }
		public int CumulativePenalty { get; set; }
		public int TotalScore => StateScore + ChoiceValue - CumulativePenalty;
		public List<string> ReasonCodes { get; set; } = new List<string>();
		public string Error { get; set; }
		public bool IsEndTurn { get; set; }
		public bool IsTerminal { get; set; }
	}
}
