// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class SilenceAndTurnTest
	{
		private static void EndTurn(Game game)
		{
			var end = game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
			Assert.True(game.Process(end));
		}

		[Theory]
		[InlineData("EX1_390", 2, 5)]
		[InlineData("EX1_393", 2, 5)]
		[InlineData("GIL_155", 1, 4)]
		[InlineData("GVG_051", 1, 2)]
		[InlineData("OG_150", 3, 5)]
		[InlineData("TRL_406", 0, 4)]
		public void SilenceOnDamagedMinion_RemovesBonusOnce(string id, int printed, int enraged)
		{
			var game = CardPlayTestHelper.NewGame(format: FormatType.FT_WILD);
			var target = (Minion)CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(printed, target.AttackDamage);
			EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_189", target);
			Assert.Equal((enraged, 1), (target.AttackDamage, target.Damage));
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", target);
			Assert.True(target.IsSilenced);
			int silenced = target.AttackDamage;
			CardPlayTestHelper.PlayFromHand(game, "CS2_092", target);
			Assert.Equal((printed, printed + 4, 1), (silenced, target.AttackDamage, target.Damage));
			Assert.Equal(target.Card.Health + 3, target.Health);
		}

		[Fact]
		public void SilenceOnSpitefulSmith_StillRemovesWeaponBonus()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			var smith = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_221");
			EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_189", smith);
			Assert.Equal(5, game.Player1.Hero.Weapon.AttackDamage);
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", smith);
			Assert.Equal(3, game.Player1.Hero.Weapon.AttackDamage);
		}

		[Theory]
		[InlineData("GVG_103")]
		[InlineData("CORE_GVG_103")]
		public void MicroMachine_GrowsAtBothTurnStarts(string id)
		{
			var game = CardPlayTestHelper.NewGame(format: FormatType.FT_WILD);
			var machine = (Minion)CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(1, machine.AttackDamage);
			for (int attack = 2; attack <= 4; attack++)
			{
				EndTurn(game);
				Assert.Equal(attack, machine.AttackDamage);
			}
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", machine);
			EndTurn(game);
			Assert.Equal(1, machine.AttackDamage);
		}

		[Fact]
		public void IronSenseiAndMicroMachine_ApplyBothBonusesAcrossTurnBoundary()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.ROGUE, format: FormatType.FT_WILD);
			var machine = (Minion)CardPlayTestHelper.PlayFromHand(game, "GVG_103");
			CardPlayTestHelper.PlayFromHand(game, "GVG_027");
			Assert.Equal((1, 2), (machine.AttackDamage, machine.Health));
			EndTurn(game);
			Assert.Equal((4, 4), (machine.AttackDamage, machine.Health));
			EndTurn(game);
			Assert.Equal((5, 4), (machine.AttackDamage, machine.Health));
		}

		[Theory]
		[InlineData("AT_063t")]
		[InlineData("WON_025")]
		public void Dreadscale_HitsOnlyEnemiesAtFriendlyTurnEnd(string id)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.HUNTER, format: FormatType.FT_WILD);
			var ally = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			var other = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			var source = (Minion)CardPlayTestHelper.PlayFromHand(game, id);
			for (int turn = 0; turn < 2; turn++)
			{
				EndTurn(game);
				Assert.Equal((1, 1, 1), (game.Player2.Hero.Damage, enemy.Damage, other.Damage));
				Assert.Equal((0, 0, 0), (game.Player1.Hero.Damage, ally.Damage, source.Damage));
			}
		}
	}
}
