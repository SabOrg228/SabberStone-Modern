// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (4 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class EmeraldDreamMetadata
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
				Races(new Card("EDR_818", 114307, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("EDR_818", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("EDR_818", "CARDTEXT", "XML255")), new Tag((GameTag)45, 7), new Tag((GameTag)47, 7), new Tag((GameTag)48, 7), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EMERALD_DREAM), new Tag((GameTag)190, 1), new Tag((GameTag)199, 1), new Tag((GameTag)200, 11), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)217, 1), new Tag((GameTag)321, 1), new Tag((GameTag)2198, 2), new Tag((GameTag)2523, 1), new Tag((GameTag)2589, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }), Race.DRAGON),
				Races(new Card("EDR_818t", 114313, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("EDR_818t", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("EDR_818t", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 1), new Tag((GameTag)47, 1), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EMERALD_DREAM), new Tag((GameTag)199, 1), new Tag((GameTag)200, 11), new Tag((GameTag)202, 4), new Tag((GameTag)2542, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }), Race.BEAST),
				new Card("EDR_819", 116018, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("EDR_819", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("EDR_819", "CARDTEXT", "XML255")), new Tag((GameTag)45, 14), new Tag((GameTag)47, 6), new Tag((GameTag)48, 9), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.EMERALD_DREAM), new Tag((GameTag)199, 1), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)217, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)542, 1), new Tag((GameTag)2589, 1), new Tag((GameTag)4065, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("EDR_819e", 118743, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("EDR_819e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("EDR_819e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.EMERALD_DREAM), new Tag((GameTag)199, 1), new Tag((GameTag)202, 6), new Tag((GameTag)330, 1), new Tag((GameTag)331, 1), new Tag((GameTag)1179, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
