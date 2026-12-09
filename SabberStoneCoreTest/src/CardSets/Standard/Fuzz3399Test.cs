// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Regression: a random replay can cast a
	/// targeted spell after its valid target has disappeared. The action under
	/// test still goes through Controller.Options() -> Game.Process().
	/// </summary>
	public sealed class Fuzz3399Test
	{
		[Fact]
		public void GalacticProjectionOrb_WhenRecastSpellHasNoFriendlyTarget_DoesNotThrow()
		{
			// shifts the pool: on 251952 the BE_252 recast leaves a Dormant WW_375 that Naturalize cannot
			// target. First fitting seed from a scan starting at 251953: 251954.
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 251954);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);

			// Put BE_252 in spell history through the public play path. Its later
			// random recast must tolerate the friendly target no longer existing.
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BE_252"), friendly);
			foreach (Minion minion in game.Player1.BoardZone.ToArray())
				FixtureGameBuilder.Kill(game, minion);
			Assert.Empty(game.Player1.BoardZone);
			Assert.Single(game.Player2.BoardZone);

			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "TOY_378");

			Assert.Empty(game.Player1.BoardZone);
			Assert.Empty(game.Player2.BoardZone);
		}
	}
}
