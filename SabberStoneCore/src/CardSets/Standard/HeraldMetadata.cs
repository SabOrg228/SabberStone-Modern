// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (10 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class HeraldMetadata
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
				new Card("CATA_190h", 125467, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_190h", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_190h", "CARDTEXT", "XML255")), new Tag((GameTag)2, 1), new Tag((GameTag)45, 30), new Tag((GameTag)48, 10), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)202, 3), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)292, 12), new Tag((GameTag)321, 1), new Tag((GameTag)380, 125466), new Tag((GameTag)476, 9153), new Tag((GameTag)1724, 1), new Tag((GameTag)2589, 1), new Tag((GameTag)2839, 506), new Tag((GameTag)3382, 1), new Tag((GameTag)3837, 1), new Tag((GameTag)4485, 1), new Tag((GameTag)4538, 1), new Tag((GameTag)4628, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)4309, 1) }),
				new Card("CATA_190p", 125466, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_190p", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_190p", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 12), new Tag((GameTag)202, 10) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CATA_190pe", 125464, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_190pe", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_190pe", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6), new Tag((GameTag)338, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CATA_190t10", 127702, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_190t10", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_190t10", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 12), new Tag((GameTag)202, 5), new Tag((GameTag)684, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CATA_190t11", 127699, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_190t11", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_190t11", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 12), new Tag((GameTag)202, 5), new Tag((GameTag)684, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CATA_190t12", 127700, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_190t12", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_190t12", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 12), new Tag((GameTag)202, 5), new Tag((GameTag)349, 1), new Tag((GameTag)684, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CATA_190t13", 127701, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_190t13", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_190t13", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 12), new Tag((GameTag)202, 5), new Tag((GameTag)684, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CATA_190t14", 127703, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_190t14", "CARDNAME", "XML255")), new Tag((GameTag)45, 12), new Tag((GameTag)47, 12), new Tag((GameTag)48, 10), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 12), new Tag((GameTag)200, 24), new Tag((GameTag)202, 4) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CATA_497", 122832, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_497", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_497", "CARDTEXT", "XML255")), new Tag((GameTag)2, 1), new Tag((GameTag)45, 7), new Tag((GameTag)47, 6), new Tag((GameTag)48, 6), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)200, 24), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)476, 9153), new Tag((GameTag)1724, 1), new Tag((GameTag)1932, 1), new Tag((GameTag)4309, 1), new Tag((GameTag)4538, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CATA_497e", 127449, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CATA_497e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CATA_497e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.CATACLYSM), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
