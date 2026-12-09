// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Regression: Wyrmrest Purifier (DRG_062) replaced deck cards with
	/// fresh entities, leaving the old ones in IdEntityDic with Zone=deck and their deck triggers alive. A transformed
	/// Patches then tried to leave the deck on a Pirate play and LimitedZone.Remove threw.
	/// </summary>
	public class FuzzFindingTest
	{
		[Fact]
		public void WyrmrestPurifier_DRG_062_TransformedPatchesNoLongerReactsToPirates()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CFM_637", "CS2_186"); // Patches the Pirate, War Golem
			FixtureGameBuilder.PlayMinion(game, "DRG_062");

			Assert.Equal(2, game.Player1.DeckZone.Count);
			foreach (IPlayable p in game.Player1.DeckZone)
			{
				Assert.Equal(CardClass.ROGUE, p.Card.Class);
				Assert.Same(p, game.IdEntityDic[p.Id]);
			}
			Assert.DoesNotContain(game.IdEntityDic.Values,
				p => p != null && p.Zone == game.Player1.DeckZone && !game.Player1.DeckZone.Contains(p));

			CardPlayTestHelper.PlayFromHand(game, "CS2_146"); // Southsea Deckhand, a Pirate
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "CFM_637");
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// The fix routes DRG_062 through ChangeEntityBlock, whose class pool includes Locations (REV_602 for Mage).
		[Fact]
		public void ChangeEntityBlock_DeckCardIntoLocation_KeepsIdAndCanBeDrawn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			IPlayable golem = CardPlayTestHelper.Deck(game.Player1, "CS2_186").Single();
			int id = golem.Id;

			IPlayable location = Generic.ChangeEntityBlock.Invoke(game.Player1, golem, Cards.FromId("REV_602"), true);

			Assert.IsType<Location>(location);
			Assert.Equal(id, location.Id);
			Assert.Same(location, game.IdEntityDic[id]);
			Assert.Same(location, Assert.Single(game.Player1.DeckZone));
			CardPlayTestHelper.PassRound(game);
			Assert.Contains(location, game.Player1.HandZone);
		}

		// Core/Wonders reprints keep their Choose One options in Entourage (CORE_OG_047 -> OG_047a/b), as Entity.FromCard reads them.
		[Fact]
		public void ChangeEntityBlock_IntoChooseOneReprint_UsesEntourageOptions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
			IPlayable golem = CardPlayTestHelper.Deck(game.Player1, "CS2_186").Single();

			IPlayable rage = Generic.ChangeEntityBlock.Invoke(game.Player1, golem, Cards.FromId("CORE_OG_047"), true);

			Assert.Equal(new[] { "OG_047a", "OG_047b" }, rage.ChooseOnePlayables.Select(p => p.Card.Id));
		}
	}
}
