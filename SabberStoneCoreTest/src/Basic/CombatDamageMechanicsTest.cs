// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using System.Collections.Generic;
using Xunit;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Actions;

namespace SabberStoneCoreTest.Basic
{
	public class CombatDamageMechanicsTest
	{
		[Fact]
		public void Lifesteal_Heals_Full_Damage_Against_Hero_Armor()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.PRIEST,
				Player2HeroClass = CardClass.WARRIOR,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();

			// Enemy hero starts with 0 armor and 0 damage
			Assert.Equal(0, game.CurrentOpponent.Hero.Damage);
			game.CurrentOpponent.Hero.Armor = 5;
			Assert.Equal(5, game.CurrentOpponent.Hero.Armor);

			// Friendly hero is damaged (takes 5 damage -> 25 health)
			game.CurrentPlayer.Hero.Damage = 5;
			Assert.Equal(5, game.CurrentPlayer.Hero.Damage);

			// Friendly minion with Lifesteal: Acolyte of Agony (3/3 Lifesteal)
			Minion lifestealAttacker = game.ProcessCard<Minion>("Acolyte of Agony", asZeroCost: true);
			lifestealAttacker.HasCharge = true;
			Assert.True(lifestealAttacker.HasLifeSteal);
			Assert.Equal(3, lifestealAttacker.AttackDamage);

			// Attack enemy hero: 3 damage dealt to enemy hero (absorbed by armor: 5 -> 2)
			bool success = game.Process(MinionAttackTask.Any(game.CurrentPlayer, lifestealAttacker, game.CurrentOpponent.Hero));
			Assert.True(success);

			// Enemy hero armor reduced by 3 (from 5 to 2)
			Assert.Equal(2, game.CurrentOpponent.Hero.Armor);
			Assert.Equal(0, game.CurrentOpponent.Hero.Damage);

			// Lifesteal MUST heal for the 3 damage dealt to the enemy hero (Damage drops from 5 to 2)
			Assert.Equal(2, game.CurrentPlayer.Hero.Damage);
		}

		[Fact]
		public void Lifesteal_Zero_Damage_Against_DivineShield()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.PRIEST,
				Player2HeroClass = CardClass.PALADIN,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();

			// Friendly hero damaged
			game.CurrentPlayer.Hero.Damage = 5;

			// Enemy has Argent Squire (1/1 Divine Shield)
			game.EndTurn();
			Minion squire = game.ProcessCard<Minion>("Argent Squire", asZeroCost: true);
			Assert.True(squire.HasDivineShield);
			game.EndTurn();

			// Friendly minion with Lifesteal attacks Divine Shield minion
			Minion lifestealAttacker = game.ProcessCard<Minion>("Acolyte of Agony", asZeroCost: true);
			lifestealAttacker.HasCharge = true;

			bool success = game.Process(MinionAttackTask.Any(game.CurrentPlayer, lifestealAttacker, squire));
			Assert.True(success);

			// Divine shield removed, minion took 0 damage
			Assert.False(squire.HasDivineShield);
			Assert.Equal(0, squire.Damage);

