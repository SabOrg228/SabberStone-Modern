// SPDX-License-Identifier: AGPL-3.0-or-later

// Card definitions from the pinned build 255130 CardDefs.xml.
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class LateMetadata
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
				new Card("LEG_RLK_753", 113189, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("LEG_RLK_753", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("LEG_RLK_753", "CARDTEXT", "XML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 2), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.LEGACY), new Tag((GameTag)199, 1), new Tag((GameTag)200, 11), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)858, 82269), new Tag((GameTag)2198, 1), new Tag((GameTag)4058, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)2559, 1) }),
				new Card("MAW_008", 79549, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MAW_008", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MAW_008", "CARDTEXT", "XML255")), new Tag((GameTag)45, 4), new Tag((GameTag)47, 5), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 14), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MAW_015", 78145, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MAW_015", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MAW_015", "CARDTEXT", "XML255")), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 5), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1452, 1652), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MAW_015e", 79601, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MAW_015e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MAW_015e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 5), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MAW_019", 79608, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MAW_019", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MAW_019", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 7), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MAW_019e", 79609, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MAW_019e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MAW_019e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 7), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MAW_030", 79774, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MAW_030", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MAW_030", "CARDTEXT", "XML255")), new Tag((GameTag)45, 10), new Tag((GameTag)47, 6), new Tag((GameTag)48, 8), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 8), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)189, 1), new Tag((GameTag)194, 1), new Tag((GameTag)791, 1) }),
				new Card("MAW_030e2", 86515, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MAW_030e2", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MAW_030e2", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 8), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MAW_030e3", 86516, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MAW_030e3", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MAW_030e3", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 8), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MAW_030e4", 86517, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MAW_030e4", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MAW_030e4", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 8), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MEND_041", 123478, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MEND_041", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MEND_041", "CARDTEXT", "XML255")), new Tag((GameTag)45, 7), new Tag((GameTag)47, 3), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)190, 1), new Tag((GameTag)199, 2), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("MEND_302", 123490, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("MEND_302", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("MEND_302", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 3), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 3), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("RLK_753e", 91991, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("RLK_753e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("RLK_753e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)199, 1), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
