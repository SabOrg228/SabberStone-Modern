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
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	public static partial class DeathKnightCardsGen
	{
		static partial void AddAdvanced(IDictionary<string, CardDef> cards)
		{
			// The location has a separate activation action, not an on-play power.
			cards.Add("NX2_036", new CardDef());
			cards.Add("CORE_EDR_003", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					IPlayable[] candidates = controller.DeckZone.Where(entity => entity.Card[GameTag.CORPSE_SPENDER] == 1).ToArray();
					if (candidates.Length > 0)
					{
						game.OnRandomHappened(true);
						Generic.Draw(controller, candidates[game.Random.Next(candidates.Length)]);
					}
				})
			}));
			cards.Add("CORE_ETC_523", new CardDef(new Power
			{
				Aura = new AdaptiveEffect(new SelfCondition(entity => entity.Controller.AmountHeroHealedThisTurn > 0), GameTag.CARD_COSTS_HEALTH)
			}));
			cards.Add("NX2_035", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, controller, source, target, stack) => source[GameTag.TAG_SCRIPT_DATA_NUM_1]++)
				},
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (source[GameTag.TAG_SCRIPT_DATA_NUM_1] < 3)
						return;
					var enemies = controller.Opponent.BoardZone.GetAll().ToList();
					if (enemies.Count > 0)
						game.OnRandomHappened(true);
					for (int i = 0; i < 3 && enemies.Count > 0; i++)
					{
						int index = game.Random.Next(enemies.Count);
						enemies[index].IsFrozen = true;
						enemies.RemoveAt(index);
					}
				})
			}));
			cards.Add("NX2_037", new CardDef(new[] { "NX2_037t", "NX2_037t2" }, new Power
			{
				Trigger = new Trigger(TriggerType.FROZEN)
				{
					TriggerSource = TriggerSource.OP_MINIONS,
					FastExecution = true,
					SingleTask = new DestroyTask(EntityType.TARGET)
				}
			}));
			// The native FREEZE flag follows the same combat path as Water Elemental.
			cards.Add("NX2_037t", new CardDef());
			cards.Add("NX2_037t2", new CardDef());
		}
	}
}
