// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (15 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ComplexBMetadata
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
				new Card("DMF_068", 61625, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("DMF_068", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("DMF_068", "CARDTEXT", "XML255")), new Tag((GameTag)45, 7), new Tag((GameTag)47, 6), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.DARKMOON_FAIRE), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)389, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("DRG_239", 55161, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("DRG_239", "CARDNAME", "XML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 2), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.DRAGONS), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("EDR_455", 114217, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("EDR_455", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("EDR_455", "CARDTEXT", "XML255")), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.EMERALD_DREAM), new Tag((GameTag)199, 10), new Tag((GameTag)202, 5), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)415, 1), new Tag((GameTag)1342, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("ETC_363", 92266, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("ETC_363", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("ETC_363", "CARDTEXT", "XML255")), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.BATTLE_OF_THE_BANDS), new Tag((GameTag)199, 10), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)2819, 1), new Tag((GameTag)2820, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("ETC_363e", 92269, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("ETC_363e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("ETC_363e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.BATTLE_OF_THE_BANDS), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6), new Tag((GameTag)338, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("ETC_363e2", 98716, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("ETC_363e2", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("ETC_363e2", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.BATTLE_OF_THE_BANDS), new Tag((GameTag)199, 10), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("GIL_655", 47516, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("GIL_655", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("GIL_655", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 7), new Tag((GameTag)47, 2), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.GILNEAS), new Tag((GameTag)199, 10), new Tag((GameTag)200, 11), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)1440, 4) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("GIL_655e", 49484, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("GIL_655e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("GIL_655e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.GILNEAS), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6), new Tag((GameTag)330, 1), new Tag((GameTag)331, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("RLK_221", 86573, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("RLK_221", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("RLK_221", "CARDTEXT", "XML255")), new Tag((GameTag)2, 5), new Tag((GameTag)45, 2), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)321, 1), new Tag((GameTag)2498, 5) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("RLK_570", 86109, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("RLK_570", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("RLK_570", "CARDTEXT", "XML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 3), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)199, 7), new Tag((GameTag)200, 11), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("RLK_570e4", 90529, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("RLK_570e4", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("RLK_570e4", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)199, 7), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
