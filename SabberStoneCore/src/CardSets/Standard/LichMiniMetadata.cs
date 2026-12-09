// SPDX-License-Identifier: AGPL-3.0-or-later

// Card definitions from the pinned build 255130 CardDefs.xml.
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class LichMiniMetadata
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
				Races(new Card("NX2_003", 86440, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("NX2_003", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("NX2_003", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 4), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)199, 4), new Tag((GameTag)200, 18), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)415, 1), new Tag((GameTag)1342, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)2553, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }), Race.NAGA),
				Races(new Card("NX2_007", 86502, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("NX2_007", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("NX2_007", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 2), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)199, 8), new Tag((GameTag)200, 18), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1452, 86503), new Tag((GameTag)1824, 1), new Tag((GameTag)2536, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }), Race.MURLOC),
				new Card("NX2_007t", 86503, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("NX2_007t", "CARDNAME", "XML255")), new Tag((GameTag)45, 1), new Tag((GameTag)47, 1), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)199, 8), new Tag((GameTag)200, 14), new Tag((GameTag)202, 4), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("NX2_016", 86595, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("NX2_016", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("NX2_016", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)199, 9), new Tag((GameTag)202, 5), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)1452, 86596), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)217, 1) }),
				new Card("NX2_016e", 94791, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("NX2_016e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("NX2_016e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)199, 9), new Tag((GameTag)202, 6), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				Races(new Card("NX2_016t", 86596, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("NX2_016t", "CARDNAME", "XML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 2), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)199, 9), new Tag((GameTag)200, 14), new Tag((GameTag)202, 4), new Tag((GameTag)1824, 1), new Tag((GameTag)1965, 1), new Tag((GameTag)2537, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }), Race.DEMON),
				new Card("NX2_023", 86661, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("NX2_023", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("NX2_023", "CARDTEXT", "XML255")), new Tag((GameTag)45, 6), new Tag((GameTag)47, 4), new Tag((GameTag)48, 5), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)190, 1), new Tag((GameTag)199, 5), new Tag((GameTag)200, 17), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
