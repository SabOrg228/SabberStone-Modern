// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TidesSupportCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["TID_000"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(source => source.Controller.RemainingMana > 0),
					SingleTask = new AddEnchantmentTask("TID_000e", EntityType.SOURCE)
				}
			});
			cards["TID_000e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2))
			});
		}
	}
}
