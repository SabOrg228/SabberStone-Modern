// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SabberStoneCoreConsole;
using SabberStoneSilverfish.Compatibility;
using SabberStoneSilverfish.Oracle;
using SabberStoneSilverfish.Reference;
using Xunit;

namespace SabberStoneCoreTest.AI
{
	public sealed class SilverfishConcurrencyTest
	{
		private static ParallelDiagnosticOptions Options(int count = 4)
		{
			return new ParallelDiagnosticOptions
			{
				GameCount = count,
				MaxActions = 6,
				Seed = 42,
				PolicySeed = 42,
				MaxWidth = 4,
				MaxNodes = 20
			};
		}

		[Fact]
		public void ParallelWorkersDoNotShareGameState()
		{
			var report = ParallelDiagnosticRunner.Run(Options());

			Assert.Equal(4, report.ParallelWorkers.Count);
			Assert.All(report.ParallelWorkers, worker => Assert.Equal("completed", worker.Status));
			Assert.Equal(4, report.ParallelWorkers.Select(worker => worker.GameInstanceId).Distinct().Count());
		}

		[Fact]
		public void ParallelWorkersSameSeedsMatchSequentialResults()
		{
			var report = ParallelDiagnosticRunner.Run(Options(6));

			Assert.True(report.SequentialParity);
			Assert.All(report.SequentialControls, worker => Assert.Equal("completed", worker.Status));
			Assert.All(report.ParallelWorkers, worker => Assert.Equal("completed", worker.Status));
		}

		[Fact]
		public void ParallelGateRunsOneHundredBoundedDiagnosticGames()
		{
			var options = Options(100);
			options.MaxActions = 8;
			options.MaxNodes = 20;
			var report = ParallelDiagnosticRunner.Run(options);

			Assert.True(report.SequentialParity);
			Assert.Equal(100, report.ParallelWorkers.Count);
			Assert.DoesNotContain(report.ParallelWorkers, worker => worker.Status != "completed");
			Assert.DoesNotContain(report.ParallelWorkers, worker => string.IsNullOrEmpty(worker.PolicyId));
		}

		[Fact]
		public void OracleExceptionFailsOnlyOwningWorker()
		{
			var options = Options(5);
			options.FailWorkerId = 2;
			var report = ParallelDiagnosticRunner.Run(options);

			Assert.Single(report.ParallelWorkers, worker => worker.Status == "failed");
			Assert.Equal(2, report.ParallelWorkers.Single(worker => worker.Status == "failed").WorkerId);
			Assert.Contains("injected_oracle_exception", report.ParallelWorkers.Single(worker => worker.Status == "failed").Error);
			Assert.Equal(4, report.ParallelWorkers.Count(worker => worker.Status == "completed"));
		}

		[Fact]
		public void SharedLookupTablesAreReadOnly()
		{
			SilverfishCardResolver.Resolve("EX1_116");
			FieldInfo field = typeof(SilverfishCardResolver).GetField("LazyCards", BindingFlags.NonPublic | BindingFlags.Static);
			Assert.NotNull(field);
			object lazy = field.GetValue(null);
			object lookup = lazy.GetType().GetProperty("Value").GetValue(lazy, null);
			Assert.IsAssignableFrom<IReadOnlyDictionary<string, SabberStoneCore.Model.Card>>(lookup);
			Assert.IsNotType<Dictionary<string, SabberStoneCore.Model.Card>>(lookup);

			object standard = SabberStoneCore.Model.Cards.Standard;
			object wild = SabberStoneCore.Model.Cards.Wild;
			object costMinions = SabberStoneCore.Model.Cards.CostMinionCards(SabberStoneCore.Enums.FormatType.FT_STANDARD);
			Assert.IsAssignableFrom<IReadOnlyDictionary<SabberStoneCore.Enums.CardClass, IReadOnlyList<SabberStoneCore.Model.Card>>>(standard);
			Assert.IsAssignableFrom<IReadOnlyDictionary<SabberStoneCore.Enums.CardClass, IReadOnlyList<SabberStoneCore.Model.Card>>>(wild);
			Assert.IsAssignableFrom<IReadOnlyDictionary<int, IReadOnlyList<SabberStoneCore.Model.Card>>>(costMinions);
			Assert.IsNotType<Dictionary<SabberStoneCore.Enums.CardClass, IReadOnlyList<SabberStoneCore.Model.Card>>>(standard);
			Assert.IsNotType<Dictionary<SabberStoneCore.Enums.CardClass, IReadOnlyList<SabberStoneCore.Model.Card>>>(wild);
			Assert.IsNotType<Dictionary<int, IReadOnlyList<SabberStoneCore.Model.Card>>>(costMinions);
			Assert.IsNotType<SabberStoneCore.Enums.CardSet[]>(SabberStoneCore.Model.Cards.StandardSets);
			Assert.IsNotType<SabberStoneCore.Enums.CardSet[]>(SabberStoneCore.Model.Cards.WildSets);
			Assert.IsNotType<Dictionary<SabberStoneCore.Enums.GameTag, Type>>(SabberStoneCore.Model.Tag.TypedTags);
		}

		[Fact]
		public void NoStaticMutablePolicyStateRemains()
		{
			var types = new[]
			{
				typeof(PenaltyManager),
				typeof(ComboBreaker),
				typeof(Settings),
				typeof(SilverfishPenaltyOracle)
			};

			foreach (Type type in types)
			{
				var mutable = type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
					.Where(field => !field.IsLiteral && !field.IsInitOnly)
					.ToList();
				Assert.Empty(mutable);
				Assert.DoesNotContain(type.GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic),
					property => property.Name == "Instance");
			}
		}

		[Fact]
		public void NoReachableMutableStaticWithoutOwnershipOrSynchronization()
		{
			var auditedTypes = new[]
			{
				typeof(PenaltyManager),
				typeof(ComboBreaker),
				typeof(Settings),
				typeof(SilverfishPenaltyOracle),
				typeof(SilverfishCardResolver)
			};

			foreach (Type type in auditedTypes)
			{
				var fields = type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
					.Where(field => !field.IsLiteral)
					.ToList();
				Assert.DoesNotContain(fields, field =>
					field.FieldType == typeof(Random) ||
					field.FieldType.IsGenericType &&
						(field.FieldType.GetGenericTypeDefinition() == typeof(Dictionary<,>) ||
						 field.FieldType.GetGenericTypeDefinition() == typeof(HashSet<> ) ||
						 field.FieldType.GetGenericTypeDefinition() == typeof(List<>)));
			}
		}
	}
}
