// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TitansBatchATest
	{
		[Fact]
		public void SonOfHodir_ShufflesFourGiantsThatSummonWhenDrawn()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1);
			CardPlayTestHelper.Deck(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "TTN_083");

			Assert.Equal(4, CardPlayTestHelper.Count(game.Player1.DeckZone, "TTN_083t"));
			IPlayable replacement = CardPlayTestHelper.Hand(game, "CS2_182");
			game.Player1.HandZone.Remove(replacement);
			game.Player1.DeckZone.Add(replacement, 0);

			CardPlayTestHelper.PassRound(game);

			Assert.Empty(game.Player1.DeckZone);
			Assert.Equal(4, CardPlayTestHelper.Count(game.Player1.BoardZone, "TTN_083t"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "TTN_083t"));
			Assert.Same(game.Player1.HandZone, replacement.Zone);
		}

		[Theory]
		[InlineData(false, 6)]
		[InlineData(true, 5)]
		public void StarstrungBow_CostsOneLessForEachFriendlySecretThatTriggered(bool triggerSecret, int expectedCost)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "EX1_554");
			Assert.Equal(1, game.Player1.SecretZone.Count);

			if (triggerSecret)
			{
				Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
				Minion attacker = CardPlayTestHelper.Board(game.Player2, "CS2_182");
				CardPlayTestHelper.EndTurn(game);
				CardPlayTestHelper.Attack(game, attacker, friendly);
				CardPlayTestHelper.EndTurn(game);
				Assert.Equal(0, game.Player1.SecretZone.Count);
			}

			IPlayable bow = CardPlayTestHelper.Hand(game, "TTN_088");
			Assert.Equal(expectedCost, bow.Cost);
			int manaBeforeBow = game.Player1.RemainingMana;
			CardPlayTestHelper.Play(game, bow);
			Assert.Equal(manaBeforeBow - expectedCost, game.Player1.RemainingMana);
		}

		[Fact]
		public void ShapelessConstellation_TransformsIntoAnEightEightCopyOfTheOnlyMinionInHand()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Hand(game, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "TTN_441");

			Minion transformed = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("CS2_182", transformed.Card.Id);
			Assert.Equal(8, transformed.AttackDamage);
			Assert.Equal(8, transformed.Health);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
		}

		[Fact]
		public void ElementalInspiration_SummonsOneVortexPerSpellSchoolRatherThanPerSpell()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);

			CardPlayTestHelper.PassRound(game);
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			CardPlayTestHelper.PlayFromHand(game, "TTN_480");

			Minion[] vortices = game.Player1.BoardZone.ToArray();
			string[] vortexIds = { "TTN_480t", "TTN_480t1", "TTN_480t2", "TTN_480t3", "TTN_480t4", "TTN_480t5", "TTN_480t6", "TTN_480t7" };
			Assert.Equal(3, vortices.Length);
			Assert.All(vortices, vortex =>
			{
				Assert.Contains(vortex.Card.Id, vortexIds);
				Assert.Equal(4, vortex.AttackDamage);
				Assert.Equal(5, vortex.Health);
			});
		}

		[Fact]
		public void StudentOfTheStars_DeathrattleShufflesAPermanentlyBuffedCopy()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion student = FixtureGameBuilder.PlayMinion(game, "TTN_482");

			FixtureGameBuilder.Kill(game, student);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "TTN_482"));
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			IPlayable copy = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "TTN_482");
			Minion minion = Assert.IsType<Minion>(copy);
			Assert.Equal(7, minion.AttackDamage);
			Assert.Equal(6, minion.Health);
		}

		[Fact]
		public void MonstrousForm_GivesThreeThreeUntilTheFriendlyPlayersNextTurn()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "TTN_486", target);

			Assert.Equal(7, target.AttackDamage);
			Assert.Equal(8, target.Health);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(7, target.AttackDamage);
			Assert.Equal(8, target.Health);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, target.AttackDamage);
			Assert.Equal(5, target.Health);
		}

		[Fact]
		public void Loken_DiscoveringADeckMinionSummonsATauntTentacleWithItsExactStats()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_200", "EX1_563");

			CardPlayTestHelper.PlayFromHand(game, "TTN_487");

			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, card => Assert.Contains(card.Id, new[] { "CS2_182", "CS2_200", "EX1_563" }));
			CardPlayTestHelper.Pick(game, Array.FindIndex(choices, card => card.Id == "CS2_182"));

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
			Minion tentacle = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "TTN_487t");
			Assert.Equal(4, tentacle.AttackDamage);
			Assert.Equal(5, tentacle.Health);
			Assert.True(tentacle.HasTaunt);
		}

		[Fact]
		public void DiscipleOfEonar_CombinesBothEffectsOfTheNextChooseOneSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "TTN_503");
			IPlayable wrath = CardPlayTestHelper.Hand(game, "EX1_154");

			CardPlayTestHelper.Play(game, wrath, enemy);

			Assert.Equal(4, enemy.Damage);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
			Assert.Empty(game.Player1.DeckZone);
		}

		[Fact]
		public void FlameBehemoth_GivesTwoRandomMagneticMechsWithTwoLessCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.MAGE);

			FixtureGameBuilder.PlayMinion(game, "TTN_716");

			IPlayable[] mechs = game.Player1.HandZone.ToArray();
			Assert.Equal(2, mechs.Length);
			Assert.All(mechs, mech =>
			{
				Assert.Equal(CardType.MINION, mech.Card.Type);
				Assert.True(mech.Card.IsRace(Race.MECHANICAL));
				Assert.True(mech.Card.Modular);
				Assert.Equal(Math.Max(0, mech.Card.Cost - 2), mech.Cost);
			});
		}

		[Fact]
		public void TramOperator_DrawsAMechEvenWhenANonMechIsOnTopAndDiscountsTheDrawnMech()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			IPlayable heldMech = CardPlayTestHelper.Hand(game, "GVG_007");
			CardPlayTestHelper.Deck(game.Player1, "GVG_006", "CS2_182");

			FixtureGameBuilder.PlayMinion(game, "TTN_723");

			IPlayable drawnMech = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "GVG_006");
			Assert.Equal(5, heldMech.Cost);
			Assert.Equal(2, drawnMech.Cost);
			Assert.Equal("GVG_006", drawnMech.Card.Id);
			Assert.True(drawnMech.Card.IsRace(Race.MECHANICAL));
			CardPlayTestHelper.Play(game, heldMech);
			Assert.Equal(4, drawnMech.Cost);
		}

		[Fact]
		public void TarSlick_DoublesMinionDamageOnlyForThisTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion secondEnemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			friendly.BaseHealth = enemy.BaseHealth = secondEnemy.BaseHealth = 30;
			IPlayable firstFrostbolt = CardPlayTestHelper.Hand(game, "CS2_024");
			IPlayable secondFrostbolt = CardPlayTestHelper.Hand(game, "CS2_024");
			IPlayable opposingFrostbolt = CardPlayTestHelper.Hand(game, "CS2_024", game.Player2);

			CardPlayTestHelper.PlayFromHand(game, "TTN_726", enemy);

			Assert.Equal(2, enemy.Damage);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
			CardPlayTestHelper.Play(game, firstFrostbolt, secondEnemy);
			Assert.Equal(6, secondEnemy.Damage);
			CardPlayTestHelper.Play(game, secondFrostbolt, game.Player2.Hero);
			Assert.Equal(3, game.Player2.Hero.Damage);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Play(game, opposingFrostbolt, friendly);
			Assert.Equal(3, friendly.Damage);
		}

		[Fact]
		public void PitStop_OffersDeckMechsAndBuffsOnlyTheChosenMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "GVG_002", "GVG_006", "GVG_007");

			CardPlayTestHelper.PlayFromHand(game, "TTN_728");

			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, card => Assert.True(card.IsRace(Race.MECHANICAL), card.Id));
			int selected = Array.FindIndex(choices, card => card.Id == "GVG_006");
			CardPlayTestHelper.Pick(game, selected);
			Minion buffed = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone, card => card.Card.Id == "GVG_006"));
			Assert.Equal(6, buffed.AttackDamage);
			Assert.Equal(5, buffed.Health);
			Assert.Equal(4, buffed.Cost);
		}
	}
}
