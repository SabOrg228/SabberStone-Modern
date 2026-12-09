// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Regression: Volume Up picks its
	/// spells before drawing; a Darkness Candle among them casts when drawn and draws the next card itself, which
	/// was also picked, and the second draw of it threw.
	/// </summary>
	public class FuzzTest
	{
		[Fact]
		public void VolumeUp_CandleDrawsAPickedSpell_EachCardIsDrawnOnce()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.MAGE);
			// With up to 3 spells Volume Up takes them in deck order: the Candle is drawn first and draws the top
			// card, Frostbolt; the Yeti keeps the deck non-empty.
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "LOOT_526t", "CS2_024");

			CardPlayTestHelper.PlayFromHand(game, "ETC_205");

			Assert.True(deck[2].Zone is HandZone);
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "LOOT_526t");
			Assert.Single(game.Player1.DeckZone);
			Assert.True(deck[0].Zone is DeckZone);
		}
	}
}
