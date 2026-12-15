// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class AlteracCardsGen
	{
		private const int Fire = 2;
		private const int Frost = 3;
		private const int Fel = 7;
		private const GameTag MammothThawed = (GameTag)116001;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["AV_100"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					var minions = controller.DeckZone.OfType<Minion>().ToArray();
					int cost = ((Playable)source).PlayedCost;
					if (!controller.BoardZone.IsFull && minions.Length > 0 && minions.All(m => m.Cost < cost))
						SummonFromZone(game, source, Pick(game, minions));
				})
			});
			cards["AV_101"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.DrawFromDeck(1, TheUnseenAtlasDrawCardsGen.IsSpellSchool(Frost))
			});
			cards["AV_127"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = TheUnseenAtlasDrawCardsGen.IsSpellSchool(Frost),
					SingleTask = new AddEnchantmentTask("AV_127e", EntityType.SOURCE)
				}
			});
			cards["AV_127e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
			cards["AV_128"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.SELF, new Effect(GameTag.FROZEN, EffectOperator.SET, 1))
				{
					Condition = new SelfCondition(minion => minion[MammothThawed] == 0)
				},
				Trigger = new Trigger(TriggerType.SPELL_CAST_RESOLVED)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = TheUnseenAtlasDrawCardsGen.IsSpellSchool(Fire),
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						source[MammothThawed] = 1;
						((Minion)source).OngoingEffect?.Remove();
						((Minion)source).IsFrozen = false;
					})
				}
			});
			cards["AV_129"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new AddEnchantmentTask("AV_129e", EntityType.MINIONS)
				}
			});
			cards["AV_129e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });
			cards["AV_142t"] = new CardDef(new Power { PowerTask = new CustomTask(Ivus) });
			cards["AV_201"] = new CardDef(new Power { ComboTask = new AddEnchantmentTask("AV_201e", EntityType.SOURCE) });
			cards["AV_201e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) });
			cards["AV_219"] = new CardDef(new Power { PowerTask = new AddCardTo("AV_219t", EntityType.HAND, 2) });
			cards["AV_219t"] = new CardDef();
			cards["AV_223"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					var minions = controller.DeckZone.OfType<Minion>().ToArray();
					int cost = ((Playable)source).PlayedCost;
					if (minions.All(m => m.Cost > cost))
						foreach (Minion minion in minions)
							Generic.AddEnchantmentBlock(game, Cards.FromId("AV_223e"), (IPlayable)source, minion);
				})
			});
			cards["AV_223e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(3)) });
			cards["AV_238"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.OP_MINIONS,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						var attacker = (Minion)source;
						if (target is Minion victim && victim.Zone?.Type == Zone.PLAY && !victim.Untouchable &&
							!victim.ToBeDestroyed && !attacker.ToBeDestroyed && attacker.AttackDamage > 0)
							Generic.AttackBlock(controller, attacker, victim, true, false);
					})
				}
			});
			cards["AV_250"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
			}, new Power { PowerTask = new CustomTask(SnowballFight) });
			cards["AV_251"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.FROZEN)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = new DamageTask(3, EntityType.TARGET)
				}
			});
			cards["AV_256"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (Minion minion in controller.HandZone.Concat(controller.Opponent.HandZone).OfType<Minion>())
						Generic.AddEnchantmentBlock(game, Cards.FromId("AV_256e"), (IPlayable)source,
							minion, minion.Health, minion.AttackDamage);
				})
			});
			cards["AV_256e"] = new CardDef(new Power { Enchant = Enchants.Enchants.SetAttackHealthScriptTag });
			cards["AV_261"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
					SingleTask = new AddEnchantmentTask("AV_261e", EntityType.SOURCE)
				}
			});
			cards["AV_261e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });
			cards["AV_262"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, new SelfCondition(minion => minion.Controller.HandZone
						.Any(card => card is Minion && card.Card.IsRace(Race.DEMON) && card.Cost >= 5))),
					new FlagTask(true, new AddEnchantmentTask("AV_262e2", EntityType.SOURCE)))
			});
			cards["AV_262e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) });
			cards["AV_264"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						var demons = controller.HandZone.OfType<Minion>().Where(m => m.IsRace(Race.DEMON)).ToArray();
						if (!controller.BoardZone.IsFull && demons.Length > 0)
							SummonFromZone(game, source, Pick(game, demons));
					}),
					RemoveAfterTriggered = true
				}
			});
			cards["AV_267"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					var demons = controller.DeckZone.OfType<Minion>().Where(m => m.IsRace(Race.DEMON)).ToArray();
					if (demons.Length == 0 || source.Zone?.Type != Zone.PLAY)
						return;
					var copy = (Minion)Generic.Copy(controller, source, Pick(game, demons), Zone.PLAY, summon: false);
					Generic.AddEnchantmentBlock(game, Cards.FromId("AV_267e2"), (IPlayable)source, copy);
					controller.BoardZone.Replace((Minion)source, copy);
					if (ReferenceEquals(game.CurrentEventData?.EventSource, source))
						game.CurrentEventData.EventSource = copy;
				})
			});
			cards["AV_267e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(6)) });
			cards["AV_277"] = new CardDef(new Power { PowerTask = new AddCardTo("AV_316t4", EntityType.DECK, 4) });
			cards["AV_316t4"] = new CardDef(new Power
			{
				PowerTask = new SummonTask("AV_316t"),
				TopdeckTask = new CustomTask((game, controller, source, target, stack) =>
				{
					var rift = (Spell)source;
					controller.SetasideZone.Remove(rift);
					game.TaskQueue.StartEvent();
					Generic.CastSpell(controller, game, rift, null, 0);
					game.TaskQueue.EndEvent();
					Generic.Draw(controller);
				})
			});
			cards["AV_316t"] = new CardDef();
			cards["AV_281"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					Spell spell = DrawSpell(game, controller);
					// Each marked damage value receives the bonus before the hit.
					int damage = Generic.SpellDamageAmount((Spell)source, 2);
					if (spell?.Card[GameTag.SPELL_SCHOOL] == Fel)
						damage += Generic.SpellDamageAmount((Spell)source, 1);
					new DamageTask(damage, EntityType.ENEMIES).Process(game, controller, source, target);
				})
			});
			cards["AV_284"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					var minion = (Minion)source;
					Spell first = DrawSpell(game, controller);
					if (first == null)
						return;
					int firstCost = first.Cost;
					Generic.AddEnchantmentBlock(game, Cards.FromId("AV_284e"), minion, first, minion.AttackDamage);
					Generic.AddEnchantmentBlock(game, Cards.FromId("AV_284e2"), minion, minion, firstCost);
					Spell second = DrawSpell(game, controller);
					if (second == null)
						return;
					int secondCost = second.Cost;
					Generic.AddEnchantmentBlock(game, Cards.FromId("AV_284e"), minion, second, minion.Health);
					Generic.AddEnchantmentBlock(game, Cards.FromId("AV_284e3"), minion, minion, secondCost);
				})
			});
			cards["AV_284e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } });
			cards["AV_284e2"] = new CardDef(new Power { Enchant = Enchants.Enchants.SetAttackScriptTag });
			cards["AV_284e3"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(0)) { UseScriptTag = true } });
			cards["AV_291"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(minion => minion.Controller.NumBeastSummonedThisGame)
			});
			cards["AV_294"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("AV_294e", EntityType.MINIONS_NOSOURCE),
					new AddEnchantmentTask("AV_294e", EntityType.HERO))
			});
			cards["AV_294e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) { IsOneTurnEffect = true } });
			cards["AV_296"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("AV_296e", EntityType.CONTROLLER) });
			cards["AV_296e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Condition = SelfCondition.IsChooseOneCard,
					RemoveTrigger = (TriggerType.PLAY_CARD, SelfCondition.IsChooseOneCard)
				}
			});
		}

		private static T Pick<T>(Game game, T[] pool)
		{
			if (pool.Length == 1)
				return pool[0];
			game.OnRandomHappened(true);
			return pool[game.Random.Next(pool.Length)];
		}

		private static Spell DrawSpell(Game game, Controller controller) =>
			StrangeEnergyMinionsCardsGen.DrawWhere(game, controller, playable => playable is Spell) as Spell;

		private static void SummonFromZone(Game game, IEntity source, Minion minion)
		{
			minion.Zone.Remove(minion);
			Generic.SummonBlock(game, minion, -1, source);
		}

		private static void Ivus(Game game, Controller controller, IEntity source, IPlayable target, TaskStack stack)
		{
			var ivus = (Minion)source;
			int mana = Math.Max(0, controller.RemainingMana);
			int temporary = Math.Min(mana, controller.TemporaryMana);
			controller.TemporaryMana -= temporary;
			controller.UsedMana += mana - temporary;
			controller.TotalManaSpentThisGame += mana;
			Generic.NotifyManaSpent(controller, ivus, mana);

			var outcomes = new List<GameTag> { GameTag.ATK };
			if (!ivus.IsRush) outcomes.Add(GameTag.RUSH);
			if (!ivus.HasDivineShield) outcomes.Add(GameTag.DIVINE_SHIELD);
			if (!ivus.HasTaunt) outcomes.Add(GameTag.TAUNT);
			for (int i = 0; i < mana; i++)
			{
				if (outcomes.Count > 1)
					game.OnRandomHappened(true);
				int index = outcomes.Count == 1 ? 0 : game.Random.Next(outcomes.Count);
				GameTag outcome = outcomes[index];
				switch (outcome)
				{
					case GameTag.ATK:
						Effects.Attack_N(2).ApplyTo(ivus);
						Effects.Health_N(2).ApplyTo(ivus);
						break;
					case GameTag.RUSH:
						ivus.IsRush = true;
						ivus.AttackableByRush = true;
						ivus.IsExhausted = false;
						game.RushMinions.Add(ivus.Id);
						break;
					case GameTag.DIVINE_SHIELD:
						ivus.HasDivineShield = true;
						break;
					case GameTag.TAUNT:
						ivus.HasTaunt = true;
						break;
				}
				if (outcome != GameTag.ATK)
					outcomes.RemoveAt(index);
			}
		}

		private static void SnowballFight(Game game, Controller controller, IEntity source, IPlayable target, TaskStack stack)
		{
			var current = target as Minion;
			for (int hit = 0; current != null && hit < AcupunctureSpellsCardsGen.BladestormMaxPasses; hit++)
			{
				Generic.DamageCharFunc((IPlayable)source, current, 1, true);
				if (current.IsDead || current.Zone?.Type != Zone.PLAY)
					return;
				game.TaskQueue.StartEvent();
				current.IsFrozen = true;
				game.ProcessTasks();
				game.TaskQueue.EndEvent();
				if (current.IsDead || current.Zone?.Type != Zone.PLAY)
					return;
				var next = controller.BoardZone.Concat(controller.Opponent.BoardZone)
					.Where(minion => minion != current && !minion.Untouchable && !minion.IsDead)
					.ToArray();
				if (current.IsImmune && next.All(minion => minion.IsImmune))
					return;
				current = next.Length == 0 ? null : Pick(game, next);
			}
		}
	}
}
