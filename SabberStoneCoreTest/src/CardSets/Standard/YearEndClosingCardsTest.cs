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
	public class YearEndClosingCardsTest
	{
		[Fact]
		public void TentacleTender_AddsAChaoticTendrilAtTheEndOfItsOwnersTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion tender = FixtureGameBuilder.PlayMinion(game, "YOG_517");

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "YOG_514"));
			Assert.Same(tender, Assert.Single(game.Player1.BoardZone));
		}

		[Theory]
		[InlineData(4, 0)]
		[InlineData(5, 4)]
		public void SaroniteShambler_GivesFourHeroAttackThisTurnAfterFiveResolvedSpells(
			int spellsCast, int expectedAttack)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			int firstTurnSpells = Math.Min(3, spellsCast);
			for (int i = 0; i < firstTurnSpells; i++)
				CardPlayTestHelper.PlayFromHand(game, "EX1_169");

			CardPlayTestHelper.PassRound(game);
			for (int i = firstTurnSpells; i < spellsCast; i++)
				CardPlayTestHelper.PlayFromHand(game, "EX1_169");

			CardPlayTestHelper.PlayFromHand(game, "YOG_521");

			Assert.Equal(expectedAttack, game.Player1.Hero.AttackDamage);
			if (expectedAttack > 0)
			{
				CardPlayTestHelper.EndTurn(game);
				Assert.Equal(0, game.Player1.Hero.AttackDamage);
			}
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(true, 1)]
		public void TentacleGrip_DealsThreeDamageAndAddsATendrilOnlyWithCombo(bool combo, int expectedTendrils)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			IPlayable spell = CardPlayTestHelper.Hand(game, "YOG_526");
			if (combo)
				CardPlayTestHelper.PlayFromHand(game, "EX1_169");

			CardPlayTestHelper.Play(game, spell, game.Player2.Hero);

			Assert.Equal(3, game.Player2.Hero.Damage);
			Assert.Equal(expectedTendrils, CardPlayTestHelper.Count(game.Player1.HandZone, "YOG_514"));
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(true, 4)]
		public void TinyWorldbreaker_DealsFourDamageOnlyWhileAnotherMechIsControlled(
			bool controlsMech, int expectedDamage)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			if (controlsMech)
				CardPlayTestHelper.Board(game.Player1, "GVG_078");
			else
				CardPlayTestHelper.Hand(game, "GVG_078");
			IPlayable breaker = CardPlayTestHelper.Hand(game, "YOG_527");
			var options = game.Player1.Options().OfType<PlayCardTask>()
				.Where(option => ReferenceEquals(option.Source, breaker)).ToArray();

			if (controlsMech)
			{
				Assert.Contains(options, option => ReferenceEquals(option.Target, game.Player2.Hero));
				CardPlayTestHelper.Play(game, breaker, game.Player2.Hero);
			}
			else
			{
				Assert.Contains(options, option => option.Target == null);
				Assert.DoesNotContain(options, option => ReferenceEquals(option.Target, game.Player2.Hero));
				CardPlayTestHelper.Play(game, breaker);
			}

			Assert.Equal(expectedDamage, game.Player2.Hero.Damage);
		}

		[Theory]
		[InlineData(4, 0)]
		[InlineData(5, 4)]
		public void ContaminatedLasher_RefreshesFourManaAfterFiveResolvedSpells(
			int spellsCast, int expectedRemainingMana)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			int firstTurnSpells = Math.Min(3, spellsCast);
			for (int i = 0; i < firstTurnSpells; i++)
				CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);

			CardPlayTestHelper.PassRound(game);
			for (int i = firstTurnSpells; i < spellsCast; i++)
				CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			game.Player1.UsedMana = 7;

			CardPlayTestHelper.PlayFromHand(game, "YOG_528");

			Assert.Equal(expectedRemainingMana, game.Player1.RemainingMana);
		}
	}
}
