// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class PerilsReplayTest
	{
		[Fact]
		public void ConnivingConman_ReplaysForeignClassCardPastNeutralAndOwnClassPlays()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CS2_093");
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_074");
			FixtureGameBuilder.PlayMinion(game, "VAC_333");
			Assert.Equal(4, game.Player2.Hero.Damage);
		}

		[Fact]
		public void ChattyMacaw_IgnoresLaterSpellsWithNoEnemyTarget()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			FixtureGameBuilder.PlayMinion(game, "VAC_407");
			Assert.Equal(6, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Sasquawk_RepeatsThePreviousOwnTurnAndDoesNotTriggerRepeatedBattlecries()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CS2_093");
			CardPlayTestHelper.PlayFromHand(game, "CS2_188", enemy);
			Assert.Equal(6, enemy.AttackDamage);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			int mana = game.Player1.RemainingMana;
			FixtureGameBuilder.PlayMinion(game, "VAC_415");
			Assert.Equal(2, game.Player1.BoardZone.Count(minion => minion.Card.Id == "CS2_188"));
			Assert.Equal(4, enemy.AttackDamage);
			Assert.Equal(mana - 7, game.Player1.RemainingMana);
			Assert.Equal(4, game.Player2.Hero.Damage);
			Assert.Equal(4, enemy.Damage);
		}

		[Fact]
		public void Sasquawk_UsesThePreviousOwnTurnWhenItWasImmediatelyBeforeThisOne()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "UNG_028t");
			CardPlayTestHelper.EndTurn(game);
			Assert.Same(game.Player1, game.CurrentPlayer);
			FixtureGameBuilder.PlayMinion(game, "VAC_415");
			Assert.Equal(2, game.Player1.BoardZone.Count(minion => minion.Card.Id == "CS2_231"));
		}

		[Fact]
		public void PetParrot_RepeatsLastPrintedOneCostCardWithoutMinionBattlecry()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CS2_188", ally);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			FixtureGameBuilder.PlayMinion(game, "VAC_961");
			Assert.Equal(2, game.Player1.BoardZone.Count(minion => minion.Card.Id == "CS2_188"));
			Assert.Equal(6, ally.AttackDamage);
		}
	}
}
