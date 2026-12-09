// SPDX-License-Identifier: AGPL-3.0-or-later

// Card definitions from the pinned build 255130 CardDefs.xml.
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class RoshamboMetadata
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
				new Card("MIS_916", 105262, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_916", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_916", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 2), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MIS_916a", 106676, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_916a", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_916a", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 5), new Tag((GameTag)684, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MIS_916b", 106677, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_916b", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_916b", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 5), new Tag((GameTag)684, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MIS_916c", 106678, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_916c", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_916c", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 5), new Tag((GameTag)684, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MIS_916e", 106680, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_916e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_916e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
