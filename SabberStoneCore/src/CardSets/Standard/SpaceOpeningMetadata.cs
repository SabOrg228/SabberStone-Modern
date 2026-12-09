// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (12 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SpaceOpeningMetadata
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
				new Card("SC_758", 113177, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_758", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_758", "CARDTEXT", "XML255")), new Tag((GameTag)2, 1), new Tag((GameTag)45, 4), new Tag((GameTag)47, 9), new Tag((GameTag)48, 12), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 4), new Tag((GameTag)200, 17), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)3469, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SC_760", 113181, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_760", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_760", "CARDTEXT", "XML255")), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 4), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)3469, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SC_761", 113192, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_761", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_761", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 7), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)220, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)3469, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SC_763", 113735, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_763", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_763", "CARDTEXT", "XML255")), new Tag((GameTag)45, 8), new Tag((GameTag)47, 5), new Tag((GameTag)48, 7), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)190, 1), new Tag((GameTag)194, 1), new Tag((GameTag)199, 2), new Tag((GameTag)200, 17), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)3469, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SC_763e", 118196, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_763e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_763e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 2), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SC_765", 113739, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_765", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_765", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 5), new Tag((GameTag)47, 3), new Tag((GameTag)48, 6), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 7), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)3469, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TSC_017", 71701, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TSC_017", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TSC_017", "CARDTEXT", "XML255")), new Tag((GameTag)325, CardTextCatalog.Get("TSC_017", "TARGETING_ARROW_TEXT", "XML255")), new Tag((GameTag)45, 4), new Tag((GameTag)47, 4), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag((GameTag)199, 12), new Tag((GameTag)200, 92), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TSC_020", 71705, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TSC_020", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TSC_020", "CARDTEXT", "XML255")), new Tag((GameTag)45, 7), new Tag((GameTag)47, 3), new Tag((GameTag)48, 6), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag((GameTag)190, 1), new Tag((GameTag)199, 12), new Tag((GameTag)200, 92), new Tag((GameTag)201, 3), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TSC_020e2", 78379, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TSC_020e2", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TSC_020e2", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TSC_034", 72021, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TSC_034", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TSC_034", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 4), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag((GameTag)199, 12), new Tag((GameTag)200, 14), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TSC_060", 73431, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TSC_060", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TSC_060", "CARDTEXT", "XML255")), new Tag((GameTag)45, 5), new Tag((GameTag)47, 2), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.THE_SUNKEN_CITY), new Tag((GameTag)199, 5), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)190, 1), new Tag((GameTag)194, 1) }),
				new Card("YOP_035", 61973, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOP_035", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOP_035", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 3), new Tag((GameTag)47, 6), new Tag((GameTag)48, 5), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag((GameTag)199, 12), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)858, 38681), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
