// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (15 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ScholomanceScholoMetadata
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
				new Card("SCH_537", 59703, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_537", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_537", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 3), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 12), new Tag((GameTag)200, 21), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)476, 136) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SCH_539", 60004, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_539", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_539", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 4), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 3), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)363, 1) }),
				new Card("SCH_539e", 64257, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_539e", "CARDNAME", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SCH_605", 59452, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_605", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_605", "CARDTEXT", "XML255")), new Tag((GameTag)45, 6), new Tag((GameTag)47, 4), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 12), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SCH_607", 59457, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_607", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_607", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 3), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)443, 1), new Tag((GameTag)476, 6) }, new Dictionary<PlayReq, int> {  }, new string[] { "SCH_607a", "SCH_607b" }, new Tag[] {  }),
				new Card("SCH_607a", 59896, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_607a", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_607a", "CARDTEXT", "XML255")), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 3), new Tag((GameTag)201, 3), new Tag((GameTag)202, 5), new Tag((GameTag)476, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SCH_607b", 59898, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_607b", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_607b", "CARDTEXT", "XML255")), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 3), new Tag((GameTag)201, 3), new Tag((GameTag)202, 5), new Tag((GameTag)476, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)240, 1) }),
				new Card("SCH_607e", 59695, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_607e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_607e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 3), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SCH_612", 59542, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_612", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_612", "CARDTEXT", "XML255")), new Tag((GameTag)48, 6), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 2), new Tag((GameTag)201, 3), new Tag((GameTag)202, 5), new Tag((GameTag)203, 4), new Tag((GameTag)215, 2), new Tag((GameTag)321, 1), new Tag((GameTag)443, 1), new Tag((GameTag)476, 130), new Tag((GameTag)1635, 4) }, new Dictionary<PlayReq, int> {  }, new string[] { "SCH_612a", "SCH_612b" }, new Tag[] { new Tag((GameTag)791, 1) }),
				new Card("SCH_612a", 59543, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_612a", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_612a", "CARDTEXT", "XML255")), new Tag((GameTag)48, 6), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 2), new Tag((GameTag)201, 3), new Tag((GameTag)202, 5), new Tag((GameTag)476, 130), new Tag((GameTag)1635, 4) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SCH_612b", 59544, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_612b", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_612b", "CARDTEXT", "XML255")), new Tag((GameTag)48, 6), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 2), new Tag((GameTag)201, 3), new Tag((GameTag)202, 5), new Tag((GameTag)215, 2), new Tag((GameTag)476, 130), new Tag((GameTag)1635, 4) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)791, 1) }),
				new Card("SCH_612t", 59552, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_612t", "CARDNAME", "XML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 2), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 2), new Tag((GameTag)200, 21), new Tag((GameTag)202, 4), new Tag((GameTag)476, 130), new Tag((GameTag)2831, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SCH_613", 59553, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_613", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_613", "CARDTEXT", "XML255")), new Tag((GameTag)325, CardTextCatalog.Get("SCH_613", "TARGETING_ARROW_TEXT", "XML255")), new Tag((GameTag)45, 5), new Tag((GameTag)47, 4), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)190, 1), new Tag((GameTag)199, 2), new Tag((GameTag)201, 3), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)476, 130) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SCH_618", 59720, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_618", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_618", "CARDTEXT", "XML255")), new Tag((GameTag)45, 1), new Tag((GameTag)47, 1), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 14), new Tag((GameTag)200, 11), new Tag((GameTag)201, 3), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)476, 8196), new Tag((GameTag)480, 7) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SCH_618e", 60357, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SCH_618e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SCH_618e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.SCHOLOMANCE), new Tag((GameTag)199, 3), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
