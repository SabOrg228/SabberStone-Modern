// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class HeraldTest
	{
		[Theory]
		[InlineData(0, 1)]
		[InlineData(1, 2)]
		[InlineData(3, 4)]
		[InlineData(5, 6)]
		public void Ultraxion_HeraldsAndDiscountsAllDeathwingsIncludingFutureCopies(int before, int discount)
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			g.Player1[GameTag.HERALD_COLOSSAL_AMOUNT] = before;
			IPlayable oldDeathwing = CardPlayTestHelper.Hand(g, "NEW1_030");
			IPlayable worldbreaker = CardPlayTestHelper.Hand(g, "CATA_190h");
			IPlayable madAspect = CardPlayTestHelper.Hand(g, "DRG_026");
			IPlayable dragonlord = CardPlayTestHelper.Hand(g, "OG_317");
			IPlayable classic = CardPlayTestHelper.Hand(g, "VAN_NEW1_030");
			IPlayable enemy = CardPlayTestHelper.Hand(g, "NEW1_030", g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "CATA_497");
			Assert.Equal(before + 1, g.Player1[GameTag.HERALD_COLOSSAL_AMOUNT]);
			g.AuraUpdate();
			Assert.Equal(10 - discount, oldDeathwing.Cost);
			Assert.Equal(10 - discount, worldbreaker.Cost);
			Assert.Equal(8 - discount, madAspect.Cost);
			Assert.Equal(10 - discount, dragonlord.Cost);
			Assert.Equal(10 - discount, classic.Cost);
			Assert.Equal(10, enemy.Cost);
			IPlayable future = CardPlayTestHelper.Hand(g, "NEW1_030");
			g.AuraUpdate();
			Assert.Equal(10 - discount, future.Cost);
			Assert.Equal(2, g.Player1.BoardZone.Count);
		}

		[Theory]
		[InlineData(0, 1)]
		[InlineData(2, 2)]
		[InlineData(4, 4)]
		public void Worldbreaker_ChoosesTheStatedNumberOfDistinctCataclysms(int heralds, int count)
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat("CS2_182", 10).ToArray());
			g.Player1[GameTag.HERALD_COLOSSAL_AMOUNT] = heralds;
			CardPlayTestHelper.PlayFromHand(g, "CATA_190h");
			Assert.Equal(CardClass.WARRIOR, g.Player1.HeroClass);
			Assert.Equal(12, g.Player1.Hero.Armor);
			for (int i = 0; i < count; i++)
			{
				Card[] offers = CardPlayTestHelper.ChoiceCards(g);
				Assert.Equal(4 - i, offers.Length);
				CardPlayTestHelper.Pick(g, 0);
			}
			Assert.Null(g.Player1.Choice);
			Assert.Equal("CATA_190p", g.Player1.Hero.HeroPower.Card.Id);
			g.Player1.UsedMana = 0;
			CardPlayTestHelper.UseHeroPower(g);
			Assert.Equal(5, g.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(0, g.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void Cataclysms_SummonTwelveTwelve_DestroyHighestHealth_AndDealFour()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(g, "CATA_190t10");
			Minion dragon = Assert.Single(g.Player1.BoardZone);
			Assert.Equal(12, dragon.AttackDamage);
			Assert.Equal(12, dragon.Health);
			Minion large = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			Minion small = CardPlayTestHelper.Board(g.Player2, "CS2_120");
			CardPlayTestHelper.PlayFromHand(g, "CATA_190t11");
			Assert.DoesNotContain(large, g.Player2.BoardZone);
			Assert.Contains(small, g.Player2.BoardZone);
			Minion second = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(g, "CATA_190t12");
			Assert.DoesNotContain(small, g.Player2.BoardZone);
			Assert.Equal(1, second.Health);
			Assert.Equal(12, dragon.Health);
		}

		[Fact]
		public void Enthrall_ShufflesFiveLegendaryDragonsThatCostOne()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.ClearDeck(g.Player1);
			CardPlayTestHelper.PlayFromHand(g, "CATA_190t13");
			Assert.Equal(5, g.Player1.DeckZone.Count);
			Assert.All(g.Player1.DeckZone, p =>
			{
				Assert.True(p.Card.IsRace(Race.DRAGON));
				Assert.Equal(Rarity.LEGENDARY, p.Card.Rarity);
				Assert.Equal(1, p.Cost);
			});
		}
	}
}
