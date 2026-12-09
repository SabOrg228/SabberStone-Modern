// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Librams and "reduce the Cost of your Librams by (1) this game" (Aldor Attendant,
	/// Interstellar Starslicer); Libram of Clarity / Divinity check their own cost when played.
	/// </summary>
	public class LibramTest
	{
		private static Game NewGame() => DrawAndTargetFixture.NewGame(CardClass.PALADIN, CardClass.MAGE);

		// ---------------- BT_020 Aldor Attendant ----------------

		[Fact]
		public void AldorAttendant_ReducesLibramsInHand_AndLibramsDrawnLater()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "GDB_138");
			IPlayable clarity = CardPlayTestHelper.Hand(game, "GDB_137");
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			Assert.Equal(3, clarity.Cost);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_020"));
			Assert.Equal(2, clarity.Cost);
			Assert.Equal(4, yeti.Cost);
			CardPlayTestHelper.PassRound(game);
			IPlayable divinity = game.Player1.HandZone.Single(p => p.Card.Id == "GDB_138");
			Assert.Equal(3, divinity.Cost);
			Assert.Equal(2, clarity.Cost);
		}

		[Fact]
		public void AldorAttendant_Stacks()
		{
			Game game = NewGame();
			IPlayable clarity = CardPlayTestHelper.Hand(game, "GDB_137");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_020"));
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_020"));
			Assert.Equal(1, clarity.Cost);
		}

		[Fact]
		public void AldorAttendant_OpponentLibramsAreNotReduced()
		{
			Game game = NewGame();
			IPlayable enemyLibram = CardPlayTestHelper.Hand(game, "GDB_137", game.Player2);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_020"));
			Assert.Equal(3, enemyLibram.Cost);
		}

		// ---------------- GDB_726 Interstellar Starslicer ----------------

		[Fact]
		public void Starslicer_BattlecryAndDeathrattle_EachReduceLibrams()
		{
			Game game = NewGame();
			IPlayable clarity = CardPlayTestHelper.Hand(game, "GDB_137");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "GDB_726"));
			Assert.NotNull(game.Player1.Hero.Weapon);
			Assert.Equal(2, clarity.Cost);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal(1, clarity.Cost);
		}

		// ---------------- GDB_137 Libram of Clarity ----------------

		[Fact]
		public void LibramOfClarity_DrawsTwoMinions()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_029", "CS2_172", "CS2_029");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "GDB_137"));
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.Equal(CardType.MINION, p.Card.Type));
			Minion yeti = (Minion)game.Player1.HandZone.Single(p => p.Card.Id == "CS2_182");
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
		}

		[Fact]
		public void LibramOfClarity_AtZeroCost_BuffsTheDrawnMinions()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_172");
			IPlayable clarity = CardPlayTestHelper.Hand(game, "GDB_137");
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_020"));
			Assert.Equal(0, clarity.Cost);
			CardPlayTestHelper.Play(game, clarity);
			var yeti = (Minion)game.Player1.HandZone.Single(p => p.Card.Id == "CS2_182");
			var raptor = (Minion)game.Player1.HandZone.Single(p => p.Card.Id == "CS2_172");
			Assert.Equal(6, yeti.AttackDamage);
			Assert.Equal(6, yeti.Health);
			Assert.Equal(5, raptor.AttackDamage);
			Assert.Equal(3, raptor.Health);
		}

		// ---------------- GDB_138 Libram of Divinity ----------------

		[Fact]
		public void LibramOfDivinity_GivesPlusThreePlusThree_AndStaysSpent()
		{
			Game game = NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "GDB_138"), yeti);
			Assert.Equal(7, yeti.AttackDamage);
			Assert.Equal(8, yeti.Health);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "GDB_138"));
		}

		[Fact]
		public void LibramOfDivinity_AtZeroCost_ReturnsToHandAtEndOfTurn()
		{
			Game game = NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable divinity = CardPlayTestHelper.Hand(game, "GDB_138");
			for (int i = 0; i < 4; i++)
				CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_020"));
			Assert.Equal(0, divinity.Cost);
			CardPlayTestHelper.Play(game, divinity, yeti);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "GDB_138"));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "GDB_138"));
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "GDB_138"));
		}
	}
}
