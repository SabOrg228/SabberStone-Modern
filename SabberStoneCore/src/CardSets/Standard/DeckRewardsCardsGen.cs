// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class DeckRewardsCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["WON_145"] = new CardDef(cards["CORE_WON_145"].Power);
		}
	}
}
