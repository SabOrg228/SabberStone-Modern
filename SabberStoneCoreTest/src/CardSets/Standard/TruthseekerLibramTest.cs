// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TruthseekerLibramTest
	{
		[Fact]
		public void Truthseeker_ReducesPresentAndLaterLibramsByTwo()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, "GDB_138");
			IPlayable clarity = CardPlayTestHelper.Hand(game, "GDB_137");
			IPlayable other = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "BT_026");
			Assert.Equal(1, clarity.Cost);
			Assert.Equal(4, other.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, Assert.Single(game.Player1.HandZone, p => p.Card.Id == "GDB_138").Cost);
		}

		[Fact]
		public void Wayfarer_BattlecryAndDeathrattleStack()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			IPlayable clarity = CardPlayTestHelper.Hand(game, "GDB_137");
			CardPlayTestHelper.PlayFromHand(game, "GDB_721");
			var wayfarer = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "GDB_721");
			Assert.Equal(2, clarity.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", wayfarer);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", wayfarer);
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "GDB_721");
			Assert.Equal(1, clarity.Cost);
		}
	}
}
