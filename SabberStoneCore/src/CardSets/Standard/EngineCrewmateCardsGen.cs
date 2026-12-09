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
	internal static class EngineCrewmateCardsGen
	{
		private const GameTag HeroAttackGain = (GameTag)91738;
		private const GameTag HeroArmorGain = (GameTag)91739;
		private const GameTag HeroGainTurn = (GameTag)91740;
		internal const GameTag DjManastormMark = (GameTag)91741;
		private const GameTag KeeperLastTick = (GameTag)91743;

		private static readonly string[] Crewmates =
		{
			"GDB_471t", "GDB_471t2", "GDB_471t3", "GDB_471t4",
			"GDB_471t5", "GDB_471t6", "GDB_471t7", "GDB_471t8"
		};

		internal static Card RandomCrewmate(Game game)
		{
			game.OnRandomHappened(true);
			return Cards.FromId(Crewmates[game.Random.Next(Crewmates.Length)]);
		}

		private static int HeroGain(Controller controller, GameTag amount)
			=> controller[HeroGainTurn] == controller.Game.Turn ? controller[amount] : 0;

		private static void RecordGain(Controller controller, GameTag tag, int amount)
		{
			if (amount <= 0) return;
			if (controller[HeroGainTurn] != controller.Game.Turn)
			{
				controller[HeroGainTurn] = controller.Game.Turn;
				controller[HeroAttackGain] = controller[HeroArmorGain] = 0;
			}
			controller[tag] += amount;
		}

		internal static void OnHeroArmorGained(Controller controller, int amount) => RecordGain(controller, HeroArmorGain, amount);
		internal static void OnHeroAttackGained(Character character, int amount)
		{
			if (character is Hero hero)
			{
				RecordGain(hero.Controller, HeroAttackGain, amount);
				StormwindHooksCardsGen.OnHeroAttackGained(hero, amount);
			}
		}

		private static bool Live(Minion minion) => minion != null && !minion.IsDead && !minion.ToBeDestroyed;

		private static void Buff(Minion minion, int attack, int health)
		{
			Effects.Attack_N(attack).ApplyTo(minion);
			Effects.Health_N(health).ApplyTo(minion);
		}

		private static void BuffRandomHand(Game game, Controller controller, IEntity source, int count, string enchantmentId)
		{
			List<Minion> pool = controller.HandZone.OfType<Minion>().ToList();
			for (int i = 0; i < count && pool.Count > 0; i++)
			{
				game.OnRandomHappened(pool.Count > 1);
				int index = game.Random.Next(pool.Count);
				Minion selected = pool[index];
				pool.RemoveAt(index);
				Generic.AddEnchantmentBlock(game, Cards.FromId(enchantmentId), (IPlayable)source, selected);
			}
		}

		private static void MosherAfterAttack(Game game, Controller controller, IEntity source)
		{
			if (!(source is Minion mosher) || mosher.Zone != controller.BoardZone || !Live(mosher))
				return;
			Generic.AddEnchantmentBlock(game, Cards.FromId("ETC_419e"), mosher, mosher);
			Minion[] enemies = controller.Opponent.BoardZone.GetAll().Where(Live).ToArray();
			if (enemies.Length > 0 && Live(mosher))
			{
				game.OnRandomHappened(enemies.Length > 1);
				Minion target = enemies[game.Random.Next(enemies.Length)];
				EventMetaData previous = game.CurrentEventData;
				Generic.AttackBlock.Invoke(controller, mosher, target, true, false);
				controller.NumOptionsPlayedThisTurn--;
				game.CurrentEventData = previous;
			}
		}

		private static void DestroyHandCard(Game game, Controller controller, IPlayable card)
		{
			if (card == null || card.Zone != controller.HandZone)
				return;
			Generic.RemoveFromZone(controller, card);
			controller.GraveyardZone.Add(card);
		}

		private static void KeeperTick(Game game, Controller controller, IEntity source)
		{
			if (!(source is Enchantment enchantment) || !(enchantment.Target is IPlayable card))
				return;
			if (enchantment[KeeperLastTick] == game.Turn)
				return;
			enchantment[KeeperLastTick] = game.Turn;
			if (card.Zone != controller.HandZone)
			{
				enchantment.Remove();
				return;
			}
			if (--enchantment[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0)
				return;
			enchantment.Remove();
			DestroyHandCard(game, controller, card);
		}

		private static void NextDraenei(Game game, Controller controller, IEntity source, IPlayable target)
		{
			if (!(source is Enchantment enchantment))
				return;
			if (!(target is Minion draenei) || !draenei.Card.IsRace(Race.DRAENEI))
				return;
			if (target.Id == enchantment.Creator.Id) return;

			enchantment.Remove();
			ICharacter[] enemies = controller.Opponent.BoardZone.GetAll().Where(Live).Cast<ICharacter>()
				.Concat(new[] { controller.Opponent.Hero }).ToArray();
			if (enemies.Length == 0 || !Live(draenei))
				return;
			game.OnRandomHappened(enemies.Length > 1);
			ICharacter defender = enemies[game.Random.Next(enemies.Length)];
			EventMetaData previous = game.CurrentEventData;
			Generic.AttackBlock.Invoke(controller, draenei, defender, true, false);
			controller.NumOptionsPlayedThisTurn--;
			game.CurrentEventData = previous;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["ETC_371"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("ETC_371e1", EntityType.CONTROLLER)
			});
			cards["ETC_371e1"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = SelfCondition.IsOverloadCard
				}
			});
			cards["ETC_371e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(1))
			});

			cards["ETC_386"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int attack = HeroGain(controller, HeroAttackGain);
					int armor = HeroGain(controller, HeroArmorGain);
					for (int i = 0; i < 2 && !controller.BoardZone.IsFull; i++)
					{
						Minion fan = (Minion)Entity.FromCard(controller, Cards.FromId("ETC_386t"));
						Buff(fan, attack, armor);
						Generic.SummonBlock(game, fan, -1, source);
					}
				})
			});
			cards["ETC_386t"] = new CardDef();

			cards["ETC_395"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (IPlayable spell in controller.HandZone.Where(p => p.Card.Type == CardType.SPELL).ToArray())
						Generic.AddEnchantmentBlock(game, Cards.FromId("ETC_395e"), (IPlayable)source, spell);
				})
			});
			cards["ETC_395e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetCost(0), new Effect(DjManastormMark, EffectOperator.SET, 1)),
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Enchantment mark && mark.Target is IPlayable other && other.Zone == c.HandZone &&
							t != null && t[DjManastormMark] > 0)
							Generic.AddEnchantmentBlock(g, Cards.FromId("ETC_395e2"), mark, other);
					})
				}
			});
			cards["ETC_395e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AddCost(1))
			});

			cards["ETC_419"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
						MosherAfterAttack(game, controller, source))
				}
			});
			cards["ETC_419e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1))
			});

			cards["ETC_427"] = Harmonic("ETC_427t", 4, "ETC_427e", 2, "ETC_427");
			cards["ETC_427t"] = Harmonic("ETC_427", 2, "ETC_427e2", 4, "ETC_427t");
			cards["ETC_427e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(2))
			});
			cards["ETC_427e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(4))
			});

			cards["EX1_193"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					IPlayable[] deck = controller.Opponent.DeckZone.ToArray();
					if (deck.Length == 0 || controller.HandZone.IsFull)
						return;
					game.OnRandomHappened(deck.Length > 1);
					Generic.Copy(controller, source, deck[game.Random.Next(deck.Length)], Zone.HAND);
				})
			});

			cards["FIR_928"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (Minion minion in controller.HandZone.OfType<Minion>().ToArray())
						Generic.AddEnchantmentBlock(game, Cards.FromId("FIR_928e"), (IPlayable)source, minion, 3);
				})
			});
			cards["FIR_928e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(3)),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
						KeeperTick(game, controller, source))
				}
			});
			cards["FIR_928e2"] = new CardDef();
			cards["FIR_928e3"] = new CardDef();

			cards["FIR_940"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					IPlayable[] hand = controller.HandZone.ToArray();
					if (hand.Select(card => card.Cost).Distinct().Count() != hand.Length)
						return;
					foreach (IPlayable card in hand)
						Effects.ReduceCost(2).ApplyTo(card);
				})
			});

			cards["FIR_960"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					Minion[] beasts = controller.HandZone.OfType<Minion>()
						.Where(minion => minion.IsRace(Race.BEAST)).ToArray();
					Minion beast = beasts.Length == 0 ? null : StrangeEnergyMinionsCardsGen.RandomOf(game,
						beasts.Where(minion => minion.Cost == beasts.Min(b => b.Cost)).ToList());
					if (beast != null && !controller.HandZone.IsFull)
						Generic.Copy(controller, source, beast, Zone.HAND);
				})
			});

			Power reactor = new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (!(target is Spell spell) || spell.Card[GameTag.SPELL_SCHOOL] != 1)
							return;
						CardEventCounters.Recast(game, controller, source, spell.Card, false);
					})
				}
			};
			cards["GDB_108"] = new CardDef(reactor);
			cards["GDB_108e"] = new CardDef(reactor);

			cards["GDB_109"] = new CardDef();
			cards["GDB_109e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.LIFESTEAL, EffectOperator.SET, 1))
			});

			cards["GDB_117"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (string id in Crewmates)
						Generic.ShuffleIntoDeck.Invoke(controller, source, Entity.FromCard(controller, Cards.FromId(id)));
				}),
				DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
				{
					for (int i = 0; i < 2; i++)
					{
						IPlayable[] deck = controller.DeckZone.Where(card => Crewmates.Contains(card.Card.Id)).ToArray();
						if (deck.Length == 0)
							break;
						game.OnRandomHappened(deck.Length > 1);
						Generic.Draw(controller, deck[game.Random.Next(deck.Length)]);
					}
				})
			});

			cards["GDB_126"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					Minion[] victims = controller.BoardZone.GetAll()
						.Concat(controller.Opponent.BoardZone.GetAll())
						.Where(minion => !minion.IsRace(Race.DEMON) && !(minion is Location))
						.ToArray();
					foreach (Minion victim in victims)
						victim.Destroy();
					game.DeathProcessingAndAuraUpdate();
				})
			});

			cards["GDB_139"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					bool free = source is Playable playable && playable.PlayedCost == 0;
					for (int i = 0; i < 3 && !controller.BoardZone.IsFull; i++)
					{
						Minion draenei = (Minion)Entity.FromCard(controller, Cards.FromId("GDB_139t"));
						if (free)
							draenei.IsRush = true;
						Generic.SummonBlock(game, draenei, -1, source);
					}
				})
			});
			cards["GDB_139t"] = new CardDef();

			cards["GDB_141"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new AddCardTo("BT_011", EntityType.HAND),
					new AddCardTo("BT_024", EntityType.HAND),
					new AddCardTo("BT_025", EntityType.HAND))
			});

			cards["GDB_229"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("GDB_229e", EntityType.CONTROLLER)
			});
			cards["GDB_229e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
						NextDraenei(game, controller, source, target))
				}
			});

			cards["GDB_230"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					SingleTask = new SwapAttackHealthTask(EntityType.SOURCE, "GDB_230e")
				}
			});
			cards["GDB_230e"] = new CardDef(new Power
			{
					Enchant = new Enchant(Effects.SetAttack(0), Effects.SetMaxHealth(0)) { UseScriptTag = true }
			});
		}

		private static CardDef Harmonic(string otherId, int count, string enchantmentId, int amount, string selfId)
		{
			return new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
					BuffRandomHand(game, controller, source, count, enchantmentId)),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					TriggerActivation = TriggerActivation.HAND,
					SingleTask = new ChangeEntityTask(otherId)
				}
			});
		}
	}
}
