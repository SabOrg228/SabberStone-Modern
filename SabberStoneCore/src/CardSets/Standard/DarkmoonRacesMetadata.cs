// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml (9 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class DarkmoonRacesMetadata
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
				new Card("YOP_009", 61947, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOP_009", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOP_009", "CARDTEXT", "XML255")), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag((GameTag)199, 12), new Tag((GameTag)202, 5), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)476, 48), new Tag((GameTag)1635, 5), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOP_013", 61951, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOP_013", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOP_013", "CARDTEXT", "XML255")), new Tag((GameTag)187, 2), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag((GameTag)199, 10), new Tag((GameTag)202, 7), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOP_013e", 62004, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOP_013e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOP_013e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOP_014", 61952, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOP_014", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOP_014", "CARDTEXT", "XML255")), new Tag((GameTag)45, 4), new Tag((GameTag)47, 2), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag((GameTag)199, 10), new Tag((GameTag)200, 17), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOP_014e", 62003, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOP_014e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOP_014e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOP_016", 61954, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOP_016", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOP_016", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag((GameTag)199, 7), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)219, 1) }),
				new Card("YOP_023", 61961, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOP_023", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOP_023", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag((GameTag)199, 8), new Tag((GameTag)202, 5), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)1635, 4), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)215, 1) }),
				new Card("YOP_028", 61966, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOP_028", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOP_028", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 4), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag((GameTag)199, 3), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOP_029", 61967, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOP_029", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOP_029", "CARDTEXT", "XML255")), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag((GameTag)199, 12), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)415, 1), new Tag((GameTag)476, 6), new Tag((GameTag)1342, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
