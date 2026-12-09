// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (6 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class QuestSpecialMetadata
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
				new Card("TLC_239", 117661, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_239", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_239", "CARDTEXT", "XML255")), new Tag((GameTag)48, 1), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 2), new Tag((GameTag)202, 5), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)462, 1), new Tag((GameTag)535, 3), new Tag((GameTag)676, 1), new Tag((GameTag)839, 1), new Tag((GameTag)1089, 117662), new Tag((GameTag)2589, 1), new Tag((GameTag)3674, 1), new Tag((GameTag)4297, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TLC_239e", 122816, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_239e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_239e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 2), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TLC_239t", 117662, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_239t", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_239t", "CARDTEXT", "XML255")), new Tag((GameTag)2, 1), new Tag((GameTag)32, 1), new Tag((GameTag)187, 5), new Tag((GameTag)47, 2), new Tag((GameTag)48, 3), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 2), new Tag((GameTag)202, 7), new Tag((GameTag)2589, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TLC_446", 117827, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_446", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_446", "CARDTEXT", "XML255")), new Tag((GameTag)48, 1), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 9), new Tag((GameTag)202, 5), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)462, 1), new Tag((GameTag)535, 6), new Tag((GameTag)676, 1), new Tag((GameTag)839, 1), new Tag((GameTag)1089, 118227), new Tag((GameTag)2589, 1), new Tag((GameTag)3674, 1), new Tag((GameTag)4297, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)3630, 1) }),
				new Card("TLC_446t", 118227, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_446t", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_446t", "CARDTEXT", "XML255")), new Tag((GameTag)48, 5), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 9), new Tag((GameTag)202, 5), new Tag((GameTag)1452, 120968), new Tag((GameTag)2589, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TLC_446t1", 120968, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TLC_446t1", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TLC_446t1", "CARDTEXT", "XML255")), new Tag((GameTag)2, 1), new Tag((GameTag)45, 1), new Tag((GameTag)48, 5), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.THE_LOST_CITY), new Tag((GameTag)199, 9), new Tag((GameTag)202, 4), new Tag((GameTag)402, 1), new Tag((GameTag)448, 1), new Tag((GameTag)684, 1), new Tag((GameTag)1508, 1), new Tag((GameTag)4089, 1), new Tag((GameTag)4257, 1), new Tag((GameTag)4839, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
