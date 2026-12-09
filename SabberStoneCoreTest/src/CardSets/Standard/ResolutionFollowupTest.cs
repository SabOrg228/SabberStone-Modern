// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class ResolutionFollowupTest
	{
		[Fact]
		public void Godfrey_RepeatingDeaths_StopsAfterFourteenWaves()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "BRM_019"); // Grim Patron: each surviving hit creates another Patron.
			CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion counter = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			counter.BaseHealth = 100;
			// Passive observation aborts a broken, otherwise infinite failing scenario before it exhausts memory.
			counter.TakeDamageTrigger += _ => Assert.True(counter.Damage <= 28, "Godfrey exceeded fourteen waves");
			CardPlayTestHelper.PlayFromHand(game, "GIL_825");
			Assert.Equal(28, counter.Damage);
		}

		[Fact]
		public void CorpseExplosion_HighHealthSurvivor_StopsAfterThirtyWaves()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			game.Player1.GainCorpses(50);
			Minion counter = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			counter.BaseHealth = 100;
			CardPlayTestHelper.PlayFromHand(game, "RLK_035");
			Assert.Equal(30, counter.Damage);
			Assert.Equal(20, game.Player1.Corpses);
		}

		[Fact]
		public void ChampionDies_ZeroHealthStarshipLosesItsLastHealthInTheSameAction()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion champion = CardPlayTestHelper.Board(game.Player1, "CS2_222");
			Minion recipient = CardPlayTestHelper.Board(game.Player1, "GDB_100t7");
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(1, recipient.Health);
			Minion attacker = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			attacker.AttackDamage = 20;
			game.Process(game.CurrentPlayer.Options().Single(t => t.PlayerTaskType == PlayerTaskType.END_TURN));
			attacker.IsExhausted = false;
			game.Process(game.CurrentPlayer.Options().Single(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source == attacker && t.Target == champion));
			Assert.Equal(Zone.GRAVEYARD, recipient.Zone.Type);
			Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), m => m.Health <= 0);
		}

		[Fact]
		public void CorruptedBlood_LethalDrawStopsReplacementDraws()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Clear(game.Player1.DeckZone);
			for (int i = 0; i < 4; i++)
				game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("TRL_541t")));
			game.Player1.Hero.Health = 3;
			int hits = 0;
			game.Player1.Hero.TakeDamageTrigger += _ => Assert.True(++hits <= 1, "Draw continued after lethal blood damage");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023"); // Arcane Intellect, draw two.
			Assert.Equal(1, hits);
			Assert.Equal(State.COMPLETE, game.State);
			Assert.Equal(PlayState.LOST, game.Player1.PlayState);
		}

		[Fact]
		public void TurnNinety_IsATieEvenWhenBothHeroesAreImmune()
		{
			Game game = FixtureGameBuilder.NewGame();
			game.Player1.Hero.IsImmune = true;
			game.Player2.Hero.IsImmune = true;
			game.Turn = 88;
			game.Process(game.CurrentPlayer.Options().Single(t => t.PlayerTaskType == PlayerTaskType.END_TURN));
			Assert.Equal(89, game.Turn);
			Assert.NotEqual(State.COMPLETE, game.State);
			game.Process(game.CurrentPlayer.Options().Single(t => t.PlayerTaskType == PlayerTaskType.END_TURN));
			Assert.Equal(90, game.Turn);
			Assert.Equal(State.COMPLETE, game.State);
			// FinalWrapUp represents a draw as LOST for both players throughout this engine.
			Assert.Equal(PlayState.LOST, game.Player1.PlayState);
			Assert.Equal(PlayState.LOST, game.Player2.PlayState);
		}
	}
}
