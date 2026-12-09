// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class PerilsMechanicsTest
	{
		[Fact]
		public void Incindius_ShufflesFiveEruptionsAndUpgradesTheirCastOnDrawDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.ClearDeck(game.Player1);
			FixtureGameBuilder.PlayMinion(game, "VAC_321");
			Assert.Equal(5, game.Player1.DeckZone.Count);
			Assert.All(game.Player1.DeckZone, card => Assert.Equal("VAC_321t", card.Card.Id));
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(10, game.Player2.Hero.Damage);
			Assert.Empty(game.Player1.DeckZone);
			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == "VAC_321t");
		}

		[Fact]
		public void MatchingOutfits_TransformsThenCopiesTheResultToTheCastersBoard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "VAC_324", target);
			Minion transformed = Assert.Single(game.Player2.BoardZone);
			Minion copy = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(5, transformed.Card.Cost);
			Assert.Equal(transformed.Card.Id, copy.Card.Id);
			Assert.NotSame(transformed, copy);
		}

		[Fact]
		public void FuriousFowls_TwoBirdsAttackWithoutTakingRetaliation()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "VAC_410", enemy);
			Assert.Same(game.Player2.GraveyardZone, enemy.Zone);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, bird =>
			{
				Assert.Equal("VAC_410t", bird.Card.Id);
				Assert.Equal(1, bird.NumAttacksThisTurn);
				Assert.Equal(0, bird.Damage);
				Assert.False(bird.IsImmune);
			});
		}

		[Fact]
		public void SaunaRegular_CountsDamageEventsDuringOwnersTurnsAndCountsArmorHits()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			IPlayable regular = CardPlayTestHelper.Hand(game, "VAC_418");
			Assert.Equal(5, regular.Cost);
			game.Player1.Hero.Armor = 5;
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
			Assert.Equal(2, game.Player1.Hero.Armor);
			Assert.Equal(4, regular.Cost);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(4, game.Player1.UsedMana);
			Assert.Equal(3, regular.Cost);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.UseHeroPower(game, game.Player1.Hero);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, regular.Cost);
		}

		[Fact]
		public void LocationActivation_DiscountsSeasideGiantAndGivesHousekeeperArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			IPlayable giant = CardPlayTestHelper.Hand(game, "VAC_439");
			FixtureGameBuilder.PlayMinion(game, "VAC_956");
			var location = (Location)CardPlayTestHelper.PlayFromHand(game, "VAC_929");
			Assert.Equal(10, giant.Cost);
			Assert.Equal(0, game.Player1.Hero.Armor);
			Activate(game, location);
			Assert.Equal(8, giant.Cost);
			Assert.Equal(3, game.Player1.Hero.Armor);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(8, giant.Cost);
		}

		[Fact]
		public void Carress_TransformsOnlyAfterTwoDistinctSchoolsWhileHeld()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			IPlayable carress = CardPlayTestHelper.Hand(game, "VAC_449");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Assert.Equal("VAC_449", game.IdEntityDic[carress.Id].Card.Id);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal("VAC_449", game.IdEntityDic[carress.Id].Card.Id);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			IPlayable transformed = game.IdEntityDic[carress.Id];
			Assert.Equal("VAC_449t6", transformed.Card.Id);
			CardPlayTestHelper.Play(game, transformed);
			Assert.Equal(18, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Lifeguard_GivesLifestealToOnlyTheNextSpellCast()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			game.Player1.Hero.Damage = 10;
			FixtureGameBuilder.PlayMinion(game, "VAC_919");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(7, game.Player1.Hero.Damage);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(7, game.Player1.Hero.Damage);
			Assert.Equal(6, game.Player2.Hero.Damage);
		}

		[Fact]
		public void SancAzel_BecomesALocationAfterAttackingThenReturnsToMinionForm()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion sancAzel = FixtureGameBuilder.PlayMinion(game, "VAC_923");
			CardPlayTestHelper.Attack(game, sancAzel, enemy);
			var location = Assert.IsType<Location>(game.IdEntityDic[sancAzel.Id]);
			Assert.Equal("VAC_923t", location.Card.Id);
			Assert.Equal(4, location.Durability);
			Activate(game, location, ally);
			var returned = Assert.IsType<Minion>(game.IdEntityDic[sancAzel.Id]);
			Assert.Equal("VAC_923", returned.Card.Id);
			Assert.Equal(3, returned.Health);
			Assert.Equal(7, ally.AttackDamage);
			Assert.True(ally.IsRush);

			Minion secondEnemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.Attack(game, returned, secondEnemy);
			var closed = Assert.IsType<Location>(game.IdEntityDic[sancAzel.Id]);
			Assert.Equal(2, closed.Durability);
			Assert.False(closed.CanActivate);
			Assert.DoesNotContain(game.Player1.Options(), option => option is ActivateLocationTask && option.Source == closed);
			CardPlayTestHelper.PassRound(game);
			Assert.True(closed.CanActivate);
		}

		[Fact]
		public void CliffDive_GivesRushToDeckMinionsAndReturnsTheSurvivors()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "VAC_926");
			Assert.Empty(game.Player1.DeckZone);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(deck, entity => Assert.True(((Minion)entity).IsRush));
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.BoardZone);
			Assert.All(deck, entity =>
			{
				Assert.Same(game.Player1.DeckZone, entity.Zone);
				Assert.False(((Minion)entity).IsRush);
			});
		}

		[Fact]
		public void SkirtingDeath_StealsAttackOnlyUntilEndOfTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "VAC_931", enemy);
			Assert.Equal(0, enemy.AttackDamage);
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, enemy.AttackDamage);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void ClimbingHook_OnlyPreservesDurabilityWithAFiveAttackMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			var weapon = (Weapon)CardPlayTestHelper.PlayFromHand(game, "VAC_932");
			Minion large = CardPlayTestHelper.Board(game.Player1, "CS2_200");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(2, weapon.Durability);
			FixtureGameBuilder.Kill(game, large);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(1, weapon.Durability);
		}

		private static void Activate(Game game, Location location, ICharacter target = null)
		{
			var task = game.CurrentPlayer.Options().OfType<ActivateLocationTask>()
				.First(option => option.Source == location && option.Target == target);
			Assert.True(game.Process(task));
		}
	}
}
