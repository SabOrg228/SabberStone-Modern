// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class GolemTest
	{
		private static IPlayable Pick(Game game, string id)
		{
			var choices = game.Player1.Choice.Choices;
			int selected = Assert.Single(choices, entityId => game.IdEntityDic[entityId].Card.Id == id);
			return CardPlayTestHelper.Pick(game, choices.IndexOf(selected));
		}

		private static (Game, IPlayable) Build(string size, string first = null, string second = null)
		{
			for (int seed = 0; seed < 100; seed++)
			{
				Game game = FixtureGameBuilder.NewGame(seed: seed);
				CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_120", "CS2_120", "CS2_120", "CS2_120");
				FixtureGameBuilder.PlayMinion(game, "BAR_079");
				Assert.Equal(new[] { "BAR_079_m1", "BAR_079_m2", "BAR_079_m3" },
					CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).ToArray());
				Pick(game, size);
				Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).Distinct().Count());
				if (first != null && !CardPlayTestHelper.ChoiceCards(game).Any(c => c.Id == first))
					continue;
				if (first == null)
					CardPlayTestHelper.Pick(game);
				else
					Pick(game, first);
				Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).Distinct().Count());
				if (second != null && !CardPlayTestHelper.ChoiceCards(game).Any(c => c.Id == second))
					continue;
				if (second == null)
					CardPlayTestHelper.Pick(game);
				else
					Pick(game, second);
				Assert.Null(game.Player1.Choice);
				return (game, Assert.Single(game.Player1.HandZone));
			}
			throw new InvalidOperationException("The requested golem ingredients were not offered.");
		}

		[Fact]
		public void Kazakus_DoesNotOfferAGolemWithAFourCostCardInDeck()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "BAR_079");
			Assert.Null(game.Player1.Choice);
			Assert.Empty(game.Player1.HandZone);
		}

		[Theory]
		[InlineData("BAR_079_m1", "BAR_079t10", 1, 1)]
		[InlineData("BAR_079_m2", "BAR_079t10b", 5, 2)]
		[InlineData("BAR_079_m3", "BAR_079t10c", 10, 4)]
		public void Kazakus_WildvineBoostsOtherMinionsByTheChosenSize(string size, string wildvine, int cost, int buff)
		{
			var (game, golem) = Build(size, "BAR_079t5", wildvine);
			Minion kazakus = Assert.Single(game.Player1.BoardZone);
			Minion opponent = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			CardPlayTestHelper.PassRound(game);

			Assert.Equal(cost, golem.Cost);
			CardPlayTestHelper.Play(game, golem);

			var minion = Assert.IsType<Minion>(golem);
			Assert.Equal((cost, cost, true), (minion.AttackDamage, minion.Health, minion.HasTaunt));
			Assert.Equal((3 + buff, 3 + buff), (kazakus.AttackDamage, kazakus.Health));
			Assert.Equal((2, 3), (opponent.AttackDamage, opponent.Health));
		}

		[Theory]
		[InlineData("BAR_079_m2", "BAR_079t13b", 2)]
		[InlineData("BAR_079_m3", "BAR_079t13c", 4)]
		public void Kazakus_FirebloomDamagesEachChosenMinionOnce(string size, string firebloom, int hits)
		{
			var (game, golem) = Build(size, second: firebloom);
			for (int i = 0; i < 4; i++)
				CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.Play(game, golem);

			Assert.Equal(hits, game.Player2.BoardZone.Count(m => m.Damage == 3));
			Assert.All(game.Player2.BoardZone, m => Assert.Contains(m.Damage, new[] { 0, 3 }));
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Kazakus_GromsbloodSummonsACopyWithTheSameKeyword()
		{
			var (game, golem) = Build("BAR_079_m1", "BAR_079t6", "BAR_079t11");
			CardPlayTestHelper.Play(game, golem);
			var golems = game.Player1.BoardZone.Where(m => m.Card.Id == golem.Card.Id).ToArray();
			Assert.Equal(2, golems.Length);
			Assert.All(golems, m => Assert.Equal((1, 1, true), (m.AttackDamage, m.Health, m.HasDivineShield)));
		}

		[Fact]
		public void Kazakus_MageroyalRaisesSpellDamage()
		{
			var (game, golem) = Build("BAR_079_m2", second: "BAR_079t14b");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, golem);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(5, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Kazakus_IcecapFreezesAllEnemyMinionsAtSuperiorSize()
		{
			var (game, golem) = Build("BAR_079_m3", second: "BAR_079t12c");
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, golem);
			Assert.True(first.IsFrozen);
			Assert.True(second.IsFrozen);
			Assert.False(game.Player2.Hero.IsFrozen);
		}

		[Fact]
		public void Kazakus_KingsbloodDrawsFourCardsAtSuperiorSize()
		{
			var (game, golem) = Build("BAR_079_m3", second: "BAR_079t15c");
			CardPlayTestHelper.PassRound(game);
			int cardsBefore = game.Player1.DeckZone.Count;
			CardPlayTestHelper.Play(game, golem);
			Assert.Equal(4, cardsBefore - game.Player1.DeckZone.Count);
			Assert.Equal(5, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Kazakus_CloneOfPendingChoicesKeepsItsOwnGolemSizeAndEffect()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_120");
			FixtureGameBuilder.PlayMinion(game, "BAR_079");
			Game copy = game.Clone(resetRandomSeed: false);
			Pick(copy, "BAR_079_m2");
			CardPlayTestHelper.Pick(copy);
			CardPlayTestHelper.Pick(copy);
			Pick(game, "BAR_079_m1");
			CardPlayTestHelper.Pick(game);
			CardPlayTestHelper.Pick(game);
			Assert.Equal(1, Assert.Single(game.Player1.HandZone).Cost);
			Assert.Equal(5, Assert.Single(copy.Player1.HandZone).Cost);
		}

		[Fact]
		public void Kazakus_RepeatedBattlecryCompletesEachGolemBeforeTheNextSizeChoice()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_120");
			FixtureGameBuilder.PlayMinion(game, "LOE_077");
			FixtureGameBuilder.PlayMinion(game, "BAR_079");

			Pick(game, "BAR_079_m1");
			CardPlayTestHelper.Pick(game);
			CardPlayTestHelper.Pick(game);
			Assert.Equal(1, Assert.Single(game.Player1.HandZone).Cost);
			Pick(game, "BAR_079_m3");
			CardPlayTestHelper.Pick(game);
			CardPlayTestHelper.Pick(game);

			Assert.Null(game.Player1.Choice);
			Assert.Equal(new[] { 1, 10 }, game.Player1.HandZone.Select(p => p.Cost).ToArray());
		}
	}
}
