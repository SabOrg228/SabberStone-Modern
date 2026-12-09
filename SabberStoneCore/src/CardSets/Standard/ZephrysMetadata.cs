// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (7 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ZephrysMetadata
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
				new Card("BT_495", 58494, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BT_495", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BT_495", "CARDTEXT", "XML255")), new Tag((GameTag)325, CardTextCatalog.Get("BT_495", "TARGETING_ARROW_TEXT", "XML255")), new Tag((GameTag)45, 4), new Tag((GameTag)47, 6), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.LEGACY), new Tag((GameTag)199, 14), new Tag((GameTag)202, 4), new Tag((GameTag)203, 2), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("BT_512", 59867, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BT_512", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BT_512", "CARDTEXT", "XML255")), new Tag((GameTag)48, 8), new Tag(GameTag.CARD_SET, (int)CardSet.LEGACY), new Tag((GameTag)199, 14), new Tag((GameTag)202, 5), new Tag((GameTag)203, 2), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("BT_512e", 57848, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BT_512e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BT_512e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.LEGACY), new Tag((GameTag)199, 14), new Tag((GameTag)202, 6), new Tag((GameTag)338, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("BT_512e3", 57568, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BT_512e3", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BT_512e3", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE), new Tag((GameTag)199, 14), new Tag((GameTag)202, 6), new Tag((GameTag)330, 2), new Tag((GameTag)331, 2) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("BT_740", 57732, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BT_740", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BT_740", "CARDTEXT", "XML255")), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.LEGACY), new Tag((GameTag)199, 14), new Tag((GameTag)202, 5), new Tag((GameTag)203, 2), new Tag((GameTag)321, 1), new Tag((GameTag)685, 1), new Tag((GameTag)1635, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("EX1_195", 60068, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("EX1_195", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("EX1_195", "CARDTEXT", "XML255")), new Tag((GameTag)325, CardTextCatalog.Get("EX1_195", "TARGETING_ARROW_TEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 2), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.LEGACY), new Tag((GameTag)199, 6), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("EX1_195e", 60072, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("EX1_195e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("EX1_195e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.EXPERT1), new Tag((GameTag)199, 6), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
