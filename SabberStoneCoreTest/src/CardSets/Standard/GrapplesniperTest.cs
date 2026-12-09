// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// DRG_077 Utgarde Grapplesniper: "Battlecry: Both players draw a card. If it's a Dragon, summon it."
	/// The drawn Dragon was summoned from hand and remained there, leaving the same entity in both zones
	/// and corrupting hand positions. The next discard (Deathwing VAN_NEW1_030) then raised ZoneException
	/// in DiscardTask. A full run reproduced this failure in CloneSameSame.
	/// </summary>
	public class GrapplesniperTest
	{
		// EX1_284 Azure Drake — a Dragon; decks hold nothing else, so every draw is a Dragon.
		private static Game NewGame()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = Enumerable.Repeat(Cards.FromId("EX1_284"), 10).ToList(),
				Player2Deck = Enumerable.Repeat(Cards.FromId("EX1_284"), 10).ToList(),
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			return game;
		}

		private static void PlayGrapplesniper(Game game)
		{
			IPlayable card = Generic.DrawCard(game.Player1, Cards.FromId("DRG_077"));
			PlayerTask task = game.Player1.Options().First(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, card));
			game.Process(task);
		}

		private static void AssertHandConsistent(Controller c)
		{
			IPlayable[] hand = c.HandZone.ToArray();
			for (int i = 0; i < hand.Length; i++)
			{
				Assert.Same(c.HandZone, hand[i].Zone);
				Assert.Equal(i, hand[i].ZonePosition);
			}
		}

		[Fact]
		public void DrawnDragonsLeaveTheHandWhenSummoned()
		{
			Game game = NewGame();
			int p1Hand = game.Player1.HandZone.Count;
			int p2Hand = game.Player2.HandZone.Count;

			PlayGrapplesniper(game);

			Assert.Equal(new[] { "DRG_077", "EX1_284" }, game.Player1.BoardZone.Select(m => m.Card.Id).OrderBy(id => id));
			Assert.Equal(new[] { "EX1_284" }, game.Player2.BoardZone.Select(m => m.Card.Id));
			// Grapplesniper left the hand; the drawn Drakes went to the board, not the hand.
			Assert.Equal(p1Hand, game.Player1.HandZone.Count);
			Assert.Equal(p2Hand, game.Player2.HandZone.Count);
			AssertHandConsistent(game.Player1);
			AssertHandConsistent(game.Player2);
			Assert.DoesNotContain(game.Player1.BoardZone, m => game.Player1.HandZone.Contains(m));
			Assert.DoesNotContain(game.Player2.BoardZone, m => game.Player2.HandZone.Contains(m));
		}

		[Fact]
		public void DrawnDragonStaysInHandWhenTheBoardIsFull()
		{
			Game game = NewGame();
			for (int i = 0; i < 7; i++)
				game.Player2.BoardZone.Add((Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_231")));
			int p2Hand = game.Player2.HandZone.Count;

			PlayGrapplesniper(game);

			Assert.Equal(7, game.Player2.BoardZone.Count);
			Assert.All(game.Player2.BoardZone, m => Assert.Equal("CS2_231", m.Card.Id));
			Assert.Equal(p2Hand + 1, game.Player2.HandZone.Count);
			Assert.Equal("EX1_284", game.Player2.HandZone[game.Player2.HandZone.Count - 1].Card.Id);
			AssertHandConsistent(game.Player2);
		}

		// FP1_022 Voidcaller uses the same summon path:
		// "Deathrattle: Put a random Demon from your hand into the battlefield." left the Demon in the hand.
		[Fact]
		public void Voidcaller_DemonLeavesTheHand()
		{
			Game game = NewGame();
			IPlayable voidcaller = Generic.DrawCard(game.Player1, Cards.FromId("FP1_022"));
			game.Process(game.Player1.Options().First(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, voidcaller)));
			IPlayable demon = Generic.DrawCard(game.Player1, Cards.FromId("CS2_065"));
			IPlayable fireball = Generic.DrawCard(game.Player1, Cards.FromId("CS2_029"));
			int hand = game.Player1.HandZone.Count;

			game.Process(game.Player1.Options().First(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, fireball) &&
				ReferenceEquals(o.Target, voidcaller)));

			Assert.Contains(demon, game.Player1.BoardZone);
			Assert.DoesNotContain(demon, game.Player1.HandZone);
			Assert.Equal(hand - 2, game.Player1.HandZone.Count); // Fireball cast, Voidwalker summoned
			AssertHandConsistent(game.Player1);
		}
	}
}
