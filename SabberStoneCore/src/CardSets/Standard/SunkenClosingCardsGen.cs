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
using BoardEffects = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using HeldCards = SabberStoneCore.CardSets.Standard.CardEventCounters;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SunkenClosingCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			HeldCards.HoldingCards.Add("TSC_947");
			var giveCurse = new CustomTask(SpecialCardsGen.GiveCurse);
			cards["TSC_917"] = Effect(new CustomTask((g, c, s, t, st) =>
			{
				if (c.Hero.Weapon != null)
					Pools.Summon(g, c, s, Cards.FromId("TSC_917t"));
			}));
			cards["TSC_917t"] = new CardDef();
			cards["TSC_924"] = Effect(ComplexTask.Create(new DamageTask(4, EntityType.ALLMINIONS, true), giveCurse));
			cards["TSC_939"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_WEAPON_EQUIPPED, 0 } },
				new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) =>
					{
						Weapon weapon = c.Hero.Weapon;
						if (weapon == null)
							return;
						int attack = weapon.AttackDamage;
						weapon.ToBeDestroyed = true;
						g.DeathProcessingAndAuraUpdate();
						if (attack > 0)
							new DrawTask(attack).Process(g, c, s, t, st);
					})
				});
			cards["TSC_943"] = Effect(new CustomTask((g, c, s, t, st) =>
			{
				foreach (Weapon weapon in c.HandZone.OfType<Weapon>().Concat(c.DeckZone.OfType<Weapon>()))
					BoardEffects.Enchant(g, s, weapon, "TSC_943e");
				BoardEffects.Enchant(g, s, c.Hero.Weapon, "TSC_943e");
			}));
			cards["TSC_943e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1))
			});
			cards["TSC_944"] = Effect(new CustomTask((g, c, s, t, st) =>
			{
				Card[] pool = Pools.FormatPool(g).Where(card => card.Type == CardType.MINION && card.Cost >= 5).ToArray();
				if (pool.Length == 0)
					return;
				foreach (IPlayable previous in c.DeckZone.ToArray())
				{
					if (previous.Zone != c.DeckZone)
						continue;
					c.SetasideZone.Add(c.DeckZone.Remove(previous));
					// ZonePosition can exceed the current deck size after earlier removals shift
					// the array; inserting at the end is the valid fallback in that case.
					int position = Math.Min(previous.ZonePosition, c.DeckZone.Count);
					var replacement = Entity.FromCard(c, BoardEffects.RandomOf(g, pool),
						zone: c.DeckZone, zonePos: position, creator: s);
					BoardEffects.Enchant(g, s, replacement, "TSC_944e");
				}
			}));
			cards["TSC_944e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(5)) });
			cards["TSC_945"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => UnfortunateSoulCardsGen.PutOnBottom(c, s, "TSC_945t"))
			});
			cards["TSC_945t"] = new CardDef(new Power
			{
				DeathrattleTask = new RecruitTask(1, new SelfCondition(p => BoardEffects.IsMinionOf(p, Race.BEAST)))
			});
			cards["TSC_947"] = Effect(new CustomTask((g, c, s, t, st) =>
			{
				bool buff = HeldCards.PlayedWhileHeld((IPlayable)s,
					card => card.Type == CardType.MINION && card.IsRace(Race.NAGA));
				var spawned = new List<Minion>(2);
				for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
				{
					var lionfish = (Minion)Entity.FromCard(c, Cards.FromId("TSC_947t"), creator: s);
					Generic.SummonBlock(g, lionfish, -1, s);
					spawned.Add(lionfish);
				}
				if (buff)
					foreach (Minion minion in spawned)
						if (minion.Zone == c.BoardZone && !minion.ToBeDestroyed)
							BoardEffects.Enchant(g, s, minion, "TSC_947e");
			}));
			cards["TSC_947t"] = new CardDef();
			cards["TSC_947e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
			cards["TSC_952"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(new HealTask(2, EntityType.TARGET), new CustomTask((g, c, s, t, st) =>
				{
					if (c.HandZone.IsFull)
						return;
					var tags = new EntityData { { GameTag.GHOSTLY, 1 }, { GameTag.DISPLAYED_CREATOR, s.Id } };
					IPlayable repeat = Entity.FromCard(c, s.Card, tags, c.HandZone);
					g.GhostlyCards.Add(repeat.Id);
				}))
			});
			cards["TSC_955"] = Effect(giveCurse);
			cards["TSC_956"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power { PowerTask = ComplexTask.Create(new DamageTask(4, EntityType.TARGET, true), giveCurse) });
			cards["TSC_957"] = Effect(new CustomTask((g, c, s, t, st) =>
			{
				int repeats = 1 + BoardEffects.Row(c).Count(m => !m.Untouchable &&
					!m.ToBeDestroyed && m.Card.IsRace(Race.MURLOC));
				for (int i = 0; i < repeats; i++)
					foreach (Minion murloc in c.HandZone.OfType<Minion>().Where(m => m.Card.IsRace(Race.MURLOC)).ToArray())
						BoardEffects.Enchant(g, s, murloc, "TSC_957e");
			}));
			cards["TSC_957e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
		}

		private static CardDef Effect(ISimpleTask task) => new CardDef(new Power { PowerTask = task });
	}
}
