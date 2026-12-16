// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using static SabberStoneCoreTest.CardSets.Standard.CardPlayTestHelper;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TransformPriceTest
	{
		private static void End(Game g) =>
			Assert.True(g.Process(g.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));

		private static void Round(Game g)
		{
			End(g);
			End(g);
		}

		private static Game Wild() => NewGame(CardClass.ROGUE, format: FormatType.FT_WILD);

		[Theory]
		[InlineData("CORE_RLK_567")]
		[InlineData("RLK_567")]
		public void ShadowCopiesThePriceAndPaysIt(string id)
		{
			var g = Wild();
			var card = Hand(g, id);
			Assert.Equal(0, card.Cost);
			PlayFromHand(g, "CS2_029", g.Player2.Hero);
			Assert.Equal("CS2_029", card.Card.Id);
			int shown = card.Cost;
			Play(g, card, g.Player2.Hero);
			Assert.Equal(12, g.Player2.Hero.Damage);
			Assert.Equal((4, 2), (shown, g.Player1.RemainingMana));
		}

		[Theory]
		[InlineData("ICC_811", "CS2_008", "BAR_308", 7)]
		[InlineData("BOT_913", "CS2_231", "TTN_866", 7)]
		[InlineData("LOE_019t2", "CS2_231", "AV_403", 5)]
		[InlineData("DAL_422", "CS2_231", "AV_403", 5)]
		public void ReplacementInHand(string source, string original, string replacement, int cost)
		{
			var g = Wild();
			var card = Hand(g, original);
			Assert.Equal(0, card.Cost);
			if (source == "ICC_811") g.SetRandomSeed(145);
			PlayFromHand(g, source);
			Assert.NotEqual(original, card.Card.Id);
			Assert.Contains(card, g.Player1.HandZone);
			// Fortitude counts itself as the only spell in hand.
			Assert.Equal((replacement, cost), (card.Card.Id, card.Cost));
		}

		[Fact]
		public void LiamReplacesTheOneCostInDeck()
		{
			var g = Wild();
			var card = Deck(g.Player1, "CS2_171").Single();
			PlayFromHand(g, "GIL_694");
			Assert.Equal(Rarity.LEGENDARY, card.Card.Rarity);
			Round(g);
			Assert.Contains(card, g.Player1.HandZone);
			Assert.Equal(("AV_403", 5), (card.Card.Id, card.Cost));
		}

		[Fact]
		public void LarvaTakesTheZergPrice()
		{
			var g = Wild();
			var larva = Hand(g, "SC_003t");
			Assert.Equal(1, larva.Cost);
			Round(g);
			Assert.NotEqual("SC_003t", larva.Card.Id);
			Assert.Equal(("SC_022", 4), (larva.Card.Id, larva.Cost));
		}

		[Fact]
		public void MirageTakesTheOnlyAvailableMinionPrice()
		{
			var g = Wild();
			var card = Hand(g, "WW_337t");
			Assert.Equal(0, card.Cost);
			Deck(g.Player1, "CS2_182", "CS2_008");
			Round(g);
			card = g.IdEntityDic[card.Id];
			Assert.Equal(("CS2_182", 4), (card.Card.Id, card.Cost));
			Deck(g.Player1, "CS2_171", "CS2_008");
			Round(g);
			Assert.Equal(("CS2_171", 1), (card.Card.Id, card.Cost));
			Play(g, card);
			Assert.Equal(9, g.Player1.RemainingMana);
		}

		[Fact]
		public void ShenanigansChangesTheSecondSpellToOneMana()
		{
			var g = Wild();
			End(g);
			PlayFromHand(g, "YOP_017");
			var spell = Deck(g.Player1, "CS2_008", "CS2_029", "CS2_008")[1];
			Assert.Equal(4, spell.Cost);
			End(g);
			PlayFromHand(g, "CS2_023");
			Assert.Empty(g.Player2.SecretZone);
			Assert.Equal(("EX1_014t", 1), (spell.Card.Id, spell.Cost));
			Play(g, spell, Board(g.Player1, "CS2_171"));
			Assert.Equal(6, g.Player1.RemainingMana);
		}

		[Fact]
		public void FloopKeepsFourManaAcrossTwoCopies()
		{
			var g = Wild();
			var card = Hand(g, "BOT_434");
			Assert.Equal(4, card.Cost);
			PlayFromHand(g, "CS2_171");
			Assert.Equal(("CS2_171", 4), (card.Card.Id, card.Cost));
			PlayFromHand(g, "CS2_120");
			Assert.Equal(("CS2_120", 4), (card.Card.Id, card.Cost));
			Play(g, card);
			Assert.Equal(3, g.Player1.RemainingMana);
		}

		[Fact]
		public void AlignmentKeepsTheSetPriceAcrossCopies()
		{
			var g = Wild();
			var card = Hand(g, "CORE_RLK_567");
			PlayFromHand(g, "BAR_539");
			Assert.Equal(("BAR_539", 1), (card.Card.Id, card.Cost));
			var copy = g.Clone(resetRandomSeed: false);
			foreach (var state in new[] { g, copy })
			{
				Round(state);
				PlayFromHand(state, "CS2_008", state.Player2.Hero);
				var shadow = state.IdEntityDic[card.Id];
				Assert.Equal(("CS2_008", 1), (shadow.Card.Id, shadow.Cost));
				Play(state, shadow, state.Player2.Hero);
				Assert.Equal(0, state.Player1.RemainingMana);
			}
		}

		[Fact]
		public void DiscountFollowsShadowIntoTheNewFormAndClone()
		{
			var g = Wild();
			var card = Hand(g, "CORE_RLK_567");
			PlayFromHand(g, "BRM_028");
			Round(g);
			var copy = g.Clone(resetRandomSeed: false);
			foreach (var state in new[] { g, copy })
			{
				PlayFromHand(state, "CS2_029", state.Player2.Hero);
				var shadow = state.IdEntityDic[card.Id];
				Assert.Equal(("CS2_029", 3), (shadow.Card.Id, shadow.Cost));
				Play(state, shadow, state.Player2.Hero);
				Assert.Equal(3, state.Player1.RemainingMana);
			}
		}
	}
}
