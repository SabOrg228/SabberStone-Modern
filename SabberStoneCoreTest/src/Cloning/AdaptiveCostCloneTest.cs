// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCoreTest.CardSets.Standard;
using Xunit;

namespace SabberStoneCoreTest.Cloning
{
	public class ImplicitAdaptiveCostLifecycleTest
	{
		[Fact]
		public void HappyGhoul_TriggeredCostResetsInCloneAndOriginalIndependently()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.Play(game, fireball, game.CurrentOpponent.Hero);
			CardPlayTestHelper.EndTurn(game);

			IPlayable happyGhoul = CardPlayTestHelper.Hand(game, "ICC_700", game.CurrentPlayer);
			game.AuraUpdate();
			Assert.Equal(3, happyGhoul.Cost);
			CardPlayTestHelper.UseHeroPower(game, game.CurrentPlayer.Hero);
			Assert.Equal(0, happyGhoul.Cost);

			Game clone = game.Clone(resetRandomSeed: false);
			IPlayable cloneHappyGhoul = clone.IdEntityDic[happyGhoul.Id];
			Assert.Equal(game.Hash(), clone.Hash());
			Assert.Equal(0, cloneHappyGhoul.Cost);

			CardPlayTestHelper.EndTurn(clone);
			Assert.Equal(3, cloneHappyGhoul.Cost);
			Assert.Equal(0, happyGhoul.Cost);

			CardPlayTestHelper.EndTurn(clone);
			CardPlayTestHelper.UseHeroPower(clone, clone.CurrentPlayer.Hero);
			Assert.Equal(0, cloneHappyGhoul.Cost);
			CardPlayTestHelper.EndTurn(clone);
			Assert.Equal(3, cloneHappyGhoul.Cost);

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, happyGhoul.Cost);
		}
	}
}
