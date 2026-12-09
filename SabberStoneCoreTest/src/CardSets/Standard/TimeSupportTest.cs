// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TimeSupportTest
	{
		[Fact]
		public void ClockworkRager_GainsOneHealthForEachOwnTurnTaken()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion first = FixtureGameBuilder.PlayMinion(game, "TIME_048");
			Assert.Equal(2, first.Health);
			CardPlayTestHelper.PassRound(game);
			Minion second = FixtureGameBuilder.PlayMinion(game, "TIME_048");
			Assert.Equal(3, second.Health);
		}

		[Fact]
		public void PastConflux_AdvancesAcrossThreeActivations()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Location past = LocationAndEnchantFixture.PlayLocation(game, "TIME_436");
			LocationAndEnchantFixture.Activate(game, past);
			Location present = Assert.IsType<Location>(game.IdEntityDic[past.Id]);
			Assert.Equal("TIME_436t1", present.Card.Id);
			Assert.Equal(2, present.Durability);
			Minion first = Assert.Single(game.Player1.BoardZone, card => card.Card.Type == CardType.MINION);
			Assert.True(first.IsRace(Race.DRAGON));
			Assert.InRange(first.Card.Cost, 5, int.MaxValue);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			LocationAndEnchantFixture.Activate(game, present);
			foreach (Card option in CardPlayTestHelper.ChoiceCards(game))
			{
				Assert.True(option.IsRace(Race.DRAGON));
				Assert.InRange(option.Cost, 5, int.MaxValue);
			}
			IPlayable second = CardPlayTestHelper.Pick(game);
			Assert.Same(game.Player1.BoardZone, second.Zone);
			Location future = Assert.IsType<Location>(game.IdEntityDic[past.Id]);
			Assert.Equal("TIME_436t2", future.Card.Id);
			Assert.Equal(1, future.Durability);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			LocationAndEnchantFixture.Activate(game, future);
			IPlayable third = CardPlayTestHelper.Pick(game);
			Assert.Same(game.Player1.BoardZone, third.Zone);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == third.Card.Id);
		}

		[Fact]
		public void EternalHold_OffersLargeDemonsAndDiscountsOnlyTheNextMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029");
			Location hold = LocationAndEnchantFixture.PlayLocation(game, "TIME_446");
			IPlayable bystander = CardPlayTestHelper.Hand(game, "CS2_182");
			LocationAndEnchantFixture.Activate(game, hold);
			Card[] offers = CardPlayTestHelper.ChoiceCards(game).ToArray();
			Assert.Equal(3, offers.Length);
			Assert.All(offers, option =>
			{
				Assert.True(option.IsRace(Race.DEMON));
				Assert.InRange(option.Cost, 5, int.MaxValue);
			});
			IPlayable chosen = CardPlayTestHelper.Pick(game);
			Assert.Equal(1, chosen.Cost);
			Assert.Equal(1, bystander.Cost);
			CardPlayTestHelper.Play(game, bystander);
			Assert.Equal(chosen.Card.Cost, chosen.Cost);
		}

		[Fact]
		public void AlternateReality_ReplacesHandAndDeckWithDiscountedChooseOneCards()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_182", "CS2_024");
			CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "TIME_707");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.All(game.Player1.HandZone.Concat(game.Player1.DeckZone).ToArray(), card =>
			{
				Assert.True(card.ChooseOne);
				Assert.Equal(System.Math.Max(0, card.Card.Cost - 1), card.Cost);
			});
		}

		[Fact]
		public void TemporalConstruct_DrawsExactlyItsExcessDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "TIME_858", target);
			Assert.Equal(5, target.Damage);
			Assert.Same(game.Player2.GraveyardZone, target.Zone);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void MisplacedPyromancer_DealsTwoOnlyToEnemyMinionsWhenDrawingShatter()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "TIME_101");
			CardPlayTestHelper.Hand(game, "CS2_172");
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CATA_479");
			CardPlayTestHelper.PassRound(game);
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CATA_479t");
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CATA_479t2");
			Assert.Equal(2, enemy.Damage);
			Assert.Equal(0, friendly.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Eternus_OffersOnlyMinionsAtOrBelowHisHealthThenTakesControl()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion equal = CardPlayTestHelper.Board(game.Player2, "CS2_172");
			Minion larger = CardPlayTestHelper.Board(game.Player2, "EX1_563");
			IPlayable eternus = CardPlayTestHelper.Hand(game, "TIME_435");
			Assert.Contains(game.Player1.Options(), task => task.Source == eternus && task.Target == equal);
			Assert.DoesNotContain(game.Player1.Options(), task => task.Source == eternus && task.Target == larger);
			CardPlayTestHelper.Play(game, eternus, equal);
			Assert.Same(game.Player1.BoardZone, equal.Zone);
			Assert.Same(game.Player2.BoardZone, larger.Zone);
		}

		[Fact]
		public void Talanji_ProvidesBothFabledCardsAndGrantsTheChosenBoonToDrawnBwonsamdi()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Assert.Equal(new[] { "TIME_619t", "TIME_619t2" },
				DeckRules.Bundle(Cards.FromId("TIME_619")).Select(card => card.Id));
			var deck = CardPlayTestHelper.Deck(game.Player1, "TIME_619t", "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "TIME_619");
			Assert.Equal(new[] { "TIME_619t3", "TIME_619t4", "TIME_619t5" },
				CardPlayTestHelper.ChoiceCards(game).Select(card => card.Id));
			CardPlayTestHelper.Pick(game);
			var bwonsamdi = Assert.IsType<Minion>(deck[0]);
			Assert.Same(game.Player1.HandZone, bwonsamdi.Zone);
			Assert.True(bwonsamdi.HasTaunt);
			CardPlayTestHelper.Play(game, bwonsamdi);
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.Kill(game, bwonsamdi);
			Minion successor = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id != "TIME_619");
			Assert.Equal(6, successor.Card.Cost);
			Assert.True(successor.HasTaunt);

			FixtureGameBuilder.PlayMinion(game, "TIME_619");
			var revived = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "TIME_619t");
			Assert.True(revived.HasTaunt);
			Assert.False(revived.HasLifeSteal);
			CardPlayTestHelper.Pick(game, 1);
			Assert.True(revived.HasLifeSteal);
			FixtureGameBuilder.Kill(game, revived);
			var secondSuccessor = Assert.Single(game.Player1.BoardZone, minion => minion.Id > revived.Id);
			Assert.Equal(8, secondSuccessor.Card.Cost);
			Assert.True(secondSuccessor.HasTaunt);
			Assert.True(secondSuccessor.HasLifeSteal);
		}
	}
}
