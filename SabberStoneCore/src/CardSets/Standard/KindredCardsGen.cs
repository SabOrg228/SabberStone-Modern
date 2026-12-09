// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Primalfin Challenger and its one-shot Kindred repeat marker.</summary>
	internal static class KindredCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["TLC_251"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask(EmeraldDreamMechanics.KindredTwiceEnchant, EntityType.CONTROLLER)
			});
			cards[EmeraldDreamMechanics.KindredTwiceEnchant] = new CardDef(new Power { Enchant = new Enchant() });
		}
	}
}
