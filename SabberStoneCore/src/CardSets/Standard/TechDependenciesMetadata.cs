// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (4 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TechDependenciesMetadata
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
				new Card("AV_126", 70226, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("AV_126", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("AV_126", "CARDTEXT", "XML255")), new Tag((GameTag)45, 4), new Tag((GameTag)47, 2), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.ALTERAC_VALLEY), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("BT_729", 57189, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BT_729", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BT_729", "CARDTEXT", "XML255")), new Tag((GameTag)325, CardTextCatalog.Get("BT_729", "TARGETING_ARROW_TEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 3), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.BLACK_TEMPLE), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("DED_523", 65702, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("DED_523", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("DED_523", "CARDTEXT", "XML255")), new Tag((GameTag)325, CardTextCatalog.Get("DED_523", "TARGETING_ARROW_TEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 2), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.STORMWIND), new Tag((GameTag)199, 12), new Tag((GameTag)200, 23), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1824, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("REV_023", 79990, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("REV_023", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("REV_023", "CARDTEXT", "XML255")), new Tag((GameTag)325, CardTextCatalog.Get("REV_023", "TARGETING_ARROW_TEXT", "XML255")), new Tag((GameTag)45, 3), new Tag((GameTag)47, 3), new Tag((GameTag)48, 3), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 12), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1720, 1), new Tag((GameTag)1743, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
