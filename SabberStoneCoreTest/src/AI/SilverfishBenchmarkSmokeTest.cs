// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;
using SabberStoneCoreConsole;
using SabberStoneSilverfish.Admission;

namespace SabberStoneCoreTest.AI
{
	public partial class SilverfishBenchmarkSmokeTest : IDisposable
	{
		private readonly List<string> _tempDirs = new List<string>();

		public void Dispose()
		{
			foreach (string dir in _tempDirs)
			{
				try
				{
					if (Directory.Exists(dir))
						Directory.Delete(dir, true);
				}
				catch
				{
					// best-effort temp cleanup
				}
			}
		}

		private string CreateTempDiagnosticsDir()
		{
			string dir = Path.Combine(Path.GetTempPath(), "sabberstone-benchmark-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(dir);
			_tempDirs.Add(dir);
			return dir;
		}

		private BenchmarkOptions FastOptions(
			string policy = "silverfish",
			string opponent = "random",
			long seed = 42,
			int batch = 10,
			int nodes = 200,
			int width = 8,
			int maxActions = 400,
			int? decisionTimeoutMs = null)
		{
			return new BenchmarkOptions
			{
				Policy = policy,
				OpponentPolicy = opponent,
				Seed = seed,
				PolicySeed = seed,
				Batch = batch,
				MaxActions = maxActions,
				SearchWidth = width,
				SearchNodes = nodes,
				DecisionTimeoutMs = decisionTimeoutMs,
				DiagnosticsPath = CreateTempDiagnosticsDir()
			};
		}

		private static BenchmarkSummary RunDiagnosticBatch(BenchmarkOptions options)
		{
			var admission = new AdmissionReport
			{
				Trusted = true,
				CardChecks = Program.CreateBasicPaladinDeck().GroupBy(card => card.Id)
					.Select(group => new CardAdmissionEntry
					{
						CardId = group.Key,
						Occurrences = group.Count(),
						Admitted = true
					}).ToList()
			};
			BenchmarkSummary summary = BenchmarkRunner.Run(options, admission);
			Assert.Equal(options.Batch, summary.Matches.Count);
			return summary;
		}

		[Fact]
		public void CliRejectsUnknownPolicy()
		{
			int exitCode = Program.Main(new[] { "--policy", "not-a-real-policy", "--batch", "1" });
			Assert.Equal(2, exitCode);
		}

		[Fact]
		public void InvalidCliReturnsExitCode2()
		{
			int badBatch = Program.Main(new[] { "--batch", "not-a-number" });
			Assert.Equal(2, badBatch);

			int missingValue = Program.Main(new[] { "--seed" });
			Assert.Equal(2, missingValue);

			int badTimeout = Program.Main(new[] { "--decision-timeout-ms", "-5" });
			Assert.Equal(2, badTimeout);
		}

		[Fact]
		public void TenGameDiagnosticBatchCompletes()
		{
			var options = FastOptions(batch: 10);
			var summary = RunDiagnosticBatch(options);

			Assert.Equal(10, summary.Matches.Count);
			Assert.Equal(0, summary.MatchErrors);
			Assert.Equal(0, summary.IllegalActions);
			Assert.Equal(0, BenchmarkRunner.ClassifyExitCode(summary));
			Assert.All(summary.Matches, m =>
				Assert.True(m.TerminationReason == "completed" || m.TerminationReason == "action_limit",
					$"match {m.MatchId} ended with {m.TerminationReason}"));
		}

		[Fact]
		public void BatchRecordsSeedAndPolicyIds()
		{
			var options = FastOptions(batch: 2);
			var summary = RunDiagnosticBatch(options);

			Assert.Equal("silverfish", summary.Policy);
			Assert.Equal("random", summary.OpponentPolicy);
			Assert.NotEmpty(summary.Matches);
			var first = summary.Matches[0];
			Assert.Equal(42L, first.Seed);
			Assert.False(string.IsNullOrEmpty(first.PolicyId));
			Assert.False(string.IsNullOrEmpty(first.OpponentPolicyId));

			string matchFile = Path.Combine(options.DiagnosticsPath, "matches.jsonl");
			Assert.True(File.Exists(matchFile));
			string firstLine = File.ReadLines(matchFile).First();
			using (var doc = System.Text.Json.JsonDocument.Parse(firstLine))
			{
				var root = doc.RootElement;
				Assert.Equal(42, root.GetProperty("seed").GetInt64());
				Assert.False(string.IsNullOrEmpty(root.GetProperty("policy_id").GetString()));
				Assert.False(string.IsNullOrEmpty(root.GetProperty("opponent_policy_id").GetString()));
			}

			// Trace must only contain the evaluated policy, never the opponent's private decisions.
			Assert.NotEmpty(summary.Decisions);
			Assert.All(summary.Decisions, d => Assert.Equal("silverfish-local-v1", d.PolicyId));
			Assert.DoesNotContain(summary.Decisions, d => d.PolicyId == "random_v1");
		}

		[Fact]
		public void BatchAlternatesSeats()
		{
			var options = FastOptions(batch: 4, nodes: 50, maxActions: 200);
			var summary = RunDiagnosticBatch(options);

			Assert.Equal(4, summary.Matches.Count);
			Assert.NotEqual(summary.Matches[0].PolicySeat, summary.Matches[1].PolicySeat);
			Assert.NotEqual(summary.Matches[2].PolicySeat, summary.Matches[3].PolicySeat);
			Assert.Equal(summary.Matches[0].Seed, summary.Matches[1].Seed);
			Assert.Equal(summary.Matches[2].Seed, summary.Matches[3].Seed);
			Assert.NotEqual(summary.Matches[0].Seed, summary.Matches[2].Seed);
		}

		[Fact]
		public void BatchNeverRecordsIllegalChosenAction()
		{
			var options = FastOptions(batch: 4, nodes: 100, maxActions: 300);
			var summary = RunDiagnosticBatch(options);

			Assert.Equal(0, summary.IllegalActions);
			foreach (var decision in summary.Decisions)
			{
				if (!string.IsNullOrEmpty(decision.ChosenActionId))
					Assert.Contains(decision.ChosenActionId, decision.LegalActionIds);
			}
		}

		[Fact]
		public void BatchReportsTimeoutAndFallbackSeparately()
		{
			var options = FastOptions(batch: 2, nodes: 5000, width: 32, maxActions: 400, decisionTimeoutMs: 1);
			var summary = RunDiagnosticBatch(options);

			Assert.True(summary.OperationalTimeoutEnabled);

			// Whether a decision actually exceeds the wall-clock budget depends on
			// machine speed, so assert consistent, independent counters rather than
			// a machine-dependent non-zero timeout count.
			int expectedTimeouts = summary.Decisions.Count(d => d.TerminationReason == "time_budget");
			int expectedFallbacks = summary.Decisions.Count(d =>
				!string.IsNullOrEmpty(d.Error) ||
				(d.PenaltyReasons != null && d.PenaltyReasons.Any(c =>
					c == "generic_fallback" || c == "unmapped_card" || c == "silverfish_oracle_error")));
			Assert.Equal(expectedTimeouts, summary.TimeoutDecisions);
			Assert.Equal(expectedFallbacks, summary.FallbackDecisions);

			string summaryFile = Path.Combine(options.DiagnosticsPath, "summary.json");
			Assert.True(File.Exists(summaryFile));
			string json = File.ReadAllText(summaryFile);
			Assert.Contains("timeout_decisions", json);
			Assert.Contains("fallback_decisions", json);
		}

		[Fact]
		public void DirtyDiagnosticBatchReturnsExitCode1()
		{
			var dirty = new BenchmarkSummary { MatchErrors = 1 };
			Assert.Equal(1, BenchmarkRunner.ClassifyExitCode(dirty));

			var illegal = new BenchmarkSummary { IllegalActions = 1 };
			Assert.Equal(1, BenchmarkRunner.ClassifyExitCode(illegal));

			var unexplained = new BenchmarkSummary();
			unexplained.Matches.Add(new MatchRecord { TerminationReason = "policy_stopped" });
			Assert.Equal(1, BenchmarkRunner.ClassifyExitCode(unexplained));
		}

		[Fact]
		public void CleanDiagnosticBatchReturnsExitCode0()
		{
			var options = FastOptions(policy: "random", opponent: "random", batch: 2, maxActions: 2000);
			var summary = RunDiagnosticBatch(options);

			Assert.Equal(0, summary.MatchErrors);
			Assert.Equal(0, summary.IllegalActions);
			Assert.Equal(0, BenchmarkRunner.ClassifyExitCode(summary));
		}

		[Fact]
		public void TwoDeterministicBatchesProduceIdenticalActionTraces()
		{
			var first = FastOptions(batch: 2, nodes: 150, maxActions: 300);
			var second = FastOptions(batch: 2, nodes: 150, maxActions: 300);

			var firstSummary = RunDiagnosticBatch(first);
			var secondSummary = RunDiagnosticBatch(second);

			var firstTrace = firstSummary.Decisions.Select(d => d.ChosenActionId).ToList();
			var secondTrace = secondSummary.Decisions.Select(d => d.ChosenActionId).ToList();

			Assert.NotEmpty(firstTrace);
			Assert.Equal(firstTrace, secondTrace);
		}
	}
}
