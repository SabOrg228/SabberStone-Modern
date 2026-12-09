// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using SabberStoneCoreConsole.Trajectory;
using Xunit;

namespace SabberStoneCoreTest.Data
{
	public sealed partial class CompletedBatchVerifierTest
	{
		[Fact]
		public void AcceptsCompleteBatchAndPublisherReusesVerifierForExistingDestination()
		{
			using (BatchFixture fixture = CreateFixture())
			{
				CompletedBatchVerificationResult verification = Verify(fixture);
				Assert.True(verification.Succeeded, verification.ErrorCode);

				WriteSuccessMarker(fixture.CompletedDirectory, "tampered");
				TrajectoryPublishResult rerun = TrajectoryBatchPublisher.Publish(fixture.Root, fixture.Run, requireCleanTree: false);
				Assert.False(rerun.Succeeded);
				Assert.Equal("completed_destination_mismatch", rerun.ErrorCode);
			}
		}

		[Fact]
		public void RejectsPathEscapeWithoutStringPrefixContainment()
		{
			using (BatchFixture fixture = CreateFixture())
			{
				Assert.Throws<ArgumentException>(() => CompletedBatchVerifier.ResolvePathWithinRoot(fixture.Root, "..", "outside"));
			}
		}

		[Fact]
		public void RejectsReparsePointInResolvedPath()
		{
			using (BatchFixture fixture = CreateFixture())
			{
				string outside = Path.Combine(Path.GetTempPath(), "sabberstone-trajectory-outside-" + Guid.NewGuid().ToString("N"));
				string link = Path.Combine(fixture.Root, "link");
				Directory.CreateDirectory(outside);
				try
				{
					Directory.CreateSymbolicLink(link, outside);
				}
				catch (UnauthorizedAccessException)
				{
					return;
				}

				try
				{
					Assert.Throws<ArgumentException>(() => CompletedBatchVerifier.ResolvePathWithinRoot(fixture.Root, "link", "child"));
				}
				finally
				{
					Directory.Delete(link);
				}
			}
		}

		[Fact]
		public void RejectsInvalidBatchId()
		{
			TrajectoryRunResult run = CreateRun();
			run.BatchId = "batch/escape";

			CompletedBatchVerificationResult verification = CompletedBatchVerifier.ValidateRun(run);

			Assert.False(verification.Succeeded);
			Assert.Equal("invalid_batch_id", verification.ErrorCode);

			string root = Path.Combine(Path.GetTempPath(), "sabberstone-trajectory-invalid-id-" + Guid.NewGuid().ToString("N"));
			try
			{
				TrajectoryPublishResult published = TrajectoryBatchPublisher.Publish(root, run, requireCleanTree: false);
				Assert.False(published.Succeeded);
				Assert.Equal("invalid_batch_id", published.ErrorCode);
				Assert.Empty(Directory.EnumerateDirectories(Path.Combine(root, "completed")));
			}
			finally
			{
				if (Directory.Exists(root))
					Directory.Delete(root, recursive: true);
			}
		}

		[Fact]
		public void RejectsMarkerManifestFileAndCountTampering()
		{
			using (BatchFixture marker = CreateFixture())
			{
				WriteSuccessMarker(marker.CompletedDirectory, "tampered");
				AssertFailure(marker, "success_marker_mismatch");
			}

			using (BatchFixture manifest = CreateFixture())
			{
				string manifestPath = Path.Combine(manifest.CompletedDirectory, "manifest.json");
				JObject value = JObject.Parse(File.ReadAllText(manifestPath));
				value["data_hash"] = "tampered";
				File.WriteAllText(manifestPath, JsonConvert.SerializeObject(value, Formatting.Indented));
				AssertFailure(manifest, "data_hash_mismatch");
			}

			using (BatchFixture file = CreateFixture())
			{
				File.AppendAllText(Path.Combine(file.CompletedDirectory, "metrics.json"), "tampered");
				AssertFailure(file, "declared_file_hash_mismatch");
			}

			using (BatchFixture count = CreateFixture())
			{
				RefreshManifest(count.CompletedDirectory, value => value["record_counts"]["decisions"] = 2);
				AssertFailure(count, "record_count_mismatch");
			}
		}

		[Fact]
		public void RejectsUndeclaredFile()
		{
			using (BatchFixture fixture = CreateFixture())
			{
				File.WriteAllText(Path.Combine(fixture.CompletedDirectory, "undeclared.txt"), "tampered");
				AssertFailure(fixture, "undeclared_file");
			}
		}

		[Fact]
		public void RejectsDuplicateAndNonContiguousDecisionIdentity()
		{
			using (BatchFixture duplicate = CreateFixture())
			{
				string row = File.ReadAllText(Path.Combine(duplicate.CompletedDirectory, "trajectories.jsonl"));
				File.WriteAllText(Path.Combine(duplicate.CompletedDirectory, "trajectories.jsonl"), row + "\n" + row);
				RefreshManifest(duplicate.CompletedDirectory, value => value["record_counts"]["decisions"] = 2);
				AssertFailure(duplicate, "duplicate_decision_identity");
			}

			using (BatchFixture nonContiguous = CreateFixture())
			{
				string path = Path.Combine(nonContiguous.CompletedDirectory, "trajectories.jsonl");
				JObject row = JObject.Parse(File.ReadAllText(path));
				row["decision_index"] = 1;
				File.WriteAllText(path, JsonConvert.SerializeObject(row, Formatting.None));
				RefreshManifest(nonContiguous.CompletedDirectory);
				AssertFailure(nonContiguous, "non_contiguous_decision_index");
			}
		}

