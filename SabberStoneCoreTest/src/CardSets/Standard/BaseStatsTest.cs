// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class BaseStatsTest
	{
		[Theory]
		[InlineData("DAL_721", 7)]
		[InlineData("EX1_085", 5)]
		[InlineData("EX1_165", 6)]
		[InlineData("EX1_323", 8)]
		[InlineData("CFM_643", 4)]
		[InlineData("ICC_910", 5)]
		[InlineData("LOOT_417", 5)]
		[InlineData("OG_121", 8)]
		[InlineData("AT_036", 8)]
		[InlineData("UNG_834", 4)]
		public void PlayRequiresAndSpendsTheSnapshotManaCost(string cardId, int cost)
		{
			var game = CardPlayTestHelper.NewGame();
			var player = game.Player1;
			var card = CardPlayTestHelper.Hand(game, cardId);
			var target = cardId == "UNG_834" ? CardPlayTestHelper.Board(game.Player2, "CS2_200") : null;
			player.BaseMana = cost - 1;
			Assert.Null(CardPlayTestHelper.PlayOption(game, card, target));

			player.BaseMana = cost;
			CardPlayTestHelper.Play(game, card, target);
			Assert.Equal(cost, player.UsedMana);
		}

		[Theory]
		[InlineData("CFM_781", 2, 4)]
		[InlineData("GVG_123", 3, 4)]
		[InlineData("KAR_069", 1, 2)]
		[InlineData("OG_121", 8, 8)]
		public void PlayedMinionHasSnapshotStats(string cardId, int attack, int health)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.ROGUE, CardClass.MAGE);
			var minion = (Minion)CardPlayTestHelper.PlayFromHand(game, cardId);

			Assert.Same(minion, Assert.Single(game.Player1.BoardZone));
			Assert.Equal(attack, minion.AttackDamage);
			Assert.Equal(health, minion.Health);
		}

		[Theory]
		[InlineData(1, "EX1_165t1", 7, 6, true, false)]
		[InlineData(2, "EX1_165t2", 4, 9, false, true)]
		public void DruidOfTheClawUsesTheChosenFormsStats(
			int choice, string form, int attack, int health, bool rush, bool taunt)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "EX1_165", chooseOne: choice);
			var minion = Assert.Single(game.Player1.BoardZone);

			Assert.Equal(form, minion.Card.Id);
			Assert.Equal(6, minion.Card.Cost);
			Assert.Equal(attack, minion.AttackDamage);
			Assert.Equal(health, minion.Health);
			Assert.Equal(rush, minion.IsRush);
			Assert.Equal(taunt, minion.HasTaunt);
		}

		[Fact]
		public void UnchosenDruidHasSixHealthWhenSummonedFromHand()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			CardPlayTestHelper.Hand(game, "EX1_165", game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "CFM_790");
			var minion = Assert.Single(game.Player2.BoardZone);

			Assert.Equal("EX1_165", minion.Card.Id);
			Assert.Equal(4, minion.AttackDamage);
			Assert.Equal(6, minion.Health);
		}

		[Fact]
		public void DevolveSearchesForOneLessThanMindControlTechsUpdatedCost()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(game.Player2, "EX1_085");
			CardPlayTestHelper.PlayFromHand(game, "CFM_696");

			Assert.Equal(4, Assert.Single(game.Player2.BoardZone).Card.Cost);
		}

		[Fact]
		public void GuildRecruiterOnlyPullsTheMinionThatStillCostsFourOrLess()
		{
			var game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CFM_643", "EX1_085");
			CardPlayTestHelper.PlayFromHand(game, "LOOT_375");

			Assert.Collection(game.Player1.BoardZone,
				recruiter => Assert.Equal("LOOT_375", recruiter.Card.Id),
				recruit => Assert.Equal("CFM_643", recruit.Card.Id));
			Assert.Equal("EX1_085", game.Player1.DeckZone.TopCard.Card.Id);
		}

		[Fact]
		public void GuildRecruiterLeavesMindControlTechInDeckEvenWithoutOtherMinions()
		{
			var game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "EX1_085");
			CardPlayTestHelper.PlayFromHand(game, "LOOT_375");

			Assert.Equal("LOOT_375", Assert.Single(game.Player1.BoardZone).Card.Id);
			Assert.Equal("EX1_085", Assert.Single(game.Player1.DeckZone).Card.Id);
		}
	}
}
