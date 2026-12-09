// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class RiffTest
	{
		[Fact]
		public void FirstFinaleDoesNotReplayItself()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			game.Player1.BaseMana = 1;
			CardPlayTestHelper.PlayFromHand(game, "ETC_363");

			Assert.Equal(0, game.Player1.RemainingMana);
			Assert.Equal(2, game.Player1.Hero.Armor);
			Assert.Equal(2, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void VerseFinaleRepeatsChorusOnceAndDoesNotSpendItsMana()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			game.Player1.BaseMana = 4;
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_231", "CS2_182", "CS2_029");

			CardPlayTestHelper.PlayFromHand(game, "ETC_364");
			Assert.Equal(1, game.Player1.HandZone.Count);
			Assert.Equal(1, game.Player1.RemainingMana);
			CardPlayTestHelper.PlayFromHand(game, "ETC_363");

			Assert.Equal(0, game.Player1.RemainingMana);
			Assert.Equal(2, game.Player1.Hero.Armor);
			var drawn = game.Player1.HandZone.OfType<Minion>().ToArray();
			Assert.Equal(2, drawn.Length);
			Assert.All(drawn, minion =>
			{
				Assert.Contains(minion, deck);
				Assert.Equal(minion.Card.ATK + 3, minion.AttackDamage);
				Assert.Equal(minion.Card.Health + 3, minion.Health);
			});
			Assert.Same(deck[2], game.Player1.DeckZone.TopCard);
		}

		[Fact]
		public void BridgeFinaleSummonsBothRockersAndReplaysTheLastManualRiff()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			game.Player1.BaseMana = 6;

			CardPlayTestHelper.PlayFromHand(game, "ETC_363");
			CardPlayTestHelper.PlayFromHand(game, "ETC_365");

			Assert.Equal(0, game.Player1.RemainingMana);
			Assert.Equal(4, game.Player1.Hero.Armor);
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			var left = game.Player1.BoardZone[0];
			var right = game.Player1.BoardZone[1];
			Assert.Equal("ETC_365t", left.Card.Id);
			Assert.Equal(3, left.AttackDamage);
			Assert.Equal(4, left.Health);
			Assert.True(left.HasTaunt);
			Assert.Equal("ETC_365t2", right.Card.Id);
			Assert.Equal(4, right.AttackDamage);
			Assert.Equal(3, right.Health);
			Assert.True(right.IsRush);
		}
	}
}
