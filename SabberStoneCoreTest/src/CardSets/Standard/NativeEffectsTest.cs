// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class NativeEffectsTest
	{
		[Theory]
		[InlineData("VAN_EX1_170")]
		[InlineData("VAN_EX1_522")]
		public void ClassicPoisonousMinionDestroysTheDamagedMinion(string cardId)
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion source = (Minion)CardPlayTestHelper.PlayFromHand(game, cardId);
			CardPlayTestHelper.EndTurn(game);
			Minion defender = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.Attack(game, source, defender);

			Assert.Same(game.Player2.GraveyardZone, defender.Zone);
		}

		[Fact]
		public void Aralon_WildseedsAwakenAfterTheirOwnDurationsAndStagEquipsGreatbow()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "REV_363");
			Minion fox = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "REV_360t");
			Minion bear = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "REV_360t1");
			Minion stag = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "REV_360t2");
			Assert.All(new[] { fox, bear, stag }, m => Assert.True(m.Untouchable));

			NextOwnerTurn(game);
			Assert.False(fox.Untouchable);
			Assert.True(fox.IsRush);
			Assert.True(bear.Untouchable);
			Assert.True(stag.Untouchable);
			NextOwnerTurn(game);
			Assert.False(bear.Untouchable);
			Assert.True(bear.HasTaunt);
			Assert.True(stag.Untouchable);
			Assert.Null(game.Player1.Hero.Weapon);
			NextOwnerTurn(game);
			Assert.False(stag.Untouchable);
			Weapon bow = game.Player1.Hero.Weapon;
			Assert.Equal("REV_360t4", bow.Card.Id);
			Assert.Equal(4, bow.AttackDamage);
			Assert.Equal(2, bow.Durability);
		}

		[Fact]
		public void GrimHarvest_DreadseedsAwakenAfterTheirOwnDurations()
		{
			var seen = new HashSet<string>();
			for (int seed = 0; seed < 16 && seen.Count < 3; seed++)
			{
				Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, seed: seed);
				CardPlayTestHelper.PlayFromHand(game, "EDR_840");
				Minion dreadseed = Assert.Single(game.Player1.BoardZone);
				int turns = dreadseed.Card.Id switch
				{
					"EDR_840t" => 2,
					"EDR_840t1" => 1,
					"EDR_840t2" => 3,
					_ => throw new System.InvalidOperationException(dreadseed.Card.Id)
				};
				if (!seen.Add(dreadseed.Card.Id))
					continue;

				for (int round = 0; round < turns; round++)
				{
					Assert.True(dreadseed.Untouchable);
					Assert.Equal(0, game.Player1.Hero.AttackDamage);
					NextOwnerTurn(game);
				}

				Assert.False(dreadseed.Untouchable);
				Assert.Equal(dreadseed.Card.Id == "EDR_840t" ? 3 : 0, game.Player1.Hero.AttackDamage);
				if (dreadseed.Card.Id == "EDR_840t")
				{
					EndTurn(game);
					Assert.Equal(0, game.Player1.Hero.AttackDamage);
				}
			}

			Assert.Equal(new[] { "EDR_840t", "EDR_840t1", "EDR_840t2" }, seen.OrderBy(id => id).ToArray());
		}

		[Theory]
		[InlineData("CFM_621t11", 1)]
		[InlineData("CFM_621t12", 5)]
		[InlineData("CFM_621t13", 10)]
		public void Kazakus_CostChoiceCreatesAPotionOfThatTier(string optionId, int cost)
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_029", "CS2_023");
			CardPlayTestHelper.PlayFromHand(game, "CFM_621");

			ChooseTask option = game.Player1.Options().OfType<ChooseTask>().Single(task =>
				game.IdEntityDic[task.Choices.Single()].Card.Id == optionId);
			Assert.True(game.Process(option));

			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.Equal(cost, card.Cost));
			Assert.True(game.Process(game.Player1.Options().OfType<ChooseTask>().First()));
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.Equal(cost, card.Cost));
			Assert.True(game.Process(game.Player1.Options().OfType<ChooseTask>().First()));

			Spell potion = Assert.IsType<Spell>(Assert.Single(game.Player1.HandZone));
			Assert.Equal(cost, potion.Cost);
			Assert.Null(game.Player1.Choice);
		}

		private static void NextOwnerTurn(Game game)
		{
			EndTurn(game);
			EndTurn(game);
		}

		private static void EndTurn(Game game) => Assert.True(game.Process(
			game.CurrentPlayer.Options().Single(option => option.PlayerTaskType == PlayerTaskType.END_TURN)));
	}
}
