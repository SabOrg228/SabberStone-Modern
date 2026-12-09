// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using SabberStoneCoreConsole.Trajectory;
using Xunit;

namespace SabberStoneCoreTest.Data
{
	public sealed class TrajectorySharedSeamTest
	{
		[Fact]
		public void CompletedBatchVerifierIsAvailableAsReusableSeam()
		{
			Type verifier = typeof(TrajectoryBatchPublisher).Assembly.GetType(
				"SabberStoneCoreConsole.Trajectory.CompletedBatchVerifier");

			Assert.NotNull(verifier);
		}

		[Fact]
		public void TrajectoryDataFingerprintIsAvailableAsReusableSeam()
		{
			Type fingerprint = typeof(TrajectoryBatchPublisher).Assembly.GetType(
				"SabberStoneCoreConsole.Trajectory.TrajectoryDataFingerprint");

			Assert.NotNull(fingerprint);
		}
	}
}
