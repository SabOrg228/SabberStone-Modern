// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	public class DemonHunterClassFoundationTest
	{
		private const CardClass DemonHunter = (CardClass)14;

		[Fact]
		public void DemonHunterGameStartsWithIllidanAndDemonClaws()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = DemonHunter,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = false,
				Shuffle = false
			});

			game.StartGame();

			Assert.Equal("DEMONHUNTER", DemonHunter.ToString());
			Assert.Contains(DemonHunter, Cards.HeroClasses);
			Assert.Equal("HERO_10", game.Player1.Hero.Card.Id);
			Assert.Equal("HERO_10bp", game.Player1.Hero.HeroPower.Card.Id);
			Assert.Equal(1, game.Player1.Hero.HeroPower.Cost);
		}

		[Fact]
		public void DemonClawsUsesPublicOptionAndExpiresAtEndOfTurn()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = DemonHunter,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = false,
				Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;

			PlayerTask heroPower = game.Player1.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.HERO_POWER);
			int manaBefore = game.Player1.RemainingMana;

			Assert.True(game.Process(heroPower));
			Assert.Equal(manaBefore - 1, game.Player1.RemainingMana);
			Assert.Equal(1, game.Player1.Hero.AttackDamage);
			Assert.True(game.Player1.Hero.HeroPower.IsExhausted);
			Assert.DoesNotContain(game.Player1.Options(), task =>
				task.PlayerTaskType == PlayerTaskType.HERO_POWER);

			Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
			Assert.True(game.Process(EndTurnTask.Any(game.Player2)));
			Assert.False(game.Player1.Hero.HeroPower.IsExhausted);
			Assert.Contains(game.Player1.Options(), task =>
				task.PlayerTaskType == PlayerTaskType.HERO_POWER);
		}

		[Fact]
		public void DemonClawsCloneIsIndependent()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = DemonHunter,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = false,
				Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			PlayerTask heroPower = game.Player1.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.HERO_POWER);
			Assert.True(game.Process(heroPower));

			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(1, game.Player1.Hero.AttackDamage);
			Assert.Equal(1, clone.Player1.Hero.AttackDamage);

			Assert.True(clone.Process(EndTurnTask.Any(clone.Player1)));
			Assert.Equal(0, clone.Player1.Hero.AttackDamage);
			Assert.Equal(1, game.Player1.Hero.AttackDamage);
			Assert.True(game.Player1.Hero.HeroPower.IsExhausted);
		}

		[Fact]
		public void DemonHunterPoolsContainOnlyDemonHunterAndNeutralCards()
		{
			Assert.True(Cards.Wild.ContainsKey(DemonHunter));
			Assert.True(Cards.Standard.ContainsKey(DemonHunter));

			var wildPool = Cards.Wild[DemonHunter];
			Assert.Contains(wildPool, card => card.Id == "AV_209");
			Assert.Contains(wildPool, card => card.Class == CardClass.NEUTRAL);
			Assert.DoesNotContain(wildPool, card =>
				!Cards.IsClassOrNeutral(card, DemonHunter));
			Assert.DoesNotContain(Cards.Standard[DemonHunter], card =>
				!Cards.IsClassOrNeutral(card, DemonHunter));
		}

		[Fact]
		public void SeededDemonHunterHeadlessSmokeRemainsPlayable()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = DemonHunter,
				Player2HeroClass = DemonHunter,
				FillDecks = true,
				FillDecksPredictably = true,
				Shuffle = false
			});
			game.StartGame();

			for (int turn = 0; turn < 12; turn++)
			{
				PlayerTask endTurn = game.CurrentPlayer.Options().Single(task =>
					task.PlayerTaskType == PlayerTaskType.END_TURN);
				Assert.True(game.Process(endTurn));
			}

			Assert.Equal(State.RUNNING, game.State);
			Assert.Equal("HERO_10", game.Player1.Hero.Card.Id);
			Assert.Equal("HERO_10", game.Player2.Hero.Card.Id);
		}
	}
}
