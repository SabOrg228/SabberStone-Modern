// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Model;

namespace SabberStoneBasicAI.Search
{
	public sealed class SearchRequest
	{
		public Game Game { get; set; }
		public int PlayerId { get; set; }
		public long PolicySeed { get; set; }
		public SearchLimits Limits { get; set; } = new SearchLimits();
		public ICandidateEvaluator CandidateEvaluator { get; set; }
		/// <summary>
		/// Optional diagnostic executor. The production default is Game.Process;
		/// tests use it to prove engine exceptions are controlled failures.
		/// </summary>
		public Action<Game, PlayerTask> SimulationExecutor { get; set; }
	}
}
