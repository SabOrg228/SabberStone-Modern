// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (1 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class CeaselessMetadata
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
				new Card("GDB_142", 111914, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("GDB_142", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("GDB_142", "CARDTEXT", "XML255")), new Tag((GameTag)45, 10), new Tag((GameTag)47, 10), new Tag((GameTag)48, 100), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)2589, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
