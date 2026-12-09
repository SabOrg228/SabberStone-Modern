// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (15 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SupplyRunMetadata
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
				new Card("CATA_820", 121757, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_820", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_820", "CARDTEXT", "XML255")), new Tag((GameTag)2, 121758), new Tag((GameTag)3, 121760), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 3), new Tag((GameTag)201, 3), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1544, 1), new Tag((GameTag)4239, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CATA_820e", 121761, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_820e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_820e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 3), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CATA_820t", 121758, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_820t", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_820t", "CARDTEXT", "XML255")), new Tag((GameTag)3, 121760), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 3), new Tag((GameTag)202, 5), new Tag((GameTag)401, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)2889, 121757), new Tag((GameTag)4240, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CATA_820t2", 121760, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_820t2", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_820t2", "CARDTEXT", "XML255")), new Tag((GameTag)3, 121758), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 3), new Tag((GameTag)202, 5), new Tag((GameTag)401, 1), new Tag((GameTag)2889, 121757), new Tag((GameTag)4240, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("DINO_405", 118413, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("DINO_405", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("DINO_405", "CARDTEXT", "XML255")), new Tag((GameTag)2, 2), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 5), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)535, 2), new Tag((GameTag)1724, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)2311, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("DINO_405e", 118415, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("DINO_405e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("DINO_405e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 5), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				// ETC_387: the Entourage lists the two options only (Actions/Generic.cs reads it when it has exactly 2 entries).
				new Card("ETC_387", 94251, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("ETC_387", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("ETC_387", "CARDTEXT", "XML255")), new Tag((GameTag)48, 4), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.BATTLE_OF_THE_BANDS), new Tag((GameTag)199, 2), new Tag((GameTag)202, 5), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)443, 1), new Tag((GameTag)818, 1), new Tag((GameTag)1635, 4) }, new Dictionary<PlayReq, int> {  }, new string[] { "ETC_387b", "ETC_387c" }, new Tag[] {  }),
				new Card("ETC_387b", 97610, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("ETC_387b", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("ETC_387b", "CARDTEXT", "XML255")), new Tag((GameTag)48, 4), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.BATTLE_OF_THE_BANDS), new Tag((GameTag)199, 2), new Tag((GameTag)202, 5), new Tag((GameTag)1635, 4) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("ETC_387c", 97611, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("ETC_387c", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("ETC_387c", "CARDTEXT", "XML255")), new Tag((GameTag)48, 4), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.BATTLE_OF_THE_BANDS), new Tag((GameTag)199, 2), new Tag((GameTag)202, 5), new Tag((GameTag)1635, 4) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("ETC_387ct", 97613, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("ETC_387ct", "CARDNAME", "XML255")), new Tag((GameTag)45, 8), new Tag((GameTag)47, 8), new Tag((GameTag)48, 8), new Tag(GameTag.CARD_SET, (int)CardSet.BATTLE_OF_THE_BANDS), new Tag((GameTag)199, 2), new Tag((GameTag)202, 4) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TIME_030", 120489, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TIME_030", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TIME_030", "CARDTEXT", "XML255")), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag((GameTag)199, 9), new Tag((GameTag)202, 5), new Tag((GameTag)203, 4), new Tag((GameTag)321, 1), new Tag((GameTag)1635, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TIME_030e1", 123012, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TIME_030e1", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TIME_030e1", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag((GameTag)199, 9), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TIME_030e2", 123013, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TIME_030e2", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TIME_030e2", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag((GameTag)199, 9), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				Races(new Card("TIME_053", 120954, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TIME_053", "CARDNAME", "XML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 7), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag((GameTag)199, 12), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)2540, 1), new Tag((GameTag)2589, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }), Race.ELEMENTAL),
				new Card("TIME_770", 121142, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TIME_770", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TIME_770", "CARDTEXT", "XML255")), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag((GameTag)199, 7), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
