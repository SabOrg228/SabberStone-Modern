// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>hand, deck and location cards.</summary>
	public class HandDeckTest
	{
		private static void Kill(Game game, Minion minion)
		{
			minion.Destroy();
			game.DeathProcessingAndAuraUpdate();
		}

		[Fact]
		public void AncientAugur_OwnerChoosesOneOfThreeEnemyCardsAndItIsDiscarded()
		{
			// recorded games (17 games): the owner gets a GENERAL choice of min(3, enemy hand) cards.
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			foreach (string id in new[] { BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Frostbolt })
				CardPlayTestHelper.Hand(game, id, game.Player2);
			Minion augur = FixtureGameBuilder.PlayMinion(game, "JAIL_303");
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(3, game.Player1.Choice.Choices.Count);
			Assert.All(game.Player1.Choice.Choices,
				id => Assert.Same(game.Player2.HandZone, ((IPlayable)game.IdEntityDic[id]).Zone));
			IPlayable chosen = CardPlayTestHelper.Pick(game, 2);
			Assert.Equal(5, game.Player2.HandZone.Count);
			Kill(game, augur);
			Assert.Equal(4, game.Player2.HandZone.Count);
			Assert.DoesNotContain(chosen, game.Player2.HandZone);
		}

		[Fact]
		public void AncientAugur_WithTwoEnemyCardsOffersBoth()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc, game.Player2);
			FixtureGameBuilder.PlayMinion(game, "JAIL_303");
			Assert.Equal(2, game.Player1.Choice.Choices.Count);
		}

		[Fact]
		public void ScarletRecruiter_SummonsTwoCheapMinionsWithRush()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_516");
			Minion[] summoned = game.Player1.BoardZone.Where(m => m.Card.Id != "JAIL_516").ToArray();
			Assert.Equal(2, summoned.Length);
			Assert.All(summoned, m => Assert.True(m[GameTag.RUSH] > 0));
		}

		[Fact]
		public void Karov_Deathrattle_GivesThreeOneOneLegendaries()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion karov = CardPlayTestHelper.Board(game.Player1, "JAIL_448");
			FixtureGameBuilder.Kill(game, karov);
			IPlayable[] legendaries = game.Player1.HandZone.Where(p => p.Card.Rarity == Rarity.LEGENDARY).ToArray();
			Assert.Equal(3, legendaries.Length);
			Assert.All(legendaries, p =>
			{
				Assert.Equal(1, p.Cost);
				var m = (Minion)p;
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
			});
		}

		[Fact]
		public void AlarmOMatic_StartOfTurn_SwapsWithAnOpponentHandMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.ClearDeck(game.Player2);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			FixtureGameBuilder.PlayMinion(game, "JAIL_502");
			CardPlayTestHelper.PassRound(game);
			Assert.True(game.Player2.HandZone.Any(p => p.Card.Id == "JAIL_502"),
				"hand=" + string.Join(",", game.Player2.HandZone.Select(p => p.Card.Id)) +
				" board=" + string.Join(",", game.Player1.BoardZone.Select(m => m.Card.Id)));
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == BoardAndWeaponFixture.Yeti);
		}

		[Fact]
		public void FranticForger_GivesATemporaryPlayableSpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "JAIL_986");
			IPlayable card = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, card.Card.Type);
			Assert.True(card[GameTag.TEMPORARY] > 0);
			Assert.True(card.Cost <= 10);
		}

		[Fact]
		public void Togwaggle_ShufflesBothHandsTogether()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Raptor, game.Player2);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Deckhand, game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_852");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player2.HandZone.Count);
		}

		[Fact]
		public void Togwaggle_ShufflesBothHandsWithHowdyfinOnBoard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			string[] ids = { BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, "CS2_231", BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Deckhand };
			foreach (string id in ids.Take(3))
				CardPlayTestHelper.Hand(game, id);
			foreach (string id in ids.Skip(3))
				CardPlayTestHelper.Hand(game, id, game.Player2);
			FixtureGameBuilder.PlayMinion(game, "WW_333");

			FixtureGameBuilder.PlayMinion(game, "JAIL_852");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player2.HandZone.Count);
			Assert.Equal(ids.OrderBy(id => id),
				game.Player1.HandZone.Concat(game.Player2.HandZone).Select(entity => entity.Card.Id).OrderBy(id => id));
		}

		[Fact]
		public void Togwaggle_HandEntryTriggerRefillingAFullHandBurnsTheSurplus()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			for (int i = 0; i < game.Player2.HandZone.MaxSize; i++)
				CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Raptor, game.Player2);
			FixtureGameBuilder.PlayMinion(game, "BE_997");

			CardPlayTestHelper.PlayFromHand(game, "JAIL_852");

			Assert.Equal(game.Player2.HandZone.MaxSize, game.Player2.HandZone.Count);
			Assert.True(game.Player1.HandZone.Count <= game.Player1.HandZone.MaxSize);
			Assert.NotEmpty(game.Player2.GraveyardZone);
		}

		[Fact]
		public void NoxiousBribe_GivesACombinedChooseOneAndAPlainCopyToTheOpponent()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_861");
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.True(picked[GameTag.CHOOSE_BOTH] > 0);
			IPlayable copy = game.Player2.HandZone.FirstOrDefault(p => p.Card.Id == picked.Card.Id);
			Assert.NotNull(copy);
			Assert.Equal(0, copy[GameTag.CHOOSE_BOTH]);
		}

		[Fact]
		public void ZuramatsPrison_DiscardsACardAndSummonsTheTaunt()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			Location prison = LocationAndEnchantFixture.PlayLocation(game, "JAIL_887");
			LocationAndEnchantFixture.Activate(game, prison);
			CardPlayTestHelper.Pick(game);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "JAIL_887t3");
			Assert.Equal(0, game.Player1.HandZone.Count);
		}

		[Fact]
		public void JadeGuardians_CostsLessForEachTwoManaCardPlayed()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_474");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.Equal(6, p.Cost));
		}

		[Fact]
		public void Hellraiser_EmptyDeck_GainsFourFour()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion hellraiser = FixtureGameBuilder.PlayMinion(game, "JAIL_734");
			Assert.Equal(6, hellraiser.AttackDamage);
			Assert.Equal(6, hellraiser.Health);
		}

		[Fact]
		public void InspectorMurlocHolmes_OwnerInvestigatesOneOfFourEnemyCards()
		{
			// recorded games (2 games, enemy hand 6 and 7): the owner chooses among 4 enemy hand cards.
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			foreach (string id in new[] { BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Fireball })
				CardPlayTestHelper.Hand(game, id, game.Player2);
			FixtureGameBuilder.PlayMinion(game, "JAIL_851");
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(4, game.Player1.Choice.Choices.Count);
			Assert.All(game.Player1.Choice.Choices,
				id => Assert.Same(game.Player2.HandZone, ((IPlayable)game.IdEntityDic[id]).Zone));
		}

		[Fact]
		public void InspectorMurlocHolmes_ChosenSuspectPlayedNextTurnGivesThreeCoins()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Moonfire, game.Player2);
			FixtureGameBuilder.PlayMinion(game, "JAIL_851");
			int moonfireIndex = CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(card => card.Id == BoardAndWeaponFixture.Moonfire);
			Assert.True(moonfireIndex >= 0);
			CardPlayTestHelper.Pick(game, moonfireIndex);
			CardPlayTestHelper.EndTurn(game);
			IPlayable moonfire = game.Player2.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.Moonfire);
			CardPlayTestHelper.Play(game, moonfire, game.Player1.Hero);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Coin));
		}

		[Fact]
		public void InspectorMurlocHolmes_OtherCardPlayedGivesNoCoins()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Moonfire, game.Player2);
			FixtureGameBuilder.PlayMinion(game, "JAIL_851");
			int yetiIndex = CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(card => card.Id == BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Pick(game, yetiIndex);
			CardPlayTestHelper.EndTurn(game);
			IPlayable moonfire = game.Player2.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.Moonfire);
			CardPlayTestHelper.Play(game, moonfire, game.Player1.Hero);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Coin));
		}
	}
}






