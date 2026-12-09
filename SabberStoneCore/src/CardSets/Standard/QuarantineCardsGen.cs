// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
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
	internal static class QuarantineCardsGen
	{
		internal static void AddAll(Dictionary<string, CardDef> cards)
		{
			cards["GDB_472"] = new CardDef(new Power
			{
				ComboTask = new AddCardTo("CS2_072", EntityType.HAND)
			});

			cards["AV_226"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = ComplexTask.Secret(ComplexTask.Create(
						new SetGameTagTask(GameTag.CANT_PLAY, 1, EntityType.TARGET),
						new CopyTask(EntityType.TARGET, Zone.HAND, addToStack: true, toOpponent: true),
						new AddEnchantmentTask("AV_226e", EntityType.STACK)))
				}
			});
			cards["AV_226e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AddCost(1))
			});

			cards["BT_493"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new EnqueueTask(6, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1))
				}
			});

			cards["EDR_481"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.IsTagValue(GameTag.ATK, 4, RelaSign.GEQ)),
					new FlagTask(true, new SummonCopyTask(EntityType.SOURCE)))
			});

			cards["NX2_027"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.HERO, new SelfCondition(p => p.Controller.Hero.Armor >= 5)),
					new FlagTask(true, new SummonCopyTask(EntityType.SOURCE)))
			});

			cards["REV_021"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.SetCost(0))
				{
					Restless = true,
					Condition = new SelfCondition(p => p is Minion &&
						p.Controller == p.Game.CurrentPlayer &&
						p.Controller.NumMinionsPlayedThisTurn % 3 == 2)
				}
			});

			cards["WW_813"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new AddCardTo("DS1_185", EntityType.HAND)
				}
			});
		}
	}
}
