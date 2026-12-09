// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (12 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class QuarantineMetadata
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
				new Card("AV_226", 67243, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("AV_226", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("AV_226", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.ALTERAC_VALLEY), new Tag((GameTag)199, 3), new Tag((GameTag)202, 5), new Tag((GameTag)203, 4), new Tag((GameTag)219, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1635, 3) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("AV_226e", 67813, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("AV_226e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("AV_226e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.ALTERAC_VALLEY), new Tag((GameTag)199, 3), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("BT_493", 58455, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BT_493", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BT_493", "CARDTEXT", "NXML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 7), new Tag((GameTag)47, 6), new Tag((GameTag)48, 7), new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE), new Tag((GameTag)199, 14), new Tag((GameTag)200, 15), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)321, 1), new Tag((GameTag)4533, 1), new Tag((GameTag)4577, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("EDR_481", 114298, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("EDR_481", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("EDR_481", "CARDTEXT", "XML255")), new Tag((GameTag)45, 4), new Tag((GameTag)47, 3), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.EMERALD_DREAM), new Tag((GameTag)190, 1), new Tag((GameTag)199, 3), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("GDB_472", 111925, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("GDB_472", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("GDB_472", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 7), new Tag((GameTag)200, 15), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)220, 1), new Tag((GameTag)321, 1), new Tag((GameTag)362, 1), new Tag((GameTag)1932, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("GDB_472e", 111923, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("GDB_472e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("GDB_472e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.SPACE), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("NX2_027", 86691, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("NX2_027", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("NX2_027", "CARDTEXT", "XML255")), new Tag((GameTag)45, 8), new Tag((GameTag)47, 3), new Tag((GameTag)48, 6), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)190, 1), new Tag((GameTag)199, 10), new Tag((GameTag)200, 11), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("NX2_027e", 86696, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("NX2_027e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("NX2_027e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)199, 10), new Tag((GameTag)202, 6), new Tag((GameTag)330, 1), new Tag((GameTag)331, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("NX2_027e2", 88398, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("NX2_027e2", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("NX2_027e2", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.RETURN_OF_THE_LICH_KING), new Tag((GameTag)199, 10), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("REV_021", 79934, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("REV_021", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("REV_021", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 7), new Tag((GameTag)47, 4), new Tag((GameTag)48, 8), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)362, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("REV_021e", 84168, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("REV_021e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("REV_021e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("WW_813", 101953, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("WW_813", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("WW_813", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)187, 3), new Tag((GameTag)47, 2), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WILD_WEST), new Tag((GameTag)199, 3), new Tag((GameTag)202, 7), new Tag((GameTag)203, 4), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
