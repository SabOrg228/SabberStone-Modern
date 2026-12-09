// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (3 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class MaestraMaskMerchantMetadata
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
				new Card("VAC_336", 107764, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("VAC_336", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("VAC_336", "CARDTEXT", "XML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 3), new Tag((GameTag)48, 2), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.ISLAND_VACATION), new Tag((GameTag)199, 7), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)415, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)2589, 1), new Tag((GameTag)2936, 1), new Tag((GameTag)3228, 9), new Tag((GameTag)3598, 1), new Tag((GameTag)4357, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				Races(new Card("VAC_450", 108965, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("VAC_450", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("VAC_450", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 2), new Tag((GameTag)47, 2), new Tag((GameTag)48, 3), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.ISLAND_VACATION), new Tag((GameTag)199, 8), new Tag((GameTag)200, 14), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)2522, 1), new Tag((GameTag)2589, 1), new Tag((GameTag)2936, 1), new Tag((GameTag)3228, 14), new Tag((GameTag)3601, 1), new Tag((GameTag)4357, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }), Race.PIRATE),
				new Card("VAC_503", 105543, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("VAC_503", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("VAC_503", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 4), new Tag((GameTag)47, 4), new Tag((GameTag)48, 4), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.ISLAND_VACATION), new Tag((GameTag)199, 9), new Tag((GameTag)200, 11), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)362, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)2589, 1), new Tag((GameTag)2936, 1), new Tag((GameTag)3228, 1), new Tag((GameTag)3599, 1), new Tag((GameTag)4357, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)217, 1) }),
			};
		}
	}
}
