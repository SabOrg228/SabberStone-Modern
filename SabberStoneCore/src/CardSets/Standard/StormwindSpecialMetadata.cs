// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (9 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class StormwindSpecialMetadata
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
				new Card("SW_044", 64397, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SW_044", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SW_044", "CARDTEXT", "XML255")), new Tag((GameTag)45, 5), new Tag((GameTag)47, 7), new Tag((GameTag)48, 8), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.STORMWIND), new Tag((GameTag)199, 14), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SW_079", 64727, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SW_079", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SW_079", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.STORMWIND), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)1518, 1) }),
				new Card("SW_079t", 64917, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SW_079t", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SW_079t", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.STORMWIND), new Tag((GameTag)199, 12), new Tag((GameTag)202, 5), new Tag((GameTag)402, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SW_079t2", 64918, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SW_079t2", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SW_079t2", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.STORMWIND), new Tag((GameTag)199, 12), new Tag((GameTag)202, 5), new Tag((GameTag)402, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SW_079t3", 64919, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SW_079t3", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SW_079t3", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.STORMWIND), new Tag((GameTag)199, 12), new Tag((GameTag)202, 5), new Tag((GameTag)402, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_529", 104938, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_529", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_529", "CARDTEXT", "XML255")), new Tag((GameTag)48, 8), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 9), new Tag((GameTag)202, 5), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)1635, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_529e1", 109229, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_529e1", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_529e1", "CARDTEXT", "XML255")), new Tag((GameTag)2, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 9), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_879", 105472, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_879", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_879", "CARDTEXT", "XML255")), new Tag((GameTag)48, 7), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 6), new Tag((GameTag)202, 5), new Tag((GameTag)203, 4), new Tag((GameTag)321, 1), new Tag((GameTag)1452, 108611) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_879t", 108611, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_879t", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_879t", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 6), new Tag((GameTag)202, 5), new Tag((GameTag)1724, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
