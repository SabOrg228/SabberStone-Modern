// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Score;
using SabberStoneBasicAI.Search;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCoreTest.AI
{
	public class HiddenInformationTest
	{
		private static List<Card> CreateBasicPaladinDeck()
		{
			return new List<Card>
			{
				Cards.FromName("Blessing of Might"),
				Cards.FromName("Blessing of Might"),
				Cards.FromName("Gnomish Inventor"),
				Cards.FromName("Gnomish Inventor"),
				Cards.FromName("Goldshire Footman"),
				Cards.FromName("Goldshire Footman"),
				Cards.FromName("Hammer of Wrath"),
				Cards.FromName("Hammer of Wrath"),
				Cards.FromName("Hand of Protection"),
				Cards.FromName("Hand of Protection"),
				Cards.FromName("Holy Light"),
				Cards.FromName("Holy Light"),
				Cards.FromName("Ironforge Rifleman"),
				Cards.FromName("Ironforge Rifleman"),
				Cards.FromName("Light's Justice"),
				Cards.FromName("Light's Justice"),
				Cards.FromName("Lord of the Arena"),
				Cards.FromName("Lord of the Arena"),
				Cards.FromName("Nightblade"),
				Cards.FromName("Nightblade"),
				Cards.FromName("Raid Leader"),
				Cards.FromName("Raid Leader"),
				Cards.FromName("Stonetusk Boar"),
				Cards.FromName("Stonetusk Boar"),
				Cards.FromName("Stormpike Commando"),
				Cards.FromName("Stormpike Commando"),
				Cards.FromName("Stormwind Champion"),
				Cards.FromName("Stormwind Champion"),
				Cards.FromName("Stormwind Knight"),
				Cards.FromName("Stormwind Knight")
			};
		}

		private static Game CreateTestGame(long seed)
		{
			var config = new GameConfig
			{
				StartPlayer = 1,
				Player1Name = "PlayerA",
				Player1HeroClass = CardClass.PALADIN,
				Player1Deck = CreateBasicPaladinDeck(),
				Player2Name = "PlayerB",
				Player2HeroClass = CardClass.PALADIN,
				Player2Deck = CreateBasicPaladinDeck(),
				FillDecks = false,
				Shuffle = true,
				SkipMulligan = false,
				Logging = false,
				History = false,
				RandomSeed = seed
			};

			var game = new Game(config);
			game.StartGame();
			game.Process(ChooseTask.Mulligan(game.Player1, new List<int>()));
			game.Process(ChooseTask.Mulligan(game.Player2, new List<int>()));
			game.MainReady();
			return game;
		}

		[Fact]
		public void PolicyObservationDoesNotExposeOpponentHiddenIdentities()
		{
			// Check reflection on PolicyObservation:
			// It must NOT have properties returning Card, List<Card>, or exposing opponent hand/deck cards.
			var properties = typeof(PolicyObservation).GetProperties(BindingFlags.Public | BindingFlags.Instance);
			var propNames = properties.Select(p => p.Name).ToList();

			Assert.DoesNotContain("OpponentHand", propNames);
			Assert.DoesNotContain("OpponentDeck", propNames);
			Assert.DoesNotContain("OpponentHandCards", propNames);
			Assert.DoesNotContain("OpponentDeckCards", propNames);
			Assert.DoesNotContain("Game", propNames);
			Assert.DoesNotContain("Controller", propNames);

			Assert.Contains("OpponentHandCount", propNames);
			Assert.Contains("OpponentDeckCount", propNames);
			Assert.Contains("OpponentSecretCount", propNames);
		}

		[Fact]
		public void OpponentHiddenZonePermutationDoesNotChangeScoreOrDecision()
		{
			var game1 = CreateTestGame(42);
			var game2 = CreateTestGame(42);

			// In game2, swap the cards in Player2's deck
			var deck = game2.Player2.DeckZone;
			if (deck.Count >= 2)
			{
				var card0 = deck[0];
				var card1 = deck[1];
				deck.Remove(card0);
				deck.Remove(card1);
				deck.Add(card1);
				deck.Add(card0);
			}

			// In game2, swap the cards in Player2's hand
			var hand = game2.Player2.HandZone;
			if (hand.Count >= 2)
			{
				var h0 = hand[0];
				var h1 = hand[1];
				hand.Remove(h0);
				hand.Remove(h1);
				hand.Add(h1);
				hand.Add(h0);
			}

			// Generate PolicyObservation from perspective of Player1 (active player)
			var obs1 = PolicyObservationFactory.Create(game1, game1.Player1.Id);
			var obs2 = PolicyObservationFactory.Create(game2, game2.Player1.Id);

			// State scores must be strictly equal
			int score1 = VisibleStateScore.Calculate(obs1);
			int score2 = VisibleStateScore.Calculate(obs2);
			Assert.Equal(score1, score2);

			// Search decisions must be strictly equal
			var req1 = new SearchRequest
			{
				Game = game1,
				PlayerId = game1.Player1.Id,
				PolicySeed = 12345,
				Limits = new SearchLimits { MaxNodes = 50, MaxWidth = 8, MaxActionsPerTurn = 3 }
			};

			var req2 = new SearchRequest
			{
				Game = game2,
				PlayerId = game2.Player1.Id,
				PolicySeed = 12345,
				Limits = new SearchLimits { MaxNodes = 50, MaxWidth = 8, MaxActionsPerTurn = 3 }
			};

			var res1 = DeterministicBeamSearch.Search(req1);
			var res2 = DeterministicBeamSearch.Search(req2);

			Assert.Equal(res1.BestActionKey.ToActionId(), res2.BestActionKey.ToActionId());
			Assert.Equal(res1.BestScore, res2.BestScore);
		}
	}
}
