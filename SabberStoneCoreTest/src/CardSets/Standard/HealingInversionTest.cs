// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class HealingInversionTest
	{
		[Fact]
		public void KvaldirInvertsTheWholeHealingEffectAndKeepsCloneStateSeparate()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "YOG_300");
			Game copy = game.Clone(resetRandomSeed: false);

			CardPlayTestHelper.PlayFromHand(game, "EX1_621");
			Assert.Equal(4, friendly.Damage);
			Assert.Equal(4, enemy.Damage);

			var copyTarget = (Minion)copy.IdEntityDic[friendly.Id];
			Assert.Equal(0, copyTarget.Damage);
			CardPlayTestHelper.UseHeroPower(copy, copyTarget);
			Assert.Equal(2, copyTarget.Damage);
			Assert.Equal(4, friendly.Damage);

			CardPlayTestHelper.UseHeroPower(game, friendly);
			Assert.Equal(2, friendly.Damage);
		}

		[Fact]
		public void KvaldirInvertsOnlyTheFirstHealingTotemAtEndOfTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion shielded = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			shielded.HasDivineShield = true;
			CardPlayTestHelper.PlayFromHand(game, "NEW1_009");
			CardPlayTestHelper.PlayFromHand(game, "NEW1_009");
			CardPlayTestHelper.PlayFromHand(game, "YOG_300");

			CardPlayTestHelper.EndTurn(game);

			Assert.False(shielded.HasDivineShield);
			Assert.Equal(0, shielded.Damage);
		}
	}
}
