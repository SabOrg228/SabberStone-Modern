// SPDX-License-Identifier: AGPL-3.0-or-later

// Generated from the pinned build 255130 CardDefs.xml by the source data (10 cards).
// Hearthstone game data © Blizzard Entertainment. All rights reserved. Source details are in README.md.
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TimeTravelMetadata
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
				new Card("CAP_004", 127055, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CAP_004", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CAP_004", "CARDTEXT", "XML255")), new Tag((GameTag)45, 2), new Tag((GameTag)47, 4), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.ESCAPEFROM_VIOLET_HOLD), new Tag((GameTag)199, 7), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)217, 1), new Tag((GameTag)321, 1), new Tag((GameTag)791, 1), new Tag((GameTag)1824, 1), new Tag((GameTag)4690, 1), new Tag((GameTag)4706, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CAP_004a", 130030, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CAP_004a", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CAP_004a", "CARDTEXT", "XML255")), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.ESCAPEFROM_VIOLET_HOLD), new Tag((GameTag)199, 7), new Tag((GameTag)202, 5), new Tag((GameTag)684, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("CAP_004b", 130031, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("CAP_004b", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("CAP_004b", "CARDTEXT", "XML255")), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.ESCAPEFROM_VIOLET_HOLD), new Tag((GameTag)199, 7), new Tag((GameTag)202, 5), new Tag((GameTag)684, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TIME_029", 120488, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TIME_029", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TIME_029", "CARDTEXT", "XML255")), new Tag((GameTag)45, 5), new Tag((GameTag)47, 5), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag((GameTag)199, 9), new Tag((GameTag)200, 24), new Tag((GameTag)202, 4), new Tag((GameTag)203, 1), new Tag((GameTag)218, 1), new Tag((GameTag)321, 1), new Tag((GameTag)791, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TIME_052", 120951, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TIME_052", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TIME_052", "CARDTEXT", "NXML255")), new Tag((GameTag)45, 12), new Tag((GameTag)47, 4), new Tag((GameTag)48, 8), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag((GameTag)190, 1), new Tag((GameTag)199, 12), new Tag((GameTag)200, 24), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)217, 1), new Tag((GameTag)321, 1), new Tag((GameTag)2589, 1), new Tag((GameTag)4533, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TIME_058", 120964, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TIME_058", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TIME_058", "CARDTEXT", "XML255")), new Tag((GameTag)45, 1), new Tag((GameTag)47, 1), new Tag((GameTag)48, 1), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag((GameTag)199, 12), new Tag((GameTag)200, 20), new Tag((GameTag)202, 4), new Tag((GameTag)203, 3), new Tag((GameTag)217, 1), new Tag((GameTag)321, 1), new Tag((GameTag)2589, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)1518, 1) }),
				new Card("TIME_711", 120793, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TIME_711", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TIME_711", "CARDTEXT", "XML255")), new Tag((GameTag)48, 2), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag((GameTag)199, 7), new Tag((GameTag)202, 5), new Tag((GameTag)203, 3), new Tag((GameTag)220, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("TIME_711e", 122828, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("TIME_711e", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("TIME_711e", "CARDTEXT", "XML255")), new Tag(GameTag.CARD_SET, (int)CardSet.TIME_TRAVEL), new Tag((GameTag)199, 7), new Tag((GameTag)202, 6) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
				new Card("WON_115", 102659, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("WON_115", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("WON_115", "CARDTEXT", "XML255")), new Tag((GameTag)48, 4), new Tag(GameTag.CARD_SET, (int)CardSet.WONDERS), new Tag((GameTag)199, 10), new Tag((GameTag)202, 5), new Tag((GameTag)203, 1), new Tag((GameTag)321, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] { new Tag((GameTag)388, 1) }),
				new Card("WW_415", 100942, new Tag[] { new Tag((GameTag)185, CardTextCatalog.Get("WW_415", "CARDNAME", "XML255")), new Tag((GameTag)184, CardTextCatalog.Get("WW_415", "CARDTEXT", "XML255")), new Tag((GameTag)32, 1), new Tag((GameTag)45, 7), new Tag((GameTag)48, 5), new Tag(GameTag.CARD_SET, (int)CardSet.WILD_WEST), new Tag((GameTag)199, 7), new Tag((GameTag)202, 4), new Tag((GameTag)203, 4), new Tag((GameTag)321, 1), new Tag((GameTag)2589, 1) }, new Dictionary<PlayReq, int> {  }, new string[] {  }, new Tag[] {  }),
			};
		}
	}
}
