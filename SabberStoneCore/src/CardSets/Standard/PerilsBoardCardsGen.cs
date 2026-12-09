// SPDX-License-Identifier: AGPL-3.0-or-later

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
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using BoardEffects = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class PerilsBoardCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["VAC_337"] = new CardDef(new Power
			{
				TopdeckTask = new CopyTask(EntityType.SOURCE, Zone.HAND)
			});
			cards["VAC_339"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion parent) || c.BoardZone.IsFull)
							return;
						var cheese = (Minion)Entity.FromCard(c, Cards.FromId("VAC_339t"), creator: s);
						cheese.AttackDamage = parent.AttackDamage;
						cheese.Health = parent.Health;
						Generic.SummonBlock.Invoke(g, cheese, -1, s);
					})
				}
			});
			cards["VAC_339t"] = new CardDef();
			cards["VAC_341"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power { PowerTask = new DestroyTask(EntityType.TARGET) });
			cards["VAC_424"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.SPELL_CAST_RESOLVED)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (c.BoardZone.IsFull)
							return;
						Card card = Pools.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 2);
						if (card == null)
							return;
						var minion = (Minion)Entity.FromCard(c, card, creator: s);
						Generic.SummonBlock.Invoke(g, minion, -1, s);
						if (minion.Zone == c.BoardZone && !minion.ToBeDestroyed)
							minion.HasDivineShield = true;
					})
				}
			});
			cards["VAC_429"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => 1, EffectOperator.SET, new SelfCondition(p =>
					p.Controller.Hero.IsFrozen || p.Controller.Opponent.Hero.IsFrozen ||
					p.Controller.BoardZone.Any(m => !(m is Location) && m.IsFrozen) ||
					p.Controller.Opponent.BoardZone.Any(m => !(m is Location) && m.IsFrozen)))
			});
			cards["VAC_438"] = new CardDef(new Power { PowerTask = Pools.Discover(p => p.Type == CardType.LOCATION, anyClass: true) });
			cards["VAC_506"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
					{
						Card location = Pools.RandomCard(g, p => p.Type == CardType.LOCATION);
						if (location != null)
							c.BoardZone.Add((Location)Entity.FromCard(c, location, creator: s));
					}
				})
			});
			cards["VAC_526"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion minion) || minion.Zone?.Type != Zone.PLAY || minion.ToBeDestroyed)
						return;
					int health = minion.Health;
					int damage = Generic.DamageChar((IPlayable)s, minion, 7, true, false);
					int excess = damage - health;
					if (excess > 0)
						BoardEffects.Enchant(g, s, BoardEffects.RandomOf(g, c.HandZone.OfType<Minion>().ToArray()), "VAC_526e", excess);
				})
			});
			cards["VAC_526e"] = new CardDef(new Power { Enchant = SabberStoneCore.Enchants.Enchants.AddAttackHealthScriptTag });
			cards["VAC_527"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PREDAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					FastExecution = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData.EventNumber > 1)
							g.CurrentEventData.EventNumber = 1;
					})
				}
			});
			cards["VAC_529"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
				{ PlayReq.REQ_LOCATION_TARGET, 0 },
				{ PlayReq.REQ_FRIENDLY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Location location && location.Zone == c.BoardZone && !c.BoardZone.IsFull)
					{
						var copy = (Location)Generic.Copy(c, s, location, Zone.PLAY, summon: false, copyNativeTags: true);
						c.BoardZone.Add(copy);
					}
				})
			});
			cards["VAC_533"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Pools.Summon(g, c.Opponent, s, Cards.FromId("VAC_533t")))
			});
			cards["VAC_533t"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => SummonFromDeck(g, c.Opponent, s))
			});
			cards["VAC_948"] = new CardDef(new Power { PowerTask = new CustomTask(ResurrectTaunts) });
			cards["VAC_950"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => 1, EffectOperator.SET, SelfCondition.Manathirst(10))
			});
			cards["VAC_954"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (var school in c.HandZone.OfType<Spell>()
						.Where(spell => spell.Card[GameTag.SPELL_SCHOOL] > 0)
						.GroupBy(spell => spell.Card[GameTag.SPELL_SCHOOL]))
						BoardEffects.Enchant(g, s, BoardEffects.RandomOf(g, school.ToArray()), "VAC_954e1");
				})
			});
			cards["VAC_954e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) });
		}

		private static void SummonFromDeck(Game game, Controller controller, IEntity source)
		{
			if (controller.BoardZone.IsFull)
				return;
			Minion minion = BoardEffects.RandomOf(game, controller.DeckZone.OfType<Minion>().Where(m => !(m is Location)).ToArray());
			if (minion == null)
				return;
			controller.DeckZone.Remove(minion);
			Generic.SummonBlock.Invoke(game, minion, -1, source);
		}

		private static void ResurrectTaunts(Game game, Controller controller, IEntity source, IPlayable target, TaskStack stack)
		{
			Card[] dead = controller.GraveyardZone.OfType<Minion>()
				.Where(m => m.IsDead && !(m is Location) && m.Card[GameTag.TAUNT] > 0)
				.Select(m => m.Card).Distinct().ToArray();
			int summons = 0;
			foreach (var group in dead.GroupBy(p => p.Cost).OrderByDescending(group => group.Key))
			{
				var tied = group.ToList();
				while (tied.Count > 0 && summons < 3 && !controller.BoardZone.IsFull)
				{
					Card pick = BoardEffects.RandomOf(game, tied);
					tied.Remove(pick);
					Pools.Summon(game, controller, source, pick);
					summons++;
				}
				if (summons >= 3 || controller.BoardZone.IsFull)
					break;
			}
		}
	}
}
