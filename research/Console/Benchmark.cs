#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
// SabberStone is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
#endregion
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using System.Threading.Tasks;
using SabberStoneCore.Model.Entities;
using System.IO;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneSilverfish.Admission;
using SabberStoneCoreConsole.Trajectory;
using SabberStoneCoreConsole.SemanticCritic;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace SabberStoneCoreConsole
{
	public partial class Program
	{
		private static int RunTrajectoryExport(BenchmarkOptions options)
		{
			if (options.DecisionTimeoutMs.HasValue)
			{
				Console.Error.WriteLine("--decision-timeout-ms is not allowed with --export-trajectories");
				return 2;
			}
			if (string.IsNullOrWhiteSpace(options.DeckAPath) || string.IsNullOrWhiteSpace(options.DeckBPath) || string.IsNullOrWhiteSpace(options.TrajectoryOutput))
			{
				Console.Error.WriteLine("--export-trajectories requires --deck-a, --deck-b and --output");
				return 2;
			}

			string root = CardAdmissionCatalog.FindRepositoryRoot() ?? Directory.GetCurrentDirectory();
			string allowedOutputRoot = Path.Combine(root, "artifacts", "trajectories");
			string output = Path.GetFullPath(options.TrajectoryOutput);
			if (!output.StartsWith(Path.GetFullPath(allowedOutputRoot) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
			{
				Console.Error.WriteLine("Trajectory output must be below artifacts/trajectories");
				return 2;
			}

			TrajectoryRunResult run = TrajectoryRunner.Run(new TrajectoryRunOptions
			{
				RepositoryRoot = root,
				DeckAPath = options.DeckAPath,
				DeckBPath = options.DeckBPath,
				Batch = options.Batch > 0 ? options.Batch : 1,
				Seed = options.Seed,
				PolicySeed = options.EffectivePolicySeed,
				Policy = options.Policy,
				OpponentPolicy = options.OpponentPolicy,
				MaxActions = options.MaxActions,
				MaxTurns = options.MaxTurns,
				MaxGameSeconds = options.MaxGameSeconds,
				SearchWidth = options.SearchWidth,
				SearchNodes = options.SearchNodes
			});
			TrajectoryPublishResult published = TrajectoryBatchPublisher.Publish(output, run, requireCleanTree: true);
			Console.WriteLine("Trajectory batch: " + (run.BatchId ?? "unavailable"));
			Console.WriteLine("Trajectory publish: " + (published.Succeeded ? (published.AlreadyExists ? "already_exists" : "published") : published.ErrorCode));
			if (published.Succeeded)
				return 0;
			return published.ErrorCode == "dirty_tree_refused" || published.ErrorCode == "run_failed" || published.ErrorCode == "admission_failed" ? 2 : 1;
		}

		private static int RunSemanticCritic(BenchmarkOptions options)
		{
			if (string.IsNullOrWhiteSpace(options.CriticInputRoot) || string.IsNullOrWhiteSpace(options.CriticBatchId) ||
				string.IsNullOrWhiteSpace(options.CriticOutputRoot) || string.IsNullOrWhiteSpace(options.CriticProfilePath))
			{
				Console.Error.WriteLine("--critique-trajectories requires --input-root, --batch, --output-root and --profile");
				return 2;
			}

			SemanticCriticRunResult run = SemanticCriticRunner.Run(new SemanticCriticRunOptions
			{
				InputRoot = options.CriticInputRoot,
				BatchId = options.CriticBatchId,
				OutputRoot = options.CriticOutputRoot,
				ProfilePath = options.CriticProfilePath,
				SelectionPath = options.CriticSelectionPath,
				MaxDecisions = options.MaxDecisions,
				Trial = options.Trial
			});
			if (!run.Succeeded)
			{
				Console.Error.WriteLine((IsCriticInputError(run.ErrorCode) ? "Critic input validation failed: " : "Critic run failed: ") + (run.ErrorCode ?? "unavailable"));
				return IsCriticInputError(run.ErrorCode) ? 3 : 4;
			}
			if (run.AlreadyExists)
			{
				Console.WriteLine("Critic publish: already_exists");
				return 0;
			}

			SemanticCriticPublishResult published = SemanticCriticPublisher.Publish(options.CriticOutputRoot, run);
			Console.WriteLine("Critic run: " + run.CriticRunId);
			Console.WriteLine("Critic publish: " + (published.Succeeded ? "published" : published.ErrorCode));
			return published.Succeeded ? 0 : 4;
		}

		private static bool IsCriticInputError(string errorCode)
		{
			return errorCode != null && (errorCode.StartsWith("profile_", StringComparison.Ordinal) ||
				errorCode.StartsWith("preflight_", StringComparison.Ordinal) ||
				errorCode.StartsWith("batch_", StringComparison.Ordinal) ||
				errorCode.StartsWith("input_", StringComparison.Ordinal) ||
				errorCode == "repository_root_missing" || errorCode == "invalid_batch_id" ||
				errorCode == "max_decisions_out_of_range" || errorCode == "trial_out_of_range" ||
				errorCode == "output_root_overlaps_input");
		}

		private static void PrintBenchmarkSummary(BenchmarkSummary summary)
		{
			Console.WriteLine($"=== SabberStone Benchmark: {summary.Policy} vs {summary.OpponentPolicy} ===");
			Console.WriteLine($"Engine commit:   {summary.EngineCommit}");
			Console.WriteLine($"Ruleset:         {summary.RulesetId} (build {summary.CardBuild})");
			Console.WriteLine($"Seed:            {summary.Seed}, policy seed: {summary.PolicySeed}, batch: {summary.Batch}");
			Console.WriteLine($"Deck validation: {(summary.TrustedAdmission ? "passed" : "failed")}");
			Console.WriteLine($"Matches:         {summary.Matches.Count} ({summary.MatchErrors} errors)");
			Console.WriteLine($"Illegal actions: {summary.IllegalActions}");
			Console.WriteLine($"Timeouts:        {summary.TimeoutDecisions}");
			Console.WriteLine($"Fallbacks:       {summary.FallbackDecisions}");
			Console.WriteLine($"Nodes/decision:  {summary.AverageNodesPerDecision:F1}");
			Console.WriteLine($"Decision p50/p95/p99: {summary.DecisionLatencyP50Ms:F1} / {summary.DecisionLatencyP95Ms:F1} / {summary.DecisionLatencyP99Ms:F1} ms");
			foreach (string reason in summary.AdmissionFailureReasons)
				Console.WriteLine($"  deck validation error: {reason}");
			if (!string.IsNullOrEmpty(summary.DiagnosticsError))
				Console.WriteLine($"  diagnostics error: {summary.DiagnosticsError}");
			Console.WriteLine($"Diagnostics:     {summary.DiagnosticsPath}");
		}
	}

	public sealed class BenchmarkOptions
	{
		public static readonly string[] KnownPolicies = { "random", "random_v1", "basic-aggro", "silverfish" };

		public string Policy { get; set; } = "random";
		public string OpponentPolicy { get; set; } = "random";
		public long Seed { get; set; } = 42;
		public long PolicySeed { get; set; }
		public int Batch { get; set; }
		public int MaxActions { get; set; } = 2000;
		public int MaxTurns { get; set; } = 100;
		public int MaxGameSeconds { get; set; } = 60;
		public int? DecisionTimeoutMs { get; set; }
		public int SearchWidth { get; set; } = 32;
		public int SearchNodes { get; set; } = 5000;
		public string DiagnosticsPath { get; set; }
		public bool Verbose { get; set; } = true;
		public bool ShowHelp { get; set; }
		public bool ExportTrajectories { get; set; }
		public bool CritiqueTrajectories { get; set; }
		public string DeckAPath { get; set; }
		public string DeckBPath { get; set; }
		public string TrajectoryOutput { get; set; }
		public string CriticInputRoot { get; set; }
		public string CriticBatchId { get; set; }
		public string CriticOutputRoot { get; set; }
		public string CriticProfilePath { get; set; }
		public string CriticSelectionPath { get; set; }
		public int MaxDecisions { get; set; } = 1;
		public int Trial { get; set; }

		public long EffectivePolicySeed => PolicySeed != 0 ? PolicySeed : Seed;

		public SearchLimits ToSearchLimits()
		{
			return new SearchLimits
			{
				MaxActionsPerTurn = 10,
				MaxWidth = SearchWidth,
				MaxNodes = SearchNodes,
				MaxDecisionMilliseconds = DecisionTimeoutMs
			};
		}

		public static bool TryParse(string[] args, out BenchmarkOptions options, out string error)
		{
			options = new BenchmarkOptions();
			error = null;
			bool critiqueMode = args != null && args.Contains("--critique-trajectories", StringComparer.Ordinal);

			for (int i = 0; i < args.Length; i++)
			{
				string arg = args[i];
				switch (arg)
				{
					case "--policy":
						if (!TryTakeValue(args, ref i, out string policy)) { error = "--policy requires a value"; return false; }
						if (!KnownPolicies.Contains(policy, StringComparer.OrdinalIgnoreCase)) { error = "unknown policy: " + policy; return false; }
						options.Policy = policy;
						break;
					case "--opponent-policy":
						if (!TryTakeValue(args, ref i, out string opponent)) { error = "--opponent-policy requires a value"; return false; }
						if (!KnownPolicies.Contains(opponent, StringComparer.OrdinalIgnoreCase)) { error = "unknown opponent policy: " + opponent; return false; }
						options.OpponentPolicy = opponent;
						break;
					case "--seed":
						if (!TryTakeValue(args, ref i, out string seedText) || !long.TryParse(seedText, out long seed)) { error = "--seed requires an integer"; return false; }
						options.Seed = seed;
						break;
					case "--policy-seed":
						if (!TryTakeValue(args, ref i, out string policySeedText) || !long.TryParse(policySeedText, out long policySeed)) { error = "--policy-seed requires an integer"; return false; }
						options.PolicySeed = policySeed;
						break;
					case "--batch":
						if (!TryTakeValue(args, ref i, out string batchText)) { error = critiqueMode ? "--batch requires an id" : "--batch requires a non-negative integer"; return false; }
						if (critiqueMode)
						{
							if (string.IsNullOrWhiteSpace(batchText)) { error = "--batch requires an id"; return false; }
							options.CriticBatchId = batchText;
						}
						else
						{
							if (!int.TryParse(batchText, out int batch) || batch < 0) { error = "--batch requires a non-negative integer"; return false; }
							options.Batch = batch;
						}
						break;
					case "--max-actions":
						if (!TryTakeValue(args, ref i, out string maxActionsText) || !int.TryParse(maxActionsText, out int maxActions) || maxActions <= 0) { error = "--max-actions requires a positive integer"; return false; }
						options.MaxActions = maxActions;
						break;
					case "--max-turns":
						if (!TryTakeValue(args, ref i, out string maxTurnsText) || !int.TryParse(maxTurnsText, out int maxTurns) || maxTurns <= 0) { error = "--max-turns requires a positive integer"; return false; }
						options.MaxTurns = maxTurns;
						break;
					case "--max-game-seconds":
						if (!TryTakeValue(args, ref i, out string maxGameSecondsText) || !int.TryParse(maxGameSecondsText, out int maxGameSeconds) || maxGameSeconds <= 0) { error = "--max-game-seconds requires a positive integer"; return false; }
						options.MaxGameSeconds = maxGameSeconds;
						break;
					case "--export-trajectories":
						options.ExportTrajectories = true;
						break;
					case "--critique-trajectories":
						options.CritiqueTrajectories = true;
						break;
					case "--input-root":
						if (!TryTakeValue(args, ref i, out string criticInputRoot)) { error = "--input-root requires a path"; return false; }
						options.CriticInputRoot = criticInputRoot;
						break;
					case "--output-root":
						if (!TryTakeValue(args, ref i, out string criticOutputRoot)) { error = "--output-root requires a path"; return false; }
						options.CriticOutputRoot = criticOutputRoot;
						break;
					case "--profile":
						if (!TryTakeValue(args, ref i, out string criticProfilePath)) { error = "--profile requires a path"; return false; }
						options.CriticProfilePath = criticProfilePath;
						break;
					case "--selection":
						if (!TryTakeValue(args, ref i, out string criticSelectionPath)) { error = "--selection requires a path"; return false; }
						options.CriticSelectionPath = criticSelectionPath;
						break;
					case "--max-decisions":
						if (!TryTakeValue(args, ref i, out string maxDecisionsText) || !int.TryParse(maxDecisionsText, out int maxDecisions) || maxDecisions < 1 || maxDecisions > 30) { error = "--max-decisions requires an integer from 1 to 30"; return false; }
						options.MaxDecisions = maxDecisions;
						break;
					case "--trial":
						if (!TryTakeValue(args, ref i, out string trialText) || !int.TryParse(trialText, out int trial) || trial < 0) { error = "--trial requires a non-negative integer"; return false; }
						options.Trial = trial;
						break;
					case "--deck-a":
						if (!TryTakeValue(args, ref i, out string deckAPath)) { error = "--deck-a requires a path"; return false; }
						options.DeckAPath = deckAPath;
						break;
					case "--deck-b":
						if (!TryTakeValue(args, ref i, out string deckBPath)) { error = "--deck-b requires a path"; return false; }
						options.DeckBPath = deckBPath;
						break;
					case "--output":
						if (!TryTakeValue(args, ref i, out string trajectoryOutput)) { error = "--output requires a path"; return false; }
						options.TrajectoryOutput = trajectoryOutput;
						break;
					case "--decision-timeout-ms":
						if (!TryTakeValue(args, ref i, out string timeoutText) || !int.TryParse(timeoutText, out int timeout) || timeout < 0) { error = "--decision-timeout-ms requires a non-negative integer"; return false; }
						options.DecisionTimeoutMs = timeout == 0 ? (int?)null : timeout;
						break;
					case "--search-width":
						if (!TryTakeValue(args, ref i, out string widthText) || !int.TryParse(widthText, out int width) || width <= 0) { error = "--search-width requires a positive integer"; return false; }
						options.SearchWidth = width;
						break;
					case "--search-nodes":
						if (!TryTakeValue(args, ref i, out string nodesText) || !int.TryParse(nodesText, out int nodes) || nodes <= 0) { error = "--search-nodes requires a positive integer"; return false; }
						options.SearchNodes = nodes;
						break;
					case "--diagnostics":
						if (!TryTakeValue(args, ref i, out string diagnostics)) { error = "--diagnostics requires a path"; return false; }
						options.DiagnosticsPath = diagnostics;
						break;
					case "--quiet":
					case "-q":
						options.Verbose = false;
						break;
					case "--verbose":
					case "-v":
						options.Verbose = true;
						break;
					case "--headless":
						break;
					case "--help":
					case "-h":
						options.ShowHelp = true;
						break;
					default:
						error = "unknown argument: " + arg;
						return false;
				}
			}

			return true;
		}

		private static bool TryTakeValue(string[] args, ref int index, out string value)
		{
			if (index + 1 >= args.Length)
			{
				value = null;
				return false;
			}
			value = args[++index];
			return true;
		}

		public static void PrintUsage()
		{
			Console.WriteLine("SabberStone Headless Runner");
			Console.WriteLine("Usage:");
			Console.WriteLine("  dotnet run -- --lab config.json [--check] [--registry support.json]");
			Console.WriteLine("  dotnet run -- [--headless] [--seed <long>] [--policy random] [--quiet]");
			Console.WriteLine("  dotnet run -- --batch <int> [--seed <long>] [--policy-seed <long>] [--policy <name>] [--opponent-policy <name>]");
			Console.WriteLine("                [--max-actions <int>] [--decision-timeout-ms <int>] [--search-width <int>] [--search-nodes <int>]");
			Console.WriteLine("                [--diagnostics <path>]");
			Console.WriteLine("  dotnet run -- --export-trajectories --deck-a <manifest> --deck-b <manifest> --output artifacts/trajectories/<run>");
			Console.WriteLine("                [--batch <int>] [--seed <long>] [--policy-seed <long>] [--policy <name>] [--opponent-policy <name>]");
			Console.WriteLine("                [--max-actions <int>] [--max-turns <int>] [--max-game-seconds <int>] [--search-width <int>] [--search-nodes <int>]");
			Console.WriteLine("  dotnet run -- --critique-trajectories --input-root <trajectory-root> --batch <id> --output-root <root> --profile <file>");
			Console.WriteLine("                [--selection <decision-selection.jsonl>] [--max-decisions 1..30] [--trial <non-negative-int>]");
			Console.WriteLine("Policies: random | basic-aggro | silverfish");
			Console.WriteLine("Exit codes: 0 published/already_exists, 1 match/policy/illegal-action failure, 2 invalid CLI, 3 critic input validation failed, 4 critic run or output failed");
		}
	}

	public sealed class DecisionRecord
	{
		public int SchemaVersion { get; set; } = 1;
		public string EngineCommit { get; set; }
		public string RulesetId { get; set; }
		public string MatchId { get; set; }
		public int DecisionIndex { get; set; }
		public int ActivePlayerId { get; set; }
		public int ActiveSeat { get; set; }
		public string PolicyId { get; set; }
		public long Seed { get; set; }
		public long PolicySeed { get; set; }
		public bool OperationalTimeoutEnabled { get; set; }
		public SearchLimitsRecord SearchLimits { get; set; }
		public List<string> LegalActionIds { get; set; } = new List<string>();
		public string ChosenActionId { get; set; }
		public int Score { get; set; }
		public int StateScore { get; set; }
		public int Penalty { get; set; }
		public List<string> PenaltyReasons { get; set; } = new List<string>();
		public int EvaluatedNodes { get; set; }
		public string TerminationReason { get; set; }
		public bool Fallback { get; set; }
		public string Error { get; set; }
		public double LatencyMs { get; set; }
	}

	public sealed class SearchLimitsRecord
	{
		public int MaxActionsPerTurn { get; set; }
		public int MaxWidth { get; set; }
		public int MaxNodes { get; set; }
		public int? MaxDecisionMs { get; set; }
	}

	public sealed class MatchRecord
	{
		public string MatchId { get; set; }
		public int Index { get; set; }
		public long Seed { get; set; }
		public int PolicySeat { get; set; }
		public string PolicyId { get; set; }
		public string OpponentPolicyId { get; set; }
		public string Winner { get; set; }
		public string TerminationReason { get; set; }
		public int Turns { get; set; }
		public int Actions { get; set; }
		public int IllegalActions { get; set; }
		public int Decisions { get; set; }
		public string Error { get; set; }
		public double LatencyMs { get; set; }
	}

	public sealed class BenchmarkSummary
	{
		public int SchemaVersion { get; set; } = 1;
		public string EngineCommit { get; set; }
		public bool EngineDirty { get; set; }
		public string RulesetId { get; set; } = "hearthstonejson-251952";
		public string CardBuild { get; set; } = "251952";
		public string Policy { get; set; }
		public string OpponentPolicy { get; set; }
		public long Seed { get; set; }
		public long PolicySeed { get; set; }
		public int Batch { get; set; }
		public bool TrustedAdmission { get; set; } = true;
		public bool OperationalTimeoutEnabled { get; set; }
		public int MaxActionsPerTurn { get; set; }
		public int MaxWidth { get; set; }
		public int MaxNodes { get; set; }
		public int? MaxDecisionMs { get; set; }
		public int IllegalActions { get; set; }
		public int MatchErrors { get; set; }
		public int TimeoutDecisions { get; set; }
		public int FallbackDecisions { get; set; }
		public int OracleErrorDecisions { get; set; }
		public int UnsupportedQuarantined { get; set; }
		public int TotalActions { get; set; }
		public double DecisionLatencyP50Ms { get; set; }
		public double DecisionLatencyP95Ms { get; set; }
		public double DecisionLatencyP99Ms { get; set; }
		public double AverageNodesPerDecision { get; set; }
		public double GameLatencyTotalMs { get; set; }
		public string DiagnosticsPath { get; set; }
		public string DiagnosticsError { get; set; }
		public List<string> AdmissionFailureReasons { get; set; } = new List<string>();

		[JsonIgnore]
		public List<MatchRecord> Matches { get; set; } = new List<MatchRecord>();

		[JsonIgnore]
		public List<DecisionRecord> Decisions { get; set; } = new List<DecisionRecord>();
	}

	public static class BenchmarkRunner
	{
		private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
		{
			ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
			Formatting = Formatting.None
		};

		private static readonly JsonSerializerSettings PrettyJsonSettings = new JsonSerializerSettings
		{
			ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
			Formatting = Formatting.Indented
		};

		public static BenchmarkSummary Run(BenchmarkOptions options, AdmissionReport admission = null)
		{
			if (options == null)
				throw new ArgumentNullException(nameof(options));

			var summary = new BenchmarkSummary
			{
				EngineCommit = ResolveEngineCommit(),
				EngineDirty = ResolveEngineDirty(),
				RulesetId = "hearthstonejson-251952",
				CardBuild = "251952",
				Policy = options.Policy,
				OpponentPolicy = options.OpponentPolicy,
				Seed = options.Seed,
				PolicySeed = options.EffectivePolicySeed,
				Batch = options.Batch > 0 ? options.Batch : 1,
				OperationalTimeoutEnabled = options.DecisionTimeoutMs.HasValue,
				MaxActionsPerTurn = 10,
				MaxWidth = options.SearchWidth,
				MaxNodes = options.SearchNodes,
				MaxDecisionMs = options.DecisionTimeoutMs
			};

			admission = admission ?? CardAdmissionCatalog.AdmitBasicPaladin();
			summary.TrustedAdmission = admission != null && admission.Trusted;
			summary.AdmissionFailureReasons = admission?.FailureReasons ?? new List<string> { "admission_not_evaluated" };
			summary.UnsupportedQuarantined = admission?.CardChecks?.Count(c => !c.Admitted) ?? 0;

			if (summary.TrustedAdmission && !DeckMatchesAdmission(admission))
			{
				summary.TrustedAdmission = false;
				summary.AdmissionFailureReasons.Add("deck_manifest_mismatch");
			}

			if (!summary.TrustedAdmission)
			{
				TryWriteDiagnostics(options, summary);
				return summary;
			}

			for (int i = 0; i < summary.Batch; i++)
			{
				long gameSeed = options.Seed + (i / 2);
				int policySeat = i % 2 == 0 ? 1 : 2;
				MatchRecord match = RunMatch(options, summary, i, gameSeed, policySeat);
				summary.Matches.Add(match);
			}

			summary.TotalActions = summary.Matches.Sum(m => m.Actions);
			summary.IllegalActions = summary.Matches.Sum(m => m.IllegalActions);
			summary.MatchErrors = summary.Matches.Count(m => !string.IsNullOrEmpty(m.Error));
			summary.GameLatencyTotalMs = summary.Matches.Sum(m => m.LatencyMs);
			// Decision metrics include actions from the policy under evaluation.
			summary.TimeoutDecisions = summary.Decisions.Count(d => d.TerminationReason == "time_budget");
			summary.FallbackDecisions = summary.Decisions.Count(d => d.Fallback);
			summary.OracleErrorDecisions = summary.Decisions.Count(d =>
				d.PenaltyReasons != null && d.PenaltyReasons.Contains("silverfish_oracle_error"));

			List<double> latencies = summary.Decisions.Select(d => d.LatencyMs).ToList();
			summary.DecisionLatencyP50Ms = Percentile(latencies, 50);
			summary.DecisionLatencyP95Ms = Percentile(latencies, 95);
			summary.DecisionLatencyP99Ms = Percentile(latencies, 99);
			summary.AverageNodesPerDecision = summary.Decisions.Count == 0
				? 0
				: summary.Decisions.Average(d => (double)d.EvaluatedNodes);

			TryWriteDiagnostics(options, summary);
			return summary;
		}

		private static bool DeckMatchesAdmission(AdmissionReport admission)
		{
			if (admission?.CardChecks == null || admission.CardChecks.Count == 0)
				return false;

			var expected = admission.CardChecks
				.GroupBy(c => c.CardId, StringComparer.Ordinal)
				.ToDictionary(g => g.Key, g => g.Sum(c => c.Occurrences), StringComparer.Ordinal);
			var actual = Program.CreateBasicPaladinDeck()
				.GroupBy(c => c.Id, StringComparer.Ordinal)
				.ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);

			return actual.Count == expected.Count &&
			       actual.All(kv => expected.TryGetValue(kv.Key, out int count) && count == kv.Value);
		}

		public static int ClassifyExitCode(BenchmarkSummary summary)
		{
			if (summary == null)
				return 2;
			if (!summary.TrustedAdmission)
				return 2;
			if (summary.MatchErrors > 0 || summary.IllegalActions > 0)
				return 1;
			if (!string.IsNullOrEmpty(summary.DiagnosticsError))
				return 1;
			foreach (MatchRecord match in summary.Matches)
			{
				if (match.TerminationReason != "completed" && match.TerminationReason != "action_limit")
					return 1;
			}
			return 0;
		}

		private static MatchRecord RunMatch(BenchmarkOptions options, BenchmarkSummary summary, int index, long seed, int policySeat)
		{
			var record = new MatchRecord
			{
				MatchId = seed + "-seat" + policySeat,
				Index = index,
				Seed = seed,
				PolicySeat = policySeat
			};

			var sw = Stopwatch.StartNew();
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
				game.StartGame();

				game.Process(ChooseTask.Mulligan(game.Player1, new List<int>()));
				game.Process(ChooseTask.Mulligan(game.Player2, new List<int>()));
				game.MainReady();

				long policySeed = options.EffectivePolicySeed;
				SearchLimits limits = options.ToSearchLimits();
				IActionPolicy seat1 = policySeat == 1
					? Program.CreatePolicy(options.Policy, policySeed, limits)
					: Program.CreatePolicy(options.OpponentPolicy, policySeed, limits);
				IActionPolicy seat2 = policySeat == 1
					? Program.CreatePolicy(options.OpponentPolicy, policySeed, limits)
					: Program.CreatePolicy(options.Policy, policySeed, limits);
				record.PolicyId = policySeat == 1 ? seat1.PolicyId : seat2.PolicyId;
				record.OpponentPolicyId = policySeat == 1 ? seat2.PolicyId : seat1.PolicyId;

				int actions = 0;
				int decisionIndex = 0;
				while (game.State != State.COMPLETE && actions < options.MaxActions)
				{
					Controller controller = game.CurrentPlayer;
					int activeSeat = controller.Id == game.Player1.Id ? 1 : 2;
					IActionPolicy policy = activeSeat == 1 ? seat1 : seat2;

					List<PlayerTask> currentOptions = controller.Options();
					List<string> legalIds = currentOptions.Select(PolicyDecision.FormatActionId).ToList();

					var decisionSw = Stopwatch.StartNew();
					PolicyDecision decision = null;
					string decisionError = null;
					try
					{
						decision = policy.Decide(game);
					}
					catch (Exception ex)
					{
						decisionError = ex.GetType().Name + ": " + ex.Message;
					}
					decisionSw.Stop();

					// Record decisions from the evaluated player's perspective to keep the opponent's hand hidden.
					bool recordDecision = activeSeat == policySeat;
					DecisionRecord decisionRecord = null;
					if (recordDecision)
					{
						decisionRecord = new DecisionRecord
						{
							SchemaVersion = 1,
							EngineCommit = summary.EngineCommit,
							RulesetId = summary.RulesetId,
							MatchId = record.MatchId,
							DecisionIndex = decisionIndex,
							ActivePlayerId = controller.Id,
							ActiveSeat = activeSeat,
							PolicyId = policy.PolicyId,
							Seed = seed,
							PolicySeed = policySeed,
							OperationalTimeoutEnabled = limits.MaxDecisionMilliseconds.HasValue,
							SearchLimits = new SearchLimitsRecord
							{
								MaxActionsPerTurn = limits.MaxActionsPerTurn,
								MaxWidth = limits.MaxWidth,
								MaxNodes = limits.MaxNodes,
								MaxDecisionMs = limits.MaxDecisionMilliseconds
							},
							LegalActionIds = legalIds,
							LatencyMs = decisionSw.Elapsed.TotalMilliseconds
						};

						if (decision != null)
						{
							decisionRecord.ChosenActionId = decision.ActionId;
							decisionRecord.Score = decision.Score;
							decisionRecord.StateScore = decision.StateScore;
							decisionRecord.Penalty = decision.Penalty;
							decisionRecord.PenaltyReasons = decision.ReasonCodes?.ToList() ?? new List<string>();
							decisionRecord.EvaluatedNodes = decision.EvaluatedNodes;
							decisionRecord.TerminationReason = decision.TerminationReason;
							decisionRecord.Error = decision.Error;
							decisionRecord.Fallback = IsFallback(decision);
						}
						else
						{
							decisionRecord.TerminationReason = "null_decision";
							decisionRecord.Error = decisionError ?? "policy_returned_null_decision";
							decisionRecord.Fallback = true;
						}

						summary.Decisions.Add(decisionRecord);
						decisionIndex++;
					}

					if (decision == null || decision.Action == null)
					{
						record.Error = decisionError ?? decision?.Error ?? "policy_returned_no_action";
						record.TerminationReason = decision?.TerminationReason ?? "policy_stopped";
						break;
					}

					PlayerTask matchedOption = currentOptions.FirstOrDefault(t =>
						ReferenceEquals(t, decision.Action) ||
						string.Equals(PolicyDecision.FormatActionId(t), decision.ActionId, StringComparison.Ordinal));
					if (matchedOption == null)
					{
						record.IllegalActions++;
						record.Error = "illegal_action:" + decision.ActionId;
						record.TerminationReason = "illegal_action";
						break;
					}

					game.Process(matchedOption);
					actions++;
				}

				record.Actions = actions;
				record.Decisions = decisionIndex;
				record.Turns = game.Turn;
				record.Winner = game.Player1.PlayState == PlayState.WON ? "PlayerA"
					: game.Player2.PlayState == PlayState.WON ? "PlayerB" : "NONE";

				if (string.IsNullOrEmpty(record.TerminationReason))
				{
					record.TerminationReason = game.State == State.COMPLETE
						? "completed"
						: actions >= options.MaxActions ? "action_limit" : "unexplained_termination";
				}

				if (record.TerminationReason == "unexplained_termination" && string.IsNullOrEmpty(record.Error))
					record.Error = "unexplained_termination";
			}
			catch (Exception ex)
			{
				record.Error = ex.GetType().Name + ": " + ex.Message;
				record.TerminationReason = "exception";
			}
			finally
			{
				sw.Stop();
				record.LatencyMs = sw.Elapsed.TotalMilliseconds;
			}

			return record;
		}

		private static bool IsFallback(PolicyDecision decision)
		{
			if (!string.IsNullOrEmpty(decision.Error))
				return true;
			if (decision.ReasonCodes == null)
				return false;
			foreach (string code in decision.ReasonCodes)
			{
				if (code == "generic_fallback" || code == "unmapped_card" || code == "silverfish_oracle_error")
					return true;
			}
			return false;
		}

		private static void TryWriteDiagnostics(BenchmarkOptions options, BenchmarkSummary summary)
		{
			try
			{
				WriteDiagnostics(options, summary);
			}
			catch (Exception ex)
			{
				summary.DiagnosticsError = ex.GetType().Name + ": " + ex.Message;
			}
		}

		private static void WriteDiagnostics(BenchmarkOptions options, BenchmarkSummary summary)
		{
			string dir = options.DiagnosticsPath;
			if (string.IsNullOrEmpty(dir))
			{
				string root = CardAdmissionCatalog.FindRepositoryRoot() ?? Directory.GetCurrentDirectory();
				dir = Path.Combine(root, "artifacts", "benchmarks", "run-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + options.Seed);
			}

			Directory.CreateDirectory(dir);
			summary.DiagnosticsPath = dir;

			File.WriteAllText(Path.Combine(dir, "summary.json"), JsonConvert.SerializeObject(summary, PrettyJsonSettings));
			File.WriteAllText(Path.Combine(dir, "matches.jsonl"), string.Join("\n", summary.Matches.Select(m => JsonConvert.SerializeObject(m, JsonSettings))));
			File.WriteAllText(Path.Combine(dir, "decisions.jsonl"), string.Join("\n", summary.Decisions.Select(d => JsonConvert.SerializeObject(d, JsonSettings))));
		}

		private static double Percentile(List<double> values, double percentile)
		{
			if (values == null || values.Count == 0)
				return 0;
			List<double> sorted = values.OrderBy(v => v).ToList();
			int idx = (int)Math.Ceiling(percentile / 100.0 * sorted.Count) - 1;
			if (idx < 0) idx = 0;
			if (idx >= sorted.Count) idx = sorted.Count - 1;
			return sorted[idx];
		}

		private static string ResolveEngineCommit()
		{
			try
			{
				var psi = new ProcessStartInfo("git", "rev-parse HEAD")
				{
					RedirectStandardOutput = true,
					UseShellExecute = false,
					CreateNoWindow = true
				};
				using (Process p = Process.Start(psi))
				{
					if (p != null)
					{
						string output = p.StandardOutput.ReadToEnd().Trim();
						p.WaitForExit(5000);
						if (p.HasExited && p.ExitCode == 0 && output.Length > 0)
							return output;
					}
				}
			}
			catch
			{
				// A Git revision is optional in the report.
			}
			return "unknown";
		}

		private static bool ResolveEngineDirty()
		{
			try
			{
				var psi = new ProcessStartInfo("git", "status --porcelain")
				{
					RedirectStandardOutput = true,
					UseShellExecute = false,
					CreateNoWindow = true
				};
				using (Process p = Process.Start(psi))
				{
					if (p != null)
					{
						string output = p.StandardOutput.ReadToEnd();
						p.WaitForExit(5000);
						if (p.HasExited && p.ExitCode == 0)
							return !string.IsNullOrWhiteSpace(output);
					}
				}
			}
			catch
			{
				// Working tree status is optional in the report.
			}
			return false;
		}
	}
}
