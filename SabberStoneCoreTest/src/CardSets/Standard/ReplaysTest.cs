// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class ReplaysTest
	{
		[Fact]
		public void ProGamer_ClonesAPendingChallengeAndCancelsItWhenTheMinionDies()
		{
			Game game = FixtureGameBuilder.NewGame();
			var gamer = FixtureGameBuilder.PlayMinion(game, "MIS_916");
			PickGesture(game, "MIS_916a");
			Game clone = game.Clone(resetRandomSeed: false);

			FixtureGameBuilder.Kill(game, gamer);
			CardPlayTestHelper.EndTurn(game);
			Assert.Null(game.Player2.Choice);

			int deckBefore = clone.Player1.DeckZone.Count;
			CardPlayTestHelper.EndTurn(clone);
			PickGesture(clone, "MIS_916c");
			Assert.Equal(deckBefore - 2, clone.Player1.DeckZone.Count);
			Assert.Null(clone.Player2.Choice);
		}

		private static void PickGesture(Game game, string id)
		{
			ChooseTask choice = game.CurrentPlayer.Options().OfType<ChooseTask>()
				.Single(task => game.IdEntityDic[task.Choices.Single()].Card.Id == id);
			Assert.True(game.Process(choice));
		}

		[Fact]
		public void WizenedWildspeaker_CountsMinionsPlayedBeforeAnExtraTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "UNG_028t");
			CardPlayTestHelper.EndTurn(game);
			Assert.Same(game.Player1, game.CurrentPlayer);

			FixtureGameBuilder.PlayMinion(game, "MEND_041");

			Assert.Equal(5, game.Player1.UsedMana);
		}

		[Fact]
		public void SliceAndDice_ReplaysOnlyThisTurnsCardsAndPrefersEnemies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player1.Hero);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player1.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player1.Hero);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_500");

			Assert.Equal(27, game.Player1.Hero.Health);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Same(game.Player2, game.CurrentPlayer);
		}

		[Fact]
		public void SliceAndDice_ResummonsTheMinionAndEquipsAFreshWeapon()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CS2_189", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			var originalWeapon = game.Player1.Hero.Weapon;
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			int healthBeforeReplay = game.Player2.Hero.Health;
			CardPlayTestHelper.PlayFromHand(game, "JAIL_500");

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_189"));
			Assert.Equal(healthBeforeReplay, game.Player2.Hero.Health);
			Assert.Equal("CS2_106", game.Player1.Hero.Weapon.Card.Id);
			Assert.NotSame(originalWeapon, game.Player1.Hero.Weapon);
			Assert.Equal(2, game.Player1.Hero.Weapon.Durability);
			Assert.Same(game.Player2, game.CurrentPlayer);
		}
	}
}
