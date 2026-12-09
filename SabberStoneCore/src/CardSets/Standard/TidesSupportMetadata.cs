// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (2 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TidesSupportMetadata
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
				new Card("TID_000", 75558, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TID_000", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TID_000", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 2), new Tag((GameTag)47, 2), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag((GameTag)199, 2), new Tag((GameTag)200, 18), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TID_000e", 75559, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TID_000e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TID_000e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag((GameTag)199, 2), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
