// SPDX-License-Identifier: AGPL-3.0-or-later

// Card definitions from the pinned build 255130 CardDefs.xml.
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class RecipeMetadata
	{
		private static Card Races(Card card, params Race[] more)
		{
			foreach (Race race in more) card.AddRace(race);
			return card;
		}

		internal static Card[] GetCards()
		{
			return new[]
			{
				new Card("TLC_245", 118224, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_245", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_245", "CARDTEXT", "XML255")), new Tag((GameTag)45, 1), new Tag((GameTag)47, 2), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 12), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)2589, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)194, 1), new Tag((GameTag)217, 1) }),
			};
		}
	}
}
