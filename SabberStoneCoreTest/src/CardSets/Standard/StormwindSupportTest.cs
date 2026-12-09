// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class StormwindSupportTest
	{
		[Fact]
		public void Cheesemonger_GeneratesOnlyForEnemySpellsAtTheCorrespondingCost()
		{
			Game game = FixtureGameBuilder.NewGame();
			FixtureGameBuilder.PlayMinion(game, "SW_073");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			IPlayable spell = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, spell.Card.Type);
			Assert.Equal(4, spell.Cost);
		}

		[Fact]
		public void Nobleman_CreatesAGoldenCopyOfABuffedHandCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			var original = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CFM_305");
			FixtureGameBuilder.PlayMinion(game, "SW_074");
			var copy = (Minion)Assert.Single(game.Player1.HandZone, card => card != original);
			Assert.Equal(original.Card.Id, copy.Card.Id);
			Assert.Equal(0, original[GameTag.PREMIUM]);
			Assert.Equal(1, copy[GameTag.PREMIUM]);
			Assert.Equal(5, copy.AttackDamage);
			Assert.Equal(6, copy.Health);
			Assert.Equal(4, copy.Cost);
		}

		[Fact]
		public void CorneliusRoame_DrawsAtTheStartAndEndOfBothPlayersTurns()
		{
			Game game = FixtureGameBuilder.NewGame();
			FixtureGameBuilder.PlayMinion(game, "SW_080");
			int initialDeck = game.Player1.DeckZone.Count;
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(initialDeck - 2, game.Player1.DeckZone.Count);
			Assert.Equal(2, game.Player1.HandZone.Count);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(initialDeck - 5, game.Player1.DeckZone.Count);
			Assert.Equal(5, game.Player1.HandZone.Count);
		}

		[Fact]
		public void SanctumChandler_DrawsASpellOnlyAfterFriendlyFireSpells()
		{
			Game game = FixtureGameBuilder.NewGame();
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_024", "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "SW_111");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Assert.Same(deck[0], Assert.Single(game.Player1.HandZone));
			Assert.Same(deck[1], Assert.Single(game.Player1.DeckZone));
		}

		[Theory]
		[InlineData(false, 3, 5)]
		[InlineData(true, 4, 6)]
		public void FirstBladeOfWrynn_GainsRushOnlyAtFourAttack(bool buffed, int attack, int health)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			var blade = (Minion)CardPlayTestHelper.Hand(game, "SW_305");
			if (buffed)
				CardPlayTestHelper.PlayFromHand(game, "CFM_305");
			CardPlayTestHelper.Play(game, blade);
			Assert.Equal(health, blade.Health);
			Assert.Equal(attack, blade.AttackDamage);
			Assert.True(blade.HasDivineShield);
			Assert.Equal(buffed, blade.IsRush);
		}

		[Fact]
		public void CounterfeitBlade_AddsACopyOfAFriendlyDeathrattleMinionThatDied()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion eligible = CardPlayTestHelper.Board(game.Player1, "FP1_002");
			Minion noDeathrattle = CardPlayTestHelper.Board(game.Player1, "CS2_172");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "FP1_002");
			FixtureGameBuilder.Kill(game, eligible);
			FixtureGameBuilder.Kill(game, noDeathrattle);
			FixtureGameBuilder.Kill(game, enemy);
			CardPlayTestHelper.PlayFromHand(game, "SW_310");
			IPlayable copy = Assert.Single(game.Player1.HandZone);
			Assert.Equal("FP1_002", copy.Card.Id);
			Assert.Same(game.Player1.GraveyardZone, eligible.Zone);
			Assert.NotSame(eligible, copy);
			Assert.Equal(4, game.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(2, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void PrestorsPyromancer_OnlyTheNextFireSpellGetsTwoSpellDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "SW_112");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(3, game.Player2.Hero.Damage);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Assert.Equal(11, game.Player2.Hero.Damage);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Assert.Equal(17, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Wickerclaw_GainsAttackWhenTheHeroGainsAttackBeforeCombat()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion claw = FixtureGameBuilder.PlayMinion(game, "SW_436");
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(1, game.Player1.Hero.AttackDamage);
			Assert.Equal(3, claw.AttackDamage);
			Assert.Equal(4, claw.Health);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(3, claw.AttackDamage);
		}
	}
}
