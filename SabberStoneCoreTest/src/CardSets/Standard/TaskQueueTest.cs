// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;
using static SabberStoneCoreTest.CardSets.Standard.OngoingSlotTest;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// A reproduction occurs when Yogg-Saron (OG_134) casts Immolation Aura (BT_514).
	/// BT_514 calls Game.GraveYard() between damage ticks; for a Reborn minion, that calls ProcessTasks()
	/// from inside the task being processed. TaskQueue.Process dequeued the task only after it completed,
	/// so the nested pass ran Immolation Aura again and the outer Dequeue encountered an empty queue.
	/// </summary>
	public class TaskQueueTest
	{
		[Fact]
		public void ImmolationAuraKillingRebornMinionResolvesOnce()
		{
			Game game = NewGame();
			var murmy = (Minion)Play(game, "ULD_723"); // 1/1 Reborn
			var yeti = (Minion)Play(game, "CS2_182");

			Play(game, "BT_514"); // Immolation Aura: 1 damage to all minions, twice

			Assert.Equal(2, yeti.Damage);
			Assert.Equal(new[] { yeti }, game.Player1.BoardZone.ToArray());
			Assert.Equal(Zone.GRAVEYARD, murmy.Zone.Type);
			Assert.Equal(2, game.Player1.GraveyardZone.Count(p => p.Card.Id == "ULD_723"));
			Assert.True(game.TaskQueue.IsEmpty);
		}
	}
}
