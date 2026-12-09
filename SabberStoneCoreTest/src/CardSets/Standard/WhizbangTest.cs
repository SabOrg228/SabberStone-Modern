// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class WhizbangTest
	{
		private const string Whizbang = "TOY_700";
		private const string Yeti = "CS2_182";
		private static readonly Dictionary<int, (CardClass HeroClass, int DeckSize)> Recipes =
			new Dictionary<int, (CardClass, int)>
			{
				[106243] = (CardClass.PRIEST, 30),
				[106244] = (CardClass.DEATHKNIGHT, 30),
				[106245] = (CardClass.ROGUE, 30),
				[106246] = (CardClass.WARLOCK, 20),
				[106248] = (CardClass.MAGE, 30),
				[106249] = (CardClass.DRUID, 30),
				[106250] = (CardClass.SHAMAN, 40),
				[106251] = (CardClass.DEMONHUNTER, 30),
				[106252] = (CardClass.PALADIN, 30),
				[106253] = (CardClass.HUNTER, 30),
				[108932] = (CardClass.WARRIOR, 30)
			};

		private static List<Card> Deck(params (string id, int count)[] parts) =>
			parts.SelectMany(p => Enumerable.Repeat(Cards.FromId(p.id), p.count)).ToList();

		private static Game NewGame(int seed = 114700)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = seed,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.PRIEST,
				Player2HeroClass = CardClass.MAGE,
				Player1Deck = Deck((Whizbang, 1), (Yeti, 29)),
				Player2Deck = Deck((Yeti, 30)),
				Shuffle = false,
				SkipMulligan = true,
				Logging = false
			});
			game.StartGame();
			return game;
		}

		[Fact]
		public void Whizbang_ReplacesTheDeckBeforeTheOpeningHand()
		{
			Game game = NewGame();
			Controller player = game.Player1;

			Assert.DoesNotContain(player.DeckCards, card => card.Id == Whizbang);
			Assert.DoesNotContain(player.DeckZone.Concat(player.HandZone), card => card.Card.Id == Whizbang);
			Assert.True(Recipes.ContainsKey(player[GameTag.WHIZBANG_DECK_ID]));
			(CardClass HeroClass, int DeckSize) recipe = Recipes[player[GameTag.WHIZBANG_DECK_ID]];
			Assert.Equal(recipe.HeroClass, player.HeroClass);
			int cardsInDeckAndHand = player.DeckZone.Count + player.HandZone.Count(card => card.Card.Id != "GAME_005");
			Assert.Equal(recipe.DeckSize, cardsInDeckAndHand);
			if (recipe.HeroClass == CardClass.SHAMAN)
				Assert.Equal(40, player.Hero.Health);
		}

		[Fact]
		public void Whizbang_ExposesAllElevenRecipesThroughTheStartOfGamePath()
		{
			var seen = new HashSet<int>();
			for (int seed = 114700; seed < 115300 && seen.Count < Recipes.Count; seed++)
			{
				Game game = NewGame(seed);
				int deckId = game.Player1[GameTag.WHIZBANG_DECK_ID];
				Assert.True(Recipes.TryGetValue(deckId, out (CardClass HeroClass, int DeckSize) recipe));
				Assert.Equal(recipe.HeroClass, game.Player1.HeroClass);
				Assert.All(game.Player1.DeckCards, card => Assert.True(card.Implemented, card.Id));
				int cardsInDeckAndHand = game.Player1.DeckZone.Count +
					game.Player1.HandZone.Count(card => card.Card.Id != "GAME_005");
				Assert.Equal(recipe.DeckSize, cardsInDeckAndHand);
				if (recipe.HeroClass == CardClass.SHAMAN)
					Assert.Equal(40, game.Player1.Hero.Health);
				seen.Add(deckId);
			}

			Assert.Equal(Recipes.Keys.OrderBy(id => id), seen.OrderBy(id => id));
		}

		[Fact]
		public void DeckWithoutWhizbangIsUnchanged()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 114701,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.PRIEST,
				Player2HeroClass = CardClass.MAGE,
				Player1Deck = Deck((Yeti, 30)),
				Player2Deck = Deck((Yeti, 30)),
				Shuffle = false,
				SkipMulligan = true,
				Logging = false
			});
			game.StartGame();

			Assert.Equal(0, game.Player1[GameTag.WHIZBANG_DECK_ID]);
			// SkipMulligan still draws the normal four-card opening hand, leaving
			// 26 cards in the 30-card deck.
			Assert.Equal(26, game.Player1.DeckZone.Count);
			Assert.All(game.Player1.DeckZone, card => Assert.Equal(Yeti, card.Card.Id));
		}

		[Fact]
		public void Whizbang_IsExpandedBeforeAzalinaCopiesTheEnemyDeck()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 114702,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.PRIEST,
				Player2HeroClass = CardClass.MAGE,
				Player1Deck = Deck((Whizbang, 1), (Yeti, 29)),
				Player2Deck = Deck((DeckRules.Azalina, 1), (Yeti, 29)),
				Shuffle = false,
				SkipMulligan = true,
				Logging = false
			});
			game.StartGame();

			Controller source = game.Player1;
			Controller azalinaPlayer = game.Player2;
			int azalina = azalinaPlayer.DeckZone.Concat(azalinaPlayer.HandZone)
				.First(card => card.Card.Id == DeckRules.Azalina).Id;
			List<IPlayable> copies = azalinaPlayer.DeckZone.Concat(azalinaPlayer.HandZone)
				.Where(card => card[GameTag.DISPLAYED_CREATOR] == azalina).ToList();
			HashSet<string> experimentalCards = source.DeckZone.Concat(source.HandZone)
				.Select(card => card.Card.Id).ToHashSet();

			Assert.Equal(20, copies.Count);
			Assert.All(copies, card => Assert.Contains(card.Card.Id, experimentalCards));
			Assert.DoesNotContain(copies, card => card.Card.Id == Whizbang);
			Assert.DoesNotContain(copies, card => card.Card.Id == Yeti);
		}

		[Fact]
		public void MorphingCard_TransformsOnTwoTurnsAndKeepsItsHandTrigger()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST, seed: 114703);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Hand(game, "TOY_700t13");

			CardPlayTestHelper.PassRound(game);
			IPlayable first = Assert.Single(game.Player1.HandZone);
			Assert.NotEqual("TOY_700t13", first.Card.Id);
			string firstId = first.Card.Id;
			Assert.Equal(System.Math.Max(0, first.Card.Cost - 1), first.Cost);
			Assert.Contains(first.AppliedEnchantments ?? new List<SabberStoneCore.Model.Entities.Enchantment>(),
				enchantment => enchantment.Card.Id == "TOY_700t13e");

			CardPlayTestHelper.PassRound(game);
			IPlayable second = Assert.Single(game.Player1.HandZone);
			Assert.NotEqual(firstId, second.Card.Id);
			Assert.Equal(System.Math.Max(0, second.Card.Cost - 1), second.Cost);
			Assert.Single(second.AppliedEnchantments ?? new List<SabberStoneCore.Model.Entities.Enchantment>(),
				enchantment => enchantment.Card.Id == "TOY_700t13e");
		}

		[Fact]
		public void Wish_OffersThreeCardsThroughTheChoiceProcess()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST, seed: 114704);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.PlayFromHand(game, "TOY_700t9t2");

			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			CardPlayTestHelper.Pick(game);
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void Clownfish_StacksTwoIndependentDiscountsAndSurvivesTheTurn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN, CardClass.PRIEST, seed: 114705);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.PlayFromHand(game, "TID_004");
			CardPlayTestHelper.PlayFromHand(game, "TID_004");
			CardPlayTestHelper.PassRound(game);

			IPlayable first = CardPlayTestHelper.Hand(game, "EX1_507");
			IPlayable second = CardPlayTestHelper.Hand(game, "EX1_507");
			game.AuraUpdate();
			Assert.Equal(0, first.Cost);
			Assert.Equal(0, second.Cost);
			CardPlayTestHelper.Play(game, first);
			game.AuraUpdate();
			Assert.Equal(1, second.Cost);
			CardPlayTestHelper.Play(game, second);

			IPlayable third = CardPlayTestHelper.Hand(game, "EX1_507");
			game.AuraUpdate();
			Assert.Equal(3, third.Cost);
			CardPlayTestHelper.PlayFromHand(game, "TID_004");
			game.AuraUpdate();
			Assert.Equal(1, third.Cost);
			CardPlayTestHelper.Play(game, third);
			IPlayable fourth = CardPlayTestHelper.Hand(game, "EX1_507");
			game.AuraUpdate();
			Assert.Equal(1, fourth.Cost);
			CardPlayTestHelper.Play(game, fourth);
			IPlayable last = CardPlayTestHelper.Hand(game, "EX1_507");
			game.AuraUpdate();
			Assert.Equal(3, last.Cost);
		}

		[Fact]
		public void Neeru_OpensPortalOnlyWithAnEmptyDeckAndFillsTheAvailableSlots()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, CardClass.PRIEST, seed: 114706);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.PlayFromHand(game, "BAR_919");

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "BAR_919t"));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(5, CardPlayTestHelper.Count(game.Player1.BoardZone, "BAR_914t3"));
			Assert.Equal(7, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void AmazingReno_ReplacesHeroAndInstallsItsPassivePower()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST, seed: 114708);
			CardPlayTestHelper.Board(game.Player1, Yeti);
			CardPlayTestHelper.Board(game.Player2, Yeti);
			game.Player1.Hero.Damage = 7;
			game.Player1.Hero.Armor = 3;
			CardPlayTestHelper.PlayFromHand(game, "YOD_009");

			Assert.Equal("YOD_009", game.Player1.Hero.Card.Id);
			Assert.Equal("YOD_009h", game.Player1.Hero.HeroPower.Card.Id);
			Assert.Empty(game.Player1.BoardZone);
			Assert.Empty(game.Player2.BoardZone);
			Assert.NotNull(game.Player1.Hero.HeroPower.Power?.Trigger);
			Assert.True(game.Player1.Hero.HeroPower.IsPassiveHeroPower);
			Assert.Empty(CardPlayTestHelper.HeroPowerOptions(game));
			Assert.Equal((23, 8), (game.Player1.Hero.Health, game.Player1.Hero.Armor));
			int spells = 0;
			game.TriggerManager.SpellCastResolvedTrigger += card =>
			{
				if (card.Controller == game.Player1) spells++;
			};
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(1, spells);
		}

		[Fact]
		public void UmpiresGrasp_BurnsTheDemonWhenTheHandIsFull()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST, seed: 114708);
			CardPlayTestHelper.Deck(game.Player1, "EX1_313");
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(game, Yeti);

			Weapon weapon = (Weapon)CardPlayTestHelper.PlayFromHand(game, "TOY_641");
			CardPlayTestHelper.Hand(game, Yeti);
			Assert.Equal(10, game.Player1.HandZone.Count);
			weapon.Durability = 1;
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == "EX1_313");
			Assert.Contains(game.Player1.GraveyardZone, card => card.Card.Id == "EX1_313");
		}
	}
}
