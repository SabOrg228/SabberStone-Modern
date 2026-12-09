// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (3 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SelectorsMetadata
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
				new Card("BE_588", 132009, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("BE_588", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("BE_588", "CARDTEXT", "XML255")), new Tag((GameTag)45, 1), new Tag((GameTag)47, 2), new Tag((GameTag)48, 1), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.BE), new Tag((GameTag)199, 3), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)2589, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)415, 1) }),
				new Card("TOY_373", 108515, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_373", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_373", "CARDTEXT", "XML255")), new Tag((GameTag)45, 5), new Tag((GameTag)47, 5), new Tag((GameTag)48, 6), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 4), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)1452, 103271) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TOY_373t", 103271, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TOY_373t", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TOY_373t", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)187, 6), new Tag((GameTag)48, 3), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.WHIZBANGS_WORKSHOP), new Tag((GameTag)199, 4), new Tag((GameTag)202, 7) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
