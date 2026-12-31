#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
// SabberStone is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
#endregion
using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.Actions
{
	public static partial class Generic
#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
	{
		public static Func<Controller, ICharacter, ICharacter, bool, bool, bool> AttackBlock
			=> delegate (Controller c, ICharacter source, ICharacter target, bool skipPrePhase, bool skipDeathPhase)
			{
				Game g = c.Game;
				if (source is Hero)
					c.NumHeroAttacksThisGame++;
				// An attack made inside another event (a trigger, a battlecry) gives that event's data back when it ends.
				EventMetaData outer = g.CurrentEventData;
				// An attack made by a start/end-of-turn trigger returns to that step.
				Step stepBefore = g.Step;

				if (skipPrePhase)
				{
					if (g.History)
					{
						g.PowerHistory.Add(PowerHistoryBuilder.BlockStart(BlockType.ATTACK, source.Id, "", -1, target.Id));

						g.ProposedAttacker = source.Id;
						g.ProposedDefender = target.Id;
					}
					g.CurrentEventData = new EventMetaData(source, target);
				}
				else if (!PreAttackPhase.Invoke(c, source, target))
					return false;

				// Random attacks ignore Taunt and Stealth after a legal declaration.
				if ((!source.IsSilenced && source[GameTag.FORGETFUL] > 0) ||
					source is Minion && c[GameTag.FORGETFUL] > 0)
				{
					var alternatives = c.Opponent.BoardZone.GetAll().Cast<ICharacter>()
						.Where(p => p != target && !p.ToBeDestroyed && p.Health > 0).ToList();
					if (target != c.Opponent.Hero && !(source is Character attacker && attacker.CantAttackHeroes) &&
						!(source is Minion rushing && rushing.AttackableByRush))
						alternatives.Add(c.Opponent.Hero);
					if (alternatives.Count > 0)
					{
						g.OnRandomHappened(true);
						if (g.Random.Next(2) == 0)
						{
							target = alternatives[g.Random.Next(alternatives.Count)];
							g.CurrentEventData.EventTarget = target;
							g.ProposedDefender = target.Id;
						}
					}
				}

				if (!OnAttackTrigger.Invoke(g, source, target))
				{
					// end block
					if (g.History)
						g.PowerHistory.Add(PowerHistoryBuilder.BlockEnd());
					if (!skipDeathPhase)
						g.DeathProcessingAndAuraUpdate();
					g.CurrentEventData = outer;
					return false;
				}
				Trigger.ValidateTriggers(g, source, SequenceType.Target);
				if (!AttackPhase.Invoke(c, source, skipDeathPhase))
				{
					// end block
					if (g.History)
						g.PowerHistory.Add(PowerHistoryBuilder.BlockEnd());
					if (!skipDeathPhase)
						g.DeathProcessingAndAuraUpdate();
					g.CurrentEventData = outer;
					return false;
				}
				// end block
				if (g.History)
					g.PowerHistory.Add(PowerHistoryBuilder.BlockEnd());

				g.TaskQueue.StartEvent();
				source.OnAfterAttackTrigger();
				if (source is Hero attackingHero)
					CardSets.Standard.TitanCardsGen.OnHeroAttack(attackingHero);
				g.TriggerManager.OnAfterAttackTrigger(source);
				g.ProcessTasks();
				g.TaskQueue.EndEvent();

				if (!skipDeathPhase)
					g.DeathProcessingAndAuraUpdate();
				g.CurrentEventData = outer;
				if (stepBefore == Step.MAIN_ACTION || stepBefore == Step.MAIN_COMBAT)
					g.NextStep = Step.MAIN_ACTION;
				else
					g.Step = stepBefore;

				return true;
			};

		private static Func<Controller, ICharacter, ICharacter, bool> PreAttackPhase
			=> delegate (Controller c, ICharacter source, ICharacter target)
			{
				if (c != source.Controller || c == target.Controller)
				{
					if (source[GameTag.AUTOATTACK] == 1)
						return true;
					c.Game.Log(LogLevel.ERROR, BlockType.ATTACK, "PreAttackPhase", !c.Game.Logging? "":"wrong controller in phase.");
					return false;
				}
				if (!source.CanAttack || !source.IsValidAttackTarget(target))
				{
					if (source[GameTag.AUTOATTACK] == 1)
						return true;
					c.Game.Log(LogLevel.ERROR, BlockType.ATTACK, "PreAttackPhase", !c.Game.Logging? "":"can't attack with this card.");
					return false;
				}
				var hero = source as Hero;

				c.Game.Log(LogLevel.INFO, BlockType.ATTACK, "PreAttackPhase", !c.Game.Logging? "":$"[PreAttackPhase]{source}[ATK:{source.AttackDamage}/HP:{source.Health}{(hero != null ? $"/ARM:{hero.Armor}" : "")}] " +
						$"{(hero?.Weapon != null ? $"[{hero.Weapon}[A:{hero.Weapon.AttackDamage}/D:{hero.Weapon.Durability}]] " : "")}is attacking " +
						$"{target}[ATK:{target.AttackDamage}/HP:{target.Health}].");

				// attack block
				if (c.Game.History)
				{
					c.Game.PowerHistory.Add(PowerHistoryBuilder.BlockStart(BlockType.ATTACK, source.Id, "", -1, target.Id));

					c.Game.ProposedAttacker = source.Id;
					c.Game.ProposedDefender = target.Id;
				}

				c.Game.CurrentEventData = new EventMetaData(source, target);

				return true;
			};

		private static Func<Game, ICharacter, ICharacter, bool> OnAttackTrigger
			=> delegate (Game g, ICharacter source, ICharacter target)
			{
				//if (g.History)
				//{

				//}
				source.IsAttacking = true;
				target.IsDefending = true;

				// Invoke onAttackTrigger
				//Trigger.ValidateTriggers(g, source, SequenceType.Attack);

				g.TaskQueue.StartEvent();
				source.Game.TriggerManager.OnAttackTrigger(source);
				g.ProcessTasks();
				g.TaskQueue.EndEvent();
				if (!source.IsAttacking || source.ToBeDestroyed || target.ToBeDestroyed || (source.Zone != null && source.Zone.Type != Zone.PLAY) ||
				    (target.Zone != null && target.Zone.Type != Zone.PLAY))
				{
					source.IsAttacking = false;
					target.IsDefending = false;

					g.Log(LogLevel.INFO, BlockType.ATTACK, "OnAttackTrigger",
						!g.Logging ? "" : "Oh shizzle, something died to the shizzeling of triggering ...");
					return false;
				}

				return true;
			};

		private static Func<Controller, ICharacter, bool, bool> AttackPhase
			=> delegate (Controller c, ICharacter source, bool noExhaustion)
			{
				Game game = c.Game;

				game.TaskQueue.StartEvent();
				game.TriggerManager.OnTargetTrigger(source);
				game.ProcessTasks();
				game.TaskQueue.EndEvent();

				var hero = source as Hero;
				var minion = source as Minion;
				//if (!game.IdEntityDic.TryGetValue(game.ProposedDefender, out IPlayable proposedDefender))
				//{
				//	game.Log(LogLevel.INFO, BlockType.ATTACK, "AttackPhase", !game.Logging? "":"target wasn't found by proposed defender call.");
				//	source.IsAttacking = false;
				//	source.IsDefending = false;
				//	return false;
				//}

				var target = (ICharacter) game.CurrentEventData.EventTarget;

				// Force the game into MAIN_COMBAT step!
				game.Step = Step.MAIN_COMBAT;

				// Save defender's attack as it might change after being damaged (e.g. enrage)
				var targetHero = target as Hero;
				int targetAttack = /*targetHero != null ? 0 : */target.AttackDamage;
				int sourceAttack = /*hero?.TotalAttackDamage ?? */source.AttackDamage;
				int defenderHealthBefore = target.Health;
				Minion[] adjacent = target is Minion defender &&
					((minion?.Card.Id == "DMF_070" || minion?.Card.Id == "CORE_SCH_605" || minion?.Card.Id == "SCH_605" || minion?.Card.Id == "JAM_004" ||
					  minion?.Card.DefinitionId == "CS3_021") && !minion.IsSilenced ||
					 hero?.Weapon?.Card.Id == "SCH_238" && hero.Weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0 ||
					 hero?.Weapon?.Card.DefinitionId == "BT_271" ||
					 hero?.Weapon != null && hero.Weapon.Card[(GameTag)90321] > 0)
					? defender.Controller.BoardZone.Where(m => m != defender && Math.Abs(m.ZonePosition - defender.ZonePosition) == 1).ToArray()
					: Array.Empty<Minion>();

				bool delayedCleave = minion?.Card.Id == "JAM_004" && !minion.IsSilenced;
				var lifestealHits = delayedCleave ? new System.Collections.Generic.List<int>() : null;
				// Damage can queue Freeze triggers. Resolve them after combat damage and before deaths.
				game.TaskQueue.StartEvent();
				int targetRealDamage = delayedCleave
					? ((Character)target).TakeDamage(source, sourceAttack, true)
					: target.TakeDamage(source, sourceAttack);
				if (delayedCleave) lifestealHits.Add(targetRealDamage);
				else foreach (Minion neighbour in adjacent) neighbour.TakeDamage(source, sourceAttack);
				bool targetDamaged = targetRealDamage > 0;
				CardSets.Standard.ServiceAceCardsGen.OnJormungarCombatDamage(minion, target,
					sourceAttack, defenderHealthBefore, targetRealDamage);

				// destroy target if attacker is poisonous
				if (targetDamaged && targetHero == null && (minion != null && minion.Poisonous || hero?.Weapon != null && hero.Weapon.Poisonous) && !target.ToBeDestroyed)
				{
					game.Log(LogLevel.VERBOSE, BlockType.ATTACK, "AttackPhase", !game.Logging? "":$"poisonous attacker has destroyed target.");
					target.Destroy();
				}

				// ignore damage from defenders with 0 attack
				if (targetAttack > 0)
				{
					int sourceRealDamage = source.TakeDamage(target, targetAttack);
					bool sourceDamaged = sourceRealDamage > 0;

					var targetMinion = target as Minion;

					// destroy source if defender is poisonous
					if (sourceDamaged && targetMinion != null && targetMinion.Poisonous && !source.ToBeDestroyed)
					{
						source.Destroy();
					}
				}

				CardSets.Standard.DarkmoonACardsGen.OnTramplingRhinoCombatDamage(
					minion, target, defenderHealthBefore, targetRealDamage);

				// Cleave damage and retaliation finish before the separate Lifesteal heals (Power.log).
				if (delayedCleave)
				{
					foreach (Minion neighbour in adjacent)
						lifestealHits.Add(neighbour.TakeDamage(source, sourceAttack, true));
					if (source.HasLifeSteal)
						foreach (int damage in lifestealHits)
							if (damage > 0) ApplyLifesteal(source, damage);
				}

				if (minion != null && minion.HasStealth)
					CardSets.Standard.CardEventCounters.OnStealthedAttack(minion);

				// Akama Prime is permanently Stealthed
				if (minion != null && minion.HasStealth && minion.Card.Id != "BT_713t")
				{
					minion.HasStealth = false;
				}

				// remove durability from weapon if hero attack
				if (hero?.Weapon != null && !hero.Weapon.IsImmune &&
					hero.Weapon.Card.Id != "AV_146" &&
					!CardSets.Standard.PerilsMechanicsCardsGen.ClimbingHookKeepsDurability(hero.Weapon))
				{
					//hero.Weapon.Durability -= hero.Weapon.Durability > 0 ? 1 : 0;
					hero.Weapon.Damage += 1;
				}

				//if (game.History)
				//{

				//}
				source.IsAttacking = false;
				target.IsDefending = false;

				int numAtk = source.NumAttacksThisTurn + 1;

				c.NumOptionsPlayedThisTurn++;
				if (minion != null)
					c.NumFriendlyMinionsThatAttackedThisTurn++;

				// set exhausted ...
				if (!noExhaustion && numAtk >= TitanMechanics.AttackAllowance(source))
				{
					game.Log(LogLevel.INFO, BlockType.ATTACK, "AttackPhase", !game.Logging? "":$"{source} is now exhausted.");
					source.IsExhausted = true;
				}

				source.NumAttacksThisTurn = numAtk;
				source.Controller[CardSets.Standard.LightOfTheNewMoonCardsGen.FriendlyAttacks]++;
				game.ProcessTasks();
				game.TaskQueue.EndEvent();

				game.Log(LogLevel.INFO, BlockType.ATTACK, "AttackPhase", !game.Logging? "":$"[AttackPhase]{source}[ATK:{source.AttackDamage}/HP:{source.Health}{(hero != null ? $"/ARM:{hero.Armor}" : "")}] " +
						$"{(hero?.Weapon != null ? $"[{hero.Weapon}[A:{hero.Weapon.AttackDamage}/D:{hero.Weapon.Durability}]] " : "")}attacked " +
						$"{target}[ATK:{target.AttackDamage}/HP:{target.Health}].");
				return true;
			};
	}
#pragma warning restore CS1591 // Missing XML comment for publicly visible type or member
}
