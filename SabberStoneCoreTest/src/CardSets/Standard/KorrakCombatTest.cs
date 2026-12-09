// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class KorrakCombatTest
	{
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void Korrak_OnlyExactEnemyLethalStopsHisDeathrattle(bool exact)
		{
			var game = CardPlayTestHelper.NewGame(p2: CardClass.MAGE);
			var korrak = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_143");
			CardPlayTestHelper.EndTurn(game);

			if (exact)
			{
				CardPlayTestHelper.PlayFromHand(game, "CS2_024", korrak);
				Assert.Equal(2, korrak.Health);
				CardPlayTestHelper.PlayFromHand(game, "DS1_185", korrak);
			}
			else
			{
				CardPlayTestHelper.PlayFromHand(game, "CS2_029", korrak);
			}

			Assert.Contains(korrak, game.Player1.GraveyardZone);
			Assert.Equal(exact ? 0 : 1, CardPlayTestHelper.Count(game.Player1.BoardZone, "AV_143"));
			if (!exact)
			{
				var replacement = Assert.Single(game.Player1.BoardZone);
				Assert.NotEqual(korrak.Id, replacement.Id);
				Assert.Equal(3, replacement.AttackDamage);
				Assert.Equal(5, replacement.Health);
			}
		}

		[Fact]
		public void Korrak_DefendersExactRetaliationDoesNotStopHisDeathrattle()
		{
			var game = CardPlayTestHelper.NewGame();
			var korrak = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_143");
			var defender = CardPlayTestHelper.Board(game.Player2, "CS2_187");
			Assert.Equal(5, defender.AttackDamage);
			CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.Attack(game, korrak, defender);

			Assert.Contains(korrak, game.Player1.GraveyardZone);
			var replacement = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("AV_143", replacement.Card.Id);
			Assert.Equal(5, replacement.Health);
		}

		[Fact]
		public void Korrak_ResummonsAfterAnEnemyDestroysHimWithoutDamage()
		{
			var game = CardPlayTestHelper.NewGame(p2: CardClass.ROGUE);
			var korrak = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_143");
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "CS2_076", korrak);

			Assert.Contains(korrak, game.Player1.GraveyardZone);
			Assert.Equal("AV_143", Assert.Single(game.Player1.BoardZone).Card.Id);
		}

		[Fact]
		public void Brukan_StacksWithSpellDamageForNatureAndLosesTheBonusWhenSilenced()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			var brukan = (Minion)CardPlayTestHelper.PlayFromHand(game, "BAR_048");
			CardPlayTestHelper.PlayFromHand(game, "CS2_142");
			var enemy = game.Player2.Hero;

			CardPlayTestHelper.PlayFromHand(game, "EX1_238", enemy);
			Assert.Equal(23, enemy.Health);
			CardPlayTestHelper.PlayFromHand(game, "CS2_037", enemy);
			Assert.Equal(21, enemy.Health);

			CardPlayTestHelper.PlayFromHand(game, "EX1_332", brukan);
			CardPlayTestHelper.PlayFromHand(game, "EX1_238", enemy);
			Assert.Equal(17, enemy.Health);
		}

		[Fact]
		public void Brukan_BoostsTheEntireWaveEvenWhenItKillsHim()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			var brukan = (Minion)CardPlayTestHelper.PlayFromHand(game, "BAR_048");
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Assert.Equal(7, enemy.Health);
			CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.PlayFromHand(game, "SCH_535");

			Assert.Contains(brukan, game.Player1.GraveyardZone);
			Assert.Equal(1, enemy.Health);
		}

		[Fact]
		public void PerplexingAnomaly_GainsAttackPriorityAfterBreakingStealth()
		{
			var game = CardPlayTestHelper.NewGame();
			var victim = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			var attacker = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			var anomaly = (Minion)CardPlayTestHelper.PlayFromHand(game, "GDB_343");
			Assert.Equal(2, anomaly.AttackDamage);
			Assert.Equal(5, anomaly.Health);
			Assert.True(anomaly.IsRace(Race.ELEMENTAL));
			Assert.True(anomaly.HasStealth);
			Assert.True(anomaly.HasTaunt);
			Assert.Contains(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				option.Source == anomaly && option.Target == victim);
			Assert.DoesNotContain(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				option.Source == anomaly && option.Target == game.Player2.Hero);

			CardPlayTestHelper.EndTurn(game);
			var hiddenTargets = game.Player2.Options().Where(option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && option.Source == attacker).ToArray();
			Assert.Same(game.Player1.Hero, Assert.Single(hiddenTargets).Target);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, anomaly, victim);
			Assert.False(anomaly.HasStealth);

			CardPlayTestHelper.EndTurn(game);
			var revealedTargets = game.Player2.Options().Where(option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && option.Source == attacker).ToArray();
			Assert.Same(anomaly, Assert.Single(revealedTargets).Target);
		}

		[Fact]
		public void Botface_GrantsTwoMinisPerHitIncludingLethalButNotThroughDivineShield()
		{
			var game = CardPlayTestHelper.NewGame(p2: CardClass.MAGE);
			var botface = (Minion)CardPlayTestHelper.PlayFromHand(game, "TOY_906");
			Assert.Equal(4, botface.AttackDamage);
			Assert.Equal(12, botface.Health);
			Assert.True(botface.IsRace(Race.MECHANICAL));
			Assert.True(botface.HasTaunt);
			CardPlayTestHelper.PlayFromHand(game, "EX1_371", botface);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "CS2_024", botface);
			Assert.Equal(12, botface.Health);
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", botface);
			Assert.Equal(6, botface.Health);
			Assert.Equal(2, game.Player1.HandZone.Count);

			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", botface);
			Assert.Contains(botface, game.Player1.GraveyardZone);
			var minis = game.Player1.HandZone.Where(p => p.Card[GameTag.MINI] != 0).ToArray();
			Assert.Equal(4, minis.Length);
			Assert.All(minis, mini =>
			{
				Assert.Equal(1, mini.Cost);
				Assert.Equal(1, mini.Card.ATK);
				Assert.True(mini.Card.Implemented);
			});
		}

		[Fact]
		public void Botface_NativeMiniPoolIncludesAllNineteenPlayableForms()
		{
			string[] expected =
			{
				"MIS_025t", "TOY_307t", "TOY_312t", "TOY_340t1", "TOY_341t", "TOY_351t",
				"TOY_375t", "TOY_380t", "TOY_501t", "TOY_513t", "TOY_521t1", "TOY_601t",
				"TOY_604t", "TOY_652t", "TOY_801t", "TOY_811t", "TOY_813t", "TOY_828t", "TOY_915t"
			};
			var actual = Cards.All.Where(card => card[GameTag.MINI] > 0).OrderBy(card => card.Id).ToArray();
			Assert.Equal(expected, actual.Select(card => card.Id));
			Assert.All(actual, card => Assert.True(card.Implemented, card.Id));
			Assert.Equal(CardType.WEAPON, Cards.FromId("TOY_604t").Type);
		}
	}
}
