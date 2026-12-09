// SPDX-License-Identifier: AGPL-3.0-or-later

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
	/// "your next X costs less" (DrawAndTargetFixture ETC_106e pattern), a next-turn minion tax (DiscardFixture SpellTax pattern)
	/// and costs that follow the game state (AdaptiveCostEffect): Kindling Elemental, Aqua Archivist, Bloodsail Deckhand,
	/// Anonymous Informant, Cold Feet, Crowd Control, Solar Flare, Cutting Class.
	/// </summary>
	internal static class KindlingElementalCostsCardsGen
	{
		/// <summary>Controller enchantment: the next card matching <paramref name="condition"/> gets <paramref name="effect"/>.</summary>
		private static CardDef NextCard(IEffect effect, SelfCondition condition, TriggerType played) => new CardDef(new Power
		{
			Aura = new Aura(AuraType.HAND, effect)
			{
				Condition = condition,
				RemoveTrigger = (played, condition)
			}
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [BAR_854] Kindling Elemental - Battlecry: The next Elemental you play costs (1) less.
			cards["BAR_854"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("BAR_854e", EntityType.CONTROLLER)
			});
			cards["BAR_854e"] = NextCard(Effects.ReduceCost(1), SelfCondition.IsRace(Race.ELEMENTAL), TriggerType.PLAY_MINION);

			// [TTN_095] Aqua Archivist - Battlecry: The next Elemental you play costs (2) less.
			cards["TTN_095"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("TTN_095e", EntityType.CONTROLLER)
			});
			cards["TTN_095e"] = NextCard(Effects.ReduceCost(2), SelfCondition.IsRace(Race.ELEMENTAL), TriggerType.PLAY_MINION);

			// [CS3_008] Bloodsail Deckhand - Battlecry: The next weapon you play costs (1) less.
			cards["CS3_008"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("CS3_008e", EntityType.CONTROLLER)
			});
			cards["CS3_008e"] = NextCard(Effects.ReduceCost(1), SelfCondition.IsWeapon, TriggerType.PLAY_CARD);

			// [REV_841] Anonymous Informant - Battlecry: The next Secret you play costs (0).
			// Replays: REV_841e lands on the player and stays past the turn.
			cards["REV_841"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("REV_841e", EntityType.CONTROLLER)
			});
			cards["REV_841e"] = NextCard(Effects.SetCost(0), SelfCondition.IsSecret, TriggerType.PLAY_CARD);

			// [JAM_006] Cold Feet - Enemy minions cost (5) more next turn.
			// Replays: the enchantment goes away when the opponent's turn ends (DiscardFixture SpellTax pattern).
			cards["JAM_006"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("JAM_006e", EntityType.OP_CONTROLLER)
			});
			cards["JAM_006e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(5))
				{
					Condition = SelfCondition.IsMinion,
					RemoveTrigger = (TriggerType.TURN_END, SelfCondition.IsOpTurn)
				}
			});

			// [JAIL_307] Crowd Control - Deal $2 damage to all minions, twice. If your deck has 25 or more cards, this costs (2) less.
			cards["JAIL_307"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.ALLMINIONS, true),
					new DamageTask(2, EntityType.ALLMINIONS, true)),
				Aura = new AdaptiveCostEffect(p => p.Controller.DeckZone.Count >= 25 ? 2 : 0)
			});

			// [GDB_305] Solar Flare - Deal $2 damage to all enemies. Costs (1) less for each Elemental you control.
			cards["GDB_305"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(2, EntityType.ENEMIES, true),
				Aura = new AdaptiveCostEffect(p => p.Controller.BoardZone.Count(m => !(m is Location) && m.IsRace(Race.ELEMENTAL)))
			});

			// [SCH_623] Cutting Class - Draw 2 cards. Costs (1) less per Attack of your weapon.
			cards["SCH_623"] = new CardDef(new Power
			{
				PowerTask = new DrawTask(2),
				Aura = new AdaptiveCostEffect(p => p.Controller.Hero.Weapon?.AttackDamage ?? 0)
			});
		}
	}
}
