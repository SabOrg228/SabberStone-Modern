// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class AbilityEffectsTest
	{
		[Fact]
		public void Nzoth_CanTargetFriendlyImmuneMinionWithItsAbilities()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion nzoth = CardPlayTestHelper.Board(game.Player1, "BE_017");
			Minion gnome = CardPlayTestHelper.Board(game.Player1, "EX1_029");
			gnome.IsImmune = true;
			PlayerTask task = game.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.OLD_GOD_ABILITY &&
				o.Source == nzoth && o.ChooseOne == 2 && o.Target == gnome);
			Assert.True(game.Process(task));
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		private static void Use(Game game, Minion source, int ability, ICharacter target = null)
		{
			PlayerTask task = game.CurrentPlayer.Options().First(option =>
				option.PlayerTaskType == PlayerTaskType.OLD_GOD_ABILITY && option.Source == source &&
				option.ChooseOne == ability && (target == null || option.Target == target));
			Assert.True(game.Process(task));
		}

		[Theory]
		[InlineData(CardClass.MAGE)]
		[InlineData(CardClass.WARLOCK)]
		[InlineData(CardClass.HUNTER)]
		public void Nzoth_Call_DiscoversFromFullPool_AndSummonsInsteadOfAddingToHand(CardClass cls)
		{
			Game game = FixtureGameBuilder.NewGame(cls);
			Minion nzoth = CardPlayTestHelper.Board(game.Player1, "BE_017");
			IPlayable existing = CardPlayTestHelper.Hand(game, "CS2_182");
			Use(game, nzoth, 1);
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.True(card.Deathrattle);
				Assert.True(card.Cost >= 5);
				Assert.True(card.Class == cls || card.Class == CardClass.NEUTRAL);
			});
			Assert.True(game.Process(game.CurrentPlayer.Options().First(o => o.PlayerTaskType == PlayerTaskType.CHOOSE)));
			Assert.Same(existing, Assert.Single(game.Player1.HandZone));
			Minion summoned = Assert.Single(game.Player1.BoardZone, m => m != nzoth);
			Assert.Contains(offers, card => card.Id == summoned.Card.Id);
			Assert.Equal(0, game.Player1.UsedMana);
		}

		[Fact]
		public void Nzoth_Army_ResurrectsFourDifferentFreshDeathrattleMinions()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion nzoth = CardPlayTestHelper.Board(game.Player1, "BE_017");
			string[] dead = { "EX1_029", "EX1_096", "EX1_012", "FP1_002", "EX1_029" };
			foreach (string id in dead) FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, id));
			Use(game, nzoth, 3);
			string[] distinct = dead.Distinct().ToArray();
			foreach (string id in distinct)
			{
				Minion resurrected = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == id);
				Assert.Equal(0, resurrected.Damage);
				Assert.Equal(resurrected.Card.Health, resurrected.Health);
			}
		}

		[Fact]
		public void Nzoth_Domain_GrantsRealDeathrattleThatDamagesEveryEnemyMinion()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion nzoth = CardPlayTestHelper.Board(game.Player1, "BE_017");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion second = CardPlayTestHelper.Board(game.Player2, "EX1_561");
			Use(game, nzoth, 4, friendly);
			Assert.True(friendly.HasDeathrattle);
			FixtureGameBuilder.Kill(game, friendly);
			Assert.Equal(3, first.Health);
			Assert.Equal(6, second.Health);
		}

		[Fact]
		public void Yshaarj_Might_GainsCurrentStatsOfBothNeighbours()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion left = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion yshaarj = CardPlayTestHelper.Board(game.Player1, "BE_784");
			Minion right = CardPlayTestHelper.Board(game.Player1, "CS2_200");
			CardPlayTestHelper.UseHeroPower(game, left);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", right);
			Use(game, yshaarj, 3);
			Assert.Equal(20, yshaarj.AttackDamage);
			Assert.Equal(18, yshaarj.Health);
		}

		[Fact]
		public void Yshaarj_Spawn_GetsTheCopyEvenWhenTheBoardIsFull()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion yshaarj = CardPlayTestHelper.Board(game.Player1, "BE_784");
			for (int i = 0; i < 6; i++) CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Use(game, yshaarj, 2);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			IPlayable copy = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, copy.Card.Type);
			Assert.True(copy.Card.Cost >= 8);
		}

		[Fact]
		public void Yshaarj_Gaze_ForcesBothEnemyMinionsToAttackIt()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion yshaarj = CardPlayTestHelper.Board(game.Player1, "BE_784");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Use(game, yshaarj, 1);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Equal(2, yshaarj.Health);
			Assert.Equal(1, yshaarj.NumAttacksThisTurn);
		}

		[Fact]
		public void Cthun_RandomDamageAndFriendlyBuffsExcludeLocations()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion cthun = CardPlayTestHelper.Board(game.Player1, "BE_013");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion ownLocation = CardPlayTestHelper.Board(game.Player1, "REV_602");
			CardPlayTestHelper.Board(game.Player2, "REV_602");
			Use(game, cthun, 1);
			Assert.Equal(7, game.Player2.Hero.Damage);
			Use(game, cthun, 2);
			Assert.Equal(6, friendly.AttackDamage);
			Assert.Equal(8, friendly.Health);
			Assert.Equal(0, ownLocation.AttackDamage);
		}
	}
}
