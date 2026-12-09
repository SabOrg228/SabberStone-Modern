// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCoreTest.Basic
{
	public class DeathKnightRunesTest
	{
		[Theory]
		[InlineData("RLK_051", "RLK_015")]
		[InlineData("RLK_083", "RLK_118")]
		public void StartingDeckRejectsIncompatibleRuneRequirementsWithoutMutatingInput(string first, string second)
		{
			var deck = new List<Card> { Cards.FromId(first), Cards.FromId(second) };
			string[] before = deck.Select(card => card.Id).ToArray();
			var config = new GameConfig
			{
				Player1HeroClass = CardClass.DEATHKNIGHT,
				Player1Deck = deck,
				Shuffle = false,
				Logging = false,
				History = false
			};
			Assert.Throws<ArgumentException>(() => new Game(config));
			Assert.Equal(before, deck.Select(card => card.Id));
		}

		[Theory]
		[InlineData("RLK_066", "RLK_015", "RLK_018")]
		[InlineData("RLK_083", "RLK_015", "RLK_015")]
		[InlineData("RLK_051", "CS2_231", "CS2_231")]
		public void StartingDeckAcceptsOneSharedAllocationAndRepeatedRequirements(string first, string second, string third)
		{
			var game = new Game(new GameConfig
			{
				Player1HeroClass = CardClass.DEATHKNIGHT,
				Player1Deck = new List<Card> { Cards.FromId(first), Cards.FromId(second), Cards.FromId(third) },
				Logging = false,
				History = false
			});
			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.Equal(CardClass.DEATHKNIGHT, game.Player1.BaseClass);
		}

		[Fact]
		public void SecondPlayersStartingDeckIsValidatedBeforeEitherInputDeckIsChanged()
		{
			var firstDeck = new List<Card> { Cards.FromId("CS2_231"), Cards.FromId("CS2_120") };
			var secondDeck = new List<Card> { Cards.FromId("RLK_051"), Cards.FromId("RLK_015") };
			var config = new GameConfig
			{
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.DEATHKNIGHT,
				Player1Deck = firstDeck,
				Player2Deck = secondDeck,
				Shuffle = false,
				Logging = false,
				History = false
			};
			ArgumentException error = Assert.Throws<ArgumentException>(() => new Game(config));
			Assert.Equal("Player2Deck", error.ParamName);
			Assert.Equal(new[] { "CS2_231", "CS2_120" }, firstDeck.Select(card => card.Id));
			Assert.Equal(new[] { "RLK_051", "RLK_015" }, secondDeck.Select(card => card.Id));
		}

		[Fact]
		public void NonDeathKnightStartingDeckIsNotRestrictedAndClones()
		{
			var game = new Game(new GameConfig
			{
				Player1HeroClass = CardClass.MAGE,
				Player1Deck = new List<Card> { Cards.FromId("RLK_051"), Cards.FromId("RLK_015") },
				Logging = false,
				History = false
			});
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(2, clone.Player1.DeckZone.Count);
		}

		[Fact]
		public void RuntimeGeneratedCardsArePlayableDespiteIncompatibleStartingRuneRequirements()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			// These generated cards would fail starting-deck validation together.
			DeathKnightTestHelper.Play(game, "RLK_051");
			DeathKnightTestHelper.Play(game, "RLK_015", game.Player2.Hero);
			Assert.Equal(35, game.Player1.Hero.BaseHealth);
			Assert.Equal(3, game.Player2.Hero.Damage);
			Assert.True(game.Player2.Hero.IsFrozen);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(game.Player1.Hero.BaseHealth, clone.Player1.Hero.BaseHealth);
		}

		[Theory]
		[InlineData(1)]
		[InlineData(251952)]
		[InlineData(731)]
		public void SeededFillPreservesAnExistingTripleBloodStartingDeck(int seed)
		{
			var game = new Game(new GameConfig
			{
				Player1HeroClass = CardClass.DEATHKNIGHT,
				Player1Deck = new List<Card> { Cards.FromId("RLK_051") },
				FillDecks = true,
				FillDecksPredictably = true,
				RandomSeed = seed,
				Logging = false,
				History = false
			});
			Assert.Equal(30, game.Player1.DeckZone.Count);
			Assert.All(game.Player1.DeckCards, card =>
			{
				Assert.Equal(0, card[GameTag.COST_FROST]);
				Assert.Equal(0, card[GameTag.COST_UNHOLY]);
			});
		}
	}
}
