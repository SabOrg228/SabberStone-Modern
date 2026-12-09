// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using static SabberStoneCoreTest.CardSets.Standard.OngoingSlotTest;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// FP1_013 Kel'Thuzad resurrects a dead Starship as a new entity from its card, but the ship's native stats are 0/0.
	/// The engine marked death only in damage and health setters, so a 0/0 minion remained on the board.
	/// Under the death-phase rule, any minion with health 0 or less dies.
	/// </summary>
	public class ZeroHealthTest
	{
		[Fact]
		public void KelThuzadResurrectedStarshipDoesNotStayAtZeroHealth()
		{
			Game game = NewGame();
			Play(game, "FP1_013"); // Kel'Thuzad
			EndTurns(game);

			var piece = (Minion)Play(game, "GDB_100"); // Arkonite Defense Crystal, Starship Piece 3/4
			Play(game, "CS2_029", piece); // Fireball
			Minion ship = game.Player1.BoardZone.GetSpan().ToArray().Single(m => m.Card[GameTag.STARSHIP] > 0);
			Assert.Equal(piece.Card.Health, ship.BaseHealth);
			EndTurns(game);

			game.Process(game.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.LAUNCH_STARSHIP));
			Minion launched = game.Player1.BoardZone.Single(m => m.Card[GameTag.STARSHIP] > 0);
			Play(game, "CS2_029", launched);
			Assert.Equal(Zone.GRAVEYARD, launched.Zone.Type);

			game.Process(EndTurnTask.Any(game.Player1)); // Kel'Thuzad resurrects the ship

			Assert.DoesNotContain(game.Player1.BoardZone.GetSpan().ToArray(),
				m => m[GameTag.DORMANT] == 0 && !m.Card.Untouchable && m.Health <= 0);
		}
	}
}
