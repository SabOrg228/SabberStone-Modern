// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (3 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class RemorniaLivingBladeMetadata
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
				new Card("REV_316", 77704, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("REV_316", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("REV_316", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 10), new Tag((GameTag)47, 5), new Tag((GameTag)48, 7), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 10), new Tag((GameTag)202, 4), new Tag((GameTag)203, 5), new Tag((GameTag)321, 1), new Tag((GameTag)791, 1), new Tag((GameTag)1342, 1), new Tag((GameTag)1452, 77705) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("REV_316e", 77707, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("REV_316e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("REV_316e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 10), new Tag((GameTag)202, 6), new Tag((GameTag)330, 1), new Tag((GameTag)331, 1), new Tag((GameTag)976, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("REV_316t", 77705, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("REV_316t", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("REV_316t", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)187, 10), new Tag((GameTag)47, 5), new Tag((GameTag)48, 7), new Tag((GameTag)114, 1), new Tag(GameTag.CARD_SET, (int)CardSet.REVENDRETH), new Tag((GameTag)199, 10), new Tag((GameTag)202, 7), new Tag((GameTag)203, 5) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
