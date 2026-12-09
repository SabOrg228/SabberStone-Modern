// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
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
	/// <summary>
	/// next-turn spell taxes (Cult Neophyte, Speaker Stomper, Mana Burn) and spells/minions whose
	/// cost depends on the board, the hand, armor, draws or deaths (cost-for-each pattern).
	/// </summary>
	internal static class CostsCardsGen
	{
		private static int UniqueMinionTypes(IPlayable owner)
		{
			int count = 0;
			foreach (Race race in Enum.GetValues(typeof(Race)))
			{
				if (race == Race.INVALID || race == Race.ALL)
					continue;
				if (owner.Controller.BoardZone.Any(m => m.IsRace(race)))
					count++;
			}
			return count;
		}

		/// <summary>Enchantment on the opponent: their spells cost <paramref name="n"/> more until their turn ends.</summary>
		private static CardDef SpellTax(int n) => new CardDef(new Power
		{
			Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(n))
			{
				Condition = SelfCondition.IsSpell,
				RemoveTrigger = (TriggerType.TURN_END, SelfCondition.IsOpTurn)
			}
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [CORE_SCH_713] Cult Neophyte - Battlecry: Your opponent's spells cost (1) more next turn.
			cards["CORE_SCH_713"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("SCH_713e", EntityType.OP_CONTROLLER)
			});
			cards["SCH_713e"] = SpellTax(1);

			// [JAM_034] Speaker Stomper - Tradeable. Battlecry: Enemy spells cost (2) more next turn.
			cards["JAM_034"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("JAM_034e", EntityType.OP_CONTROLLER)
			});
			cards["JAM_034e"] = SpellTax(2);

			// [BT_753] Mana Burn - Your opponent has 2 fewer Mana Crystals next turn.
			// Replay BT_753e: at the start of their turn the opponent's RESOURCES_USED rises by 2 (no overload involved).
			cards["BT_753"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("BT_753e", EntityType.OP_CONTROLLER)
			});
			cards["BT_753e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					EitherTurn = true,
					Condition = SelfCondition.IsOpTurn,
					SingleTask = ComplexTask.Create(
						new CustomTask((g, c, s, t, st) => c.Opponent.UsedMana += 2),
						RemoveEnchantmentTask.Task)
				}
			});

			// [TOY_883] Table Flip - Deal $3 damage to all enemy minions. Costs (1) less for each other card in your hand.
			cards["TOY_883"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(3, EntityType.OP_MINIONS, true),
				Aura = new AdaptiveCostEffect(p => Math.Max(0, p.Controller.HandZone.Count - 1))
			});

			// [WW_336] Prismatic Beam - Deal $3 damage to all enemies. Costs (1) less for each enemy minion.
			cards["WW_336"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(3, EntityType.ENEMIES, true),
				Aura = new AdaptiveCostEffect(p => p.Controller.Opponent.BoardZone.Count)
			});

			// [TIME_715] For Glory! - Draw 2 cards. Costs (1) less for each minion your opponent controls.
			cards["TIME_715"] = new CardDef(new Power
			{
				PowerTask = new DrawTask(2),
				Aura = new AdaptiveCostEffect(p => p.Controller.Opponent.BoardZone.Count)
			});

			// [RLK_603] Light of the Phoenix - Draw 2 cards. Costs (1) less for each damaged friendly character.
			cards["RLK_603"] = new CardDef(new Power
			{
				PowerTask = new DrawTask(2),
				Aura = new AdaptiveCostEffect(p => p.Controller.BoardZone.Count(m => m.Damage > 0)
				                                   + (p.Controller.Hero.Damage > 0 ? 1 : 0))
			});

			// [AV_108] Shield Shatter - Deal $5 damage to all minions. Costs (1) less for each Armor you have.
			cards["AV_108"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(5, EntityType.ALLMINIONS, true),
				Aura = new AdaptiveCostEffect(p => p.Controller.Hero.Armor)
			});

			// [SW_037] Irebound Brute - Taunt. Costs (1) less for each card drawn this turn.
			cards["SW_037"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.NumCardsDrawnThisTurn)
			});

			// [SW_092] Anetheron - Costs (1) if your hand is full.
			cards["SW_092"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => 1, EffectOperator.SET,
					new SelfCondition(me => me.Controller.HandZone.IsFull))
			});

			// [CATA_308] Medivh's Triumph - Deal $4 damage to all minions. Costs (1) if you control a Legendary card.
			cards["CATA_308"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(4, EntityType.ALLMINIONS, true),
				Aura = new AdaptiveCostEffect(p => 1, EffectOperator.SET,
					new SelfCondition(me => me.Controller.BoardZone.Any(m => m.Card.Rarity == Rarity.LEGENDARY)))
			});

			// [DMF_528] Tent Trasher - Rush. Costs (1) less for each friendly minion with a unique minion type.
			// Read as: each minion type present among your minions counts once.
			cards["DMF_528"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(UniqueMinionTypes)
			});

			// [END_004] Remnant of Rage - Costs (1) less for each minion that died this turn. Battlecry: Draw 2 cards.
			cards["END_004"] = new CardDef(new Power
			{
				PowerTask = new DrawTask(2),
				Aura = AdaptiveCostEffect.NumEachMinionDiedThisTurn
			});
		}
	}
}
