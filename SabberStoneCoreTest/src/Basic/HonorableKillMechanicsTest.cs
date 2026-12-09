// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	public sealed class HonorableKillMechanicsTest
	{
		[Fact]
		public void ExactLethalDamage_RaisesHonorableKillForDamageSource()
		{
			Game game = CreateGame();
			Minion source = AddMinion(game.Player1, "Wisp");
			Minion target = AddMinion(game.Player2, "Wisp");
			var observedSources = new List<IEntity>();
			game.TriggerManager.HonorableKillTrigger += observedSources.Add;

			target.TakeDamage(source, 1);

			Assert.Same(source, Assert.Single(observedSources));
			Assert.Same(game.CurrentPlayer, source.Controller);
		}

		[Fact]
		public void UnderOrOverDamage_DoesNotRaiseHonorableKill()
		{
			Game underGame = CreateGame();
			Minion underSource = AddMinion(underGame.Player1, "Wisp");
			Minion underTarget = AddMinion(underGame.Player2, "River Crocolisk");
			var underSources = new List<IEntity>();
			underGame.TriggerManager.HonorableKillTrigger += underSources.Add;

			underTarget.TakeDamage(underSource, 2);

			Assert.Empty(underSources);

			Game overGame = CreateGame();
			Minion overSource = AddMinion(overGame.Player1, "Wisp");
			Minion overTarget = AddMinion(overGame.Player2, "Wisp");
			var overSources = new List<IEntity>();
			overGame.TriggerManager.HonorableKillTrigger += overSources.Add;

			overTarget.TakeDamage(overSource, 2);

			Assert.Empty(overSources);
		}

		[Fact]
		public void FriendlyOrOffTurnDamage_DoesNotRaiseHonorableKill()
		{
			Game game = CreateGame();
			Minion friendlySource = AddMinion(game.Player1, "Wisp");
			Minion friendlyTarget = AddMinion(game.Player1, "Wisp");
			Minion offTurnSource = AddMinion(game.Player2, "Wisp");
			Minion offTurnTarget = AddMinion(game.Player1, "Wisp");
			var observedSources = new List<IEntity>();
			game.TriggerManager.HonorableKillTrigger += observedSources.Add;

			friendlyTarget.TakeDamage(friendlySource, 1);
			offTurnTarget.TakeDamage(offTurnSource, 1);

			Assert.Empty(observedSources);
		}

		[Fact]
		public void DivineShieldImmunityAndZeroDamage_DoNotRaiseHonorableKill()
		{
			Game game = CreateGame();
			Minion source = AddMinion(game.Player1, "Wisp");
			Minion shieldedTarget = AddMinion(game.Player2, "Argent Squire");
			Minion immuneTarget = AddMinion(game.Player2, "Wisp");
			Minion zeroDamageTarget = AddMinion(game.Player2, "Wisp");
			immuneTarget.IsImmune = true;
			var observedSources = new List<IEntity>();
			game.TriggerManager.HonorableKillTrigger += observedSources.Add;

			Assert.Equal(0, shieldedTarget.TakeDamage(source, 1));
			Assert.Equal(0, immuneTarget.TakeDamage(source, 1));
			Assert.Equal(0, zeroDamageTarget.TakeDamage(source, 0));

			Assert.Empty(observedSources);
			Assert.False(shieldedTarget.HasDivineShield);
			Assert.Equal(1, shieldedTarget.Health);
		}

		[Fact]
		public void PoisonousUnderdamageAndDestroy_DoNotRaiseHonorableKill()
		{
			Game game = CreateGame();
			Minion poisonousSource = AddMinion(game.Player1, "Wisp");
			Minion poisonedTarget = AddMinion(game.Player2, "River Crocolisk");
			Minion destroyedTarget = AddMinion(game.Player2, "Wisp");
			poisonousSource.Poisonous = true;
			var observedSources = new List<IEntity>();
			game.TriggerManager.HonorableKillTrigger += observedSources.Add;

			poisonedTarget.TakeDamage(poisonousSource, 1);
			destroyedTarget.Destroy();
			game.DeathProcessingAndAuraUpdate();

			Assert.Empty(observedSources);
			Assert.Contains(poisonedTarget, game.Player2.GraveyardZone);
			Assert.Contains(destroyedTarget, game.Player2.GraveyardZone);
		}

		[Fact]
		public void HonorableKillEvent_PrecedesDeathProcessing()
		{
			Game game = CreateGame();
			Minion source = AddMinion(game.Player1, "Wisp");
			Minion target = AddMinion(game.Player2, "Wisp");
			var observedEvents = new List<string>();
			game.TriggerManager.HonorableKillTrigger += _ => observedEvents.Add("honorable-kill");
			game.TriggerManager.DeathTrigger += entity =>
			{
				if (entity == target)
					observedEvents.Add("death");
			};

			target.TakeDamage(source, 1);
			Assert.Equal(new[] { "honorable-kill" }, observedEvents);

			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(new[] { "honorable-kill", "death" }, observedEvents);
		}

		[Fact]
		public void MultiTargetDamage_RaisesHonorableKillInBoardOrder()
		{
			Game game = CreateGame();
			Minion source = AddMinion(game.Player1, "Wisp");
			Minion firstTarget = AddMinion(game.Player2, "Wisp");
			Minion secondTarget = AddMinion(game.Player2, "Wisp");
			var lethalSnapshots = new List<int[]>();
			game.TriggerManager.HonorableKillTrigger += _ => lethalSnapshots.Add(new[]
			{
				firstTarget.Health,
				secondTarget.Health
			});
			ISimpleTask damageAllEnemies = new DamageTask(1, EntityType.OP_MINIONS);
			Controller controller = source.Controller;
			IPlayable sourcePlayable = source;
			IPlayable noTarget = null;

			game.TaskQueue.Execute(in damageAllEnemies, in controller, in sourcePlayable, in noTarget);

			Assert.Equal(2, lethalSnapshots.Count);
			Assert.Equal(new[] { 0, 1 }, lethalSnapshots[0]);
			Assert.Equal(new[] { 0, 0 }, lethalSnapshots[1]);
		}

		[Fact]
		public void SpellAndHeroWeaponDamage_ReportTheEffectCardAsSource()
		{
			Game game = CreateGame();
			var spell = (Spell)Entity.FromCard(game.Player1, Cards.FromName("Moonfire"));
			var weapon = (Weapon)Entity.FromCard(game.Player1, Cards.FromName("Fiery War Axe"));
			Minion spellTarget = AddMinion(game.Player2, "Wisp");
			Minion weaponTarget = AddMinion(game.Player2, "Wisp");
			game.Player1.Hero.AddWeapon(weapon);
			var observedSources = new List<IEntity>();
			game.TriggerManager.HonorableKillTrigger += observedSources.Add;

			spellTarget.TakeDamage(spell, 1);
			weaponTarget.TakeDamage(game.Player1.Hero, 1);

			Assert.Equal(new IEntity[] { spell, weapon }, observedSources);
		}

		[Fact]
		public void Clone_RebindsHonorableKillTriggerWithoutSharedState()
		{
			Game original = CreateGame();
			Minion originalSource = AddMinion(original.Player1, "River Crocolisk");
			Minion originalTarget = AddMinion(original.Player2, "Wisp");
			Minion opponentSource = AddMinion(original.Player2, "Wisp");
			new Trigger(TriggerType.HONORABLE_KILL)
			{
				TriggerSource = TriggerSource.SELF,
				SingleTask = new HealTask(1, EntityType.SOURCE)
			}.Activate(originalSource);
			originalSource.TakeDamage(opponentSource, 2);

			Game clone = original.Clone(resetRandomSeed: false);
			Minion cloneSource = clone.Player1.BoardZone[0];
			Minion cloneTarget = clone.Player2.BoardZone[0];

			Assert.NotNull(originalSource.ActivatedTrigger);
			Assert.NotNull(cloneSource.ActivatedTrigger);
			Assert.NotSame(originalSource.ActivatedTrigger, cloneSource.ActivatedTrigger);

			cloneTarget.TakeDamage(cloneSource, 1);

			Assert.Equal(1, originalSource.Health);
			Assert.Equal(2, cloneSource.Health);
			Assert.Equal(1, originalTarget.Health);
		}

		private static Minion AddMinion(Controller controller, string cardName)
		{
			var minion = (Minion)Entity.FromCard(controller, Cards.FromName(cardName));
			controller.BoardZone.Add(minion);
			return minion;
		}

		private static Game CreateGame()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = true,
				FillDecksPredictably = true,
				Shuffle = false
			});
			game.StartGame();
			return game;
		}
	}
}
