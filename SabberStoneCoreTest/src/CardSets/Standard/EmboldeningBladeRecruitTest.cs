// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class EmboldeningBladeRecruitTest
	{
		[Fact]
		public void EmboldeningBlade_BuffsExistingAndFutureRecruits_AndStacks()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			var recruit = CardPlayTestHelper.Board(game.Player1, "CS2_101t");
			var other = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_101t");
			CardPlayTestHelper.PlayFromHand(game, "MEND_803");
			Assert.Equal(2, recruit.AttackDamage);
			Assert.Equal(2, recruit.Health);
			Assert.Equal(4, other.AttackDamage);
			Assert.Equal(1, enemy.AttackDamage);
			CardPlayTestHelper.UseHeroPower(game);
			var summoned = game.Player1.BoardZone.Where(m => m.Card.Id == "CS2_101t").Last();
			Assert.Equal(2, summoned.AttackDamage);
			Assert.Equal(2, summoned.Health);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "MEND_803");
			Assert.Equal(3, recruit.AttackDamage);
			Assert.Equal(3, summoned.Health);
		}

		[Fact]
		public void BrashBattlemaster_DeathrattleBuffsFutureRecruits()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "MEND_800");
			var battlemaster = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "MEND_800");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", battlemaster);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.UseHeroPower(game);
			var recruit = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CS2_101t");
			Assert.Equal(2, recruit.AttackDamage);
			Assert.Equal(1, recruit.Health);
		}
	}
}
