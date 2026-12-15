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
using Combat = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SoulFragmentCardsGen
	{
		private const string Fragment = "SCH_307t";
		private static readonly AttackTask ForcedAttack = new AttackTask(EntityType.SOURCE, EntityType.TARGET);

		private static readonly Dictionary<PlayReq, int> SpellMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> OptionalEnemyMinion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> OptionalCharacter = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["SCH_700"] = new CardDef(new Power { PowerTask = new AddCardTo(Fragment, EntityType.DECK, 2) });
			cards["SCH_701"] = new CardDef(SpellMinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(3, EntityType.TARGET, true), new AddCardTo(Fragment, EntityType.DECK, 2))
			});
			cards["SCH_703"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int fragments = controller.DeckZone.Count(card => card.Card.Id == Fragment);
					for (int i = 0; i < fragments && !controller.BoardZone.IsFull; i++)
						Combat.Summon(game, controller, source, Cards.FromId("SCH_703t"));
				})
			});
			cards["SCH_703t"] = new CardDef();
			cards["SCH_704"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					IPlayable fragment = controller.DeckZone.FirstOrDefault(card => card.Card.Id == Fragment);
					if (fragment == null)
						return;

					controller.GraveyardZone.Add(controller.DeckZone.Remove(fragment));
					Generic.AddEnchantmentBlock(game, Cards.FromId("SCH_704e"), (IPlayable)source, controller.Hero);
				})
			});
			cards["SCH_704e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(5)) { IsOneTurnEffect = true }
			});
			cards["SCH_710"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = new SummonTask("SCH_710t")
				}
			});
			cards["SCH_710t"] = new CardDef();
			cards["SCH_714"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PLAY_CARD)
				{
					TriggerSource = TriggerSource.ALL,
					Condition = new SelfCondition(playable => playable is Spell),
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (game.CurrentEventData?.EventSource is Spell spell)
							Enchantment.GetInstance(controller, (IPlayable)source, source, Cards.FromId("SCH_714e"))
								.CapturedCard = spell.Card;
					})
				}
			});
			cards["SCH_714e"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (target is Enchantment memory && memory.CapturedCard != null && !controller.DeckZone.IsFull)
						new AddCardTo(memory.CapturedCard, EntityType.DECK).Process(game, controller, source, null, stack);
				})
			});

			cards["SC_407"] = new CardDef(SpellMinionTarget, new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					Generic.AddEnchantmentBlock(game, Cards.FromId("SC_407e"), (IPlayable)source, target);
					StarshipMechanics.AddLaunchDiscount(controller, 2);
				})
			});
			cards["SC_407e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(1)) });
			cards["SC_408"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					Controller opponent = controller.Opponent;
					if (StarshipMechanics.Construction(controller) == null || opponent.HandZone.Count == 0)
						return;
					int cost = opponent.HandZone.Min(card => card.Cost);
					IPlayable[] cheapest = opponent.HandZone.Where(card => card.Cost == cost).ToArray();
					game.OnRandomHappened(cheapest.Length > 1);
					opponent.GraveyardZone.Add(opponent.HandZone.Remove(cheapest[game.Random.Next(cheapest.Length)]));
				})
			});
			cards["SC_413"] = SiegeTank(false);
			cards["SC_413t"] = SiegeTank(true);
			cards["SC_414"] = Thor(false);
			cards["SC_414t"] = Thor(true);
			cards["SC_752"] = new CardDef(OptionalEnemyMinion, new Power
			{
				PowerTask = new DestroyTask(EntityType.TARGET),
				Trigger = TemplarMerge()
			});
			cards["SC_671t1"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = ComplexTask.Create(new DamageTask(8, EntityType.OP_HERO), new DamageTask(2, EntityType.OP_MINIONS))
				}
			});
			cards["SC_756"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						for (int i = 0; i < 4 && !controller.BoardZone.IsFull && game.State == State.RUNNING &&
							!controller.Opponent.Hero.IsDead; i++)
						{
							Minion interceptor = Combat.Summon(game, controller, source, Cards.FromId("SC_756t"));
							if (interceptor?.Zone != controller.BoardZone || interceptor.IsDead)
								continue;
							List<ICharacter> enemies = Combat.Enemies(controller);
							if (enemies.Count == 0)
								break;
							game.OnRandomHappened(enemies.Count > 1);
							ForcedAttack.Process(game, controller, interceptor, enemies[game.Random.Next(enemies.Count)], stack);
						}
					})
				}
			});
			cards["SC_756t"] = new CardDef();
		}

		private static bool IsTemplar(IPlayable playable) =>
			playable.Card.Id == "SC_752" || playable.Card.Id == "SC_765";

		internal static Trigger TemplarMerge() => new Trigger(TriggerType.AFTER_PLAY_MINION)
		{
			TriggerSource = TriggerSource.FRIENDLY,
			Condition = new SelfCondition(IsTemplar),
			SingleTask = new CustomTask((game, controller, source, target, stack) =>
			{
				if (source is Minion first && first.Zone == controller.BoardZone &&
					game.CurrentEventData?.EventSource is Minion second &&
					second != first && second.Zone == controller.BoardZone && IsTemplar(second))
				{
					int position = second.ZonePosition;
					controller.SetasideZone.Add(controller.BoardZone.Remove(second));
					controller.SetasideZone.Add(controller.BoardZone.Remove(first));
					var archon = (Minion)Entity.FromCard(controller, Cards.FromId("SC_671t1"));
					Generic.SummonBlock(game, archon, Math.Min(position, controller.BoardZone.Count), second);
				}
			})
		};

		internal static void UpdateDeployment(IPlayable playable)
		{
			if (StarshipMechanics.Launches(playable.Controller) > 0 &&
				(playable.Card.Id == "SC_412" || playable.Card.Id == "SC_413" || playable.Card.Id == "SC_414"))
				Generic.ChangeEntityBlock(playable.Controller, playable, Cards.FromId(playable.Card.Id + "t"), false);
		}

		private static CardDef SiegeTank(bool deployed) => new CardDef(new Power
		{
			PowerTask = new CustomTask((game, controller, source, target, stack) =>
			{
				List<Minion> enemies = Combat.EnemyMinions(controller);
				if (enemies.Count == 0)
					return;
				game.OnRandomHappened(enemies.Count > 1);
				Minion victim = enemies[game.Random.Next(enemies.Count)];
				int excess = deployed ? Math.Max(0, 10 - victim.Health) : 0;
				Combat.Hit(source, victim, 10 - excess, false);
				if (excess > 0)
					Combat.Hit(source, controller.Opponent.Hero, excess, false);
			})
		});

		private static CardDef Thor(bool deployed) => new CardDef(OptionalCharacter, new Power
		{
			PowerTask = new CustomTask((game, controller, source, target, stack) =>
			{
				if (target is ICharacter character)
					Combat.Hit(source, character, 5, false);

				int repeats = deployed ? StarshipMechanics.Launches(controller) : 0;
				for (int i = 0; i < repeats && !controller.Opponent.Hero.IsDead; i++)
				{
					List<ICharacter> enemies = Combat.Enemies(controller);
					if (enemies.Count == 0)
						break;
					game.OnRandomHappened(enemies.Count > 1);
					Combat.Hit(source, enemies[game.Random.Next(enemies.Count)], 5, false);
				}
			})
		});
	}
}
