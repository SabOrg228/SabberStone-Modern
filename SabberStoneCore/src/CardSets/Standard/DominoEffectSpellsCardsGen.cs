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
	/// <summary>
	/// Spells (Domino Effect, Confront the Tol'vir, Shield of Honor, Wildfire,
	/// Wound Prey, Overwhelm, Ritual of Doom, Grimoire of Sacrifice, Undying Allies, Mind Sear, First Flame).
	/// </summary>
	internal static class DominoEffectSpellsCardsGen
	{
		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		/// <summary>
		/// Domino Effect chain. Replays (61 casts, every target at an edge): the chain runs from the target to the
		/// far edge, +1 damage per step, Spell Damage does not apply, deaths do not stop it, a location stops it.
		/// a Dormant minion stops it too. From the middle the direction is unknown (no replay): a random
		/// side with a neighbour is picked once and kept.
		/// </summary>
		private static void DominoEffect(Game g, IEntity source, Minion target)
		{
			List<Minion> row = target.Controller.BoardZone.ToList();
			int pos = row.IndexOf(target);
			if (pos < 0)
				return;

			bool hasLeft = pos > 0, hasRight = pos < row.Count - 1;
			int dir;
			if (hasLeft && hasRight)
			{
				dir = g.Random.Next(2) == 0 ? -1 : 1;
				g.OnRandomHappened(true);
			}
			else
				dir = hasLeft ? -1 : 1;

			var chain = new List<Minion> { target };
			for (int i = pos + dir; i >= 0 && i < row.Count; i += dir)
			{
				if (row[i] is Location || row[i].Untouchable)
					break;
				chain.Add(row[i]);
			}

			for (int k = 0; k < chain.Count; k++)
				Generic.DamageCharFunc.Invoke((IPlayable)source, chain[k], 2 + k, false);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [MIS_027] Domino Effect - Deal $2 damage to a minion. Repeat to the left or right, dealing 1 more damage each time.
			cards["MIS_027"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion target)
						DominoEffect(g, s, target);
				})
			});

			// [CATA_560] Confront the Tol'vir - Summon each 1-Cost minion you've played this game.
			// every play counts, duplicates included (30 copies of one 1-drop -> all of them), while there is room.
			// Not checked on replays: the opponent's plays are hidden there.
			cards["CATA_560"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (PlayHistoryEntry e in c.PlayHistory.ToList())
					{
						if (c.BoardZone.IsFull)
							break;
						if (e.SourceCard.Type != CardType.MINION || e.SourceCard.Cost != 1)
							continue;
						var minion = (Minion)Entity.FromCard(c, e.SourceCard, new EntityData
						{
							{ GameTag.ZONE, (int)Zone.PLAY },
							{ GameTag.DISPLAYED_CREATOR, s.Id }
						});
						Generic.SummonBlock.Invoke(g, minion, -1, s);
					}
				})
			});

			// [SCH_524] Shield of Honor - Give a damaged minion +3 Attack and Divine Shield.
			cards["SCH_524"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_DAMAGED_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("SCH_524e", EntityType.TARGET),
					new SetGameTagTask(GameTag.DIVINE_SHIELD, 1, EntityType.TARGET))
			});
			cards["SCH_524e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) });

			// [BAR_546] Wildfire - Your Hero Power deals 1 more damage this game.
			cards["BAR_546"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("BAR_546e", EntityType.CONTROLLER)
			});
			cards["BAR_546e"] = new CardDef(new Power
			{
				Enchant = new Enchant(GameTag.HEROPOWER_DAMAGE, EffectOperator.ADD, 1)
			});

			// [CORE_BAR_801] Wound Prey - Deal $1 damage. Summon a 1/1 Hyena with Rush.
			cards["CORE_BAR_801"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(1, EntityType.TARGET, true),
					new SummonTask("BAR_035t"))
			});

			// [SCH_604] Overwhelm - Deal $2 damage to a minion. Deal one more damage for each Beast you control.
			cards["SCH_604"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is ICharacter target))
						return;
					int beasts = c.BoardZone.Count(m => !(m is Location) && m.IsRace(Race.BEAST));
					Generic.DamageCharFunc.Invoke((IPlayable)s, target, 2 + beasts, true);
				})
			});

			// [CS3_002] Ritual of Doom - Destroy a friendly minion. If you had 5 or more, summon a 5/5 Demon.
			// Replays: the victim dies (DEATHS block, Deathrattles) before the Demon is summoned.
			cards["CS3_002"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool hadFive = c.BoardZone.Count(m => !(m is Location)) >= 5;
					new DestroyTask(EntityType.TARGET, true).Process(g, c, s, t, st);
					if (hadFive)
						new SummonTask("CS3_002t").Process(g, c, s, t, st);
				})
			});

			// [BAR_910] Grimoire of Sacrifice - Destroy a friendly minion. Deal $2 damage to all enemy minions.
			// Replays: two power blocks, no DEATHS between them.
			cards["BAR_910"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DestroyTask(EntityType.TARGET),
					new DamageTask(2, EntityType.OP_MINIONS, true))
			});

			// [RLK_823] Undying Allies - After you play an Undead this turn, give it Reborn.
			// RLK_823e carries TAG_ONE_TURN_EFFECT: the engine removes it at the end of the turn.
			cards["RLK_823"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("RLK_823e", EntityType.CONTROLLER)
			});
			cards["RLK_823e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsRace(Race.UNDEAD),
					SingleTask = new SetGameTagTask(GameTag.REBORN, 1, EntityType.TARGET)
				}
			});

			// [NX2_019] Mind Sear - Deal $2 damage to a minion. If it dies, deal $3 damage to the enemy hero.
			cards["NX2_019"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.TARGET, true),
					new ConditionTask(EntityType.TARGET, SelfCondition.IsDead),
					new FlagTask(true, new DamageTask(3, EntityType.OP_HERO, true)))
			});

			// [CORE_SW_108] First Flame - Deal $2 damage to a minion. Add a Second Flame to your hand.
			cards["CORE_SW_108"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.TARGET, true),
					new AddCardTo("SW_108t", EntityType.HAND))
			});

			// [SW_108t] Second Flame - Deal $2 damage to a minion.
			cards["SW_108t"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new DamageTask(2, EntityType.TARGET, true)
			});
		}
	}
}
