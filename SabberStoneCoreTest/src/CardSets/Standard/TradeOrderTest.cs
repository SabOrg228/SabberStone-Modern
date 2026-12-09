// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TradeOrderTest
	{
		[Fact]
		public void TradeSelfTrigger_SeesReplacementAlreadyInHand()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029");
			var source = CardPlayTestHelper.Hand(game, "EX1_002");
			bool sawDrawnCard = false;
			new Trigger(TriggerType.TRADE)
			{
				TriggerSource = TriggerSource.SELF,
				SingleTask = new CustomTask((g, c, s, t, st) => sawDrawnCard = c.HandZone.Any(p => p.Card.Id == "CS2_029"))
			}.Activate(source, TriggerActivation.HAND);
			var trade = game.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(o.Source, source));
			Assert.True(game.Process(trade));
			Assert.True(sawDrawnCard);
		}
	}
}
