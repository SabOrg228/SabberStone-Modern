// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Public-path tests for the permanent-trigger family.</summary>
	public sealed class PersistentTest
	{
		[Fact]
		public void Ammunae_CopiesAFriendlyDeathrattleMinionAfterItIsPlayed()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "BE_852");

			// BE_852 is an 8-cost minion; refill the setup turn before testing the
			// AFTER_PLAY_MINION effect itself.
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, "EX1_556"); // Harvest Golem, Deathrattle.

			Minion[] golems = BoardAndWeaponFixture.BoardOf(game.Player1, "EX1_556");
			Assert.Equal(2, golems.Length);
			Assert.All(golems, golem => Assert.Equal((2, 3), (golem.AttackDamage, golem.Health)));
		}

		[Fact]
		public void Ammunae_DoesNotCopyAnOrdinaryMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "BE_852");

			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Yeti);

			Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, BoardAndWeaponFixture.Yeti));
		}

		[Fact]
		public void Neptulon_SetsStatsOfElementalsSummonedAfterItsBattlecry()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion before = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Elemental);
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, "BE_209");
			CardPlayTestHelper.PassRound(game);
			Minion after = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Elemental);

			Assert.Equal((2, 3), (before.AttackDamage, before.Health));
			Assert.Equal((5, 5), (after.AttackDamage, after.Health));
		}

		[Fact]
		public void Neptulon_PersistsAfterTheSourceLeavesTheBoard()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion neptulon = FixtureGameBuilder.PlayMinion(game, "BE_209");
			FixtureGameBuilder.Kill(game, neptulon);

			CardPlayTestHelper.PassRound(game);
			Minion elemental = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Elemental);

			Assert.Equal((5, 5), (elemental.AttackDamage, elemental.Health));
		}
	}
}
