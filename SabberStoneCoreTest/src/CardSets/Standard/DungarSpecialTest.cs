// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class DungarSpecialTest
	{
		[Fact]
		public void Jace_RecastsFelSpellsWithDuplicatesAndPrefersLegalEnemyTargets()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "BT_801", friendly);
			CardPlayTestHelper.PlayFromHand(game, "RLK_209");
			CardPlayTestHelper.PlayFromHand(game, "RLK_209");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, "SW_044");
			Assert.Equal(5, game.Player2.Hero.Damage);
			Assert.Equal(5, enemy.Damage);
			Assert.Same(game.Player2.GraveyardZone, enemy.Zone);
			Assert.Equal(3, friendly.Damage);
		}

		[Theory]
		[InlineData("SW_079t", 1, 0, 0)]
		[InlineData("SW_079t2", 3, 10, 0)]
		[InlineData("SW_079t3", 5, 0, 12)]
		public void Dungar_AwakensWithTheChosenFlightReward(string flight, int turns, int healing, int damage)
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
			Minion dungar = FixtureGameBuilder.PlayMinion(game, "SW_079");
			string[] choices = game.Player1.Choice.Choices.Select(id => game.IdEntityDic[id].Card.Id).ToArray();
			Assert.Equal(new[] { "SW_079t", "SW_079t2", "SW_079t3" }, choices);
			ChooseTask choose = game.Player1.Options().OfType<ChooseTask>()
				.Single(task => game.IdEntityDic[task.Choices.Single()].Card.Id == flight);
			Assert.True(game.Process(choose));
			Assert.True(dungar.Untouchable);
			for (int round = 1; round < turns; round++)
			{
				CardPlayTestHelper.PassRound(game);
				Assert.True(dungar.Untouchable);
				Assert.Equal(9, game.Player1.Hero.Damage);
				Assert.Equal(0, game.Player2.Hero.Damage);
			}
			CardPlayTestHelper.PassRound(game);
			Assert.False(dungar.Untouchable);
			Assert.Equal(System.Math.Max(0, 9 - healing), game.Player1.Hero.Damage);
			Assert.Equal(damage, game.Player2.Hero.Damage);
			if (flight == "SW_079t")
			{
				Minion adventurer = Assert.Single(game.Player1.BoardZone, minion => minion != dungar);
				Assert.StartsWith("WC_034t", adventurer.Card.Id);
				Assert.Equal(2, adventurer.AttackDamage);
				Assert.Equal(2, adventurer.Health);
			}
			else
				Assert.Same(dungar, Assert.Single(game.Player1.BoardZone));
		}

		[Fact]
		public void WheelOfDeath_DestroysDeckAndWinsAtTheFifthOwnerTurnStart()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_172");
			int otherDeck = game.Player2.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "TOY_529");
			Assert.Empty(game.Player1.DeckZone);
			Assert.All(deck, card => Assert.Same(game.Player1.GraveyardZone, card.Zone));
			Assert.Equal(otherDeck, game.Player2.DeckZone.Count);
			for (int round = 0; round < 4; round++)
			{
				CardPlayTestHelper.PassRound(game);
				Assert.Equal(State.RUNNING, game.State);
				Assert.Equal(30, game.Player2.Hero.Health);
			}
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(State.RUNNING, game.State);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(State.COMPLETE, game.State);
			Assert.Equal(PlayState.WON, game.Player1.PlayState);
			Assert.Equal(PlayState.LOST, game.Player2.PlayState);
		}

		[Fact]
		public void Repackage_BoxesBothBoardsAndReturnsCardsWhenOpponentPlaysTheBox()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion first = CardPlayTestHelper.Board(game.Player1, "FP1_002");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.ClearDeck(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "TOY_879");
			Assert.Empty(game.Player1.BoardZone);
			Assert.Empty(game.Player2.BoardZone);
			Assert.IsNotType<SabberStoneCore.Model.Zones.GraveyardZone>(first.Zone);
			Assert.IsNotType<SabberStoneCore.Model.Zones.GraveyardZone>(second.Zone);
			IPlayable box = Assert.Single(game.Player2.DeckZone);
			Assert.Equal("TOY_879t", box.Card.Id);
			Assert.Equal(2, box.Cost);
			CardPlayTestHelper.EndTurn(game);
			Assert.Same(game.Player2.HandZone, box.Zone);
			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.Play(clone, clone.IdEntityDic[box.Id]);
			Assert.Equal(2, clone.Player2.HandZone.Count);
			Assert.Same(game.Player2.HandZone, box.Zone);
			CardPlayTestHelper.Play(game, box);
			Assert.Equal(new[] { "CS2_182", "FP1_002" }, game.Player2.HandZone.Select(card => card.Card.Id).OrderBy(id => id));
			Assert.Empty(game.Player1.HandZone);
		}
	}
}
