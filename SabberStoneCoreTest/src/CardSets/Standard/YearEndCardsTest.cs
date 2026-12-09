// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class YearEndCardsTest
	{
		[Fact]
		public void ExplosiveEvolution_TransformsOnlyTheSelectedMinionIntoACardThreeCostsHigher()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion selected = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion otherFriendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable spell = CardPlayTestHelper.Hand(game, "YOD_020");

			Assert.Equal(4, selected.Card.Cost);
			Assert.Contains(game.Player1.Options().OfType<PlayCardTask>(), option =>
				ReferenceEquals(option.Source, spell) && ReferenceEquals(option.Target, selected));
			Assert.Contains(game.Player1.Options().OfType<PlayCardTask>(), option =>
				ReferenceEquals(option.Source, spell) && ReferenceEquals(option.Target, enemy));

			CardPlayTestHelper.Play(game, spell, selected);

			Assert.Equal(7, selected.Card.Cost);
			Assert.Equal(7, selected.Cost);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Same(otherFriendly, game.Player1.BoardZone.Single(minion => minion != selected));
			Assert.Same(enemy, Assert.Single(game.Player2.BoardZone));
		}

		[Fact]
		public void SkydivingInstructor_SummonsAOneCostMinionFromTheDeckAndLeavesOtherCostsThere()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_231", "CS2_182", "CS2_168");

			Minion instructor = (Minion)CardPlayTestHelper.PlayFromHand(game, "YOD_028");

			Minion summoned = Assert.Single(game.Player1.BoardZone, minion => minion != instructor);
			Assert.Equal("CS2_168", summoned.Card.Id);
			Assert.Equal(1, summoned.Card.Cost);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Equal(new[] { "CS2_231", "CS2_182" }, game.Player1.DeckZone.Select(card => card.Card.Id).ToArray());
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(true, 1)]
		public void RotnestDrake_OnlyDestroysAnEnemyMinionWhenHoldingADragon(bool holdingDragon, int expectedDestroyed)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_182");
			if (holdingDragon)
				CardPlayTestHelper.Hand(game, "EX1_561");

			CardPlayTestHelper.PlayFromHand(game, "YOD_036");

			Assert.Equal(expectedDestroyed, new[] { first, second }
				.Count(minion => ReferenceEquals(minion.Zone, game.Player2.GraveyardZone)));
			Assert.Equal(2 - expectedDestroyed, game.Player2.BoardZone.Count);
		}

		[Theory]
		[InlineData("CS2_029", 4, 3)]
		[InlineData("CS2_032", 7, 8)]
		public void SteelBeetle_GainsFiveArmorOnlyWhenHoldingAFiveCostOrHigherSpell(
			string spellId, int spellCost, int expectedArmor)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable heldSpell = CardPlayTestHelper.Hand(game, spellId);
			game.Player1.Hero.Armor = 3;

			Assert.Equal(spellCost, heldSpell.Cost);
			CardPlayTestHelper.PlayFromHand(game, "YOD_040");

			Assert.Equal(expectedArmor, game.Player1.Hero.Armor);
		}

		[Fact]
		public void TheFistOfRaden_SummonsALegendaryMinionOfTheCastSpellsCostAndLosesOneDurability()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Weapon fist = (Weapon)CardPlayTestHelper.PlayFromHand(game, "YOD_042");
			Assert.Equal(4, fist.Durability);

			CardPlayTestHelper.PlayFromHand(game, "CS2_022", target);

			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(Rarity.LEGENDARY, summoned.Card.Rarity);
			Assert.Equal(4, summoned.Card.Cost);
			Assert.Equal(3, fist.Durability);
		}

		[Fact]
		public void TheFistOfRaden_UsesTheSpellCostAfterHandDiscounts()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_022");
			Minion apprentice = (Minion)CardPlayTestHelper.PlayFromHand(game, "EX1_608");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Weapon fist = (Weapon)CardPlayTestHelper.PlayFromHand(game, "YOD_042");
			Assert.Equal(3, spell.Cost);

			CardPlayTestHelper.Play(game, spell, target);

			Minion summoned = Assert.Single(game.Player1.BoardZone, minion => minion != apprentice);
			Assert.Equal(Rarity.LEGENDARY, summoned.Card.Rarity);
			Assert.Equal(3, summoned.Card.Cost);
			Assert.Equal(3, fist.Durability);
		}

		[Fact]
		public void Scalelord_GivesDivineShieldToFriendlyMurlocsOnly()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion friendlyMurloc = CardPlayTestHelper.Board(game.Player1, "CS2_168");
			Minion anotherFriendlyMurloc = CardPlayTestHelper.Board(game.Player1, "CS2_168");
			Minion friendlyNonMurloc = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemyMurloc = CardPlayTestHelper.Board(game.Player2, "CS2_168");

			CardPlayTestHelper.PlayFromHand(game, "YOD_043");

			Assert.True(friendlyMurloc.HasDivineShield);
			Assert.True(anotherFriendlyMurloc.HasDivineShield);
			Assert.False(friendlyNonMurloc.HasDivineShield);
			Assert.False(enemyMurloc.HasDivineShield);
		}

		[Fact]
		public void ShadowtouchedKvaldir_ConvertsTheNextHealToDamageAndConsumesItWhenDivineShieldBlocks()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion shielded = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			shielded.Damage = 1;
			shielded[GameTag.DIVINE_SHIELD] = 1;
			Minion damaged = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			damaged.Damage = 2;
			CardPlayTestHelper.PlayFromHand(game, "YOG_300");

			CardPlayTestHelper.UseHeroPower(game, shielded);

			Assert.False(shielded.HasDivineShield);
			Assert.Equal(1, shielded.Damage);
			Assert.Equal(2, damaged.Damage);

			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.UseHeroPower(game, damaged);

			Assert.Equal(0, damaged.Damage);
		}

		[Fact]
		public void Mindbender_DealsOneDamageForEachCardDrawnThisTurnToTheSelectedCharacter()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_231", "CS2_182", "CS2_231");
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(1, game.Player1.NumCardsDrawnThisTurn);

			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Equal(3, game.Player1.NumCardsDrawnThisTurn);
			CardPlayTestHelper.PlayFromHand(game, "YOG_402", game.Player2.Hero);

			Assert.Equal(3, game.Player2.Hero.Damage);
		}

		[Theory]
		[InlineData(4, 0)]
		[InlineData(5, 2)]
		public void PrisonBreaker_DealsTwoDamageToAllEnemiesAtFiveSpellsCastThisGame(
			int spellsCast, int expectedDamage)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			int firstTurnSpells = Math.Min(3, spellsCast);
			for (int i = 0; i < firstTurnSpells; i++)
				CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);

			CardPlayTestHelper.PassRound(game);
			for (int i = firstTurnSpells; i < spellsCast; i++)
				CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "YOG_411");

			Assert.Equal(expectedDamage, game.Player2.Hero.Damage);
			Assert.Equal(expectedDamage, enemy.Damage);
		}

		[Fact]
		public void CurseOfFlesh_MakesOnlyEnemyMinionsCostHealthForTheOpponentsNextTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable firstMinion = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			IPlayable nextTurnMinion = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_023", game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "YOG_503");

			CardPlayTestHelper.EndTurn(game);
			game.Player2.UsedMana = game.Player2.BaseMana;
			PlayerTask minionOption = game.Player2.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(option.Source, firstMinion));
			Assert.DoesNotContain(game.Player2.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(option.Source, spell));
			Assert.True(game.Process(minionOption));
			Assert.Equal(4, game.Player2.Hero.Damage);
			Assert.Equal(0, game.Player2.RemainingMana);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			game.Player2.UsedMana = game.Player2.BaseMana;
			Assert.DoesNotContain(game.Player2.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(option.Source, nextTurnMinion));
			Assert.Equal(4, game.Player2.Hero.Damage);
		}

		[Fact]
		public void AlarmedSecuritybot_DrawsAMinionAndSetsItsAttackHealthAndCostToFive()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_231");
			Minion securitybot = (Minion)CardPlayTestHelper.PlayFromHand(game, "YOG_510");

			CardPlayTestHelper.PlayFromHand(game, "EX1_161", securitybot);

			Minion drawn = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
			Assert.Equal("CS2_231", drawn.Card.Id);
			Assert.Equal(5, drawn.AttackDamage);
			Assert.Equal(5, drawn.Health);
			Assert.Equal(5, drawn.Cost);
			Assert.Equal(0, drawn.Card.Cost);
		}

		[Fact]
		public void SicklyGrimewalker_GivesPoisonousToSummonedUndeadButNotOtherMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "YOG_512");

			Minion undead = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Minion other = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_182");

			Assert.True(undead.Poisonous);
			Assert.False(other.Poisonous);
		}
	}
}
