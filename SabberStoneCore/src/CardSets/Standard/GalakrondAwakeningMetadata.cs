// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml (5 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class GalakrondAwakeningMetadata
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
				new Card("YOD_006", 56068, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOD_006", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOD_006", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 5), new Tag((GameTag)47, 3), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.YEAR_OF_THE_DRAGON), new Tag((GameTag)191, 1), new Tag((GameTag)199, 12), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)321, 1), new Tag((GameTag)1584, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOD_014", 56089, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOD_014", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOD_014", "CARDTEXT", "XML255")), new Tag((GameTag)325, CardTextCatalog.Get("YOD_014", "TARGETING_ARROW_TEXT", "XML255")), new Tag((GameTag)45, 4), new Tag((GameTag)47, 4), new Tag((GameTag)48, 6), new Tag(GameTag.CARD_SET, (int)CardSet.YEAR_OF_THE_DRAGON), new Tag((GameTag)199, 6), new Tag((GameTag)200, 24), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOD_017", 56093, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOD_017", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOD_017", "CARDTEXT", "XML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 3), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.YEAR_OF_THE_DRAGON), new Tag((GameTag)199, 7), new Tag((GameTag)201, 1), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)220, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("YOD_018", 56094, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOD_018", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOD_018", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.YEAR_OF_THE_DRAGON), new Tag((GameTag)199, 7), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)415, 1), new Tag((GameTag)1342, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)218, 1) }),
				new Card("YOD_018e", 56095, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("YOD_018e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("YOD_018e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.YEAR_OF_THE_DRAGON), new Tag((GameTag)199, 7), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
