// SPDX-License-Identifier: AGPL-3.0-or-later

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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class YearEndCardsGen
	{
		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> CharacterTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Explosive Evolution transforms any selected minion into a minion costing exactly three more.
			cards["YOD_020"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion minion))
						return;
					Card replacement = GoldwingMinionsCardsGen.RandomCard(g,
						card => card.Type == CardType.MINION && card.Cost == minion.Card.Cost + 3);
					if (replacement != null)
						Generic.ChangeEntityBlock(minion.Controller, minion, replacement, true);
				})
			});

			// Skydiving Instructor recruits one minion with printed cost one.
			cards["YOD_028"] = new CardDef(new Power
			{
				PowerTask = new RecruitTask(1, new SelfCondition(p => p.Card.Cost == 1))
			});

			// Rotnest Drake checks for a Dragon in hand, then destroys one random enemy minion.
			cards["YOD_036"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!c.HandZone.Any(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.DRAGON)))
						return;
					Minion target = StrangeEnergyMinionsCardsGen.RandomOf(g,
						BreakingOutMechanics.EnemyMinions(c));
					target?.Destroy();
				})
			});

			// Steel Beetle counts the held spell's current cost, including cost changes.
			cards["YOD_040"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.HandZone.Any(p => p.Card.Type == CardType.SPELL && p.Cost >= 5))
						new ArmorTask(5).Process(g, c, s, t, st);
				})
			});

			// Resolve after a spell and use its current cost for the Legendary minion pool.
			cards["YOD_042"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.SPELL_CAST_RESOLVED)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Weapon weapon) || weapon.Controller.Hero.Weapon != weapon || !(t is Spell spell))
							return;
						int cost = spell.Cost;
						int lastKnownCost = spell[GameTag.TAG_LAST_KNOWN_COST_IN_HAND];
						if (cost > 0 && lastKnownCost > 0)
							cost = lastKnownCost;
						Card legendary = GoldwingMinionsCardsGen.RandomCard(g, card =>
							card.Type == CardType.MINION && card.Rarity == Rarity.LEGENDARY && card.Cost == cost);
						GoldwingMinionsCardsGen.Summon(g, c, weapon, legendary);
						weapon.Damage++;
					})
				}
			});

			// Scalelord grants Divine Shield to all friendly Murlocs, including itself if it qualifies.
			cards["YOD_043"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in StrangeEnergyMinionsCardsGen.Row(c)
						.Where(minion => !minion.Untouchable && !minion.ToBeDestroyed && minion.Health > 0 &&
							minion.Card.IsRace(Race.MURLOC)))
						minion.HasDivineShield = true;
				})
			});

			cards["YOG_300"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					SpellMechanics.GrantHealingInversion(c))
			});

			cards["YOG_402"] = new CardDef(CharacterTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is ICharacter target && c.NumCardsDrawnThisTurn > 0)
						Generic.DamageCharFunc((IPlayable)s, target, c.NumCardsDrawnThisTurn, false);
				})
			});

			cards["YOG_411"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c[UnderbrushTrackerCardsGen.ResolvedSpells] >= 5)
						new DamageTask(2, EntityType.ENEMIES).Process(g, c, s, t, st);
				})
			});

			cards["YOG_503"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					SpellMechanics.ScheduleHealthCosts(c.Opponent))
			});

			cards["YOG_510"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = StrangeEnergyMinionsCardsGen.DrawWhere(g, c,
						p => p.Card.Type == CardType.MINION);
					if (drawn == null || drawn.Zone != c.HandZone)
						return;
					StrangeEnergyMinionsCardsGen.Enchant(g, s, drawn, "YOG_510e");
					StrangeEnergyMinionsCardsGen.Enchant(g, s, drawn, "YOG_510e2");
				})
			});
			cards["YOG_510e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetAttackHealth(5))
			});
			cards["YOG_510e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetCost(5))
			});

			cards["YOG_512"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion summoned && summoned.Card.IsRace(Race.UNDEAD))
							summoned.Poisonous = true;
					})
				}
			});
		}
	}
}
