// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (3 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class StormwindHooksMetadata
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
				new Card("SW_112", 64436, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SW_112", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SW_112", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 2), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.STORMWIND), new Tag((GameTag)199, 4), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)1946, 1) }),
				new Card("SW_436", 64384, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SW_436", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SW_436", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 4), new Tag((GameTag)47, 1), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.STORMWIND), new Tag((GameTag)199, 2), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1584, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SW_436e", 64389, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SW_436e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SW_436e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.STORMWIND), new Tag((GameTag)199, 2), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
