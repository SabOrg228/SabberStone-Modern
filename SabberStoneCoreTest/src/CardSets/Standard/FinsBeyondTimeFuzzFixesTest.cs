// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Regressions observed while The Fins Beyond Time holds the starting hand. Each test uses legal game actions.
	/// </summary>
	public class FinsBeyondTimeFuzzFixesTest
	{
		/// <summary>Seed 1829: an Echo copy made while The Fins Beyond Time holds the starting hand leaves with that hand at the
		/// end of the turn; Game.MainCleanUp then met a Ghostly id whose entity has no zone (NullReferenceException).</summary>
		[Fact]
		public void FinsBeyondTime_WithAnEchoCopyInTheSwappedHand_EndsTheTurnAndGetsTheOldHandBack()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			IPlayable kept = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TIME_706");
			Assert.DoesNotContain(kept, g.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(g, "GIL_207");          // Phantom Militia: Echo, Taunt
			Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "GIL_207" && p[GameTag.GHOSTLY] == 1);

			CardPlayTestHelper.EndTurn(g);                           // used to throw

			Assert.Empty(g.GhostlyCards);
			Assert.Single(g.Player1.HandZone);
			Assert.Same(kept, g.Player1.HandZone.Single());
			Assert.Equal(Step.MAIN_ACTION, g.Step);
		}

		/// <summary>Seed 1255: Necrotic Geist (opponent) summons a Ghoul for each death and Bayfin Bodybuilder (player) destroys every
		/// minion summoned for the opponent during the player's turn: an endless chain that grew memory to gigabytes. The engine ends
		/// such a game as a tie, as it does for turn 90.</summary>
		[Fact]
		public void NecroticGeistWithBayfinBodybuilder_EndlessDeathLoop_EndsTheGameAsATie()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Board(g.Player1, "VAC_531");           // Bayfin Bodybuilder
			Minion attacker = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(g.Player2, "ICC_900");           // Necrotic Geist
			Minion ghoul = CardPlayTestHelper.Board(g.Player2, "ICC_900t");

			CardPlayTestHelper.Attack(g, attacker, ghoul);

			Assert.Equal(State.COMPLETE, g.State);
			// FinalWrapUp turns a tie into LOST for both players, the engine's form of a draw (as for turn 90).
			Assert.Equal(PlayState.LOST, g.Player1.PlayState);
			Assert.Equal(PlayState.LOST, g.Player2.PlayState);
			Assert.DoesNotContain(g.Player2.BoardZone, m => m.ToBeDestroyed);
		}
	}
}
