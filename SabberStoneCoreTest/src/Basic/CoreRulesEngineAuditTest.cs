// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Actions;
using SabberStoneCoreTest.CardSets.Standard;

namespace SabberStoneCoreTest.Basic
{
	public class CoreRulesEngineAuditTest
	{
		[Fact]
		public void FailClosed_UnimplementedCard_RejectedAndExcludedFromOptions()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();
			game.CurrentPlayer.BaseMana = 10;

			// Find an unimplemented card in the catalog
			Card unimplementedCard = Cards.All.FirstOrDefault(c => !c.Implemented && c.Type == CardType.MINION);
			Assert.NotNull(unimplementedCard);
			Assert.False(unimplementedCard.Implemented);

			// Add unimplemented card directly to hand
			IPlayable playable = Entity.FromCard(game.CurrentPlayer, unimplementedCard, zone: game.CurrentPlayer.HandZone);
			Assert.Contains(playable, game.CurrentPlayer.HandZone);

			// 1. Must NOT be generated in legal options
			List<PlayerTask> options = game.CurrentPlayer.Options(skipPrePhase: false);
			bool appearsInOptions = options.OfType<PlayCardTask>().Any(p => p.Source == playable);
			Assert.False(appearsInOptions, "Unimplemented card must not appear in Options()");

			// 2. Direct execution of PlayCardTask must be rejected (fail-closed)
			int manaBefore = game.CurrentPlayer.RemainingMana;
			int handCountBefore = game.CurrentPlayer.HandZone.Count;
			int boardCountBefore = game.CurrentPlayer.BoardZone.Count;

			bool success = game.Process(PlayCardTask.Any(game.CurrentPlayer, playable));
			Assert.False(success, "PlayCardTask must return false for unimplemented card");

			// 3. State must be preserved (fail-closed, no partial execution)
			Assert.Equal(manaBefore, game.CurrentPlayer.RemainingMana);
			Assert.Equal(handCountBefore, game.CurrentPlayer.HandZone.Count);
			Assert.Equal(boardCountBefore, game.CurrentPlayer.BoardZone.Count);
			Assert.Contains(playable, game.CurrentPlayer.HandZone);
		}

