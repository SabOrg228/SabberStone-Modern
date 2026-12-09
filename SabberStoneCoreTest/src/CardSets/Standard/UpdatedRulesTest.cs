// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class UpdatedRulesTest
	{
		[Theory]
		[InlineData(3, false)]
		[InlineData(4, false)]
		[InlineData(4, true)]
		public void MindControlTechUsesSelectedEnemyAtFourMinions(int enemyCount, bool fillOwnBoard)
		{
			var game = CardPlayTestHelper.NewGame();
			var enemyMinions = Enumerable.Range(0, enemyCount)
				.Select(_ => CardPlayTestHelper.Board(game.Player2, "CS2_172")).ToArray();
			var target = enemyMinions[enemyMinions.Length - 1];
			var friendly = CardPlayTestHelper.Board(game.Player1, "CS2_172");
			if (fillOwnBoard)
				for (int i = 0; i < 5; i++)
					CardPlayTestHelper.Board(game.Player1, "CS2_172");
			var tech = CardPlayTestHelper.Hand(game, "EX1_085");
			var options = game.Player1.Options().Where(o => o.Source == tech).ToArray();

			if (enemyCount < 4)
			{
				Assert.NotEmpty(options);
				Assert.All(options, option => Assert.Null(option.Target));
				Assert.True(game.Process(options[0]));
				Assert.Equal(3, game.Player2.BoardZone.Count);
				return;
			}

			Assert.Equal(enemyMinions, options.Select(option => option.Target).Distinct());
			CardPlayTestHelper.Play(game, tech, target);
			Assert.Equal(3, game.Player2.BoardZone.Count);
			Assert.Contains(friendly, game.Player1.BoardZone);
			if (fillOwnBoard)
				Assert.Contains(target, game.Player2.GraveyardZone);
			else
				Assert.Contains(target, game.Player1.BoardZone);
		}

		[Fact]
		public void MindControlTechWithBrannKeepsTheMinionStolenByTheFirstBattlecry()
		{
			var game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "LOE_077");
			for (int i = 0; i < 4; i++)
			{
				CardPlayTestHelper.Board(game.Player1, "CS2_172");
				CardPlayTestHelper.Board(game.Player2, "CS2_172");
			}
			var target = game.Player2.BoardZone[3];

			CardPlayTestHelper.PlayFromHand(game, "EX1_085", target);

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(3, game.Player2.BoardZone.Count);
			Assert.Contains(target, game.Player1.BoardZone);
		}

		[Fact]
		public void SpectralPillagerComboTargetsOnlyMinionsAndDealsTwoPerPriorCard()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			var target = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			var pillager = CardPlayTestHelper.Hand(game, "ICC_910");
			Assert.Null(Assert.Single(game.Player1.Options(), o => o.Source == pillager).Target);

			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.Null(CardPlayTestHelper.PlayOption(game, pillager, game.Player2.Hero));
			Assert.Null(CardPlayTestHelper.PlayOption(game, pillager, game.Player1.Hero));
			CardPlayTestHelper.Play(game, pillager, target);
			Assert.Equal(4, target.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Theory]
		[InlineData(1, 1)]
		[InlineData(4, 2)]
		public void CataclysmDestroysBothBoardsAndDiscardsAtMostTwoCards(int handCount, int discarded)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "CS2_172");
			CardPlayTestHelper.Board(game.Player2, "CS2_172");
			for (int i = 0; i < handCount; i++)
				CardPlayTestHelper.Hand(game, "CS2_231");

			CardPlayTestHelper.PlayFromHand(game, "LOOT_417");

			Assert.Empty(game.Player1.BoardZone);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Equal(discarded, game.Player1.DiscardedEntities.Count);
			Assert.Equal(handCount - discarded, game.Player1.HandZone.Count);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void CatrinaResurrectsOnlyFriendlyUndeadOtherThanCatrina(bool eligibleUndead)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "DAL_721");
			CardPlayTestHelper.Board(game.Player1, "CS2_172");
			CardPlayTestHelper.Board(game.Player2, "ICC_092");
			if (eligibleUndead)
				CardPlayTestHelper.Board(game.Player1, "ICC_092");
			CardPlayTestHelper.PlayFromHand(game, "LOOT_417");
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "DAL_721");
			var endTurn = Assert.Single(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.END_TURN);
			Assert.True(game.Process(endTurn));

			Assert.Equal(eligibleUndead ? new[] { "DAL_721", "ICC_092" } : new[] { "DAL_721" },
				game.Player1.BoardZone.Select(m => m.Card.Id));
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void CatrinaResurrectsAnUndeadThatReturnedToHandAfterDying(bool clone)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.PRIEST, CardClass.MAGE);
			var undead = CardPlayTestHelper.Board(game.Player1, "ICC_092");
			CardPlayTestHelper.PlayFromHand(game, "UNG_956");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.UseHeroPower(game, undead);
			Assert.Contains(undead, game.Player1.HandZone);
			Assert.DoesNotContain(undead, game.Player1.GraveyardZone);
			CardPlayTestHelper.EndTurn(game);
			int originalId = undead.Id;
			if (clone)
				game = game.Clone(resetRandomSeed: false);

			CardPlayTestHelper.PlayFromHand(game, "DAL_721");
			CardPlayTestHelper.EndTurn(game);

			var revived = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "ICC_092");
			Assert.NotEqual(originalId, revived.Id);
			Assert.Contains(game.Player1.HandZone, card => card.Id == originalId);
		}

		[Theory]
		[InlineData("KAR_069", false)]
		[InlineData("CORE_KAR_069", false)]
		[InlineData("CFM_781", true)]
		[InlineData("CORE_CFM_781", true)]
		public void BurgleMinionsGenerateFromAnotherClassInARogueMirror(string cardId, bool mustAttack)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.ROGUE, CardClass.ROGUE,
				p1Deck: TestUtils.VanillaDeck());
			var minion = (Minion)CardPlayTestHelper.PlayFromHand(game, cardId);
			if (mustAttack)
			{
				Assert.Empty(game.Player1.HandZone);
				CardPlayTestHelper.PassRound(game);
				CardPlayTestHelper.Clear(game.Player1.HandZone);
				CardPlayTestHelper.Attack(game, minion, game.Player2.Hero);
			}

			var card = Assert.Single(game.Player1.HandZone).Card;
			Assert.False(Cards.IsClassOrNeutral(card, CardClass.ROGUE));
		}

		[Theory]
		[InlineData(FormatType.FT_STANDARD)]
		[InlineData(FormatType.FT_WILD)]
		public void SwashburglarCanGenerateACollectibleHeroOfAnotherClass(FormatType format)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.ROGUE, CardClass.ROGUE, p1Deck: TestUtils.VanillaDeck(), format: format);
			var swashburglar = CardPlayTestHelper.Hand(game, "CORE_KAR_069");
			game.SetRandomSeed(42345);

			CardPlayTestHelper.Play(game, swashburglar);

			var hero = Assert.IsType<Hero>(Assert.Single(game.Player1.HandZone)).Card;
			Assert.True(hero.Collectible);
			Assert.True(hero.Implemented);
			Assert.False(Cards.IsClassOrNeutral(hero, CardClass.ROGUE));
			Assert.NotEqual(CardSet.HERO_SKINS, hero.Set);
			if (format == FormatType.FT_STANDARD)
				Assert.Contains(hero.Set, Cards.StandardSets);
		}

		[Fact]
		public void FeedingTimeAdaptsBothTokensWhenOnlyTwoBoardSlotsAreFree()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_172");
			var target = CardPlayTestHelper.Board(game.Player2, "CS2_200");

			CardPlayTestHelper.PlayFromHand(game, "UNG_834", target);

			Assert.Equal(3, target.Damage);
			var tokens = game.Player1.BoardZone.Where(m => m.Card.Id == "UNG_834t1").ToArray();
			Assert.Equal(2, tokens.Length);
			var choices = game.Player1.Options();
			Assert.Equal(3, choices.Count);
			Assert.All(choices, choice => Assert.IsType<ChooseTask>(choice));
			var pick = (ChooseTask)choices[0];
			string enchantment = game.IdEntityDic[Assert.Single(pick.Choices)].Card.Id + "e";
			Assert.True(game.Process(pick));
			Assert.Null(game.Player1.Choice);
			Assert.All(tokens, token => Assert.Equal(enchantment, Assert.Single(token.AppliedEnchantments).Card.Id));
		}

		[Fact]
		public void FeedingTimeDealsDamageWithoutAnAdaptChoiceWhenTheBoardIsFull()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, format: FormatType.FT_WILD);
			for (int i = 0; i < 7; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_172");
			var target = CardPlayTestHelper.Board(game.Player2, "CS2_200");

			CardPlayTestHelper.PlayFromHand(game, "UNG_834", target);

			Assert.Equal(3, target.Damage);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, minion => Assert.Equal("CS2_172", minion.Card.Id));
			Assert.Null(game.Player1.Choice);
		}
	}
}
