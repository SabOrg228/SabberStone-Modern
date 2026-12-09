// SPDX-License-Identifier: AGPL-3.0-or-later

// Card definitions from the pinned build 255130 CardDefs.xml.
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ReplayMetadata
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
				new Card("JAIL_500", 125983, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("JAIL_500", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("JAIL_500", "CARDTEXT", "XML255")), new Tag((GameTag)48, 5), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.ESCAPEFROM_VIOLET_HOLD), new Tag((GameTag)199, 7), new Tag((GameTag)202, 5), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)676, 1), new Tag((GameTag)2589, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
