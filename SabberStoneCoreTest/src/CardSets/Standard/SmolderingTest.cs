// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class SmolderingTest
	{
		private static Game Setup(int turns)
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat("CS2_182", 12).ToArray());
			return game;
		}

		[Theory]
		[InlineData(0)] [InlineData(1)] [InlineData(2)]
		public void Grove_DrawsMoreForEachTurnHeld(int turns)
		{
			Game game = Setup(turns);
			var spell = CardPlayTestHelper.Hand(game, "FIR_911");
			for (int i = 0; i < turns; i++) CardPlayTestHelper.PassRound(game);
			int before = game.Player1.HandZone.Count;
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(before - 1 + turns + 1, game.Player1.HandZone.Count);
		}

		[Theory]
		[InlineData(0)] [InlineData(1)] [InlineData(2)]
		public void Ascent_DealsMoreForEachTurnHeld(int turns)
		{
			Game game = Setup(turns);
			var spell = CardPlayTestHelper.Hand(game, "FIR_916");
			for (int i = 0; i < turns; i++) CardPlayTestHelper.PassRound(game);
			var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(turns + 1, enemy.Damage);
		}

		[Theory]
		[InlineData(0)] [InlineData(1)] [InlineData(2)]
		public void Strength_GivesMoreForEachTurnHeld(int turns)
		{
			Game game = Setup(turns);
			var spell = CardPlayTestHelper.Hand(game, "FIR_914");
			for (int i = 0; i < turns; i++) CardPlayTestHelper.PassRound(game);
			var friendly = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, spell, friendly);
			Assert.Equal(5 + turns, friendly.AttackDamage);
			Assert.Equal(6 + turns, friendly.Health);
		}

		[Theory]
		[InlineData("FIR_911")] [InlineData("FIR_914")] [InlineData("FIR_916")]
		public void Smoldering_DiscardedAtEndOfThirdTurn(string id)
		{
			Game game = Setup(0);
			IPlayable spell = CardPlayTestHelper.Hand(game, id);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			Assert.Contains(spell, game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.DoesNotContain(spell, game.Player1.HandZone);
			Assert.Contains(spell, game.Player1.GraveyardZone);
			Assert.Equal(spell.Id, game.Player1.LastCardDiscarded);
		}
	}
}
