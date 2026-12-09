// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class MoonTest
	{
		[Fact]
		public void Wish_CountsSpellCastFromDeck()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_024");
			CardPlayTestHelper.Hand(game, "EDR_460");
			CardPlayTestHelper.PlayFromHand(game, "TLC_438");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "EDR_460t");
		}

		[Fact]
		public void Wish_UpgradesAfterThreeSpellsHeldAndGainsLifesteal()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.Hand(game, "EDR_460");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "EDR_460");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			var upgraded = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "EDR_460t");
			var target = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Play(game, upgraded, target);
			Assert.Equal(6, target.Damage);
			Assert.Equal(26, game.Player1.Hero.Health);
		}

		[Fact]
		public void Wish_BeforeUpgradeDoesNotHaveLifesteal()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 10;
			var target = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "EDR_460", target);
			Assert.Equal(6, target.Damage);
			Assert.Equal(20, game.Player1.Hero.Health);
		}
	}
}
