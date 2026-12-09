// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Reborn cards.</summary>
	public class RebornTest
	{
		private static void Kill(Game game, Minion minion)
		{
			minion.Destroy();
			game.DeathProcessingAndAuraUpdate();
		}

		[Fact]
		public void SpecterSpecialist_GivesRebornOrSummonsACopy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion plain = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CAP_804", plain);
			Assert.True(plain[GameTag.REBORN] > 0);

			Minion reborn = CardPlayTestHelper.Board(game.Player1, "BE_861");
			CardPlayTestHelper.Hand(game, "CAP_804");
			IPlayable second = game.Player1.HandZone.Last();
			CardPlayTestHelper.Play(game, second, reborn);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "BE_861"));
		}

		[Fact]
		public void RaithVanGeist_ResurrectsRebornMinionsAndTheyAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion reborn = CardPlayTestHelper.Board(game.Player1, "BE_861");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			Kill(game, reborn);
			Assert.Single(game.Player1.RebornThisGame);
			FixtureGameBuilder.PlayMinion(game, "CAP_806");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "BE_861"));
			Assert.True(enemy.ToBeDestroyed || enemy.Damage > 0 || enemy.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
		}
	}
}
