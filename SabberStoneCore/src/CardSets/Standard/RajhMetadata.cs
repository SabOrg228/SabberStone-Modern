// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (2 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class RajhMetadata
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
				new Card("BE_004", 132353, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BE_004", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BE_004", "CARDTEXT", "XML255")), new Tag((GameTag)45, 4), new Tag((GameTag)47, 4), new Tag((GameTag)48, 5), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.BE), new Tag((GameTag)199, 5), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1932, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)4556, 1) }),
				new Card("BE_004p", 132368, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BE_004p", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BE_004p", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.BE), new Tag((GameTag)199, 12), new Tag((GameTag)202, 10), new Tag((GameTag)684, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