		[Fact]
		public void RNG_Determinism_SameSeed_ProducesIdenticalSequence()
		{
			// Initialize two independent games with the same seed
			var game1 = new Game(new GameConfig
			{
				RandomSeed = 424242,
				StartPlayer = 1,
				Player1HeroClass = CardClass.PRIEST,
				Player2HeroClass = CardClass.WARRIOR,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game1.StartGame();

			var game2 = new Game(new GameConfig
			{
				RandomSeed = 424242,
				StartPlayer = 1,
				Player1HeroClass = CardClass.PRIEST,
				Player2HeroClass = CardClass.WARRIOR,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game2.StartGame();

			// Generate 100 random values from both games
			for (int i = 0; i < 100; i++)
			{
				int val1 = game1.Random.Next(1000);
				int val2 = game2.Random.Next(1000);
				Assert.Equal(val1, val2);
			}
		}

		[Fact]
		public void RNG_Clone_PreservesState_WhenResetRandomSeedIsFalse()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 98765,
				StartPlayer = 1,
				Player1HeroClass = CardClass.HUNTER,
				Player2HeroClass = CardClass.DRUID,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();

			// Advance RNG by 10 calls
			for (int i = 0; i < 10; i++) game.Random.Next();

			// Clone with resetRandomSeed: false (preserves PRNG state)
			Game clonePreserved = game.Clone(resetRandomSeed: false);

			// Next 50 random numbers must match exactly
			for (int i = 0; i < 50; i++)
			{
				int origVal = game.Random.Next(1000);
				int cloneVal = clonePreserved.Random.Next(1000);
				Assert.Equal(origVal, cloneVal);
			}

			// Clone with resetRandomSeed: true (upstream default, re-seeds randomly)
			Game cloneDiverged = game.Clone(resetRandomSeed: true);
			bool anyDiverged = false;
			for (int i = 0; i < 20; i++)
			{
				if (game.Random.Next(1000) != cloneDiverged.Random.Next(1000))
				{
					anyDiverged = true;
					break;
				}
			}
			Assert.True(anyDiverged, "resetRandomSeed: true must diverge from source RNG");
		}

		[Fact]
		public void QueueOrder_SimultaneousDeaths_ExecuteDeathrattlesInOrderOfPlay()
		{
			CheckDeathrattleOrder("FP1_001", "EX1_029", 28);
			CheckDeathrattleOrder("EX1_029", "FP1_001", 29);
		}

		private static void CheckDeathrattleOrder(string firstId, string secondId, int expectedEnemyHealth)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Minion first = FixtureGameBuilder.PlayMinion(game, firstId);
			Minion second = FixtureGameBuilder.PlayMinion(game, secondId);

			CardPlayTestHelper.PlayFromHand(game, "CS2_062");

			Assert.Equal(expectedEnemyHealth, game.Player2.Hero.Health);
			Assert.Empty(game.Player1.BoardZone);
			Assert.Same(game.Player1.GraveyardZone, first.Zone);
			Assert.Same(game.Player1.GraveyardZone, second.Zone);
		}

		[Fact]
		public void HandFull_DrawnCardBurntToGraveyard()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();

			// Fill player hand to MaxHandSize (10)
			while (!game.CurrentPlayer.HandZone.IsFull)
			{
				Generic.Draw(game.CurrentPlayer);
			}
			Assert.Equal(10, game.CurrentPlayer.HandZone.Count);
			int graveyardBefore = game.CurrentPlayer.GraveyardZone.Count;

			// Draw 11th card -> must be burnt to graveyard
			IPlayable drawn = Generic.Draw(game.CurrentPlayer);
			Assert.NotNull(drawn);
			Assert.Equal(10, game.CurrentPlayer.HandZone.Count);
			Assert.Equal(graveyardBefore + 1, game.CurrentPlayer.GraveyardZone.Count);
			Assert.Contains(drawn, game.CurrentPlayer.GraveyardZone);
		}

		[Fact]
		public void BoardFull_MinionPlayBlockedAndSummonsCapAtSeven()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.PALADIN,
				Player2HeroClass = CardClass.PALADIN,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();
			game.CurrentPlayer.BaseMana = 10;

			// Fill board with 7 Wisps
			for (int i = 0; i < 7; i++)
			{
				game.ProcessCard<Minion>("Wisp");
			}
			Assert.Equal(7, game.CurrentPlayer.BoardZone.Count);
			Assert.True(game.CurrentPlayer.BoardZone.IsFull);

			// Attempting to play an 8th minion must be rejected by PrePlayPhase
			Minion extraMinion = (Minion)Entity.FromCard(game.CurrentPlayer, Cards.FromName("Bloodfen Raptor"), zone: game.CurrentPlayer.HandZone);
			bool success = game.Process(PlayCardTask.Minion(game.CurrentPlayer, extraMinion));
			Assert.False(success, "Cannot play minion to full board");
			Assert.Equal(7, game.CurrentPlayer.BoardZone.Count);

			// Direct SummonTask on full board must not increase board beyond 7
			new SummonTask("CS2_231").Process(game, game.CurrentPlayer, game.CurrentPlayer.Hero, null); // Wisp
			Assert.Equal(7, game.CurrentPlayer.BoardZone.Count);
		}

		[Fact]
		public void Silence_RemovesEnchantmentsStatBuffsAndKeywords()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.PRIEST,
				Player2HeroClass = CardClass.PRIEST,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();
			game.CurrentPlayer.BaseMana = 10;

			// Play Leper Gnome (2/1 with Deathrattle)
			Minion leper = game.ProcessCard<Minion>("Leper Gnome", asZeroCost: true);
			Assert.True(leper.HasDeathrattle);

			// Buff with Power Word: Shield (+2 Health) and give Taunt/Divine Shield
			game.ProcessCard("Power Word: Shield", leper, asZeroCost: true);
			leper.HasTaunt = true;
			leper.HasDivineShield = true;
			Assert.Equal(3, leper.Health);
			Assert.True(leper.HasTaunt);
			Assert.True(leper.HasDivineShield);

			// Silence the minion
			game.ProcessCard("Silence", leper, asZeroCost: true);

			// Verify reset to base card stats and keywords removed
			Assert.Equal(leper.Card.Health, leper.Health); // resets to 1
			Assert.Equal(leper.Card.ATK, leper.AttackDamage); // resets to 2
			Assert.False(leper.HasTaunt);
			Assert.False(leper.HasDivineShield);
			Assert.False(leper.HasDeathrattle);

