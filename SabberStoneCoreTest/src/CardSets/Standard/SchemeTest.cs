// SPDX-License-Identifier: AGPL-3.0-or-later

using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class SchemeTest
	{
		[Theory]
		[InlineData(0, 1)]
		[InlineData(1, 2)]
		public void RafaamsSchemeSummonsTheUpgradedNumberOfImps(int turns, int count)
		{
			var game = CardPlayTestHelper.NewGame();
			var scheme = CardPlayTestHelper.Hand(game, "DAL_007");
			if (turns == 1)
				CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, scheme);

			Assert.Equal(count, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, imp =>
			{
				Assert.Equal("DAL_751t", imp.Card.Id);
				Assert.Equal(1, imp.AttackDamage);
				Assert.Equal(1, imp.Health);
			});
		}

		[Theory]
		[InlineData(0, 1)]
		[InlineData(1, 2)]
		public void DrBoomsSchemeGainsTheUpgradedArmor(int turns, int armor)
		{
			var game = CardPlayTestHelper.NewGame();
			var scheme = CardPlayTestHelper.Hand(game, "DAL_008");
			if (turns == 1)
				CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, scheme);

			Assert.Equal(armor, game.Player1.Hero.Armor);
		}

		[Theory]
		[InlineData(0, false, 6)]
		[InlineData(0, true, 5)]
		[InlineData(1, false, 5)]
		[InlineData(1, true, 4)]
		public void HagathasSchemeAddsSpellDamageToEveryMinion(int turns, bool spellDamage, int remainingHealth)
		{
			var game = CardPlayTestHelper.NewGame();
			var scheme = CardPlayTestHelper.Hand(game, "DAL_009");
			if (turns == 1)
				CardPlayTestHelper.PassRound(game);
			if (spellDamage)
				CardPlayTestHelper.Board(game.Player1, "CS2_142");
			var friendly = CardPlayTestHelper.Board(game.Player1, "CS2_200");
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Play(game, scheme);
			Assert.Equal(remainingHealth, friendly.Health);
			Assert.Equal(remainingHealth, enemy.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData(0, 1)]
		[InlineData(1, 2)]
		public void TogwagglesSchemeShufflesTheUpgradedNumberOfCopies(int turns, int count)
		{
			var game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_172");
			var scheme = CardPlayTestHelper.Hand(game, "DAL_010");
			if (turns == 1)
				CardPlayTestHelper.PassRound(game);
			var target = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Play(game, scheme, target);

			Assert.Equal(count, CardPlayTestHelper.Count(game.Player1.DeckZone, target.Card.Id));
			Assert.Same(target, Assert.Single(game.Player2.BoardZone));
		}

		[Theory]
		[InlineData(0, 5)]
		[InlineData(1, 4)]
		public void LazulsSchemeReducesAttackByItsUpgradeUntilTheNextFriendlyTurn(int turns, int attack)
		{
			var game = CardPlayTestHelper.NewGame();
			var scheme = CardPlayTestHelper.Hand(game, "DAL_011");
			if (turns == 1)
				CardPlayTestHelper.PassRound(game);
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Play(game, scheme, enemy);
			Assert.Equal(attack, enemy.AttackDamage);

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(attack, enemy.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(6, enemy.AttackDamage);
		}
	}
}
