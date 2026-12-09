// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Reflection;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// AT_060 Bear Trap. The secret is played from hand; every attack goes through
	/// Controller.Options() -> Game.Process(). Fixture (board fill, enemy hand) is placed directly.
	/// </summary>
	public sealed class BearTrapTest
	{
		private const string BearTrap = "AT_060";
		private const string Bear = "CS2_125";
		private const string Crocolisk = "CS2_120";   // River Crocolisk 2/3
		private const string WarAxe = "CS2_106";      // Fiery War Axe 3/2

		/// <summary>P1 (Hunter) plays Bear Trap and passes the turn; P2 is on turn with a ready minion.</summary>
		private static (Game game, Minion attacker) TrapSet(CardClass p2 = CardClass.WARRIOR)
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER, p2);
			CardPlayTestHelper.PlayFromHand(game, BearTrap);
			Assert.Equal(1, game.Player1.SecretZone.Count);
			CardPlayTestHelper.EndTurn(game);
			Minion attacker = CardPlayTestHelper.Board(game.Player2, Crocolisk);
			return (game, attacker);
		}

		[Fact]
		public void Enemy_Minion_Attacking_Hero_Summons_Taunt_Bear_After_Combat()
		{
			var (game, attacker) = TrapSet();
			CardPlayTestHelper.Attack(game, attacker, game.Player1.Hero);

			Assert.Equal(28, game.Player1.Hero.Health);
			Minion bear = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(Bear, bear.Card.Id);
			Assert.Equal(3, bear.AttackDamage);
			Assert.Equal(3, bear.Health);
			Assert.True(bear.HasTaunt);
			Assert.Equal(0, game.Player1.SecretZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.GraveyardZone, BearTrap));
			Assert.Equal(0, game.Player2.BoardZone.Count(m => m.Card.Id == Bear));
		}

		[Fact]
		public void Enemy_Hero_With_Weapon_Attacking_Hero_Summons_Bear()
		{
			var (game, _) = TrapSet();
			CardPlayTestHelper.PlayFromHand(game, WarAxe);
			Assert.Equal(WarAxe, game.Player2.Hero.Weapon?.Card.Id);
			CardPlayTestHelper.Attack(game, game.Player2.Hero, game.Player1.Hero);

			Assert.Equal(27, game.Player1.Hero.Health);
			Minion bear = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(Bear, bear.Card.Id);
			Assert.True(bear.HasTaunt);
			Assert.Equal(0, game.Player1.SecretZone.Count);
		}

		[Fact]
		public void Enemy_Minion_Attacking_Minion_Does_Not_Trigger()
		{
			var (game, attacker) = TrapSet();
			// the target minion enters the owner's board after the secret was set, so it is a legal target
			Minion defender = CardPlayTestHelper.Board(game.Player1, "CS2_182"); // Chillwind Yeti 4/5
			CardPlayTestHelper.Attack(game, attacker, defender);

			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, Bear));
			Assert.Equal(1, game.Player1.SecretZone.Count);
		}

		[Fact]
		public void Own_Attack_On_Own_Turn_Does_Not_Trigger()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER, CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, BearTrap);
			Minion own = CardPlayTestHelper.Board(game.Player1, Crocolisk);
			CardPlayTestHelper.Attack(game, own, game.Player2.Hero);

			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, Bear));
			Assert.Equal(1, game.Player1.SecretZone.Count);
		}

		[Fact]
		public void Full_Board_Keeps_The_Secret_Until_There_Is_Room()
		{
			// Board-full rule is the engine convention shared with Snake Trap (not confirmed by the client: see ).
			var (game, attacker) = TrapSet();
			for (int i = 0; i < 7; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_231"); // Wisp
			Assert.True(game.Player1.BoardZone.IsFull);

			CardPlayTestHelper.Attack(game, attacker, game.Player1.Hero);
			Assert.Equal(28, game.Player1.Hero.Health);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, Bear));
			Assert.Equal(1, game.Player1.SecretZone.Count);

			game.Player1.BoardZone.Remove(game.Player1.BoardZone[0]);
			Minion second = CardPlayTestHelper.Board(game.Player2, Crocolisk);
			CardPlayTestHelper.Attack(game, second, game.Player1.Hero);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, Bear));
			Assert.Equal(0, game.Player1.SecretZone.Count);
		}

		[Fact]
		public void Trigger_Is_Unsubscribed_When_Secret_Is_Removed_Without_Triggering()
		{
			var (game, attacker) = TrapSet(CardClass.HUNTER);
			Assert.True(HasAfterAttackSubscribers(game));

			CardPlayTestHelper.PlayFromHand(game, "EX1_544"); // Flare destroys enemy secrets
			Assert.Equal(0, game.Player1.SecretZone.Count);
			Assert.False(HasAfterAttackSubscribers(game));

			CardPlayTestHelper.Attack(game, attacker, game.Player1.Hero);
			Assert.Equal(0, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void Secret_Triggers_In_A_Cloned_Game()
		{
			var (game, attacker) = TrapSet();
			Game clone = game.Clone();
			Assert.True(HasAfterAttackSubscribers(clone));

			Minion cloneAttacker = clone.Player2.BoardZone.First(m => m.Card.Id == Crocolisk);
			CardPlayTestHelper.Attack(clone, cloneAttacker, clone.Player1.Hero);
			Assert.Equal(Bear, Assert.Single(clone.Player1.BoardZone).Card.Id);
			Assert.False(HasAfterAttackSubscribers(clone));

			// the original is untouched
			Assert.Equal(0, game.Player1.BoardZone.Count);
			Assert.Equal(1, game.Player1.SecretZone.Count);
			Assert.True(HasAfterAttackSubscribers(game));
			CardPlayTestHelper.Attack(game, attacker, game.Player1.Hero);
			Assert.Equal(Bear, Assert.Single(game.Player1.BoardZone).Card.Id);
		}

		private static bool HasAfterAttackSubscribers(Game game)
		{
			FieldInfo field = typeof(TriggerManager).GetField("AfterAttackTrigger",
				BindingFlags.Instance | BindingFlags.NonPublic);
			Assert.NotNull(field);
			return field.GetValue(game.TriggerManager) != null;
		}
	}
}
