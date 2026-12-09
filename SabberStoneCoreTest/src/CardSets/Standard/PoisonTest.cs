// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class PoisonTest
	{
		[Fact]
		public void UrchinSpines_AppliesToAreaDamageInClone()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "TSC_946");
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.PlayFromHand(clone, "CS2_032");
			Assert.Empty(clone.Player2.BoardZone);
			Assert.Equal(2, game.Player2.BoardZone.Count);
		}

		[Fact]
		public void UrchinSpines_PoisonsSpellsButNotMinionAttacks_AndRespectsDivineShield()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "TSC_946");
			var attacker = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, attacker, enemy);
			Assert.Equal(1, enemy.Damage);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", enemy);
			Assert.DoesNotContain(enemy, game.Player2.BoardZone);
			var shield = CardPlayTestHelper.Board(game.Player2, "EX1_008");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", shield);
			Assert.Contains(shield, game.Player2.BoardZone);
			Assert.False(shield.HasDivineShield);
			var second = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", second);
			Assert.DoesNotContain(second, game.Player2.BoardZone);
		}

		[Fact]
		public void UrchinSpines_DoesNotPoisonOpponentsSpells()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "TSC_946");
			var friendly = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", friendly);
			Assert.Contains(friendly, game.Player1.BoardZone);
			Assert.Equal(1, friendly.Damage);
		}

		[Fact]
		public void UrchinSpines_ExpiresAtEndOfTurn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "TSC_946");
			CardPlayTestHelper.PassRound(game);
			var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", enemy);
			Assert.Contains(enemy, game.Player2.BoardZone);
			Assert.Equal(1, enemy.Damage);
		}
	}
}
