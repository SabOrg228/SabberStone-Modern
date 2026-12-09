// SPDX-License-Identifier: AGPL-3.0-or-later

// Card definitions from the pinned build 255130 CardDefs.xml.
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class WhizbangsWorkshopWhizbangMetadata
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
				new Card("MIS_101", 105512, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_101", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_101", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)187, 1), new Tag((GameTag)47, 5), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 1), new Tag((GameTag)202, 7), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)2198, 1), new Tag((GameTag)4058, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)2559, 1) }),
				new Card("MIS_101e", 105513, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_101e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_101e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MIS_102", 105514, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_102", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_102", "CARDTEXT", "XML255")), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 14), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)415, 1), new Tag((GameTag)1342, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)217, 1) }),
				new Card("MIS_701", 105500, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_701", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_701", "CARDTEXT", "XML255")), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 8), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1635, 4), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MIS_705", 105505, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_705", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_705", "CARDTEXT", "XML255")), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 10), new Tag((GameTag)202, 5), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)190, 1), new Tag((GameTag)3630, 1) }),
				new Card("MIS_706", 105516, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_706", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_706", "CARDTEXT", "XML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 7), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)217, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MIS_902", 102376, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_902", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_902", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 10), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MIS_902e", 114352, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MIS_902e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MIS_902e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 10), new Tag((GameTag)202, 6), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
