// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using static SabberStoneCore.Enchants.Enchants;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Behaviour for the Return of the Lich King Death Knight minions in the
	/// pinned card build.  The metadata rows are intentionally kept separate;
	/// this file only supplies executable powers for those rows.
	/// </summary>
	public static partial class DeathKnightCardsGen
	{
		private const int FrostSpellSchool = 3;

		static partial void AddMinions(IDictionary<string, CardDef> cards)
		{
			// The token rows are registered by DeathKnightCardsGen.AddAll.  Keeping
			// them out of this method also prevents duplicate dictionary entries.
			cards.Add("RLK_061", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (controller.BoardZone.IsFull)
							return;
						if (controller.SpendUpToCorpses(1) != 1)
							return;
						Minion footman = Entity.FromCard(controller, Cards.FromId("RLK_061t")) as Minion;
						if (footman != null)
							Generic.SummonBlock.Invoke(game, footman, controller.BoardZone.Count, source);
					})
				}
			}));

			cards.Add("RLK_062", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT),
					new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT))
			}));

			cards.Add("RLK_083", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsSpell,
					SingleTask = ComplexTask.DamageRandomTargets(2, EntityType.ENEMIES, 1)
				}
			}));

			cards.Add("RLK_110", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (!(source is ICharacter character))
						return;
					int frostSpells = controller.HandZone.Count(p => p.Card.Type == CardType.SPELL &&
						p.Card[GameTag.SPELL_SCHOOL] == FrostSpellSchool);
					if (frostSpells > 0)
						Effects.Attack_N(frostSpells).ApplyTo(character);
				})
			}));

			cards.Add("RLK_120", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new IncludeTask(EntityType.DECK),
					new FilterStackTask(SelfCondition.IsMinion),
					new RandomTask(1, EntityType.STACK),
					new RemoveFromDeck(EntityType.STACK),
					new CustomTask((game, controller, source, target, stack) => controller.GainCorpses(4)))
			}));

			cards.Add("RLK_121", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.MINIONS,
					Condition = SelfCondition.IsRace(Race.UNDEAD),
					SingleTask = ComplexTask.DrawCardTask()
				}
			}));

			cards.Add("RLK_223", new CardDef(new Power
			{
				PowerTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 2),
				DeathrattleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 2)
			}));

			// Native helper enchantments used by Blightfang and Mograine.  They are
			// metadata-only rows, but their powers must be registered before the
			// enchantments are attached at runtime.
			cards.Add("RLK_225e", new CardDef(new Power
			{
				DeathrattleTask = new SummonOpTask("RLK_118t3")
			}));

			cards.Add("RLK_225", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (!(source is IPlayable creator))
						return;
					Card infection = Cards.FromId("RLK_225e");
					foreach (Minion minion in controller.Opponent.BoardZone.GetAll().ToArray())
						if (!minion.Untouchable)
							Generic.AddEnchantmentBlock(game, infection, creator, minion);
				})
			}));

			cards.Add("RLK_503", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) => controller.GainCorpses(1))
			}));

			cards.Add("RLK_504", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (controller.BoardZone.IsFull)
						return;
					int spent = controller.SpendUpToCorpses(10);
					if (spent == 0)
						return;
					Minion groom = Entity.FromCard(controller, Cards.FromId("RLK_506t")) as Minion;
					if (groom == null)
						return;
					groom.AttackDamage = spent;
					groom.Health = spent;
					Generic.SummonBlock.Invoke(game, groom, controller.BoardZone.Count, source);
				})
			}));

			cards.Add("RLK_505", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int spent = controller.SpendUpToCorpses(5);
					for (int i = 0; i < spent; i++)
					{
						List<ICharacter> enemies = IncludeTask.GetEntities(EntityType.ENEMIES, controller, source, target, null)
							.OfType<ICharacter>()
							.Where(p => !p.ToBeDestroyed && !p.Card.Untouchable)
							.ToList();
						if (enemies.Count == 0)
							break;
						ICharacter enemy = enemies[game.Random.Next(enemies.Count)];
						game.OnRandomHappened(true);
						Generic.DamageCharFunc.Invoke((IPlayable)source, enemy, 2, false);
					}
				})
			}));

			cards.Add("RLK_506", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int slots = 7 - controller.BoardZone.Count;
					int spent = controller.SpendUpToCorpses(Math.Min(6, Math.Max(0, slots)));
					for (int i = 0; i < spent && !controller.BoardZone.IsFull; i++)
					{
						Minion footman = Entity.FromCard(controller, Cards.FromId("RLK_061t")) as Minion;
						if (footman == null)
							break;
						Generic.SummonBlock.Invoke(game, footman, controller.BoardZone.Count, source);
					}
				})
			}));

			cards.Add("RLK_511", new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.DrawFromDeck(1,
					SelfCondition.IsSpell,
					new SelfCondition(p => p.Card[GameTag.SPELL_SCHOOL] == FrostSpellSchool))
			}));

			cards.Add("RLK_706e3", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = false,
					SingleTask = new DamageTask(3, EntityType.OP_HERO)
				}
			}));

			cards.Add("RLK_706", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (source is IPlayable creator)
						Generic.AddEnchantmentBlock(game, Cards.FromId("RLK_706e3"), creator, controller.Hero);
				})
			}));

			cards.Add("RLK_708", new CardDef(new Power
			{
				PowerTask = ComplexTask.DrawCardTask(),
				DeathrattleTask = ComplexTask.DrawCardTask()
			}));

			cards.Add("RLK_711", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					// Choose a hand minion after playing the body. Native requirements
					// are empty; board-target requirements would suppress this choice.
					var handMinions = controller.HandZone
						.Where(p => p is Minion)
						.ToList();
					if (handMinions.Count == 0)
						return;

					Generic.QueueChoice(controller, new Choice(controller)
					{
						ChoiceType = ChoiceType.GENERAL,
						ChoiceAction = ChoiceAction.STACK,
						Choices = handMinions.Select(p => p.Id).ToList(),
						SourceId = source.Id,
						AfterChooseTask = new CustomTask((choiceGame, choiceController, choiceSource, choiceTarget, choiceStack) =>
						{
							if (choiceSource is ICharacter chosenSource && choiceTarget is Minion chosenTarget &&
								chosenTarget.Controller == choiceController && chosenTarget.Zone?.Type == Zone.HAND)
								Effects.Attack_N(chosenSource.AttackDamage).ApplyTo(chosenTarget);
						})
					});
				})
			}));

			cards.Add("RLK_958", new CardDef(
				new Dictionary<PlayReq, int>
				{
					{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
					{ PlayReq.REQ_FRIENDLY_TARGET, 0 },
					{ PlayReq.REQ_MINION_TARGET, 0 },
					{ PlayReq.REQ_TARGET_WITH_RACE, (int)Race.UNDEAD }
				},
				new Power
				{
					PowerTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (target is ICharacter character)
							Effects.Attack_N(2).ApplyTo(character);
					})
				}));

			cards.Add("RLK_713", new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new IncludeTask(EntityType.HAND),
					new FilterStackTask(SelfCondition.IsSpell,
						new SelfCondition(p => p.Card[GameTag.SPELL_SCHOOL] == FrostSpellSchool)),
					new CopyTask(EntityType.STACK, Zone.HAND))
			}));

			cards.Add("RLK_720", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = false,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (!(source is Minion attacker) || attacker.ToBeDestroyed)
							return;
						ICharacter[] enemies = IncludeTask.GetEntities(EntityType.ENEMIES, controller, source, target, null)
							.OfType<ICharacter>()
							.Where(p => !p.ToBeDestroyed && !p.Card.Untouchable)
							.ToArray();
						if (enemies.Length == 0)
							return;
						int lowestHealth = enemies.Min(p => p.Health);
						ICharacter[] lowestHealthEnemies = enemies
							.Where(p => p.Health == lowestHealth)
							.ToArray();
						ICharacter victim = lowestHealthEnemies.Length == 1
							? lowestHealthEnemies[0]
							: lowestHealthEnemies[game.Random.Next(lowestHealthEnemies.Length)];
						if (lowestHealthEnemies.Length > 1)
							game.OnRandomHappened(true);
						Generic.AttackBlock.Invoke(controller, attacker, victim, true, false);
					})
				}
			}));

			cards.Add("RLK_731", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (!controller.TrySpendCorpses(2))
						return;
					foreach (IPlayable card in controller.HandZone.Where(p => p is Minion).ToArray())
						Effects.Attack_N(2).ApplyTo(card);
				})
			}));

			cards.Add("RLK_741", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int enemyCount = controller.Opponent.BoardZone.Count(m => m != null && !m.Untouchable && !m.ToBeDestroyed);
					foreach (Minion minion in controller.BoardZone.GetAll().Where(m => m != source).ToArray())
						if (!minion.Untouchable)
							minion.Destroy();
					foreach (Minion minion in controller.Opponent.BoardZone.GetAll().Where(m => !m.Untouchable).ToArray())
						minion.Destroy();
					controller.GainCorpses(enemyCount);
				})
			}));

			cards.Add("RLK_745", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = false,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (controller.BoardZone.IsFull || !controller.TrySpendCorpses(4))
							return;
						new SummonCopyTask(EntityType.SOURCE).Process(in game, in controller, in source, in target, in stack);
					})
				}
			}));
		}
	}
}
