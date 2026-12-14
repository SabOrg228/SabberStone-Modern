// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class DrawSequenceTest
	{
		[Theory]
		[InlineData("CS2_023", 2, 3)]
		[InlineData("CORE_CS2_023", 2, 3)]
		[InlineData("VAN_CS2_023", 2, 3)]
		[InlineData("CS2_077", 4, 10)]
		[InlineData("VAN_CS2_077", 4, 10)]
		[InlineData("TRL_525", 2, 3)]
		[InlineData("ULD_177", 8, 36)]
		public void EmptyDeck_EachAttemptDealsFatigue(string id, int attempts, int damage)
		{
			var game = CardPlayTestHelper.NewGame(format: FormatType.FT_WILD);
			var c = game.Player1;
			CardPlayTestHelper.ClearDeck(c);
			c.Hero.Armor = 40;
			var card = CardPlayTestHelper.PlayFromHand(game, id);
			if (card is Minion minion)
			{
				CardPlayTestHelper.PlayFromHand(game, "EX1_161", minion);
				Assert.Contains(minion, c.GraveyardZone);
			}
			Assert.Equal((attempts, 40 - damage), (c.Hero.Fatigue, c.Hero.Armor));
			Assert.Equal(30, c.Hero.Health);
			Assert.Empty(c.HandZone);
		}

		[Theory]
		[InlineData(0, 4, 10)]
		[InlineData(1, 3, 6)]
		[InlineData(4, 0, 0)]
		public void Sprint_DrawsInOrderThenFatigues(int available, int fatigue, int damage)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			var c = game.Player1;
			var deck = CardPlayTestHelper.Deck(c, Enumerable.Repeat("CS2_182", available).ToArray());
			CardPlayTestHelper.PlayFromHand(game, "CS2_077");
			Assert.Equal(deck.AsEnumerable().Reverse(), c.HandZone.ToArray());
			Assert.Equal((fatigue, 30 - damage), (c.Hero.Fatigue, c.Hero.Health));
		}

		[Fact]
		public void Sprint_StopsAtLethalFatigue()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			var c = game.Player1;
			CardPlayTestHelper.ClearDeck(c);
			c.Hero.Damage = 27;
			CardPlayTestHelper.PlayFromHand(game, "CS2_077");
			Assert.Equal(2, c.Hero.Fatigue);
			Assert.Equal(PlayState.LOST, c.PlayState);
		}

		[Theory]
		[InlineData(0, 0, 0)]
		[InlineData(4, 0, 4)]
		[InlineData(4, 8, 2)]
		public void Myra_OnlyDrawsRemainingCards(int count, int held, int received)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			var c = game.Player1;
			var deck = CardPlayTestHelper.Deck(c, Enumerable.Repeat("CS2_182", count).ToArray());
			for (int i = 0; i < held; i++)
				CardPlayTestHelper.Hand(game, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "BOT_242");
			Assert.Empty(c.DeckZone);
			Assert.Equal(deck.AsEnumerable().Reverse().Take(received), c.HandZone.Skip(held));
			foreach (var burned in deck.Take(count - received))
				Assert.Contains(burned, c.GraveyardZone);
			Assert.Equal((0, 30), (c.Hero.Fatigue, c.Hero.Health));
		}

		[Theory]
		[InlineData("CFM_604")]
		[InlineData("CORE_CFM_604")]
		public void GreaterHealingPotion_FullHealthStillDrawsAfterHealing(string id)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			var c = game.Player1;
			CardPlayTestHelper.ClearDeck(c);
			CardPlayTestHelper.PlayFromHand(game, id, c.Hero);
			Assert.Equal((1, 29), (c.Hero.Fatigue, c.Hero.Health));
		}

		[Theory]
		[InlineData("CFM_604")]
		[InlineData("CORE_CFM_604")]
		public void GreaterHealingPotion_HealsThenDraws(string id)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			var c = game.Player1;
			c.Hero.Damage = 15;
			var deck = CardPlayTestHelper.Deck(c, "CS2_120", "CS2_182");
			var potion = CardPlayTestHelper.Hand(game, id);
			Assert.Null(CardPlayTestHelper.PlayOption(game, potion, game.Player2.Hero));
			CardPlayTestHelper.Play(game, potion, c.Hero);
			Assert.Equal(3, c.Hero.Damage);
			Assert.Same(deck[1], Assert.Single(c.HandZone));
			Assert.Same(deck[0], Assert.Single(c.DeckZone));
		}
	}
}
