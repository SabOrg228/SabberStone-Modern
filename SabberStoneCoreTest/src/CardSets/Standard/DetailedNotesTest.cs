// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class DetailedNotesTest
	{
		private static IPlayable Pick(Game game, int index = 0)
		{
			Controller controller = game.CurrentPlayer;
			Assert.NotNull(controller.Choice);
			int id = controller.Choice.Choices[index];
			PlayerTask task = controller.Options().OfType<ChooseTask>()
				.Single(option => option.Choices.Count == 1 && option.Choices[0] == id);
			Assert.True(game.Process(task));
			return game.IdEntityDic[id] as IPlayable;
		}

		private static void EndTurn(Game game)
		{
			PlayerTask task = game.CurrentPlayer.Options()
				.Single(option => option.PlayerTaskType == PlayerTaskType.END_TURN);
			Assert.True(game.Process(task));
		}

		private static void PassRound(Game game)
		{
			EndTurn(game);
			EndTurn(game);
		}

		[Fact]
		public void DetailedNotes_OffersOnlyFivePlusCostBeastsAndReducesThePickByTwo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "GDB_844");

			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.True(card.IsRace(Race.BEAST));
				Assert.InRange(card.Cost, 5, int.MaxValue);
			});

			IPlayable picked = Pick(game);
			Assert.IsType<HandZone>(picked.Zone);
			Assert.Equal(offers[0].Id, picked.Card.Id);
			Assert.Equal(picked.Card.Cost - 2, picked.Cost);
		}

		[Fact]
		public void Uluu_GainsTwoChooseOneChoicesWhileHeldAndKeepsThemAfterCloning()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable uluu = CardPlayTestHelper.Hand(game, "GDB_854");
			Assert.True(uluu.ChooseOne);

			PassRound(game);

			Assert.Equal(2, uluu.ChooseOnePlayables.Length);
			Assert.All(uluu.ChooseOnePlayables, option => Assert.NotNull(option));
			Assert.False(uluu.ChooseOnePlayables.All(option => option.Card.TargetingType != TargetingType.None));

			Game clone = game.Clone(resetRandomSeed: false);
			IPlayable clonedUluu = Assert.Single(clone.Player1.HandZone, card => card.Card.Id == "GDB_854");
			Assert.Equal(uluu.ChooseOnePlayables.Select(option => option.Card.Id),
				clonedUluu.ChooseOnePlayables.Select(option => option.Card.Id));
			Assert.All(clonedUluu.ChooseOnePlayables, option => Assert.Same(clone.Player1, option.Controller));
			PlayerTask play = clone.Player1.Options().FirstOrDefault(option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				ReferenceEquals(option.Source, clonedUluu) && option.ChooseOne == 1);
			Assert.NotNull(play);
			Assert.True(clone.Process(play));
			Assert.Equal(1, clone.Player1.PlayHistory.Last().SubOption);
			Assert.Contains(game.Player1.HandZone, card => ReferenceEquals(card, uluu));
		}

		[Fact]
		public void ExarchOthaar_DoesNotGetSpellsWithoutAStarshipUnderConstruction()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);

			FixtureGameBuilder.PlayMinion(game, "GDB_856");

			Assert.Empty(game.Player1.HandZone);
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void ExarchOthaar_GetsThreeDifferentArcaneSpellsReducedByTwoWhenBuildingAStarship()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			C65Ship.Build(game, C65Ship.Capacitor);

			FixtureGameBuilder.PlayMinion(game, "GDB_856");

			IPlayable[] spells = game.Player1.HandZone.ToArray();
			Assert.Equal(3, spells.Length);
			Assert.Equal(3, spells.Select(card => card.Card.Id).Distinct().Count());
			Assert.All(spells, spell =>
			{
				Assert.Equal(CardType.SPELL, spell.Card.Type);
				Assert.Equal(1, spell.Card[GameTag.SPELL_SCHOOL]);
				Assert.Equal(System.Math.Max(0, spell.Card.Cost - 2), spell.Cost);
			});
		}

		[Fact]
		public void FinalFrontier_OffersTenCostMinionsFromPastAndSetsThePickToOne()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "GDB_857");

			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.Equal(10, card.Cost);
				Assert.DoesNotContain(card, Cards.AllStandard);
			});

			IPlayable picked = Pick(game);
			Assert.IsType<HandZone>(picked.Zone);
			Assert.Equal(10, picked.Card.Cost);
			Assert.Equal(1, picked.Cost);
		}

		[Fact]
		public void LunarTrailblazer_SetsOneHandSpellToFiveAndLeavesMinionsAlone()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			IPlayable minion = CardPlayTestHelper.Hand(game, "CS2_172");

			FixtureGameBuilder.PlayMinion(game, "GDB_863");

			Assert.Equal(5, fireball.Cost);
			Assert.Equal(2, minion.Cost);
		}

		[Fact]
		public void LunarTrailblazer_UsesItsDiscountedPlayableCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable trailblazer = CardPlayTestHelper.Hand(game, "GDB_863");
			IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_029");
			FixtureGameBuilder.PlayMinion(game, "GDB_444");
			Assert.Equal(3, trailblazer.Cost);

			CardPlayTestHelper.Play(game, trailblazer);

			Assert.Equal(3, spell.Cost);
		}

		[Fact]
		public void LuckyComet_DiscoversComboMinionsAndDoublesOnlyTheNextCombo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion firstEnemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Minion secondEnemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");

			CardPlayTestHelper.PlayFromHand(game, "GDB_873");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.True(card.Combo);
			});
			Pick(game);

			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.PlayFromHand(game, "EX1_134", firstEnemy);
			Assert.Equal(6, firstEnemy.Damage);

			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.PlayFromHand(game, "EX1_134", secondEnemy);
			Assert.Equal(3, secondEnemy.Damage);
		}

		[Theory]
		[InlineData(CardClass.ROGUE)]
		[InlineData(CardClass.DRUID)]
		public void ScroungingShipwright_GetsOneStarshipPieceFromAnotherClass(CardClass heroClass)
		{
			Game game = FixtureGameBuilder.NewGame(heroClass);

			FixtureGameBuilder.PlayMinion(game, "GDB_876");

			IPlayable piece = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, piece.Card.Type);
			Assert.Equal(1, piece.Card[GameTag.STARSHIP_PIECE]);
			Assert.False(Cards.IsClassCard(piece.Card, heroClass));
			Assert.NotEqual(CardClass.NEUTRAL, piece.Card.Class);
		}

		[Fact]
		public void CosmicPhenomenon_FillsTheBoardThenBuffsAllFriendlyMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion[] existing = Enumerable.Range(0, 6)
				.Select(_ => CardPlayTestHelper.Board(game.Player1, "CS2_182")).ToArray();

			CardPlayTestHelper.PlayFromHand(game, "GDB_882");

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Minion summoned = Assert.Single(game.Player1.BoardZone, minion => !existing.Contains(minion));
			Assert.Equal("GDB_882t", summoned.Card.Id);
			Assert.Equal((3, 4), (summoned.AttackDamage, summoned.Health));
			Assert.True(summoned.HasTaunt);
			Assert.All(existing, minion => Assert.Equal((5, 6), (minion.AttackDamage, minion.Health)));
		}

		[Fact]
		public void CosmicPhenomenon_DoesNotBuffWhenSummoningThreeLeavesAnOpenSlot()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion[] existing = Enumerable.Range(0, 3)
				.Select(_ => CardPlayTestHelper.Board(game.Player1, "CS2_182")).ToArray();

			CardPlayTestHelper.PlayFromHand(game, "GDB_882");

			Assert.Equal(6, game.Player1.BoardZone.Count);
			Assert.All(existing, minion => Assert.Equal((4, 5), (minion.AttackDamage, minion.Health)));
			Assert.All(game.Player1.BoardZone.Except(existing), minion =>
			{
				Assert.Equal((2, 3), (minion.AttackDamage, minion.Health));
				Assert.True(minion.HasTaunt);
			});
		}

		[Fact]
		public void CosmicPhenomenon_BuffsFriendlyMinionsWhenTheBoardStartsFull()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion[] existing = Enumerable.Range(0, 7)
				.Select(_ => CardPlayTestHelper.Board(game.Player1, "CS2_182")).ToArray();

			CardPlayTestHelper.PlayFromHand(game, "GDB_882");

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.All(existing, minion => Assert.Equal((5, 6), (minion.AttackDamage, minion.Health)));
		}

		[Theory]
		[InlineData("GIFT_05", CardClass.PALADIN, "EX1_619", "CS2_093", "CS2_092")]
		[InlineData("GIFT_08", CardClass.DEMONHUNTER, "SW_040", "BT_035", "BT_235")]
		[InlineData("GIFT_09", CardClass.ROGUE, "CS2_072", "CS2_074", "EX1_129")]
		public void ClassGift_DiscoversTheThreeFixedTemporarySpellsAndDiscardsThePickAtTurnEnd(
			string giftId, CardClass cardClass, string first, string second, string third)
		{
			Game game = FixtureGameBuilder.NewGame(cardClass);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, giftId));

			Assert.Equal(new[] { first, second, third }.OrderBy(id => id),
				CardPlayTestHelper.ChoiceCards(game).Select(card => card.Id).OrderBy(id => id));
			IPlayable picked = Pick(game, 1);
			Assert.Equal(1, picked[GameTag.TEMPORARY]);

			EndTurn(game);

			Assert.IsType<GraveyardZone>(picked.Zone);
			Assert.Equal(0, picked[GameTag.TEMPORARY]);
		}

		[Fact]
		public void BootlegAlchemist_TransformsTheChosenHandCardToAFiveHigherCostSpellAndKeepsItsCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Hand(game, "CS2_172");

			FixtureGameBuilder.PlayMinion(game, "JAIL_313");

			Assert.Equal(new[] { "CS2_172" }, CardPlayTestHelper.ChoiceCards(game).Select(card => card.Id));
			Pick(game);
			IPlayable transformed = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, transformed.Card.Type);
			Assert.Equal(7, transformed.Card.Cost);
			Assert.Equal(2, transformed.Cost);
		}

		[Fact]
		public void ThiefsTools_GetsTwoRandomFourCostSpellsAtExactlyTwoMana()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);

			CardPlayTestHelper.PlayFromHand(game, "JAIL_706");

			IPlayable[] spells = game.Player1.HandZone.ToArray();
			Assert.Equal(2, spells.Length);
			Assert.All(spells, spell =>
			{
				Assert.Equal(CardType.SPELL, spell.Card.Type);
				Assert.Equal(4, spell.Card.Cost);
				Assert.Equal(2, spell.Cost);
				Assert.Contains(spell.Card, Cards.FormatTypeCards(game.FormatType));
			});
		}
	}
}
