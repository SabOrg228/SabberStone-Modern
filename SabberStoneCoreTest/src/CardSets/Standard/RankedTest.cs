// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class RankedTest
	{
		private static IPlayable Rank(Game game, string root, int rank)
		{
			game.Player1.BaseMana = rank == 1 ? 3 : rank == 2 ? 4 : 9;
			CardPlayTestHelper.Hand(game, root);
			if (rank > 1) CardPlayTestHelper.PassRound(game);
			string id = root + (rank == 1 ? "" : rank == 2 ? "t" : "t2");
			return Assert.Single(game.Player1.HandZone, p => p.Card.Id == id);
		}

		[Theory]
		[InlineData(1)] [InlineData(2)] [InlineData(3)]
		public void WingsOfHate_SummonsFelwingsAtEachRank(int rank)
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			IPlayable spell = Rank(game, "ONY_016", rank);
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(rank + 1, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => { Assert.Equal("BT_922t", m.Card.Id); Assert.Equal(1, m.AttackDamage); Assert.Equal(1, m.Health); });
		}

		[Theory]
		[InlineData(1)] [InlineData(2)] [InlineData(3)]
		public void Flurry_FreezesDistinctEnemyMinionsAtEachRank(int rank)
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			IPlayable spell = Rank(game, "BAR_305", rank);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			for (int i = 0; i < 3; i++) CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(rank, game.Player2.BoardZone.Count(m => m.IsFrozen));
			Assert.False(friendly.IsFrozen);
		}

		[Fact]
		public void Flurry_DoesNotSelectLocations()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 3;
			var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			var location = CardPlayTestHelper.Board(game.Player2, "REV_290");
			CardPlayTestHelper.PlayFromHand(game, "BAR_305");
			Assert.True(enemy.IsFrozen);
			Assert.False(location.IsFrozen);
		}

		[Theory]
		[InlineData(1)] [InlineData(2)] [InlineData(3)]
		public void Conditioning_BuffsOnlyMinionsInHandAtEachRank(int rank)
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			IPlayable spell = Rank(game, "BAR_842", rank);
			var minion = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			int attack = minion.AttackDamage, health = minion.Health;
			Minion board = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(attack + rank, minion.AttackDamage);
			Assert.Equal(health + rank, minion.Health);
			Assert.Equal(4, board.AttackDamage);
			Assert.Equal(5, board.Health);
		}
	}
}
