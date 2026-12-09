// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (8 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TlcMetadata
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
				new Card("TLC_109", 117889, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_109", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_109", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)415, 1), new Tag((GameTag)1342, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TLC_233", 117652, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_233", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_233", "CARDTEXT", "NXML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 2), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 2), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)4533, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)190, 1) }),
				new Card("TLC_233e", 117647, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_233e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_233e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 2), new Tag((GameTag)202, 6), new Tag((GameTag)330, 1), new Tag((GameTag)331, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TLC_483", 120582, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_483", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_483", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 4), new Tag((GameTag)47, 2), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 4), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)415, 1) }),
				new Card("TLC_517", 117699, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_517", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_517", "CARDTEXT", "XML255")), new Tag((GameTag)2, 1), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 7), new Tag((GameTag)202, 5), new Tag((GameTag)203, 4), new Tag((GameTag)321, 1), new Tag((GameTag)1724, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TLC_633", 117950, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_633", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_633", "CARDTEXT", "XML255")), new Tag((GameTag)325, CardTextCatalog.Get("TLC_633", "TARGETING_ARROW_TEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 5), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 14), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TLC_903", 117687, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_903", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_903", "CARDTEXT", "NXML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 5), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 14), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)791, 1), new Tag((GameTag)4028, 1), new Tag((GameTag)4533, 1), new Tag((GameTag)4548, 1), new Tag((GameTag)4578, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TLC_903e", 123335, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_903e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_903e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 14), new Tag((GameTag)202, 6), new Tag((GameTag)338, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
