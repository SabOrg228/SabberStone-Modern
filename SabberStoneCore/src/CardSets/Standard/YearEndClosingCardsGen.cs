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
	internal static class YearEndClosingCardsGen
	{
		private static readonly Dictionary<PlayReq, int> OptionalCharacterTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }
		};

		private static readonly Dictionary<PlayReq, int> RequiredCharacterTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Give one 1/1 Chaotic Tendril at the end of the owner's turn.
			cards["YOG_517"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new AddCardTo("YOG_514", EntityType.HAND)
				}
			});

			// Count resolved spells and grant the temporary hero attack at five.
			cards["YOG_521"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c[UnderbrushTrackerCardsGen.ResolvedSpells] >= 5)
						Generic.AddEnchantmentBlock(g, Cards.FromId("YOG_521e"), (IPlayable)s, c.Hero);
				})
			});
			cards["YOG_521e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(4)) { IsOneTurnEffect = true }
			});

			cards["YOG_522"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					SpellMechanics.GrantConductivity(c))
			});

			// Deal three damage in both paths; Combo additionally gives a Tendril.
			ISimpleTask tentacleGripEffect = new DamageTask(3, EntityType.TARGET, true);
			cards["YOG_526"] = new CardDef(RequiredCharacterTarget, new Power
			{
				PowerTask = tentacleGripEffect,
				ComboTask = ComplexTask.Create(tentacleGripEffect, new AddCardTo("YOG_514", EntityType.HAND))
			});

			// The Battlecry only has a target while another live, targetable Mech is controlled.
			cards["YOG_527"] = new CardDef(OptionalCharacterTarget, new Power
			{
				TargetingCondition = new SelfCondition(p => p.Controller.BoardZone.GetAll().Any(m =>
					m != p && m.Card.Type == CardType.MINION && m.Card.IsRace(Race.MECHANICAL) &&
					!m.Untouchable && !m.ToBeDestroyed && m.Health > 0)),
				PowerTask = new DamageTask(4, EntityType.TARGET)
			});

			// Four mana crystals are refreshed only after at least five resolved spells.
			cards["YOG_528"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c[UnderbrushTrackerCardsGen.ResolvedSpells] >= 5)
						c.UsedMana = System.Math.Max(0, c.UsedMana - 4);
				})
			});
		}
	}
}
