// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class BoundedCostTest
	{
		[Fact]
		public void RemovingACappedAuraRestoresCostOnlyInTheClone()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			var spell = CardPlayTestHelper.Hand(game, "CS2_024");
			var first = FixtureGameBuilder.PlayMinion(game, "EX1_608");
			var second = FixtureGameBuilder.PlayMinion(game, "EX1_608");
			Assert.Equal(1, spell.Cost);
			var clone = game.Clone(resetRandomSeed: false);
			var copiedSpell = clone.IdEntityDic[spell.Id];
			FixtureGameBuilder.Kill(clone, (Minion)clone.IdEntityDic[first.Id]);
			Assert.Equal(1, copiedSpell.Cost);
			FixtureGameBuilder.Kill(clone, (Minion)clone.IdEntityDic[second.Id]);
			Assert.Equal(2, copiedSpell.Cost);
			Assert.Equal(1, spell.Cost);
		}

		[Fact]
		public void AnotherDiscountCanMakeASpellFreeWhileTheCappedAuraIsActive()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			var spell = CardPlayTestHelper.Hand(game, "CS2_024");
			var nextSpell = CardPlayTestHelper.Hand(game, "CS2_024");
			FixtureGameBuilder.PlayMinion(game, "EX1_608");
			Assert.Equal(1, spell.Cost);
			CardPlayTestHelper.PlayFromHand(game, "EX1_145");
			Assert.Equal(0, spell.Cost);
			int spent = game.Player1.UsedMana;
			CardPlayTestHelper.Play(game, spell, game.Player2.Hero);
			Assert.Equal(spent, game.Player1.UsedMana);
			Assert.Equal(1, nextSpell.Cost);
		}
	}
}
