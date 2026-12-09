// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneBasicAI.Search
{
	public sealed class SearchResult
	{
		public ActionKey BestActionKey { get; set; }
		public PlayerTask BestAction { get; set; }
		public int BestScore { get; set; }
		public int StateScore { get; set; }
		public int Penalty { get; set; }
		public int EvaluatedNodes { get; set; }
		public string TerminationReason { get; set; }
		public IReadOnlyList<string> ReasonCodes { get; set; }
		public string Error { get; set; }
		public IReadOnlyList<ActionKey> BestPath { get; set; }

		public static SearchResult Failure(string terminationReason, string error = null)
		{
			return Failure(terminationReason, error, new string[0]);
		}

		public static SearchResult Failure(string terminationReason, string error, IReadOnlyList<string> reasonCodes)
		{
			return new SearchResult
			{
				TerminationReason = terminationReason,
				Error = error,
				ReasonCodes = reasonCodes ?? new string[0],
				BestPath = new ActionKey[0]
			};
		}
	}
}
