// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class PerilsBoardTest
	{
		[Fact]
		public void LineCook_CopiesItselfWhenActuallyDrawn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable original = Assert.Single(CardPlayTestHelper.Deck(game.Player1, "VAC_337"));
			FixtureGameBuilder.PlayMinion(game, "EX1_015");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Contains(original, game.Player1.HandZone);
			Assert.All(game.Player1.HandZone, card => Assert.Equal("VAC_337", card.Card.Id));
		}

		[Fact]
		public void Muensterosity_SummonsAnElementalWithCurrentStatsAtEndOfTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(game, "VAC_339");
			CardPlayTestHelper.PlayFromHand(game, "CFM_614");
			CardPlayTestHelper.EndTurn(game);
			Minion cheese = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "VAC_339t");
			Assert.Equal(7, cheese.AttackDamage);
			Assert.Equal(10, cheese.Health);
		}

		[Fact]
		public void UndercookedCalamari_OnlyTargetsEnemiesAtOrBelowItsAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			IPlayable calamari = CardPlayTestHelper.Hand(game, "VAC_341");
			Minion small = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			Minion large = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_179");
			Assert.Null(CardPlayTestHelper.PlayOption(game, calamari, large));
			Assert.Null(CardPlayTestHelper.PlayOption(game, calamari, friendly));
			CardPlayTestHelper.Play(game, calamari, small);
			Assert.Same(game.Player2.GraveyardZone, small.Zone);
			Assert.Same(large, Assert.Single(game.Player2.BoardZone));
		}

		[Fact]
		public void UndercookedCalamari_UsesItsBuffedAttackFromHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			IPlayable calamari = CardPlayTestHelper.Hand(game, "VAC_341");
			Minion defender = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Assert.Null(CardPlayTestHelper.PlayOption(game, calamari, defender));
			CardPlayTestHelper.PlayFromHand(game, "CFM_305");
			CardPlayTestHelper.Play(game, calamari, defender);
			Assert.Same(game.Player2.GraveyardZone, defender.Zone);
		}

		[Fact]
		public void Raylla_SummonsATwoCostMinionWithDivineShieldAfterSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "VAC_424");
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Minion summoned = Assert.Single(game.Player1.BoardZone,
				m => m.Card.Id != "VAC_424" && m.Card.Id != "CS2_231");
			Assert.Equal(2, summoned.Card.Cost);
			Assert.Equal(1, summoned[GameTag.DIVINE_SHIELD]);
		}

		[Fact]
		public void SnowShredder_CostRespondsToFrozenEnemyHero()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable shredder = CardPlayTestHelper.Hand(game, "VAC_429");
			Assert.Equal(4, shredder.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(1, shredder.Cost);
			CardPlayTestHelper.Play(game, shredder);
			Assert.Equal(3, game.Player1.UsedMana);
		}

		[Fact]
		public void TravelAgent_OffersOnlyLocationsAndAddsTheChosenOne()
		{
			Game game = FixtureGameBuilder.NewGame();
			FixtureGameBuilder.PlayMinion(game, "VAC_438");
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(3, game.Player1.Choice.Choices.Count);
			Assert.All(game.Player1.Choice.Choices, id => Assert.IsType<Location>(game.IdEntityDic[id]));
			IPlayable chosen = game.IdEntityDic[game.Player1.Choice.Choices[0]];
			Assert.True(game.Process(game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.CHOOSE)));
			Assert.Same(chosen, Assert.Single(game.Player1.HandZone));
		}

		[Fact]
		public void CruiseCaptainLora_SummonsTwoLocations()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "VAC_506");
			Assert.Equal(2, game.Player1.BoardZone.OfType<Location>().Count());
		}

		[Fact]
		public void Char_BuffsTheHandMinionByExactExcessDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			var held = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "VAC_526", target);
			Assert.Same(game.Player2.GraveyardZone, target.Zone);
			Assert.Equal(6, held.AttackDamage);
			Assert.Equal(7, held.Health);
		}

		[Fact]
		public void DraconicDelicacy_TakesOnlyOneDamageFromEachAttack()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion dragon = FixtureGameBuilder.PlayMinion(game, "VAC_527");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Attack(game, dragon, enemy);
			Assert.Equal(1, dragon.Damage);
			Assert.Same(game.Player2.GraveyardZone, enemy.Zone);
		}

		[Fact]
		public void ScrapbookingStudent_CopiesTheFriendlyLocation()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			var location = (Location)CardPlayTestHelper.PlayFromHand(game, "VAC_929");
			CardPlayTestHelper.PlayFromHand(game, "VAC_529", location);
			Location copy = Assert.Single(game.Player1.BoardZone.OfType<Location>(), item => item != location);
			Assert.Equal(location.Card.Id, copy.Card.Id);
			Assert.Equal(location.Durability, copy.Durability);
		}

		[Fact]
		public void FoodFight_OnlySummonsFromCastersDeckWhenTheEntreeDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable deckMinion = Assert.Single(CardPlayTestHelper.Deck(game.Player1, "CS2_182"));
			CardPlayTestHelper.PlayFromHand(game, "VAC_533");
			Assert.Empty(game.Player1.BoardZone);
			Minion entree = Assert.Single(game.Player2.BoardZone);
			Assert.Equal("VAC_533t", entree.Card.Id);
			CardPlayTestHelper.PlayFromHand(game, "EX1_161", entree);
			Assert.Same(deckMinion, Assert.Single(game.Player1.BoardZone));
		}

		[Fact]
		public void HydrationStation_ResurrectsThreeDifferentHighestCostTaunts()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			foreach (string id in new[] { "EX1_097", "CS2_179", "CS2_179", "CS2_121", "CS2_127", "CS2_182" })
				FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, id));
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "VAC_948");
			Assert.Equal(new[] { "CS2_127", "CS2_179", "EX1_097" },
				game.Player1.BoardZone.Select(m => m.Card.Id).OrderBy(id => id).ToArray());
		}

		[Fact]
		public void BoulderingBuddy_OnlyDiscountsAtTenCrystals()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			game.Player1.BaseMana = 9;
			IPlayable buddy = CardPlayTestHelper.Hand(game, "VAC_950");
			Assert.Equal(7, buddy.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(10, game.Player1.BaseMana);
			Assert.Equal(1, buddy.Cost);
			CardPlayTestHelper.Play(game, buddy);
			Assert.Equal(1, game.Player1.UsedMana);
		}

		[Fact]
		public void CabaretHeadliner_DiscountsOneSpellPerPresentSchool()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			IPlayable fire = CardPlayTestHelper.Hand(game, "CS2_029");
			IPlayable fire2 = CardPlayTestHelper.Hand(game, "CS2_029");
			IPlayable frost = CardPlayTestHelper.Hand(game, "CS2_024");
			IPlayable coin = CardPlayTestHelper.Hand(game, "GAME_005");
			FixtureGameBuilder.PlayMinion(game, "VAC_954");
			Assert.Equal(new[] { 2, 4 }, new[] { fire.Cost, fire2.Cost }.OrderBy(cost => cost).ToArray());
			Assert.Equal(0, frost.Cost);
			Assert.Equal(0, coin.Cost);
		}
	}
}
