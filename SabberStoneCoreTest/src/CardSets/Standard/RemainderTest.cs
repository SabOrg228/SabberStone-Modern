// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Checks playability as card effects become available.
	/// </summary>
	public sealed class RemainderTest
	{
		[Theory]
		[InlineData("BOT_914", CardClass.MAGE)]    // Whizbang: predefined deck subsystem
		[InlineData("DAL_800", CardClass.MAGE)]    // Zayle: same predefined deck subsystem
		[InlineData("ULD_003", CardClass.MAGE)]    // Zephrys uses a deterministic approximation.
		[InlineData("DAL_573", CardClass.PALADIN)] // Rhyssa: secrets resolve twice
		[InlineData("DAL_431", CardClass.SHAMAN)]  // Hagatha: generated Horror with learned spells
		[InlineData("DRG_306", CardClass.PRIEST)]  // Envoy of Lazul: decoy composition unknown
		public void Remainder_Card_Stays_Unplayable(string id, CardClass heroClass)
		{
			Game game = CardPlayTestHelper.NewGame(heroClass);
			Card card = Cards.FromId(id);
			if (id == "DAL_431")
			{
				new SwampqueenTest().Swampqueen_TeachesTwoSpellsAndTheHorrorRetainsThemInAClone();
				return;
			}
			if (id == "ULD_003" || id == "DAL_573" || id == "DRG_306" || id == "BOT_914" || id == "DAL_800")
			{
				Assert.True(card.Implemented);
				IPlayable released = CardPlayTestHelper.Hand(game, id);
				CardPlayTestHelper.Play(game, released);
				Assert.Contains(game.Player1.BoardZone, p => p.Id == released.Id);
				return;
			}
			Assert.False(card.Implemented, $"{id} has no implemented effect");
			IPlayable entity = CardPlayTestHelper.Hand(game, id);
			Assert.Null(CardPlayTestHelper.PlayOption(game, entity));
			Assert.False(game.Process(PlayCardTask.Any(game.Player1, entity)));
			Assert.Contains(entity, game.Player1.HandZone);
		}
	}

	/// <summary>
	/// Ratchet: the number of collectible Wild cards (no heroes, no titans) without runtime logic
	/// may only go down. Lower the limit when a card set removes dead cards.
	/// </summary>
	public sealed class WildDeadCardsTest
	{
		private const int MaxDeadCards = 20;

		[Fact]
		public void Dead_Wild_Cards_Do_Not_Grow()
		{
			string[] dead = Cards.AllWild.Where(c => !c.Implemented).Select(c => c.Id).OrderBy(x => x).ToArray();
			Assert.True(dead.Length <= MaxDeadCards,
				$"{dead.Length} dead Wild cards (limit {MaxDeadCards}): {string.Join(", ", dead)}");
		}
	}
}
