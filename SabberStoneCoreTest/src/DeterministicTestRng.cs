// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Runtime.CompilerServices;
using SabberStoneCore.Model;

namespace SabberStoneCoreTest
{
	/// <summary>
	/// Makes a whole test process reproducible.
	///
	/// 2,977 of 3,132 test GameConfigs do not set RandomSeed. For those tests, Game creates
	/// Util.DeepCloneableRandom() using a seed from the process-wide Util.ThreadLocalRandom,
	/// which is seeded from entropy by default. This source also fills and shuffles decks
	/// (DeckZone.Fill), so the same command could produce different opening hands and a test
	/// could pass in one run and fail in another.
	///
	/// Seeding this source once per process removes run-to-run variation: a full-run failure
	/// becomes reproducible instead of random. Tests that set RandomSeed explicitly are
	/// unaffected; they create their generator directly from that value.
	/// </summary>
	internal static class DeterministicTestRng
	{
		/// <summary>
		/// Fixed seed for the default source. Change it only with expectations that depend
		/// on randomly filled decks.
		/// </summary>
		internal const int Seed = 20261005;

		[ModuleInitializer]
		internal static void Initialize() => Util.ThreadLocalRandom.SetGlobalSeed(Seed);
	}
}
