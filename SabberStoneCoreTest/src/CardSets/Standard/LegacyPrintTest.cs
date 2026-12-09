// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class LegacyPrintTest
	{
		[Theory]
		[InlineData("CS2_032", 5)]
		[InlineData("CORE_CS2_032", 5)]
		[InlineData("VAN_CS2_032", 4)]
		public void FlamestrikeDealsItsPrintingsDamageToEnemyMinions(string id, int damage)
		{
			var game = FixtureGameBuilder.NewGame();
			var friendly = CardPlayTestHelper.Board(game.Player1, "CS2_200");
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(0, friendly.Damage);
			Assert.Equal(damage, enemy.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void HolyLightHealsOnlyTheCastingHeroByEight()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			game.Player1.Hero.Damage = 12;
			game.Player2.Hero.Damage = 12;
			var minion = CardPlayTestHelper.Board(game.Player1, "CS2_200");
			minion.Damage = 3;
			var spell = CardPlayTestHelper.Hand(game, "CS2_089");
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, minion));
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(4, game.Player1.Hero.Damage);
			Assert.Equal(12, game.Player2.Hero.Damage);
			Assert.Equal(3, minion.Damage);
		}

		[Theory]
		[InlineData("DS1_184")]
		[InlineData("CORE_DS1_184")]
		public void TrackingLeavesEveryUnselectedCardInTheDeck(string id)
		{
			var game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			var original = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_172", "CS2_120", "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, id);
			var offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.Equal(4, game.Player1.DeckZone.Count);
			CardPlayTestHelper.Pick(game);
			var selected = Assert.Single(game.Player1.HandZone);
			Assert.Same(original.Single(card => card.Card.Id == offers[0].Id), selected);
			Assert.Equal(original.Where(card => card != selected).Select(card => card.Id).OrderBy(x => x),
				game.Player1.DeckZone.Select(card => card.Id).OrderBy(x => x));
		}
	}
}
