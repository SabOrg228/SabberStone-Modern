// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class DarkmoonRacesTest
	{
		[Fact]
		public void RallyResurrectsOneOriginalOneTwoAndThreeCostMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			var dead = new[] { "CS2_171", "CS2_172", "CS2_124", "CS2_182" }
				.Select(id => CardPlayTestHelper.Board(game.Player1, id)).ToArray();
			foreach (Minion minion in dead)
				FixtureGameBuilder.Kill(game, minion);

			CardPlayTestHelper.PlayFromHand(game, "YOP_009");

			Assert.Equal(new[] { 1, 2, 3 }, game.Player1.BoardZone.Select(m => m.Card.Cost).OrderBy(cost => cost));
			Assert.All(dead, minion => Assert.Same(game.Player1.GraveyardZone, minion.Zone));
			Assert.Equal(new[] { "CS2_124", "CS2_171", "CS2_172" },
				game.Player1.BoardZone.Select(m => m.Card.Id).OrderBy(id => id));
		}

		[Fact]
		public void SpikedWheelHasAttackOnlyWhileTheHeroKeepsArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			Weapon wheel = Assert.IsType<Weapon>(CardPlayTestHelper.PlayFromHand(game, "YOP_013"));
			Assert.Equal(0, wheel.AttackDamage);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(2, game.Player1.Hero.Armor);
			Assert.Equal(3, wheel.AttackDamage);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(3, game.Player2.Hero.Damage);
			Assert.Equal(1, wheel.Durability);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
			Assert.Equal(0, game.Player1.Hero.Armor);
			Assert.Equal(0, wheel.AttackDamage);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void IroncladChecksItsHerosArmorAtBattlecry(bool armored)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			if (armored)
				CardPlayTestHelper.UseHeroPower(game);

			Minion minion = FixtureGameBuilder.PlayMinion(game, "YOP_014");

			Assert.Equal(armored ? 4 : 2, minion.AttackDamage);
			Assert.Equal(armored ? 6 : 4, minion.Health);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void SparkjoyCheatCastsTheHeldSecretAndDrawsOneCard(bool holdingSecret)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			IPlayable secret = holdingSecret ? CardPlayTestHelper.Hand(game, "BT_707") : null;
			IPlayable top = Assert.Single(CardPlayTestHelper.Deck(game.Player1, "CS2_182"));

			CardPlayTestHelper.PlayFromHand(game, "YOP_016");

			if (holdingSecret)
			{
				Assert.Same(secret, Assert.Single(game.Player1.SecretZone));
				Assert.Same(top, Assert.Single(game.Player1.HandZone));
				Assert.Empty(game.Player1.DeckZone);
			}
			else
			{
				Assert.Empty(game.Player1.SecretZone);
				Assert.Empty(game.Player1.HandZone);
				Assert.Same(top, Assert.Single(game.Player1.DeckZone));
			}
		}

		[Fact]
		public void SparkjoyCheatDoesNotDrawForAnUncastableDuplicateSecret()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			IPlayable active = CardPlayTestHelper.PlayFromHand(game, "BT_707");
			IPlayable duplicate = CardPlayTestHelper.Hand(game, "BT_707");
			IPlayable top = Assert.Single(CardPlayTestHelper.Deck(game.Player1, "CS2_182"));

			CardPlayTestHelper.PlayFromHand(game, "YOP_016");

			Assert.Same(active, Assert.Single(game.Player1.SecretZone));
			Assert.Same(duplicate, Assert.Single(game.Player1.HandZone));
			Assert.Same(top, Assert.Single(game.Player1.DeckZone));
		}

		[Theory]
		[InlineData(0, 1)]
		[InlineData(1, 2)]
		[InlineData(2, 2)]
		public void LandslideHitsEnemyMinionsTwiceWithOwedOrLockedOverload(int overload, int damage)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			if (overload > 0)
				CardPlayTestHelper.PlayFromHand(game, "EX1_238", game.Player2.Hero);
			if (overload == 2)
				CardPlayTestHelper.PassRound(game);
			int enemyHeroDamage = game.Player2.Hero.Damage;

			CardPlayTestHelper.PlayFromHand(game, "YOP_023");

			Assert.Equal(0, friendly.Damage);
			Assert.Equal(damage, enemy.Damage);
			Assert.Equal(enemyHeroDamage, game.Player2.Hero.Damage);
		}

		[Fact]
		public void LandslideHitsTheMinionSpawnedByADeathrattleBetweenWaves()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion harvestGolem = CardPlayTestHelper.Board(game.Player2, "EX1_556");
			harvestGolem.Damage = 2;
			CardPlayTestHelper.PlayFromHand(game, "EX1_238", game.Player2.Hero);

			CardPlayTestHelper.PlayFromHand(game, "YOP_023");

			Assert.Empty(game.Player2.BoardZone);
			Assert.Same(game.Player2.GraveyardZone, harvestGolem.Zone);
			Assert.Single(game.Player2.GraveyardZone, card => card.Card.Id == "skele21");
		}

		[Fact]
		public void SaddlemasterGeneratesABeastOnlyAfterABeastIsPlayed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			FixtureGameBuilder.PlayMinion(game, "YOP_028");
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			Assert.Empty(game.Player1.HandZone);

			FixtureGameBuilder.PlayMinion(game, "CS2_171");

			IPlayable generated = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, generated.Card.Type);
			Assert.True(generated.Card.IsRace(Race.BEAST));
		}

		[Fact]
		public void ResizingPouchOffersCardsAtTheCostRemainingAfterItWasPaid()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "YOP_029");

			Assert.Equal(5, game.Player1.RemainingMana);
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card => Assert.Equal(5, card.Cost));
			Assert.True(game.Process(game.CurrentPlayer.Options()[0]));
			Assert.Equal(5, Assert.Single(game.Player1.HandZone).Cost);
		}
	}
}
