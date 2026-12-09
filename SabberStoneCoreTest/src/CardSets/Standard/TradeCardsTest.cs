// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TradeCardsTest
	{
		private static void Trade(Game game, IPlayable source)
		{
			var task = game.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(o.Source, source));
			Assert.True(game.Process(task));
		}

		[Fact]
		public void Cutlass_DiscountsTheSpellDrawnByItsTrade()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029");
			var cutlass = CardPlayTestHelper.Hand(game, "DED_004");
			Trade(game, cutlass);
			var fireball = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_029");
			Assert.Equal(3, fireball.Cost);
			Assert.Contains(cutlass, game.Player1.DeckZone);
		}

		[Fact]
		public void Hammer_TradeImprovementSurvivesDrawingAndEquipping()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029");
			var hammer = CardPlayTestHelper.Hand(game, "DED_527");
			Trade(game, hammer);
			Assert.Contains(hammer, game.Player1.DeckZone);
			CardPlayTestHelper.PassRound(game);
			var drawn = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "DED_527");
			CardPlayTestHelper.Play(game, drawn);
			Assert.Equal(3, game.Player1.Hero.Weapon.Durability);
		}
	}
}
