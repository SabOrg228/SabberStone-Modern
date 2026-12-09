// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>tokens and enchantments of the batch that have no effect of their own.</summary>
	internal static class TokenAndEnchantmentDefinitions
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			foreach (Model.Card card in ShadowHunterVoljinMetadata.GetCards())
				if (!cards.ContainsKey(card.Id))
					cards[card.Id] = card.Type == Enums.CardType.ENCHANTMENT ? new CardDef(new SabberStoneCore.Enchants.Power()) : new CardDef();
		}
	}
}
