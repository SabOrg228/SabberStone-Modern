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
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using Mechanics = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class BarrensCardsGen
	{
		internal const GameTag WatchPostsSummoned = (GameTag)91180;

		private static bool IsPoison(Card card) =>
			card.Type == CardType.SPELL && Cards.IsClassCard(card, CardClass.ROGUE) &&
			card.Name.EndsWith("Poison", StringComparison.OrdinalIgnoreCase);

		private static void AddRandomPoison(Game game, Controller controller, IEntity source)
		{
			Card poison = Pools.RandomCard(game, IsPoison);
			Pools.AddToHand(controller, source, poison);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["BAR_035"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new SummonTask("BAR_035t")
				}
			});
			cards["BAR_035t"] = new CardDef();

			cards["BAR_038"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsRace(Race.BEAST),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (c.BoardZone.IsFull || !(t is Minion beast))
							return;

						Minion pick = Mechanics.RandomOf(g, c.DeckZone.OfType<Minion>()
							.Where(m => m.Card.IsRace(Race.BEAST) && m.Cost == beast.Cost - 1).ToList());
						if (pick != null)
							Generic.SummonBlock(g, (Minion)c.DeckZone.Remove(pick), -1, s);
					})
				}
			});

			cards["BAR_042"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable[] spells = c.DeckZone.Where(p => p.Card.Type == CardType.SPELL).ToArray();
					if (spells.Length == 0)
						return;

					int cost = spells.Max(p => p.Cost);
					IPlayable spell = Mechanics.RandomOf(g, spells.Where(p => p.Cost == cost).ToList());
					Generic.Draw(c, spell);

					Card minion = Pools.RandomCard(g, card =>
						card.Type == CardType.MINION && card.Cost == cost);
					Pools.Summon(g, c, s, minion);
				})
			});

			cards["BAR_043"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
						Mechanics.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.MURLOC)))
				}
			});

			cards["BAR_064"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("BAR_064e", EntityType.CONTROLLER)
			});
			cards["BAR_064e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 2))
				{
					RemoveTrigger = (TriggerType.TURN_END, null)
				},
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = RemoveEnchantmentTask.Task
				}
			});

			cards["BAR_076"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = new SummonTask("BAR_076t")
				}
			});
			cards["BAR_076t"] = new CardDef();

			cards["BAR_077"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					new SummonTask("BAR_077t", c[WatchPostsSummoned]).Process(g, c, s, t, st))
			});
			cards["BAR_077t"] = new CardDef();

			cards["BAR_312"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable spell = Mechanics.RandomOf(g, c.Opponent.DeckZone
							.Where(p => p.Card.Type == CardType.SPELL).ToList());
						if (spell != null && !c.HandZone.IsFull)
							Generic.Copy(c, s, spell, Zone.HAND);
					})
				}
			});

			cards["BAR_316"] = new CardDef(new Dictionary<PlayReq, int>
			{
				[PlayReq.REQ_TARGET_TO_PLAY] = 0
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int damage = s is Playable playable && playable.EnteredHandTurn == g.Turn ? 4 : 2;
					new DamageTask(damage, EntityType.TARGET).Process(g, c, s, t, st);
				})
			});

			cards["BAR_322"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(me => IsPoison(me.Card)),
					SingleTask = new AddEnchantmentTask("BAR_322e", EntityType.WEAPON)
				}
			});
			cards["BAR_322e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1))
			});

			cards["BAR_324"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => AddRandomPoison(g, c, s)),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => AddRandomPoison(g, c, s))
			});

			cards["BAR_326"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull)
						return;

					Minion pick = Mechanics.RandomOf(g, c.HandZone.OfType<Minion>()
						.Where(m => m.HasDeathrattle && m.Cost <= 4).ToList());
					if (pick != null)
						Generic.SummonBlock(g, (Minion)c.HandZone.Remove(pick), -1, s);
				})
			});

			cards["BAR_430"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Spell opponentSecret in c.Opponent.SecretZone.Where(secret => secret.IsSecret).ToArray())
					{
						if (c.SecretZone.IsFull)
							break;
						Spell copy = (Spell)Entity.FromCard(c, opponentSecret.Card,
							new EntityData { [GameTag.DISPLAYED_CREATOR] = s.Id });
						if (!c.SecretZone.CanAdd(copy))
							continue;
						copy.IsExhausted = true;
						copy.Power?.Trigger?.Activate(copy);
						c.SecretZone.Add(copy);
					}
				})
			});

			cards["BAR_540"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p is Minion m && m.HasTaunt),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (c.BoardZone.IsFull || !(t is Minion dead))
							return;

						Minion copy = Generic.Copy(c, s, dead, Zone.PLAY, summon: false) as Minion;
						if (copy == null)
							return;
						copy.HasTaunt = false;
						Generic.SummonBlock(g, copy, -1, s);
					})
				}
			});
		}
	}
}
