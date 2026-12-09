// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class FormsTest
	{
		[Fact]
		public void DruidOfTheClawRushFormCanAttackAMinionImmediately()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.DRUID, CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion cat = (Minion)CardPlayTestHelper.PlayFromHand(game, "EX1_165", chooseOne: 1);

			Assert.Equal(7, cat.AttackDamage);
			Assert.Equal(6, cat.Health);
			Assert.True(cat.IsRush);
			var attacks = game.Player1.Options().Where(option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(option.Source, cat)).ToList();
			Assert.Same(enemy, Assert.Single(attacks).Target);
			Assert.DoesNotContain(attacks, option => ReferenceEquals(option.Target, game.Player2.Hero));

			CardPlayTestHelper.Attack(game, cat, enemy);
			Assert.Contains(enemy, game.Player2.GraveyardZone);
			Assert.Equal(2, cat.Health);
		}

		[Theory]
		[InlineData("EX1_323")]
		[InlineData("CORE_EX1_323")]
		public void LordJaraxxusHeroPrintingsPreserveHealthAndArmor(string cardId)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			game.Player1.Hero.Damage = 4;
			game.Player1.Hero.Armor = 3;
			IPlayable jaraxxus = CardPlayTestHelper.Hand(game, cardId);
			Assert.Equal(8, jaraxxus.Cost);

			CardPlayTestHelper.Play(game, jaraxxus);

			Assert.Same(jaraxxus, game.Player1.Hero);
			Assert.Equal(26, game.Player1.Hero.Health);
			Assert.Equal(8, game.Player1.Hero.Armor);
			Assert.Equal(3, game.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(8, game.Player1.Hero.Weapon.Durability);
			Assert.Empty(game.Player1.BoardZone);

			CardPlayTestHelper.UseHeroPower(game);
			Minion infernal = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(6, infernal.AttackDamage);
			Assert.Equal(6, infernal.Health);
		}
	}
}
