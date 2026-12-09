// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class More2Test
	{
		[Fact]
		public void TID_716_TidalRevenant_DealsFiveDamageAndGainsEightArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "TID_716", enemy);

			Assert.Equal(5, enemy.Damage);
			Assert.Equal(8, game.Player1.Hero.Armor);
		}

		[Fact]
		public void TIME_036_RoyalInformant_OffersTheRightmostCardAndMitigationSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Hand(game, "CS2_172", game.Player2);

			CardPlayTestHelper.PlayFromHand(game, "TIME_036");

			Assert.NotEmpty(CardPlayTestHelper.ChoiceCards(game));
			Assert.Contains(CardPlayTestHelper.ChoiceCards(game), card => card.Id == "TIME_036t");
			Assert.Contains(CardPlayTestHelper.ChoiceCards(game), card => card.Id == "CS2_172");
		}

		[Fact]
		public void TIME_042_KingMaluk_DiscardsTheHandAndAddsAnInfiniteBanana()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Hand(game, "CS2_172");
			CardPlayTestHelper.Hand(game, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "TIME_042");

			IPlayable banana = Assert.Single(game.Player1.HandZone);
			Assert.Equal("TIME_042t", banana.Card.Id);
			Assert.Equal(1, banana.Cost);
		}

		[Fact]
		public void TIME_217_Stormrook_ReplacesNatureDamageWithAFiveCostMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion rook = CardPlayTestHelper.Board(game.Player1, "TIME_217");
			var before = game.Player1.BoardZone.ToList();

			CardPlayTestHelper.PlayFromHand(game, "EX1_238", rook);

			Assert.Equal(0, rook.Damage);
			Minion summoned = Assert.Single(game.Player1.BoardZone, minion => !before.Contains(minion));
			Assert.Equal(5, summoned.Cost);
		}

		[Fact]
		public void TIME_810_Silvermoon_AdvancesThroughItsThreeLocationForms()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Location location = LocationAndEnchantFixture.PlayLocation(game, "TIME_810");

			LocationAndEnchantFixture.Activate(game, location);
			Assert.Equal("TIME_810t1", location.Card.Id);
			CardPlayTestHelper.PassRound(game);
			LocationAndEnchantFixture.Activate(game, location);
			Assert.Equal("TIME_810t2", location.Card.Id);
		}

		[Fact]
		public void TIME_870_GladiatorialCombat_SummonsDeckMinionAndOpposingStealthTiger()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "TIME_870");

			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "CS2_182");
			Minion tiger = Assert.Single(game.Player2.BoardZone, minion => minion.Card.Id == "TIME_870t");
			Assert.Equal(5, tiger.AttackDamage);
			Assert.Equal(5, tiger.Health);
			Assert.True(tiger.HasStealth);
		}

		[Fact]
		public void TIME_876_Shapeshifter_TransformsInHandAtTheStartOfItsTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Hand(game, "TIME_876");
			CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_029");

			CardPlayTestHelper.PassRound(game);

			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
		}

		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void TLC_246_AncientPterrordax_AppliesTheSelectedKeyword(int choice)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion pterrordax = (Minion)CardPlayTestHelper.PlayFromHand(game, "TLC_246");
			CardPlayTestHelper.Pick(game, choice - 1);

			Assert.Equal(choice == 1, pterrordax.HasStealth);
			Assert.Equal(choice == 2, pterrordax.CantBeTargetedBySpells);
			Assert.Equal(choice == 3, pterrordax.HasWindfury);
		}

		[Fact]
		public void TLC_257_Loh_MakesAllMinionsInHandCostFiveThisGame()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable held = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_062");

			CardPlayTestHelper.PlayFromHand(game, "TLC_257");

			Assert.Equal(5, held.Cost);
			Assert.Equal(3, spell.Cost);
		}

		[Fact]
		public void TLC_452_TitanographerOsk_ChangesTheGeneratedHandAbilityEachTurn()
		{
			string[] childIds =
			{
				"TLC_452t1", "TLC_452t2", "TLC_452t3", "TLC_452t4", "TLC_452t5", "TLC_452t6", "TLC_452t7", "TLC_452t8", "TLC_452t9",
				"TLC_452t13", "TLC_452t14", "TLC_452t15", "TLC_452t16", "TLC_452t17", "TLC_452t18", "TLC_452t19", "TLC_452t20", "TLC_452t21", "TLC_452t22", "TLC_452t23", "TLC_452t24",
				"TLC_452t26", "TLC_452t27", "TLC_452t28", "TLC_452t29", "TLC_452t30", "TLC_452t31", "TLC_452t32", "TLC_452t33", "TLC_452t34", "TLC_452t35"
			};
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Hand(game, "TLC_452");

			CardPlayTestHelper.PassRound(game);
			string first = Assert.Single(game.Player1.HandZone, card => childIds.Contains(card.Card.Id)).Card.Id;
			Assert.Contains(first, childIds);
			CardPlayTestHelper.PassRound(game);
			string second = Assert.Single(game.Player1.HandZone, card => childIds.Contains(card.Card.Id)).Card.Id;
			Assert.Contains(second, childIds);
			Assert.NotEqual(first, second);
		}
	}
}