			// Friendly hero was NOT healed because 0 damage was dealt
			Assert.Equal(5, game.CurrentPlayer.Hero.Damage);
		}

		[Fact]
		public void Poisonous_Destroys_Minion_On_NonAttack_Damage()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.PRIEST,
				Player2HeroClass = CardClass.WARRIOR,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();

			// Friendly minion with Poisonous: Stubborn Gastropod (1/2 Poisonous Taunt)
			Minion gastropod = game.ProcessCard<Minion>("Stubborn Gastropod", asZeroCost: true);
			Assert.True(gastropod.Poisonous);

			// Enemy minion with high health (e.g. Faceless Behemoth 10/10)
			game.EndTurn();
			Minion behemoth = game.ProcessCard<Minion>("Faceless Behemoth", asZeroCost: true);
			Assert.Equal(10, behemoth.Health);
			game.EndTurn();

			// Gastropod deals 1 NON-ATTACK damage via DamageTask to behemoth
			var damageTask = new DamageTask(1, EntityType.TARGET);
			damageTask.Process(game, game.CurrentPlayer, gastropod, behemoth);
			game.DeathProcessingAndAuraUpdate();

			// Behemoth took only 1 damage out of 10, but MUST BE DESTROYED due to Poisonous
			Assert.DoesNotContain(behemoth, game.CurrentOpponent.BoardZone);
			Assert.Contains(behemoth, game.CurrentOpponent.GraveyardZone);
		}

		[Fact]
		public void Poisonous_Does_Not_Destroy_On_DivineShield()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.PRIEST,
				Player2HeroClass = CardClass.PALADIN,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();

			Minion gastropod = game.ProcessCard<Minion>("Stubborn Gastropod", asZeroCost: true);

			game.EndTurn();
			Minion squire = game.ProcessCard<Minion>("Argent Squire", asZeroCost: true);
			Assert.True(squire.HasDivineShield);
			game.EndTurn();

			// 1 damage to Divine Shield
			var damageTask = new DamageTask(1, EntityType.TARGET);
			damageTask.Process(game, game.CurrentPlayer, gastropod, squire);
			game.DeathProcessingAndAuraUpdate();

			// Divine Shield popped, but Squire took 0 damage and must SURVIVE
			Assert.False(squire.HasDivineShield);
			Assert.Contains(squire, game.CurrentOpponent.BoardZone);
			Assert.DoesNotContain(squire, game.CurrentOpponent.GraveyardZone);
		}

		[Fact]
		public void Poisonous_Does_Not_Destroy_Hero()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.PRIEST,
				Player2HeroClass = CardClass.WARRIOR,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();

			Minion gastropod = game.ProcessCard<Minion>("Stubborn Gastropod", asZeroCost: true);
			gastropod.HasCharge = true;

			// Attack enemy hero with 1 attack poisonous minion
			bool success = game.Process(MinionAttackTask.Any(game.CurrentPlayer, gastropod, game.CurrentOpponent.Hero));
			Assert.True(success);
			game.DeathProcessingAndAuraUpdate();

			// Hero took 1 damage, but is NOT destroyed
			Assert.Equal(1, game.CurrentOpponent.Hero.Damage);
			Assert.False(game.CurrentOpponent.Hero.ToBeDestroyed);
			Assert.Equal(State.RUNNING, game.State);
		}

		[Fact]
		public void Taunt_Bypassed_When_Immune()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.PRIEST,
				Player2HeroClass = CardClass.WARRIOR,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();

			// Enemy summons Shieldbearer (0/4 Taunt) and Wisp (1/1 non-taunt)
			game.EndTurn();
			Minion shieldbearer = game.ProcessCard<Minion>("Shieldbearer", asZeroCost: true);
			Minion wisp = game.ProcessCard<Minion>("Wisp", asZeroCost: true);
			// Make the Taunt minion Immune
			shieldbearer.IsImmune = true;
			Assert.True(shieldbearer.HasTaunt);
			Assert.True(shieldbearer.IsImmune);
			game.EndTurn();

			Minion attacker = game.ProcessCard<Minion>("Bloodfen Raptor", asZeroCost: true);
			attacker.HasCharge = true;

			var validTargets = attacker.ValidAttackTargets.ToList();

			// Immune minion CANNOT be an attack target
			Assert.DoesNotContain(shieldbearer, validTargets);

			// Because Taunt minion is Immune, Taunt is bypassed: Wisp and Hero are valid targets!
			Assert.Contains(wisp, validTargets);
			Assert.Contains(game.CurrentOpponent.Hero, validTargets);
		}

		[Fact]
		public void Rush_Cannot_Target_Hero_When_No_Minions()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.WARRIOR,
				Player2HeroClass = CardClass.PRIEST,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();

			// Opponent has NO minions on board
			Assert.Empty(game.CurrentOpponent.BoardZone);

			// Play a minion with Rush on this turn: Rabid Worgen (3/3 Rush)
			Minion worgen = game.ProcessCard<Minion>("Rabid Worgen", asZeroCost: true);
			Assert.True(worgen.IsRush);
			Assert.True(worgen.AttackableByRush);

			// Worgen cannot attack Hero on turn played, and opponent has no minions
			Assert.False(worgen.HasAnyValidAttackTargets);
			Assert.False(worgen.CanAttack);
			Assert.Empty(worgen.ValidAttackTargets);
		}

		[Fact]
		public void Silence_Removes_Poisonous()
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

			Minion gastropod = game.ProcessCard<Minion>("Stubborn Gastropod", asZeroCost: true);
			Assert.True(gastropod.Poisonous);

			gastropod.Silence();

			// Silence must remove Poisonous
			Assert.False(gastropod.Poisonous);
		}
	}
}
