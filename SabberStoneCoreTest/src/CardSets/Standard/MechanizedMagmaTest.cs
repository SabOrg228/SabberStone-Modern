// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class MechanizedMagmaTest
	{
		private const string Magma = "TLC_224";
		private const string Fireball = "CS2_029";   // 4-cost Fire spell
		private const string Frostbolt = "CS2_024";  // 2-cost Frost spell

		[Fact]
		public void TLC_224_FireSpell_GainsStatsEqualToItsCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion magma = CardPlayTestHelper.Board(game.Player1, Magma);
			CardPlayTestHelper.PlayFromHand(game, Fireball, game.Player2.Hero);

			Assert.Equal(2 + 4, magma.AttackDamage);
			Assert.Equal(5 + 4, magma.Health);
		}

		[Fact]
		public void TLC_224_NonFireSpell_GainsNothing()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion magma = CardPlayTestHelper.Board(game.Player1, Magma);
			CardPlayTestHelper.PlayFromHand(game, Frostbolt, game.Player2.Hero);

			Assert.Equal(2, magma.AttackDamage);
			Assert.Equal(5, magma.Health);
		}

		[Fact]
		public void TLC_224_TwoFireSpells_StatsAccumulate()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion magma = CardPlayTestHelper.Board(game.Player1, Magma);
			CardPlayTestHelper.PlayFromHand(game, Fireball, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, Fireball, game.Player2.Hero);

			Assert.Equal(2 + 4 + 4, magma.AttackDamage);
			Assert.Equal(5 + 4 + 4, magma.Health);
		}

		[Fact]
		public void TLC_224_EnemyFireSpell_GainsNothing()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion magma = CardPlayTestHelper.Board(game.Player1, Magma);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, Fireball, game.Player1.Hero);

			Assert.Equal(2, magma.AttackDamage);
			Assert.Equal(5, magma.Health);
		}
	}
}
