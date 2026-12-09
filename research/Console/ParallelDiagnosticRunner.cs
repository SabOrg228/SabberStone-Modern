// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneSilverfish.Policy;

namespace SabberStoneCoreConsole
{
	public sealed class ParallelDiagnosticOptions
	{
		public int GameCount { get; set; } = 100;
		public int MaxActions { get; set; } = 40;
		public long Seed { get; set; } = 42;
		public long PolicySeed { get; set; } = 42;
		public int MaxWidth { get; set; } = 8;
		public int MaxNodes { get; set; } = 80;
		public int? FailWorkerId { get; set; }
	}

	public sealed class DiagnosticWorkerResult
	{
		public int WorkerId { get; set; }
		public long Seed { get; set; }
		public string PolicyId { get; set; }
		public string Status { get; set; }
		public string Error { get; set; }
		public int Actions { get; set; }
		public int Turns { get; set; }
		public string GameHash { get; set; }
		public int GameInstanceId { get; set; }
		public List<string> Trace { get; set; } = new List<string>();
	}

	public sealed class ParallelDiagnosticReport
	{
		public List<DiagnosticWorkerResult> SequentialControls { get; } = new List<DiagnosticWorkerResult>();
		public List<DiagnosticWorkerResult> ParallelWorkers { get; } = new List<DiagnosticWorkerResult>();
		public bool SequentialParity { get; set; }
		public int FailedWorkers => ParallelWorkers.Count(w => w.Status == "failed");
	}

	/// <summary>
	/// Checks concurrent policy evaluation in separate games. Each worker creates its own
	/// game, policy and evaluator. The command-line benchmark runs independently.
	/// </summary>
	public static class ParallelDiagnosticRunner
	{
		public static ParallelDiagnosticReport Run(ParallelDiagnosticOptions options = null)
		{
			options = options ?? new ParallelDiagnosticOptions();
			if (options.GameCount <= 0)
				throw new ArgumentOutOfRangeException(nameof(options.GameCount));
			if (options.MaxActions <= 0)
				throw new ArgumentOutOfRangeException(nameof(options.MaxActions));

			// Initialize shared lookup tables before starting the workers.
			Cards.Count.ToString();
			var report = new ParallelDiagnosticReport();
			for (int i = 0; i < options.GameCount; i++)
				report.SequentialControls.Add(RunWorker(i, options, options.FailWorkerId == i));

			var tasks = Enumerable.Range(0, options.GameCount)
				.Select(i => Task.Run(() => RunWorker(i, options, options.FailWorkerId == i)))
				.ToArray();
			Task.WaitAll(tasks);
			report.ParallelWorkers.AddRange(tasks.Select(t => t.Result).OrderBy(r => r.WorkerId));

			report.SequentialParity = report.SequentialControls.Count == report.ParallelWorkers.Count &&
				report.SequentialControls.Zip(report.ParallelWorkers, (sequential, parallel) =>
					sequential.Status == parallel.Status &&
					sequential.Error == parallel.Error &&
					sequential.Actions == parallel.Actions &&
					sequential.GameHash == parallel.GameHash &&
					sequential.Trace.SequenceEqual(parallel.Trace)).All(equal => equal);
			return report;
		}

		private static DiagnosticWorkerResult RunWorker(int workerId, ParallelDiagnosticOptions options, bool injectFailure)
		{
			long seed = options.Seed + workerId;
			var result = new DiagnosticWorkerResult
			{
				WorkerId = workerId,
				Seed = seed,
				Status = "failed"
			};
			try
			{
				var config = new GameConfig
				{
					StartPlayer = 1,
					Player1Name = "PlayerA",
					Player1HeroClass = CardClass.PALADIN,
					Player1Deck = Program.CreateBasicPaladinDeck(),
					Player2Name = "PlayerB",
					Player2HeroClass = CardClass.PALADIN,
					Player2Deck = Program.CreateBasicPaladinDeck(),
					FillDecks = false,
					Shuffle = true,
					SkipMulligan = false,
					Logging = false,
					History = false,
					RandomSeed = (int)seed
				};
				var game = new Game(config);
				result.GameInstanceId = RuntimeHelpers.GetHashCode(game);
				game.StartGame();
				game.Process(ChooseTask.Mulligan(game.Player1, new List<int>()));
				game.Process(ChooseTask.Mulligan(game.Player2, new List<int>()));
				game.MainReady();

				var policy = new SilverfishHeuristicPolicy(options.PolicySeed, new SearchLimits
				{
					MaxActionsPerTurn = 10,
					MaxWidth = options.MaxWidth,
					MaxNodes = options.MaxNodes,
					MaxDecisionMilliseconds = null
				});
				result.PolicyId = policy.PolicyId;
				for (int actionIndex = 0; game.State != State.COMPLETE && actionIndex < options.MaxActions; actionIndex++)
				{
					if (injectFailure)
						throw new InvalidOperationException("injected_oracle_exception");

					var decision = policy.Decide(game);
					if (decision == null || decision.Action == null)
						throw new InvalidOperationException(decision?.Error ?? "worker_policy_returned_no_action");

					var currentOptions = game.CurrentPlayer.Options();
					var matched = currentOptions.FirstOrDefault(option =>
						string.Equals(PolicyDecision.FormatActionId(option), decision.ActionId, StringComparison.Ordinal));
					if (matched == null)
						throw new InvalidOperationException("worker_illegal_action:" + decision.ActionId);

					result.Trace.Add(decision.ActionId);
					game.Process(matched);
				}

				result.Actions = result.Trace.Count;
				result.Turns = game.Turn;
				result.GameHash = game.Hash();
				result.Status = "completed";
			}
			catch (Exception ex)
			{
				result.Error = ex.GetType().Name + ": " + ex.Message;
				result.Status = "failed";
			}
			return result;
		}
	}
}
