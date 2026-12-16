// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using Xunit;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCoreTest.Tasks
{
	/// <summary>
	/// Regression coverage for empty and undersized Discover pools.
	///
	/// DiscoverTask.GetChoices selects cards directly from pool arrays, and
	/// Util.DeepCloneableRandom.Next(bound) is custom: when bound is 0, it returns 0
	/// instead of throwing. An empty pool therefore tried to read index [0] from an empty
	/// array (IndexOutOfRangeException), while a pool smaller than the requested number
	/// of choices caused an infinite search for another card.
	///
	/// A full run failed when CloneStressTest.CloneSameSame played a minion with a Discover
	/// Battlecry whose criteria matched no cards in the format. An empty Discover pool is
	/// a valid game state (for example, when the requested effect has no cards in that
	/// format), not a programmer error. The task should offer as many choices as exist,
	/// and offer none when the pool is empty (DiscoverTask.Process already handles an
	/// empty result through STOP).
	/// </summary>
	public class DiscoverGetChoicesTest
	{
		private static readonly string[] KnownIds =
		{
			"ULD_205", "CS2_024", "CS2_171", "CS2_029", "EX1_277", "CS2_023", "UNG_018"
		};

		private static Card[] Pool(int skip, int take) =>
			KnownIds.Skip(skip).Take(take).Select(Cards.FromId).ToArray();

		private static Util.DeepCloneableRandom Rng() => new Util.DeepCloneableRandom(251952L);

		[Fact]
		public void EmptyPoolsOfferNothing()
		{
			Card[] result = DiscoverTask.GetChoices(
				new[] { Array.Empty<Card>(), Array.Empty<Card>() }, 3, Rng());

			Assert.Empty(result);
		}

		[Fact]
		public void EmptySinglePoolOffersNothing()
		{
			Card[] result = DiscoverTask.GetChoices(new[] { Array.Empty<Card>() }, 3, Rng());

			Assert.Empty(result);
		}

		[Fact]
		public void TwoEmptySetsAndOneFilledOfferTheFilledOne()
		{
			Card[][] sets =
			{
				Array.Empty<Card>(), new[] { Cards.FromId("ULD_205") }, Array.Empty<Card>()
			};

			Card[] result = DiscoverTask.GetChoices(sets, 3, Rng());

			Assert.Single(result);
			Assert.Equal("ULD_205", result[0].Id);
		}

		[Fact]
		public void PoolSmallerThanRequestOffersWhatItHolds()
		{
			Card[][] sets =
			{
				new[] { Cards.FromId("ULD_205") }, new[] { Cards.FromId("CS2_024") }
			};

			Card[] result = DiscoverTask.GetChoices(sets, 3, Rng());

			Assert.Equal(2, result.Length);
			Assert.DoesNotContain(result, card => card == null);
			Assert.Equal(2, result.Select(card => card.Id).Distinct().Count());
		}

		[Fact]
		public void ThreeSetsWithAnEmptySetOfferTheRest()
		{
			Card[][] sets =
			{
				new[] { Cards.FromId("ULD_205") },
				new[] { Cards.FromId("CS2_024") },
				Array.Empty<Card>()
			};

			Card[] result = DiscoverTask.GetChoices(sets, 3, Rng());

			Assert.Equal(2, result.Length);
			Assert.DoesNotContain(result, card => card == null);
		}

		[Fact]
		public void ThreeEmptySetsOfferNothing()
		{
			Card[][] sets =
			{
				Array.Empty<Card>(), Array.Empty<Card>(), Array.Empty<Card>()
			};

			Card[] result = DiscoverTask.GetChoices(sets, 3, Rng());

			Assert.Empty(result);
		}

		[Fact]
		public void FilledPoolsStillOfferExactlyTheRequestedCount()
		{
			Card[][] sets = { Pool(0, 4), Pool(4, 3) };

			Card[] result = DiscoverTask.GetChoices(sets, 3, Rng());

			Assert.Equal(3, result.Length);
			Assert.DoesNotContain(result, card => card == null);
			Assert.Equal(3, result.Select(card => card.Id).Distinct().Count());
		}

		[Fact]
		public void SeededFilledPoolKeepsItsChoiceSequence()
		{
			Card[][] sets = { Pool(0, 4), Pool(4, 3) };

			Card[] result = DiscoverTask.GetChoices(sets, 3, Rng());

			// A neutral/class partition has the same odds as a single pool since patch 15.2.
			Assert.Equal(DiscoverTask.GetChoices(new[] { Pool(0, 7) }, 3, Rng()), result);
			Assert.Equal("UNG_018,CS2_024,ULD_205", string.Join(",", result.Select(card => card.Id)));
		}
	}
}