		[Fact]
		public void RejectsChosenActionMembershipMismatch()
		{
			using (BatchFixture fixture = CreateFixture())
			{
				string path = Path.Combine(fixture.CompletedDirectory, "trajectories.jsonl");
				JObject row = JObject.Parse(File.ReadAllText(path));
				row["chosen_action_id"] = "not-legal";
				File.WriteAllText(path, JsonConvert.SerializeObject(row, Formatting.None));
				RefreshManifest(fixture.CompletedDirectory);
				AssertFailure(fixture, "chosen_action_not_unique_member");
			}
		}

		private static void AssertFailure(BatchFixture fixture, string expectedCode)
		{
			CompletedBatchVerificationResult verification = Verify(fixture);
			Assert.False(verification.Succeeded);
			Assert.Equal(expectedCode, verification.ErrorCode);
		}

		private static CompletedBatchVerificationResult Verify(BatchFixture fixture)
		{
			return CompletedBatchVerifier.VerifyCompletedBatch(
				fixture.CompletedDirectory,
				fixture.Run.BatchId,
				fixture.Run.DataHash,
				fixture.Run.EngineCommit);
		}

		private static BatchFixture CreateFixture()
		{
			string root = Path.Combine(Path.GetTempPath(), "sabberstone-trajectory-verifier-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(root);
			TrajectoryRunResult run = CreateRun();
			TrajectoryPublishResult published = TrajectoryBatchPublisher.Publish(root, run, requireCleanTree: false);
			Assert.True(published.Succeeded, published.ErrorCode);
			return new BatchFixture(root, published.CompletedDirectory, run);
		}

		private static TrajectoryRunResult CreateRun()
		{
			var observation = new TrajectoryObservation
			{
				ActivePlayerId = 1,
				PerspectivePlayerId = 1,
				Step = "before_action",
				BaseMana = 1,
				CurrentMana = 1
			};
			var outcome = new TrajectoryOutcome
			{
				PerspectiveResult = "draw",
				TerminationReason = "max_actions",
				Completed = true
			};
			var row = new TrajectoryDecisionRow
			{
				EngineCommit = "engine-1",
				DataHash = "data-1",
				BatchId = "batch-1",
				GameId = "g-1",
				DecisionIndex = 0,
				Seed = 1,
				PolicyId = "random_v1",
				Observation = observation,
				LegalActions = new List<TrajectoryAction>
				{
					new TrajectoryAction { Ordinal = 0, ActionId = "end-0", Type = "end_turn", ControllerId = 1 }
				},
				ChosenActionId = "end-0",
				Events = new List<TrajectoryEvent> { new TrajectoryEvent { Observation = observation } },
				Outcome = outcome
			};
			var game = new TrajectoryGameRow
			{
				BatchId = "batch-1",
				GameId = "g-1",
				Seed = 1,
				Actions = 1,
				Decisions = 1,
				Outcome = outcome
			};
			return new TrajectoryRunResult
			{
				Succeeded = true,
				BatchId = "batch-1",
				DataHash = "data-1",
				EngineCommit = "engine-1",
				Decisions = new List<TrajectoryDecisionRow> { row },
				Games = new List<TrajectoryGameRow> { game },
				CanonicalTrajectoriesJsonl = SerializeJsonl(new[] { row }),
				CanonicalGamesJsonl = SerializeJsonl(new[] { game }),
				MetricsJson = "{}"
			};
		}

		private static string SerializeJsonl<T>(IEnumerable<T> values)
		{
			var settings = new JsonSerializerSettings
			{
				ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
				Formatting = Formatting.None
			};
			return string.Join("\n", values.Select(value => JsonConvert.SerializeObject(value, settings)));
		}

		private static void RefreshManifest(string completedDirectory, Action<JObject> mutate = null)
		{
			string manifestPath = Path.Combine(completedDirectory, "manifest.json");
			JObject manifest = JObject.Parse(File.ReadAllText(manifestPath));
			mutate?.Invoke(manifest);
			JObject hashes = (JObject)manifest["file_hashes"];
			foreach (string fileName in new[] { "games.jsonl", "trajectories.jsonl", "metrics.json" })
				hashes[fileName] = Sha256(Path.Combine(completedDirectory, fileName));
			File.WriteAllText(manifestPath, JsonConvert.SerializeObject(manifest, Formatting.Indented));
			WriteSuccessMarker(completedDirectory, Sha256(manifestPath));
		}

		private static void WriteSuccessMarker(string completedDirectory, string value)
		{
			File.WriteAllText(Path.Combine(completedDirectory, "_SUCCESS"), "manifest_sha256=" + value + "\n");
		}

		private static string Sha256(string path)
		{
			using (FileStream stream = File.OpenRead(path))
				return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
		}

		private sealed class BatchFixture : IDisposable
		{
			public BatchFixture(string root, string completedDirectory, TrajectoryRunResult run)
			{
				Root = root;
				CompletedDirectory = completedDirectory;
				Run = run;
			}

			public string Root { get; }
			public string CompletedDirectory { get; }
			public TrajectoryRunResult Run { get; }

			public void Dispose()
			{
				if (Directory.Exists(Root))
					Directory.Delete(Root, recursive: true);
			}
		}
	}
}
