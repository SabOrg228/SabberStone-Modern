// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// follow-up: every test drives the public
	/// Controller.Options() -> Game.Process() path for a secret-zone entry.
	/// </summary>
	public class SecretFollowupTest
	{
		[Fact]
		public void Tess_ReplaysAnAlreadyActiveSidequest_TheReplayIsDiscarded()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Spell active = (Spell)CardPlayTestHelper.PlayFromHand(game, "DRG_008"); // Righteous Cause, summon five minions.
			CardPlayTestHelper.PlayFromHand(game, "GIL_598");
			Assert.Same(active, game.Player1.SecretZone.Single(p => p.Card.Id == "DRG_008"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.GraveyardZone, "DRG_008"));
		}

		[Fact]
		public void Tess_ReplaysAnAlreadyActiveSecret_TheReplayIsDiscarded()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Spell active = (Spell)CardPlayTestHelper.PlayFromHand(game, "EX1_287"); // Counterspell

			CardPlayTestHelper.PlayFromHand(game, "GIL_598"); // Tess Greymane

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.SecretZone, "EX1_287"));
			Assert.Same(active, game.Player1.SecretZone.First(p => p.Card.Id == "EX1_287"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.GraveyardZone, "EX1_287"));
		}

		[Fact]
		public void PhaseStalker_WithAnAlreadyActiveDeckSecret_LeavesTheDuplicateInDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "EX1_287"); // active Counterspell
			var deckSecret = CardPlayTestHelper.Deck(game.Player1, "EX1_287").Single();

			CardPlayTestHelper.PlayFromHand(game, "DRG_252");
			CardPlayTestHelper.UseHeroPower(game);

			Assert.Same(game.Player1.DeckZone, deckSecret.Zone);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.SecretZone, "EX1_287"));
		}

		[Fact]
		public void MysteriousChallenger_WithAnAlreadyActiveSecret_PutsOnlyNewKindsInPlay()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "EX1_287"); // active Counterspell
			CardPlayTestHelper.Deck(game.Player1, "EX1_287", "EX1_287", "EX1_289"); // duplicate plus Explosive Trap

			CardPlayTestHelper.PlayFromHand(game, "AT_079");

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.SecretZone, "EX1_287"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.SecretZone, "EX1_289"));
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "EX1_287"));
		}

		[Fact]
		public void MadScientist_WithAnAlreadyActiveSecret_LeavesTheDuplicateInDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "EX1_287"); // active Counterspell
			var deckSecret = CardPlayTestHelper.Deck(game.Player1, "EX1_287").Single();

			Minion scientist = (Minion)CardPlayTestHelper.PlayFromHand(game, "FP1_004");
			FixtureGameBuilder.Kill(game, scientist);

			Assert.Same(game.Player1.DeckZone, deckSecret.Zone);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.SecretZone, "EX1_287"));
		}
	}
}
