// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (10 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ZilliaxMetadata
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
				new Card("TOY_330", 102983, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_330", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_330", "CARDTEXT", "XML255")), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)200, 17), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)676, 1), new Tag((GameTag)684, 1), new Tag((GameTag)1724, 1), new Tag((GameTag)2931, 3), new Tag((GameTag)2936, 1), new Tag((GameTag)3427, 2), new Tag((GameTag)3459, 3), new Tag((GameTag)3471, 1), new Tag((GameTag)3472, 1), new Tag((GameTag)3476, 18465), new Tag((GameTag)4659, 1), new Tag((GameTag)4688, 19618) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_330t92", 104944, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_330t92", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_330t92", "CARDTEXT", "XML255")), new Tag((GameTag)45, 1), new Tag((GameTag)47, 1), new Tag((GameTag)48, 1), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)217, 1), new Tag((GameTag)542, 1), new Tag((GameTag)676, 1), new Tag((GameTag)3377, 1), new Tag((GameTag)3450, 110440) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_330t93", 104945, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_330t93", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_330t93", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 4), new Tag((GameTag)47, 4), new Tag((GameTag)48, 2), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)676, 1), new Tag((GameTag)3377, 1), new Tag((GameTag)3450, 110442) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_330t94", 104946, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_330t94", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_330t94", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 3), new Tag((GameTag)47, 1), new Tag((GameTag)48, 2), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)676, 1), new Tag((GameTag)3377, 1), new Tag((GameTag)3450, 112530) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_330t94e", 104952, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_330t94e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_330t94e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_330t95", 104947, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_330t95", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_330t95", "CARDTEXT", "XML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 2), new Tag((GameTag)48, 3), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)362, 1), new Tag((GameTag)676, 1), new Tag((GameTag)3377, 1), new Tag((GameTag)3450, 110444) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_330t96", 104948, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_330t96", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_330t96", "CARDTEXT", "XML255")), new Tag((GameTag)45, 5), new Tag((GameTag)47, 2), new Tag((GameTag)48, 4), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)363, 1), new Tag((GameTag)676, 1), new Tag((GameTag)1211, 1), new Tag((GameTag)3377, 1), new Tag((GameTag)3450, 110441) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_330t97", 104949, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_330t97", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_330t97", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 3), new Tag((GameTag)48, 4), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)218, 1), new Tag((GameTag)676, 1), new Tag((GameTag)3377, 1), new Tag((GameTag)3450, 110443) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_330t98", 104950, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_330t98", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_330t98", "CARDTEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 1), new Tag((GameTag)48, 4), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)676, 1), new Tag((GameTag)3377, 1), new Tag((GameTag)3450, 110445) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_330t99", 104951, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_330t99", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_330t99", "CARDTEXT", "XML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 3), new Tag((GameTag)48, 5), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)190, 1), new Tag((GameTag)194, 1), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)676, 1), new Tag((GameTag)685, 1), new Tag((GameTag)791, 1), new Tag((GameTag)3377, 1), new Tag((GameTag)3450, 110446) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
