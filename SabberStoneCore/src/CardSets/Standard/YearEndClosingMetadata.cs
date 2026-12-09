// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml (8 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class YearEndClosingMetadata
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
				new Card("YOG_517", 101045, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOG_517", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOG_517", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 5), new Tag((GameTag)47, 2), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.TITANS), new Tag((GameTag)199, 9), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1452, 101021), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOG_521", 101080, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOG_521", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOG_521", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 2), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.TITANS), new Tag((GameTag)199, 14), new Tag((GameTag)200, 18), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)2459, 2), new Tag((GameTag)2460, 5) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOG_521e", 101081, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOG_521e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOG_521e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.TITANS), new Tag((GameTag)199, 14), new Tag((GameTag)202, 6), new Tag((GameTag)330, 1), new Tag((GameTag)338, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOG_522", 101097, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOG_522", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOG_522", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.TITANS), new Tag((GameTag)199, 8), new Tag((GameTag)202, 5), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)1635, 4), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOG_522e", 101098, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOG_522e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOG_522e", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag(GameTag.CARD_SET, (int)CardSet.TITANS), new Tag((GameTag)199, 8), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOG_526", 101557, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOG_526", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOG_526", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.TITANS), new Tag((GameTag)199, 7), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)220, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1452, 101021), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOG_527", 101559, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOG_527", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOG_527", "CARDTEXT", "XML255")), new Tag((GameTag)325, CardTextCatalog.Get("YOG_527", "TARGETING_ARROW_TEXT", "XML255")), new Tag((GameTag)45, 4), new Tag((GameTag)47, 4), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.TITANS), new Tag((GameTag)199, 7), new Tag((GameTag)200, 17), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOG_528", 101563, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOG_528", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOG_528", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.TITANS), new Tag((GameTag)199, 2), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)2459, 2), new Tag((GameTag)2460, 5) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
