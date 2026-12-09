// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Reflection;
using SabberStoneCore.Model;
using Xunit;
using Xunit.Sdk;

[assembly: SabberStoneCoreTest.DeterministicTestSeed]

namespace SabberStoneCoreTest
{
	/// <summary>
	/// Re-seeds the process-wide generator before every test method.
	///
	/// Why this is needed on top of <see cref="DeterministicTestRng"/>: seeding the process
	/// source once at assembly load only fixes the *entropy*. The generator is still consumed
	/// as a single shared stream, so the deck a test gets depends on how many games were
	/// created before it — i.e. on the order the runner happens to execute the tests in. That
	/// order is not stable (observed: two full runs of the same binary differed in all 5481
	/// positions, and each run failed a different card test: Doom_OG_239,
	/// MaelstromPortal_KAR_073, UnstablePortal_GVG_003, LunarVisions_CFM_811,
	/// GrimestreetOutfitter_CFM_753 — all absolute numbers asserted on a randomly filled deck).
	///
	/// Resetting the source before each test makes every test independent of its neighbours:
	/// the deck it draws depends only on its own consumption. A test that still needs a
	/// specific deck should pin <c>GameConfig.RandomSeed</c> itself.
	/// </summary>
	public sealed class DeterministicTestSeed : BeforeAfterTestAttribute
	{
		public override void Before(MethodInfo methodUnderTest)
		{
			Util.ThreadLocalRandom.SetGlobalSeed(DeterministicTestRng.Seed);
		}
	}
}
