// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class BadlandsSecondTest
	{
		[Fact]
		public void AntiqueFlinger_OnlyDestroysAnEnemyAfterTwoExcavations()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable uncharged = CardPlayTestHelper.Hand(game, "WW_413");
			Assert.Null(CardPlayTestHelper.PlayOption(game, uncharged, enemy));
			CardPlayTestHelper.Play(game, uncharged);
			Assert.Contains(enemy, game.Player2.BoardZone);

			Game excavated = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Excavate(excavated.Player1, 2);
			Minion target = CardPlayTestHelper.Board(excavated.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(excavated, "WW_413", target);
			Assert.DoesNotContain(target, excavated.Player2.BoardZone);
		}

		[Fact]
		public void ShellGame_GetsOneRandomCardOfEachRarityFromOtherClasses()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);

			CardPlayTestHelper.PlayFromHand(game, "WW_416");

			IPlayable[] generated = game.Player1.HandZone.ToArray();
			Assert.Equal(3, generated.Length);
			Assert.Equal(new[] { Rarity.COMMON, Rarity.RARE, Rarity.EPIC },
				generated.Select(card => card.Card.Rarity).OrderBy(rarity => rarity).ToArray());
			Assert.All(generated, card =>
			{
				Assert.False(Cards.IsClassOrNeutral(card.Card, CardClass.ROGUE));
			});
		}

		[Fact]
		public void DrillyTheKid_ExcavatesForBattlecryQuickdrawAndDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "WW_417");
			IPlayable drilly = Generic.Draw(game.Player1);
			Assert.Same(game.Player1.HandZone, drilly.Zone);
			Assert.Equal(game.Turn, ((Playable)drilly).EnteredHandTurn);

			CardPlayTestHelper.Play(game, drilly);
			Assert.Equal(2, ExcavateMechanics.Total(game.Player1));
			FixtureGameBuilder.Kill(game, (Minion)drilly);
			Assert.Equal(3, ExcavateMechanics.Total(game.Player1));
		}

		[Fact]
		public void KingpinPud_ResurrectsOgreGangMinionsAndGivesThemWindfury()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			foreach (string id in new[]
			{
				"WW_418", "WW_419", "WW_420", "CS2_200", "VAN_CS2_200", "Core_CS2_200"
			})
				FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, id));
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_182"));
			IPlayable pudCard = CardPlayTestHelper.Hand(game, "WW_421");
			CardPlayTestHelper.PassRound(game);

			Minion pud = Assert.IsType<Minion>(pudCard);
			CardPlayTestHelper.Play(game, pudCard);

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Same(game.Player1.BoardZone, pud.Zone);
			Assert.All(game.Player1.BoardZone.Where(minion => minion != pud), minion =>
			{
				Assert.Contains(minion.Card.Id,
					new[] { "WW_418", "WW_419", "WW_420", "CS2_200", "VAN_CS2_200", "Core_CS2_200" });
				Assert.True(minion.HasWindfury);
			});
		}

		[Fact]
		public void Gattlesnake_LoadsTwoBulletsAtYourTurnEndAndFiresThemAtEnemies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion gattlesnake = (Minion)CardPlayTestHelper.PlayFromHand(game, "WW_431");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			int enemyHealthBefore = enemy.Health;
			int enemyHeroDamageBefore = game.Player2.Hero.Damage;

			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.Kill(game, gattlesnake);

			Assert.Equal(2, enemyHealthBefore - enemy.Health + game.Player2.Hero.Damage - enemyHeroDamageBefore);
			Assert.Equal(0, game.Player1.Hero.Damage);
		}

		[Fact]
		public void LinedancePartner_SummonsARandomThreeCostMinionOnlyWhenAnotherThreeCostCardIsHeld()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable heldThreeCost = CardPlayTestHelper.Hand(game, "CS2_124");
			Assert.Equal(3, heldThreeCost.Cost);
			Minion partner = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "WW_433"));
			Minion summoned = Assert.Single(game.Player1.BoardZone, minion => minion != partner);
			Assert.Equal(3, summoned.Card.Cost);

			Game noTrigger = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Hand(noTrigger, "CS2_182");
			Minion plainPartner = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(noTrigger, "WW_433"));
			Assert.Equal(new[] { plainPartner }, noTrigger.Player1.BoardZone.ToArray());
		}

		[Fact]
		public void TramConductorGerry_SummonsSixThreeThreeRushCarsAfterTwoExcavations()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Excavate(game.Player1, 2);

			Minion gerry = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "WW_437"));

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(6, game.Player1.BoardZone.Count(minion => minion.Card.Id == "WW_437t"));
			Assert.All(game.Player1.BoardZone.Where(minion => minion.Card.Id == "WW_437t"), car =>
			{
				Assert.Equal(3, car.AttackDamage);
				Assert.Equal(3, car.Health);
				Assert.True(car.IsRush);
			});
			Assert.Contains(gerry, game.Player1.BoardZone);
		}

		[Fact]
		public void TenGallonHat_DrawsABuriedMinionBuffsItAndGivesItAnotherHatWhenItDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "WW_811");

			Minion minion = Assert.Single(game.Player1.HandZone.OfType<Minion>());
			Assert.Equal("CS2_182", minion.Card.Id);
			Assert.Equal(5, minion.AttackDamage);
			Assert.Equal(6, minion.Health);
			Assert.Single(game.Player1.DeckZone, card => card.Card.Id == "CS2_029");
			CardPlayTestHelper.Play(game, minion);
			Assert.Equal(5, minion.AttackDamage);
			Assert.Equal(6, minion.Health);
			FixtureGameBuilder.Kill(game, minion);
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "WW_811");
		}

		[Fact]
		public void TenGallonHat_DeathrattleEnchantmentOnASpellDoesNotThrow()
		{
			// A draw replacement can turn the drawn minion into a spell (Bananas); the hat's
			// Deathrattle must be skipped instead of failing the game.
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			IPlayable hat = CardPlayTestHelper.Hand(game, "WW_811");
			IPlayable bananas = CardPlayTestHelper.Hand(game, "EX1_014t");

			Generic.AddEnchantmentBlock(game, Cards.FromId("WW_811e"), hat, bananas);

			Assert.False(bananas.HasDeathrattle);
		}

		[Fact]
		public void Spurfang_SummonsATwoCostBeastForItsBattlecryAndDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion spurfang = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "WW_814"));
			Minion battlecryBeast = Assert.Single(game.Player1.BoardZone, minion => minion != spurfang);
			Assert.True(battlecryBeast.Card.IsRace(Race.BEAST));
			Assert.Equal(2, battlecryBeast.Card.Cost);

			FixtureGameBuilder.Kill(game, spurfang);

			Minion deathrattleBeast = Assert.Single(game.Player1.BoardZone, minion => minion != battlecryBeast);
			Assert.True(deathrattleBeast.Card.IsRace(Race.BEAST));
			Assert.Equal(2, deathrattleBeast.Card.Cost);
		}

		[Fact]
		public void EscapedManasaber_GainsOneTemporaryManaCrystalWhenItAttacks()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion manasaber = CardPlayTestHelper.Board(game.Player1, "YOD_006");
			int manaBefore = game.Player1.RemainingMana;

			CardPlayTestHelper.Attack(game, manasaber, game.Player2.Hero);

			Assert.Equal(manaBefore + 1, game.Player1.RemainingMana);
			Assert.Equal(10, game.Player1.BaseMana);
			Assert.Equal(1, game.Player1.TemporaryMana);
		}

		[Fact]
		public void AeonReaver_DealsDamageEqualToTheTargetMinionsAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "YOD_014", target);

			Assert.Equal(4, target.Damage);
			Assert.Contains(target, game.Player2.BoardZone);
		}

		[Fact]
		public void ShadowSculptor_ComboDrawsOneCardForEachEarlierPlay()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(1, game.Player1.NumCardsPlayedThisTurn);

			CardPlayTestHelper.PlayFromHand(game, "YOD_017");

			Assert.Equal(2, game.Player1.NumCardsPlayedThisTurn);
			Assert.Equal(1, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void Waxmancy_DiscoversABattlecryMinionAndReducesItsCostByTwo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);

			CardPlayTestHelper.PlayFromHand(game, "YOD_018");

			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.NotEmpty(offers);
			Assert.All(offers, card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.Equal(1, card[GameTag.BATTLECRY]);
			});
			Card pickedCard = offers[0];
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Same(pickedCard, picked.Card);
			Assert.Equal(System.Math.Max(0, pickedCard.Cost - 2), picked.Cost);
		}

		private static void Excavate(Controller controller, int times)
		{
			IPlayable source = CardPlayTestHelper.Hand(controller.Game, "WW_001", controller);
			for (int i = 0; i < times; i++)
				ExcavateMechanics.Excavate(controller, source);
		}
	}
}
