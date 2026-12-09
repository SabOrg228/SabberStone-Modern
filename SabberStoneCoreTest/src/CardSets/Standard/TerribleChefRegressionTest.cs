// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TerribleChefRegressionTest
	{
		[Fact]
		public void VAC_946_TerribleChef_DestroysItsPhysicalEggAfterMindControl()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion chef = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_946");
			Minion egg = Assert.Single(game.Player1.BoardZone, minion => minion != chef);

			CardPlayTestHelper.EndTurn(game);
			game.Player2.BaseMana = 20;
			CardPlayTestHelper.PlayFromHand(game, "CS1_113", chef);
			Assert.Same(game.Player2, chef.Controller);
			Assert.Contains(egg, game.Player1.BoardZone);

			CardPlayTestHelper.PlayFromHand(game, "EX1_161", chef);
			Assert.Contains(chef, game.Player2.GraveyardZone);

			Assert.DoesNotContain(egg, game.Player1.BoardZone);
			Assert.DoesNotContain(egg, game.Player2.BoardZone);
		}

		[Fact]
		public void WORK_017t_GilneasBrochure_CanTargetAnEnemyMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable brochure = CardPlayTestHelper.Hand(game, "WORK_017t");

			CardPlayTestHelper.Play(game, brochure, target);

			Assert.True(target.IsSilenced);
			Assert.Equal(2, target.AttackDamage);
			Assert.Equal(3, target.Health);
		}

		[Fact]
		public void WORK_017_SilvermoonBrochure_FlipsAtBothPlayersTurnEnds()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			IPlayable brochure = CardPlayTestHelper.Hand(game, "WORK_017");

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal("WORK_017t", brochure.Card.Id);

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal("WORK_017", brochure.Card.Id);
		}
	}
}
