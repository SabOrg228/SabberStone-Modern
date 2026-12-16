// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class DrawTest
	{
		private const string Innervate = "EX1_169";
		private const string Wisp = "CS2_231";

		private static void EndTurn(Game game)
		{
			var endTurn = game.CurrentPlayer.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.END_TURN);
			Assert.True(game.Process(endTurn));
		}

		private static void PassRound(Game game)
		{
			EndTurn(game);
			EndTurn(game);
		}

		[Fact]
		public void Sheldras_CastsExactlyThreeDrawnSpellsAndDrawsReplacements()
		{
			var game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			var player = game.Player1;
			var deck = CardPlayTestHelper.Deck(player, Innervate, Innervate, Innervate, Innervate, Wisp);
			CardPlayTestHelper.PlayFromHand(game, "SW_447");

			PassRound(game);
			Assert.Same(deck[4], Assert.Single(player.HandZone));
			Assert.Equal(4, player.DeckZone.Count);

			PassRound(game);
			Assert.Equal(3, player.TemporaryMana);
			Assert.Equal(new[] { Wisp, Innervate }, player.HandZone.Select(p => p.Card.Id));
			Assert.Contains(deck[0], player.HandZone);
			Assert.All(deck.Skip(1).Take(3), spell => Assert.Contains(spell, player.GraveyardZone));
			Assert.Empty(player.DeckZone);
		}

		[Fact]
		public void Surfalopod_ClonesThePendingCastAndSpendsItOnce()
		{
			var game = CardPlayTestHelper.NewGame();
			var player = game.Player1;
			CardPlayTestHelper.Deck(player, Innervate, Innervate);
			CardPlayTestHelper.PlayFromHand(game, "VAC_443");
			Game clone = game.Clone(resetRandomSeed: false);

			PassRound(clone);
			Assert.Equal(1, clone.Player1.TemporaryMana);
			Assert.Equal(Innervate, Assert.Single(clone.Player1.HandZone).Card.Id);
			Assert.Empty(clone.Player1.DeckZone);
			Assert.Equal(2, player.DeckZone.Count);
			Assert.Empty(player.HandZone);

			PassRound(game);
			Assert.Equal(1, player.TemporaryMana);
			Assert.Equal(Innervate, Assert.Single(player.HandZone).Card.Id);
		}

		[Fact]
		public void Surfalopod_KeepsThePendingCastWhenTheDrawBurns()
		{
			var game = CardPlayTestHelper.NewGame();
			var player = game.Player1;
			var deck = CardPlayTestHelper.Deck(player, Wisp, Innervate, Innervate);
			CardPlayTestHelper.PlayFromHand(game, "VAC_443");
			for (int i = 0; i < 10; i++)
				CardPlayTestHelper.Hand(game, Wisp);

			PassRound(game);
			Assert.Equal(0, player.TemporaryMana);
			Assert.Equal(2, player.DeckZone.Count);
			Assert.Contains(deck[2], player.GraveyardZone);

			CardPlayTestHelper.Play(game, player.HandZone.First());
			PassRound(game);
			Assert.Equal(1, player.TemporaryMana);
			Assert.Contains(deck[1], player.GraveyardZone);
			Assert.Contains(deck[0], player.HandZone);
			Assert.Empty(player.DeckZone);
		}

		[Fact]
		public void RunicAdornment_ShufflesTwoIndependentlyMarkedCopiesAndKeepsThePick()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 252195,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.DEMONHUNTER,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = TestUtils.VanillaDeck(),
				Player2Deck = TestUtils.VanillaDeck(),
				Shuffle = false,
				SkipMulligan = true
			});
			game.StartGame();
			var player = game.Player1;
			player.BaseMana = 10;
			CardPlayTestHelper.Clear(player.HandZone);
			var original = Assert.Single(CardPlayTestHelper.Deck(player, Wisp));
			game.SetRandomSeed(10);
			CardPlayTestHelper.PlayFromHand(game, "TTN_845");

			var choices = player.Options().OfType<ChooseTask>().ToArray();
			Assert.Equal(3, choices.Length);
			var offered = choices.Select(task => game.IdEntityDic[Assert.Single(task.Choices)]).ToArray();
			Assert.All(offered, option =>
			{
				Assert.Equal(CardType.SPELL, option.Card.Type);
				Assert.InRange(option.Card.Cost, 0, 3);
				Assert.True(Cards.IsClassOrNeutral(option.Card, CardClass.DEMONHUNTER), option.Card.Id);
			});
			var picked = Assert.Single(offered, option => option.Card.Id == "WORK_014");
			var pick = choices.Single(option => option.Choices[0] == picked.Id);
			Assert.True(game.Process(pick));

			Assert.Same(picked, Assert.Single(player.HandZone));
			var copies = player.DeckZone.Where(p => p != original).ToArray();
			Assert.Equal(2, copies.Length);
			Assert.All(copies, copy => Assert.Equal(picked.Card.Id, copy.Card.Id));

			// Put the two shuffled copies on top, keeping their original entity identities.
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Assert.Equal(7, enemy.Health);
			player.DeckZone.Add(player.DeckZone.Remove(copies[0]));
			player.DeckZone.Add(player.DeckZone.Remove(copies[1]));
			PassRound(game);

			Assert.Equal(3, enemy.Health);
			Assert.Contains(copies[1], player.GraveyardZone);
			Assert.Same(copies[0], player.DeckZone.TopCard);
			Assert.Equal(2, player.HandZone.Count);
			Assert.Equal(0, player.UsedMana);

			PassRound(game);
			Assert.Contains(enemy, game.Player2.GraveyardZone);
			Assert.All(copies, copy => Assert.Contains(copy, player.GraveyardZone));
			Assert.Same(original, Assert.Single(player.DeckZone));
			Assert.Contains(picked, player.HandZone);
			Assert.Equal(3, player.HandZone.Count);
			Assert.All(player.HandZone.Where(card => card != picked), card =>
			{
				Assert.True(card.Card.IsRace(Race.DEMON));
				Assert.InRange(card.Card.Cost, 5, int.MaxValue);
			});
			Assert.Equal(0, player.UsedMana);
		}
	}
}
