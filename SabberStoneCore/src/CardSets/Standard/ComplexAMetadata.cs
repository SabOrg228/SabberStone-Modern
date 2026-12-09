// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (15 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ComplexAMetadata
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
				new Card("AV_107", 67192, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("AV_107", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("AV_107", "CARDTEXT", "XML255")), new Tag((GameTag)48, 6), new Tag(GameTag.CARD_SET, (int)CardSet.ALTERAC_VALLEY), new Tag((GameTag)199, 8), new Tag((GameTag)202, 5), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)415, 1), new Tag((GameTag)1342, 1), new Tag((GameTag)1635, 3) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)208, 1) }),
				Races(new Card("AV_257", 67778, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("AV_257", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("AV_257", "CARDTEXT", "XML255")), new Tag((GameTag)45, 6), new Tag((GameTag)47, 6), new Tag((GameTag)48, 7), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.ALTERAC_VALLEY), new Tag((GameTag)199, 8), new Tag((GameTag)200, 18), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1452, 72818), new Tag((GameTag)2165, 1), new Tag((GameTag)2542, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)208, 1) }), Race.BEAST),
				Races(new Card("AV_257t", 72818, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("AV_257t", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("AV_257t", "CARDTEXT", "XML255")), new Tag((GameTag)45, 4), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.ALTERAC_VALLEY), new Tag((GameTag)199, 8), new Tag((GameTag)200, 18), new Tag((GameTag)201, 3), new Tag((GameTag)202, 4), new Tag((GameTag)208, 1), new Tag((GameTag)2542, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }), Race.BEAST),
				new Card("AV_292", 70249, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("AV_292", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("AV_292", "CARDTEXT", "XML255")), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.ALTERAC_VALLEY), new Tag((GameTag)199, 2), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("AV_292e", 70250, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("AV_292e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("AV_292e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.ALTERAC_VALLEY), new Tag((GameTag)199, 2), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("AV_292e2", 74750, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("AV_292e2", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("AV_292e2", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.ALTERAC_VALLEY), new Tag((GameTag)199, 2), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("AV_333", 70103, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("AV_333", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("AV_333", "CARDTEXT", "XML255")), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.ALTERAC_VALLEY), new Tag((GameTag)199, 3), new Tag((GameTag)202, 5), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)415, 1), new Tag((GameTag)1342, 1), new Tag((GameTag)1635, 4) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("BAR_030", 62750, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BAR_030", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BAR_030", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.THE_BARRENS), new Tag((GameTag)199, 3), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)415, 1), new Tag((GameTag)1342, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)219, 1) }),
				new Card("BAR_539", 63040, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BAR_539", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BAR_539", "CARDTEXT", "XML255")), new Tag((GameTag)48, 8), new Tag(GameTag.CARD_SET, (int)CardSet.THE_BARRENS), new Tag((GameTag)199, 2), new Tag((GameTag)202, 5), new Tag((GameTag)203, 4), new Tag((GameTag)321, 1), new Tag((GameTag)1635, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("BAR_539e", 63041, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BAR_539e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BAR_539e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.THE_BARRENS), new Tag((GameTag)199, 2), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("BT_114", 56471, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BT_114", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BT_114", "CARDTEXT", "XML255")), new Tag((GameTag)45, 6), new Tag((GameTag)47, 5), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE), new Tag((GameTag)199, 8), new Tag((GameTag)200, 18), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("BT_292", 57546, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BT_292", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BT_292", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE), new Tag((GameTag)199, 5), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1635, 5) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("BT_292e", 57548, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BT_292e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BT_292e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE), new Tag((GameTag)199, 5), new Tag((GameTag)202, 6), new Tag((GameTag)203, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("BT_301", 56502, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BT_301", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BT_301", "CARDTEXT", "XML255")), new Tag((GameTag)45, 5), new Tag((GameTag)47, 5), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE), new Tag((GameTag)199, 9), new Tag((GameTag)200, 15), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)791, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				Races(new Card("BT_341", 57688, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BT_341", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BT_341", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 9), new Tag((GameTag)47, 4), new Tag((GameTag)48, 7), new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE), new Tag((GameTag)190, 1), new Tag((GameTag)199, 6), new Tag((GameTag)200, 24), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)321, 1), new Tag((GameTag)2534, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }), Race.UNDEAD),
			};
		}
	}
}
