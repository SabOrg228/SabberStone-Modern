// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class ImplicitChoiceLifecycleTest
	{
		private static void Pick(Game game, int id)
		{
			ChooseTask option = game.CurrentPlayer.Options().OfType<ChooseTask>()
				.Single(o => o.Choices.Single() == id);
			Assert.True(game.Process(option));
		}

		[Fact]
		public void Pilgrim_DisposeOfEvidence_PreservesNestedChoiceAndCloneIsolation()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable croc = CardPlayTestHelper.Hand(game, "CS2_120");
			CardPlayTestHelper.Deck(game.Player1, "REV_507");
			CardPlayTestHelper.PlayFromHand(game, "ULD_236");
			Pick(game, Assert.Single(game.Player1.Choice.Choices));

			Assert.Equal(3, game.Player1.Hero.AttackDamage);
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(new[] { yeti.Id, croc.Id }.OrderBy(id => id),
				game.Player1.Choice.Choices.OrderBy(id => id));
			Assert.Equal("REV_507", game.IdEntityDic[game.Player1.Choice.SourceId].Card.Id);

			Game clone = game.Clone(resetRandomSeed: false);
			Pick(clone, yeti.Id);
			Assert.Null(clone.Player1.Choice);
			Assert.Equal(new[] { croc.Id }, clone.Player1.HandZone.Select(p => p.Id));
			Assert.Contains(clone.Player1.DeckZone, p => p.Id == yeti.Id);
			Assert.Equal(2, clone.Player1.DeckZone.Count);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.NotNull(game.Player1.Choice);

			Pick(game, croc.Id);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(new[] { yeti.Id }, game.Player1.HandZone.Select(p => p.Id));
			Assert.Contains(game.Player1.DeckZone, p => p.Id == croc.Id);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Theory]
		[InlineData("CATA_490")]
		[InlineData("CATA_566")]
		[InlineData("RLK_711")]
		public void Brann_HandChoices_ResolveBothBattlecries(string cardId)
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(game.Player1, "LOE_077");
			IPlayable first = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable second = CardPlayTestHelper.Hand(game, "CS2_120");
			Minion source = (Minion)CardPlayTestHelper.PlayFromHand(game, cardId);
			Assert.NotNull(game.Player1.Choice);
			Assert.NotNull(game.Player1.Choice.NextChoice);
			Pick(game, first.Id);
			Assert.NotNull(game.Player1.Choice);
			Pick(game, second.Id);
			Assert.Null(game.Player1.Choice);

			if (cardId == "CATA_490")
			{
				Assert.Empty(game.Player1.HandZone);
				Assert.Contains(first, game.Player1.GraveyardZone);
				Assert.Contains(second, game.Player1.GraveyardZone);
			}
			else if (cardId == "RLK_711")
			{
				Assert.Equal(4 + source.AttackDamage, ((Minion)first).AttackDamage);
				Assert.Equal(2 + source.AttackDamage, ((Minion)second).AttackDamage);
			}
			else
			{
				CardPlayTestHelper.PassRound(game);
				Assert.Equal(3, first.Cost);
				Assert.Equal(1, second.Cost);
			}
		}

		[Fact]
		public void Pilgrim_TributeDance_WaitsForSecondChoiceBeforeTransforming()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.Deck(game.Player1, "DINO_414");
			CardPlayTestHelper.PlayFromHand(game, "ULD_236");
			string[] originalCards = game.Player1.BoardZone.Select(m => m.Card.Id).ToArray();
			Pick(game, Assert.Single(game.Player1.Choice.Choices));

			Assert.Equal(originalCards, game.Player1.BoardZone.Select(m => m.Card.Id));
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(2, game.Player1.Choice.Choices.Count);
			Assert.Equal("DINO_414", game.IdEntityDic[game.Player1.Choice.SourceId].Card.Id);
			int chosen = game.Player1.Choice.Choices[0];
			string copiedCard = game.IdEntityDic[chosen].Card.Id;
			Pick(game, chosen);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == copiedCard));
		}

		[Fact]
		public void Brann_Inspector_QueuesIndependentEnemyHandChoices()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(game.Player1, "LOE_077");
			IPlayable first = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			IPlayable second = CardPlayTestHelper.Hand(game, "CS2_120", game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_851");
			Assert.NotNull(game.Player1.Choice.NextChoice);
			Pick(game, first.Id);
			Assert.NotNull(game.Player1.Choice);
			Pick(game, second.Id);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(new[] { first.Card.Id, second.Card.Id },
				game.Player1.Hero.AppliedEnchantments.Where(e => e.Card.Id == "JAIL_851e1")
					.Select(e => e.CapturedCard.Id));
			Assert.Equal(2, game.Player2.HandZone.Count);
		}
	}
}
