// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class RecruitTest
	{
		[Theory]
		[InlineData("GVG_061", 3)]
		[InlineData("OG_273", 5)]
		[InlineData("UNG_960", 2)]
		public void SpellSummonsThePrintedNumberOfOneOneRecruits(string cardId, int count)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, cardId);
			Assert.Equal(count, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, AssertRecruit);
			if (cardId == "GVG_061")
			{
				Assert.Equal(1, game.Player1.Hero.Weapon.AttackDamage);
				Assert.Equal(4, game.Player1.Hero.Weapon.Durability);
			}
		}

		[Fact]
		public void SilverHandRegentSummonsOneRecruitPerHeroPower()
		{
			var game = CardPlayTestHelper.NewGame();
			var regent = CardPlayTestHelper.PlayFromHand(game, "AT_100");
			Assert.Same(regent, Assert.Single(game.Player1.BoardZone));
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			AssertRecruit(Assert.Single(game.Player1.BoardZone, minion => minion != regent));
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone.Where(minion => minion != regent), AssertRecruit);
		}

		private static void AssertRecruit(Minion recruit)
		{
			Assert.Equal("CS2_101t", recruit.Card.Id);
			Assert.Equal(1, recruit.AttackDamage);
			Assert.Equal(1, recruit.Health);
		}
	}
}
