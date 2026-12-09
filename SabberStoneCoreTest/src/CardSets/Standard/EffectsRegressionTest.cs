// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Regression witnesses for effects that enumerate board minions.
	/// Setup places a real Dormant minion on the board; every effect under test
	/// is then initiated through Controller.Options() and Game.Process().
	/// </summary>
	public sealed class EffectsRegressionTest
	{
		[Fact]
		public void MaltedMagma_DoesNotDamageDormantEnemy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion dormant = CardPlayTestHelper.Board(game.Player2, "SW_077");
			Minion ordinary = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Assert.True(dormant.Untouchable);

			CardPlayTestHelper.PlayFromHand(game, "VAC_323");

			Assert.Equal(0, dormant.Damage);
			Assert.Equal(1, ordinary.Damage);
		}

		[Fact]
		public void OmenDeathrattle_DoesNotDamageDormantEnemy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion dormant = CardPlayTestHelper.Board(game.Player2, "SW_077");
			Minion ordinary = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Assert.True(dormant.Untouchable);
			Minion omen = FixtureGameBuilder.PlayMinion(game, "EDR_421");
			game.Player1.UsedMana = 0;

			FixtureGameBuilder.Kill(game, omen);

			Assert.Equal(0, dormant.Damage);
			Assert.Equal(1, ordinary.Damage);
		}

		[Fact]
		public void Skarr_DoesNotDamageDormantEnemy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion dormant = CardPlayTestHelper.Board(game.Player2, "SW_077");
			Minion ordinary = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Assert.True(dormant.Untouchable);

			CardPlayTestHelper.PlayFromHand(game, "WW_026");

			Assert.Equal(0, dormant.Damage);
			Assert.Equal(1, ordinary.Damage);
		}

		[Fact]
		public void DiscoMaul_DeathrattleDoesNotBuffDormantFriendlyMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion dormant = CardPlayTestHelper.Board(game.Player1, "SW_077");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			Assert.True(dormant.Untouchable);
			int attack = dormant.AttackDamage;
			int health = dormant.BaseHealth;

			CardPlayTestHelper.PlayFromHand(game, "ETC_317");
			game.Player1.Hero.Weapon.Durability = 1;
			CardPlayTestHelper.Attack(game, game.Player1.Hero, enemy);

			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal(attack, dormant.AttackDamage);
			Assert.Equal(health, dormant.BaseHealth);
		}
	}
}
