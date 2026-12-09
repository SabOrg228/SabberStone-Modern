// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (10 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SpaceSpaceMetadata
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
				new Card("SC_001", 112812, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_001", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_001", "CARDTEXT", "XML255")), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 1), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)3457, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)217, 1) }),
				new Card("SC_011", 112869, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_011", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_011", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 14), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)535, 3), new Tag((GameTag)1724, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)2311, 1), new Tag((GameTag)2329, 1), new Tag((GameTag)3457, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)791, 1) }),
				new Card("SC_011e", 112871, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_011e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_011e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 14), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SC_013", 113249, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_013", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_013", "CARDTEXT", "XML255")), new Tag((GameTag)325, CardTextCatalog.Get("SC_013", "TARGETING_ARROW_TEXT", "XML255")), new Tag((GameTag)3, 4), new Tag((GameTag)45, 4), new Tag((GameTag)47, 3), new Tag((GameTag)48, 8), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 12), new Tag((GameTag)200, 14), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)1932, 1), new Tag((GameTag)2108, 3) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SC_019t", 113666, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_019t", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_019t", "CARDTEXT", "XML255")), new Tag((GameTag)45, 1), new Tag((GameTag)47, 1), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 1), new Tag((GameTag)202, 4), new Tag((GameTag)217, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)3457, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SC_020", 113667, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_020", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_020", "CARDTEXT", "XML255")), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 9), new Tag((GameTag)202, 5), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)349, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)3457, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SC_021", 113671, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_021", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_021", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 3), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)3457, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SC_021e", 113705, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_021e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_021e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 3), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SC_021e2", 114028, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_021e2", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_021e2", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 3), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("SC_404", 112858, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("SC_404", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("SC_404", "CARDTEXT", "XML255")), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 5), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)3458, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)190, 1), new Tag((GameTag)3555, 1) }),
			};
		}
	}
}