			// Destroy silenced minion: its Deathrattle must NOT trigger (enemy hero damage unchanged)
			int enemyHeroDamageBefore = game.CurrentOpponent.Hero.Damage;
			leper.Destroy();
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(enemyHeroDamageBefore, game.CurrentOpponent.Hero.Damage);
		}

		[Fact]
		public void Transform_ReplacesMinionAndClearsOldEffects()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();
			game.CurrentPlayer.BaseMana = 10;

			// Play Leper Gnome (2/1 Deathrattle) at position 0
			Minion leper = game.ProcessCard<Minion>("Leper Gnome", asZeroCost: true);
			Assert.Equal(1, game.CurrentPlayer.BoardZone.Count);

			// Polymorph Leper Gnome into 1/1 Sheep (CS2_tk1)
			game.ProcessCard("Polymorph", leper, asZeroCost: true);

			// Minion at position 0 must now be a Sheep
			Assert.Equal(1, game.CurrentPlayer.BoardZone.Count);
			Minion sheep = game.CurrentPlayer.BoardZone[0];
			Assert.Equal("CS2_tk1", sheep.Card.Id);
			Assert.Equal(1, sheep.AttackDamage);
			Assert.Equal(1, sheep.Health);
			Assert.False(sheep.HasDeathrattle);

			// Killing the Sheep does NOT trigger Leper Gnome's deathrattle
			int enemyHeroDamageBefore = game.CurrentOpponent.Hero.Damage;
			sheep.Destroy();
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(enemyHeroDamageBefore, game.CurrentOpponent.Hero.Damage);
		}

		[Fact]
		public void CostModifiers_SpellCostReductionDownToZero()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();
			game.CurrentPlayer.BaseMana = 10;

			// Frostbolt costs 2 base
			Spell frostbolt = (Spell)Entity.FromCard(game.CurrentPlayer, Cards.FromName("Frostbolt"), zone: game.CurrentPlayer.HandZone);
			Assert.Equal(2, frostbolt.Cost);

			// The historical Apprentice can reduce spells to zero.
			CardSets.Standard.CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_608");
			Assert.Equal(1, frostbolt.Cost);

			CardSets.Standard.CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_608");
			Assert.Equal(0, frostbolt.Cost);

			CardSets.Standard.CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_608");
			Assert.Equal(0, frostbolt.Cost);
		}

		[Fact]
		public void TargetResolver_DamagedEnemyMinionPredicate()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.WARRIOR,
				Player2HeroClass = CardClass.WARRIOR,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();
			game.CurrentPlayer.BaseMana = 10;

			// Friendly minion (undamaged)
			Minion friendlyUndamaged = game.ProcessCard<Minion>("Bloodfen Raptor", asZeroCost: true);
			// Friendly minion (damaged)
			Minion friendlyDamaged = game.ProcessCard<Minion>("Bloodfen Raptor", asZeroCost: true);
			friendlyDamaged.Damage = 1;

			// Switch turn to summon enemy minions
			game.EndTurn();
			Minion enemyUndamaged = game.ProcessCard<Minion>("Bloodfen Raptor", asZeroCost: true);
			Minion enemyDamaged = game.ProcessCard<Minion>("Bloodfen Raptor", asZeroCost: true);
			enemyDamaged.Damage = 1;
			game.EndTurn();

			// Card in hand: Execute (Destroy a damaged enemy minion)
			Spell execute = (Spell)Entity.FromCard(game.CurrentPlayer, Cards.FromName("Execute"), zone: game.CurrentPlayer.HandZone);

			// Validate targeting
			Assert.False(execute.IsValidPlayTarget(friendlyUndamaged), "Execute cannot target friendly undamaged minion");
			Assert.False(execute.IsValidPlayTarget(friendlyDamaged), "Execute cannot target friendly damaged minion (REQ_ENEMY_TARGET)");
			Assert.False(execute.IsValidPlayTarget(enemyUndamaged), "Execute cannot target enemy undamaged minion (REQ_DAMAGED_TARGET)");
			Assert.True(execute.IsValidPlayTarget(enemyDamaged), "Execute CAN target enemy damaged minion");

			// Play Execute on enemyDamaged -> successfully destroyed
			bool success = game.Process(PlayCardTask.SpellTarget(game.CurrentPlayer, execute, enemyDamaged));
			Assert.True(success);
			Assert.True(enemyDamaged.IsDead);
		}

		[Fact]
		public void ParallelSimulation_NoSharedStateCorruption()
		{
			// Run 20 game simulations in parallel across thread pool
			Parallel.For(0, 20, i =>
			{
				var game = new Game(new GameConfig
				{
					RandomSeed = 1000 + i,
					StartPlayer = 1,
					Player1HeroClass = CardClass.MAGE,
					Player2HeroClass = CardClass.WARRIOR,
					FillDecks = true,
					FillDecksPredictably = true
				});
				game.StartGame();
				game.CurrentPlayer.BaseMana = 10;

				for (int step = 0; step < 5; step++)
				{
					Minion m = game.ProcessCard<Minion>("Wisp");
					Assert.NotNull(m);
					Assert.Equal(step + 1, game.CurrentPlayer.BoardZone.Count);
				}

				Game clone = game.Clone(resetRandomSeed: false);
				Assert.Equal(game.CurrentPlayer.BoardZone.Count, clone.CurrentPlayer.BoardZone.Count);
			});
		}
	}
}
