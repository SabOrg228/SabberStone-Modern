// Hearthstone game data © Blizzard Entertainment. All rights reserved.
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
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ChaoticTendrilCardsGen
	{
		private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> action,
			Dictionary<PlayReq, int> requirements = null)
		{
			var power = new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st))
			};
			return requirements == null ? new CardDef(power) : new CardDef(requirements, power);
		}

		private static Dictionary<PlayReq, int> Target(bool minion = false, bool friendly = false,
			bool enemy = false)
		{
			var result = new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } };
			if (minion) result[PlayReq.REQ_MINION_TARGET] = 0;
			if (friendly) result[PlayReq.REQ_FRIENDLY_TARGET] = 0;
			if (enemy) result[PlayReq.REQ_ENEMY_TARGET] = 0;
			return result;
		}

		private static void Summon(Game game, Controller controller, IEntity source, string id)
		{
			if (controller.BoardZone.IsFull)
				return;
			Minion minion = Entity.FromCard(controller, Cards.FromId(id)) as Minion;
			if (minion != null)
				Generic.SummonBlock.Invoke(game, minion, -1, source);
		}

		private static void AddTendrils(Controller controller, IEntity source, int amount)
		{
			for (int i = 0; i < amount && !controller.HandZone.IsFull; i++)
				EmeraldDreamMechanics.AddCopy(controller, source, Cards.FromId("YOG_514"));
		}

		private static void CastRune(Game game, Controller controller, IPlayable source)
		{
			Card[] pool = Cards.FormatTypeCards(game.FormatType)
				.Where(card => card.Type == CardType.SPELL && card.Class == CardClass.MAGE &&
					!card.IsQuest)
				.ToArray();
			if (pool.Length == 0)
				return;
			int remaining = 20;
			while (remaining > 0)
			{
				Card card;
				do
				{
					game.OnRandomHappened(pool.Length > 1);
					card = pool[game.Random.Next(pool.Length)];
				}
				while (!card.Implemented || card.HideStat);
				Spell spell = Entity.FromCard(controller, card) as Spell;
				if (spell == null)
					continue;

				ICharacter[] valid = spell.ValidPlayTargets.ToArray();
				ICharacter[] enemies = valid.Where(target => target.Controller != controller).ToArray();
				ICharacter[] targets = enemies.Length > 0 ? enemies : valid;
				ICharacter target = targets.Length > 0 ? targets[game.Random.Next(targets.Length)] : null;
				if (spell.Card.RequiresTarget && target == null)
				{
					controller.GraveyardZone.Add(spell);
					remaining -= card.Cost;
					if (remaining <= 0)
						break;
					continue;
				}

				Choice savedChoice = controller.Choice;
				controller.Choice = null;
				game.TaskQueue.StartEvent();
				Generic.CastSpell.Invoke(controller, game, spell, target, card.ChooseOne ? game.Random.Next(1, 3) : 0);
				game.DeathProcessingAndAuraUpdate();
				game.TaskQueue.EndEvent();
				while (controller.Choice != null)
				{
					game.TaskQueue.StartEvent();
					Generic.ChoicePick.Invoke(controller, game,
						controller.Choice.Choices[game.Random.Next(controller.Choice.Choices.Count)]);
					game.ProcessTasks();
					game.TaskQueue.EndEvent();
					game.DeathProcessingAndAuraUpdate();
				}
				controller.Choice = savedChoice;
				remaining -= card.Cost;
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["YOD_038"] = Effect((g, c, s, t, st) =>
			{
				if (c.PlayHistory.Any(entry => entry.SourceCard.IsQuest))
					Summon(g, c, s, "YOD_038t");
			});

			cards["YOG_506"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion source) || c.BoardZone.IsFull)
						return;
					int attack = source.AttackDamage;
					Minion token = Entity.FromCard(c, Cards.FromId("YOG_506t")) as Minion;
					if (token == null)
						return;
					token.AttackDamage = attack;
					token.Health = attack;
					Generic.SummonBlock.Invoke(g, token, -1, s);
				})
			});

			cards["YOG_509"] = Effect((g, c, s, t, st) =>
			{
				if (!(t is Minion target))
					return;
				Generic.AddEnchantmentBlock(g, Cards.FromId("YOG_509e"), (IPlayable)s, target);
				int damage = target.AttackDamage;
				foreach (Minion minion in c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll())
					.OfType<Minion>().Where(minion => minion != target && !(minion is Location)).ToArray())
					Generic.DamageCharFunc.Invoke((IPlayable)s, minion, damage, true);
			}, Target(minion: true, friendly: true));
			cards["YOG_509e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2))
			});

			cards["YOG_515"] = new CardDef(new Power
			{
				PowerTask = new AddCardTo("YOG_514", EntityType.HAND, 2)
			});

			cards["YOG_523"] = new CardDef(new Power
			{
				DeathrattleTask = new AddCardTo("YOG_514", EntityType.HAND, 2)
			});

			cards["YOP_004"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					string[] primes = { "BT_019t", "BT_028t", "BT_109t", "BT_123t", "BT_136t", "BT_197t", "BT_210t", "BT_309t" };
					for (int i = 0; i < 3 && !c.DeckZone.IsFull; i++)
					{
						g.OnRandomHappened(primes.Length > 1);
						string id = primes[g.Random.Next(primes.Length)];
						IPlayable prime = Entity.FromCard(c, Cards.FromId(id));
						Generic.ShuffleIntoDeck.Invoke(c, s, prime);
					}
				})
			});

			cards["YOP_005"] = Effect((g, c, s, t, st) =>
			{
				int minionsBefore = c.BoardZone.GetAll().OfType<Minion>().Count(minion => !(minion is Location));
				Summon(g, c, s, "YOP_005t");
				if (minionsBefore == 0)
					Summon(g, c, s, "YOP_005t");
			});

			cards["AV_133"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEAL_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData?.EventTarget is ICharacter damaged)
							damaged[GameTag.FROZEN] = 1;
					})
				}
			});

			cards["AV_136"] = new CardDef(new Power
			{
				PowerTask = new AddCardTo("AV_136t", EntityType.HAND, 2)
			});
			cards["AV_136t"] = new CardDef(Target(minion: true, friendly: true), new Power
			{
				PowerTask = new AddEnchantmentTask("AV_136e", EntityType.TARGET)
			});
			cards["AV_136e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Health_N(2))
			});

			cards["AV_139"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Minion[] candidates = c.Opponent.BoardZone.GetAll().OfType<Minion>()
							.Where(minion => !(minion is Location) && !minion.ToBeDestroyed && minion.Health > 0 && !minion.Untouchable)
							.ToArray();
						if (candidates.Length == 0 || !(s is Minion lieutenant))
							return;
						g.OnRandomHappened(candidates.Length > 1);
						Minion victim = candidates[g.Random.Next(candidates.Length)];
						int attack = victim.AttackDamage;
						int health = victim.Health;
						victim.Destroy();
						Effects.Attack_N(attack).ApplyTo(lieutenant);
						Effects.Health_N(health).ApplyTo(lieutenant);
					})
				}
			});

			cards["AV_145"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Minion minion && c[ArmorGainedThisGame] >= 15)
						Generic.AddEnchantmentBlock(g, Cards.FromId("AV_145e"), (IPlayable)s, minion);
				})
			});
			cards["AV_145e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(3), Effects.Charge)
			});

			cards["AV_210"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					PlayHistoryEntry? last = c.PlayHistory
						.Where(entry => entry.SourceController == c.PlayerId && entry.SourceCard.Type == CardType.SPELL &&
							entry.SourceCard.ChooseOne)
						.Select(entry => (PlayHistoryEntry?)entry)
						.LastOrDefault();
					if (!last.HasValue)
						return;
					PlayHistoryEntry history = last.Value;
					Spell spell = Entity.FromCard(c, history.SourceCard) as Spell;
					if (spell == null)
						return;
					int otherChoice = history.SubOption == 1 ? 2 : 1;
					ICharacter target = spell.GetRandomValidTarget();
					if (spell.Card.RequiresTarget && target == null)
						return;
					Choice savedChoice = c.Choice;
					c.Choice = null;
					Generic.CastSpell.Invoke(c, g, spell, target, otherChoice);
					while (c.Choice != null)
					{
						Generic.ChoicePick.Invoke(c, g, c.Choice.Choices[g.Random.Next(c.Choice.Choices.Count)]);
						g.ProcessTasks();
					}
					c.Choice = savedChoice;
				})
			});

			cards["AV_283"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => CastRune(g, c, (IPlayable)s))
			});

			cards["AV_329"] = Effect((g, c, s, t, st) =>
			{
				if (!(t is Minion minion))
					return;
				Generic.AddEnchantmentBlock(g, Cards.FromId("AV_329e"), (IPlayable)s, minion);
				minion.AttackDamage = minion.Health;
			}, Target(minion: true));
			cards["AV_329e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Health_N(2))
			});
			cards["AV_329e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Health_N(2))
			});

			cards["AV_339"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					Condition = new SelfCondition(p => p.Game.CurrentEventData?.EventTarget is Minion target &&
						!(target is Location)),
					SingleTask = new CustomTask((g, c, s, t, st) => Summon(g, c, s, "AV_342t"))
				}
			});

			cards["AV_341"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull)
						return;
					Minion[] candidates = c.HandZone.OfType<Minion>()
						.Where(minion => !(minion is Location))
						.ToArray();
					if (candidates.Length == 0)
						return;
					int cost = candidates.Min(minion => minion.Cost);
					Minion[] cheapest = candidates.Where(minion => minion.Cost == cost).ToArray();
					g.OnRandomHappened(cheapest.Length > 1);
					Minion picked = cheapest[g.Random.Next(cheapest.Length)];
					c.HandZone.Remove(picked);
					Generic.SummonBlock.Invoke(g, picked, -1, s);
				})
			});

			cards["AV_345"] = new CardDef();

			cards["AV_400"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("AV_400e"), (IPlayable)s, c, 3))
			});
			cards["AV_400e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.CONTROLLER,
					new Effect(GameTag.EXTRA_DEATHRATTLES_BASE, EffectOperator.ADD, 1)),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = DurationCardsGen.Counted((g, c, marker) => { })
				}
			});

			cards["AV_401"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsSpell,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Minion[] candidates = c.HandZone.OfType<Minion>()
							.Where(minion => !(minion is Location))
							.ToArray();
						if (candidates.Length == 0)
							return;
						g.OnRandomHappened(candidates.Length > 1);
						Minion picked = candidates[g.Random.Next(candidates.Length)];
						Generic.AddEnchantmentBlock(g, Cards.FromId("AV_401e"), (IPlayable)s, picked);
					})
				}
			});
			cards["AV_401e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1))
			});

			cards["BAR_044"] = Effect((g, c, s, t, st) =>
			{
				if (!(s is Spell spell) || !(t is Minion target))
					return;
				int available = c.RemainingMana + spell.Cost;
				int damage = available >= 10 ? 4 : available >= 5 ? 3 : 2;
				Minion[] adjacent = target.Controller.BoardZone.GetAll().OfType<Minion>()
					.Where(minion => !(minion is Location) && minion != target && !minion.Untouchable &&
						Math.Abs(minion.ZonePosition - target.ZonePosition) == 1)
					.ToArray();
				Generic.DamageCharFunc.Invoke(spell, target, damage, true);
				if (adjacent.Length > 0)
				{
					g.OnRandomHappened(adjacent.Length > 1);
					Generic.DamageCharFunc.Invoke(spell, adjacent[g.Random.Next(adjacent.Length)], damage, true);
				}
			}, Target(minion: true));
			cards["BAR_044t"] = cards["BAR_044"];
			cards["BAR_044t2"] = cards["BAR_044"];

			cards["BAR_045"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.NumElementalsPlayedLastTurn > 0)
						Generic.AddEnchantmentBlock(g, Cards.FromId("BAR_045e"), (IPlayable)s, (IEntity)s);
				})
			});
			cards["BAR_045e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Rush, Effects.Windfury)
			});

			cards["BAR_061"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero.Weapon != null)
						Generic.AddEnchantmentBlock(g, Cards.FromId("BAR_061e"), (IPlayable)s, c.Hero.Weapon);
				})
			});
			cards["BAR_061e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1))
			});

			cards["BAR_317"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p.Card[GameTag.BATTLECRY] > 0 || p.Card[GameTag.COMBO] > 0),
					SingleTask = new DrawTask()
				}
			});

			cards["BAR_325"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull)
						return;
					Minion[] candidates = c.HandZone.OfType<Minion>()
						.Where(minion => !(minion is Location) && minion.Cost <= 3 && minion.HasDeathrattle)
						.ToArray();
					if (candidates.Length == 0)
						return;
					g.OnRandomHappened(candidates.Length > 1);
					Minion picked = candidates[g.Random.Next(candidates.Length)];
					c.HandZone.Remove(picked);
					Generic.SummonBlock.Invoke(g, picked, -1, s);
				})
			});

			cards["BAR_329"] = Effect((g, c, s, t, st) =>
			{
				for (int i = 0; i < 3 && !c.BoardZone.IsFull; i++)
				{
					Minion[] candidates = c.DeckZone.OfType<Minion>()
						.Where(minion => !(minion is Location) && minion.Cost <= 5 && minion.HasDeathrattle)
						.ToArray();
					if (candidates.Length == 0)
						break;
					g.OnRandomHappened(candidates.Length > 1);
					Minion picked = candidates[g.Random.Next(candidates.Length)];
					c.DeckZone.Remove(picked);
					Generic.SummonBlock.Invoke(g, picked, -1, s);
				}
			});
		}

		internal const GameTag ArmorGainedThisGame = (GameTag)90960;
		private const GameTag SaidanStatGuard = (GameTag)90961;

		internal static void OnArmorGained(Controller controller, int amount)
		{
			if (controller != null && amount > 0)
				controller[ArmorGainedThisGame] += amount;
		}

		internal static void OnSaidanStatChanged(IEntity entity, GameTag stat, int delta, bool oneTurnEffect = false)
		{
			if (delta <= 0 || !(entity is Character character) || character.Card.Id != "AV_345" ||
				character[SaidanStatGuard] != 0)
				return;

			character[SaidanStatGuard] = 1;
			try
			{
				if (stat == GameTag.ATK)
					Effects.Attack_N(delta).ApplyTo(character, oneTurnEffect);
				else if (stat == GameTag.HEALTH)
					Effects.Health_N(delta).ApplyTo(character, oneTurnEffect);
			}
			finally
			{
				character[SaidanStatGuard] = 0;
			}
		}

		internal static Card[] AdditionalCards() => new[]
		{
			// Snapshot token referenced by AV_339 (dbfId 71151).
			new Card("AV_342t", 71151, new Tag[]
			{
				new Tag((GameTag)185, CardTextCatalog.Get("AV_342t", "CARDNAME", "XML255")),
				new Tag((GameTag)184, CardTextCatalog.Get("AV_342t", "CARDTEXT", "XML255")),
				new Tag((GameTag)45, 5),
				new Tag((GameTag)47, 5),
				new Tag((GameTag)48, 5),
				new Tag(GameTag.CARD_SET, (int)CardSet.ALTERAC_VALLEY),
				new Tag((GameTag)190, 1),
				new Tag((GameTag)199, 5),
				new Tag((GameTag)202, 4)
			}, new Dictionary<PlayReq, int> { }, new string[] { }, new Tag[] { })
		};
	}
}
