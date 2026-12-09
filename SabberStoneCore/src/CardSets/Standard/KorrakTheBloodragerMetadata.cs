// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml (7 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class KorrakTheBloodragerMetadata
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
				new Card("AV_143", 70258, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("AV_143", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("AV_143", "CARDTEXT", "XML255")), new Tag((GameTag)45, 5), new Tag((GameTag)47, 3), new Tag((GameTag)48, 4), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.ALTERAC_VALLEY), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)217, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1932, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)1920, 1) }),
				new Card("BAR_048", 63074, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BAR_048", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BAR_048", "CARDTEXT", "XML255")), new Tag((GameTag)45, 4), new Tag((GameTag)47, 5), new Tag((GameTag)48, 4), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_BARRENS), new Tag((GameTag)199, 8), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)1932, 1), new Tag((GameTag)1948, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("GDB_343", 112084, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("GDB_343", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("GDB_343", "CARDTEXT", "XML255")), new Tag((GameTag)45, 5), new Tag((GameTag)47, 2), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)190, 1), new Tag((GameTag)191, 1), new Tag((GameTag)199, 12), new Tag((GameTag)200, 18), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)791, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SW_447", 64439, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SW_447", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SW_447", "CARDTEXT", "XML255")), new Tag((GameTag)45, 5), new Tag((GameTag)47, 5), new Tag((GameTag)48, 8), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.STORMWIND), new Tag((GameTag)199, 2), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)1077, 1) }),
				new Card("TOY_906", 102405, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_906", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_906", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 12), new Tag((GameTag)47, 4), new Tag((GameTag)48, 7), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)190, 1), new Tag((GameTag)199, 10), new Tag((GameTag)200, 17), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)3319, 1) }),
				new Card("TTN_845", 97527, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TTN_845", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TTN_845", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.TITANS), new Tag((GameTag)199, 14), new Tag((GameTag)202, 5), new Tag((GameTag)203, 4), new Tag((GameTag)321, 1), new Tag((GameTag)415, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)1077, 1) }),
				new Card("VAC_443", 108348, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("VAC_443", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("VAC_443", "CARDTEXT", "XML255")), new Tag((GameTag)45, 4), new Tag((GameTag)47, 4), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.ISLAND_VACATION), new Tag((GameTag)199, 4), new Tag((GameTag)200, 20), new Tag((GameTag)201, 3), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)1077, 1) }),
			};
		}
	}
}
