// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Amitut, Keeper of Amitus (BE_143).
	/// The battlecry creates one Cast When Drawn copy for every Holy spell already
	/// in the deck.  Tests drive the battlecry and subsequent draws through the
	/// public Controller.Options() -> Game.Process() path.
	/// </summary>
	public class DrawnTest
	{
		private const string Amitut = "BE_143";
		private const string HolySpell = "CORE_CS2_093"; // Consecration, Holy, no target

		private static Game New() => CardPlayTestHelper.NewGame(CardClass.PALADIN, CardClass.MAGE);

		[Fact]
		public void Amitut_ShufflesOneCastWhenDrawnCopyPerHolySpellInDeck()
		{
			Game game = New();
			CardPlayTestHelper.Deck(game.Player1, HolySpell, BoardAndWeaponFixture.Wisp, HolySpell);

			CardPlayTestHelper.PlayFromHand(game, Amitut);

			Assert.Equal(5, game.Player1.DeckZone.Count);
			Assert.Equal(4, CardPlayTestHelper.Count(game.Player1.DeckZone, HolySpell));
			Assert.Single(game.Player1.DeckZone, p => p.Card.Id == BoardAndWeaponFixture.Wisp);
		}

		[Fact]
		public void Amitut_WithNoHolySpellDoesNotChangeTheDeck()
		{
			Game game = New();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Wisp);

			CardPlayTestHelper.PlayFromHand(game, Amitut);

			Assert.Single(game.Player1.DeckZone, p => p.Card.Id == BoardAndWeaponFixture.Wisp);
		}

		[Fact]
		public void Amitut_CastWhenDrawnCopyCastsAndOriginalHolySpellStaysInDeckFlow()
		{
			Game game = New();
			CardPlayTestHelper.Deck(game.Player1, HolySpell);

			CardPlayTestHelper.PlayFromHand(game, Amitut);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, HolySpell));

			// Draw both entities through turn-start draws.  Exactly one is the
			// Cast When Drawn copy; the original remains a normal hand card.
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);

			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == HolySpell);
			Assert.Empty(game.Player1.DeckZone);
		}
	}
}
