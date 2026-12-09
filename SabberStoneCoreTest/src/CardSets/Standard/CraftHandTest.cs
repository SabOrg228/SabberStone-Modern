// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// craft/hand cards.  These tests deliberately use the public
	/// Options -> Game.Process helpers (CardPlayTestHelper) instead of invoking a CardDef task.
	/// The custom creations are intentionally checked by their generated card ids,
	/// costs and zone transitions; the full native treasure/location pools remain
	/// represented by the metadata and are covered by the card set evidence.
	/// </summary>
	public class CraftHandTest
	{
		private static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST) => FixtureGameBuilder.NewGame(p1, p2);

		private static void Refill(Game game) => game.CurrentPlayer.UsedMana = 0;

		private static Game NewGameWithStartingDeck(CardClass p1, params string[] ids)
		{
			List<Card> deck = ids.Select(Cards.FromId).ToList();
			while (deck.Count < 30)
				deck.Add(Cards.FromId("CS2_168"));
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = p1,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = deck,
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			return game;
		}

		private static Location CraftEliseLocation(Game game, string rootId, string firstId, string secondId)
		{
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "TLC_100");
			CardPlayTestHelper.Pick(game, CardPlayTestHelper.ChoiceCards(game).Select((card, index) => new { card, index })
				.Single(x => x.card.Id == rootId).index);
			Card[] firstOffers = CardPlayTestHelper.ChoiceCards(game);
			CardPlayTestHelper.Pick(game, firstOffers.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == firstId).index);
			Card[] secondOffers = CardPlayTestHelper.ChoiceCards(game);
			CardPlayTestHelper.Pick(game, secondOffers.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == secondId).index);
			Location location = Assert.IsType<Location>(Assert.Single(game.Player1.HandZone));
			// Elise spent this turn's mana; the crafted location keeps its real cost.
			Refill(game);
			CardPlayTestHelper.Play(game, location);
			return Assert.Single(game.Player1.BoardZone.OfType<Location>(),
				candidate => candidate.Card[GameTag.MODULAR_ENTITY_PART_1] == Cards.FromId(firstId).AssetId &&
				             candidate.Card[GameTag.MODULAR_ENTITY_PART_2] == Cards.FromId(secondId).AssetId);
		}

        [Fact]
        public void Mixologist_TwoChoices_CreateOnePlayableCombinedPotion()
        {
            Game g=NewGame();
            CardPlayTestHelper.PlayFromHand(g,"VAC_523");
            Assert.Equal(3,CardPlayTestHelper.ChoiceCards(g).Length);
            string first=CardPlayTestHelper.ChoiceCards(g)[0].Id;
            CardPlayTestHelper.Pick(g,0);
            Assert.Equal(3,CardPlayTestHelper.ChoiceCards(g).Length);
            Assert.DoesNotContain(CardPlayTestHelper.ChoiceCards(g),c=>c.Id==first);
            CardPlayTestHelper.Pick(g,0);
            IPlayable potion=Assert.Single(g.Player1.HandZone);
            Assert.Equal("VAC_523t",potion.Card.Id);
            Assert.Equal(1,potion.Cost);
            Assert.Contains(Cards.FromId(first).Text,potion.Card.Text);
            Assert.True(potion.Card.Implemented);
            Assert.NotNull(potion.Power.PowerTask);

            // A generated potion must travel through the normal play path, not
            // merely exist as a hand entity.  Keep an enemy minion available for
            // the native one-cost damage/polymorph requirements when they are
            // among the two selected ingredients.
            CardPlayTestHelper.Board(g.Player2, "CS2_200");
            ICharacter target = potion.Card.PlayRequirements.ContainsKey(PlayReq.REQ_TARGET_TO_PLAY)
                ? g.Player2.Hero : null;
            CardPlayTestHelper.Play(g, potion, target);
            Assert.DoesNotContain(g.Player1.HandZone, p => p.Id == potion.Id);
        }

		[Fact]
		public void Theotar_OffersBothHandsAndSwapsThePickedCards()
		{
			Game game = NewGame();
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_189");
			CardPlayTestHelper.Hand(game, "CS2_168");
			CardPlayTestHelper.Hand(game, "CS2_201", game.Player2);
			CardPlayTestHelper.Hand(game, "CS2_118", game.Player2);
			CardPlayTestHelper.Hand(game, "CS2_120", game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "REV_238");
			IPlayable ownChoice = game.IdEntityDic[game.CurrentPlayer.Choice.Choices[0]];
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			CardPlayTestHelper.Pick(game, 0);
			IPlayable enemyChoice = game.IdEntityDic[game.CurrentPlayer.Choice.Choices[0]];
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			CardPlayTestHelper.Pick(game, 0);
			Assert.Contains(game.Player1.HandZone, p => p.Id == enemyChoice[GameTag.LINKED_ENTITY]);
			Assert.Contains(game.Player2.HandZone, p => p.Id == ownChoice[GameTag.LINKED_ENTITY]);
		}

		[Fact]
		public void MindrenderIllucia_RestoresTheOriginalHandAtTheEndOfTurn()
		{
			Game game = NewGame();
			IPlayable own = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable enemy = CardPlayTestHelper.Hand(game, "CS2_189", game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "SCH_159");
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_189");
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(game.Player1.HandZone, p => p.Id == own.Id);
            Assert.DoesNotContain(game.Player1.SetasideZone,p=>p.Id==own.Id);
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == enemy.Card.Id);
		}

		[Fact]
		public void SecretPassage_RestoresSavedCardsAtTheNextTurn()
		{
			Game game = NewGame();
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Deck(game.Player1, "CS2_189", "CS2_168", "CS2_120", "CS2_118");
			CardPlayTestHelper.PlayFromHand(game, "SCH_305");
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CS2_182");
			Assert.True(game.Player1.HandZone.Count > 0);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_182");
            Assert.Equal(4,game.Player1.DeckZone.Count+game.Player1.HandZone.Count(p=>p.Card.Id!="CS2_182"));
            Assert.DoesNotContain(game.Player1.SetasideZone,p=>game.Player1.HandZone.Any(h=>h.Id==p.Id));
		}

		[Fact]
		public void Elise_DoesNotCraftWhenTheStartingDeckHasFewerThanTenDifferentCosts()
		{
			Game game = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "TLC_100");
			Assert.Null(game.Player1.Choice);
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id.StartsWith("TLC_100t"));
		}

		[Fact]
		public void Elise_CraftsAndActivatesAConfiguredLocationFromTenStartingCosts()
		{
			Game game = NewGameWithStartingDeck(CardClass.DRUID,
				"GAME_005", "CS2_168", "CS2_172", "CS2_118", "CS2_119", "CS2_151",
				"CS2_200", "CS2_201", "CS2_232", "EX1_561");
			CardPlayTestHelper.PlayFromHand(game, "TLC_100");
			Card[] roots = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, roots.Length);
			int rootIndex = roots.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == "TLC_100t1").index;
			CardPlayTestHelper.Pick(game, rootIndex);

			Card[] firstEffects = CardPlayTestHelper.ChoiceCards(game);
			// Patch 35.0 removed Radiant Crystals (TLC_100t17) from the tier-1
			// offer pool; the metadata token remains addressable for old entities.
			Assert.Equal(6, firstEffects.Length);
			Assert.All(firstEffects, card => Assert.StartsWith("TLC_100t1", card.Id));
			int armorIndex = firstEffects.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == "TLC_100t16").index;
			Card firstEffect = firstEffects[armorIndex];
			CardPlayTestHelper.Pick(game, armorIndex);

			Card[] secondEffects = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(5, secondEffects.Length);
			Assert.DoesNotContain(secondEffects, card => card.Id == firstEffect.Id);
			int raptorIndex = secondEffects.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == "TLC_100t15").index;
			Card secondEffect = secondEffects[raptorIndex];
			CardPlayTestHelper.Pick(game, raptorIndex);

			Location crafted = Assert.IsType<Location>(Assert.Single(game.Player1.HandZone));
			Assert.Equal(CardType.LOCATION, crafted.Card.Type);
			Assert.Equal(1, crafted.Cost);
			Assert.Equal(2, crafted.Durability);
			Assert.Equal(firstEffect.AssetId, crafted.Card[GameTag.MODULAR_ENTITY_PART_1]);
			Assert.Equal(secondEffect.AssetId, crafted.Card[GameTag.MODULAR_ENTITY_PART_2]);

			CardPlayTestHelper.Play(game, crafted);
			Location placed = Assert.Single(game.Player1.BoardZone.OfType<Location>());
			int armorBefore = game.Player1.Hero.Armor;
			int raptorsBefore = game.Player1.BoardZone.Count(p => p.Card.Id == "CS2_172");
			LocationAndEnchantFixture.Activate(game, placed);
			Assert.Equal(armorBefore + 3, game.Player1.Hero.Armor);
			Assert.Equal(raptorsBefore + 1, game.Player1.BoardZone.Count(p => p.Card.Id == "CS2_172"));
		}

		[Theory]
		[InlineData("TLC_100t1", "TLC_100t11", "TLC_100t12")]
		[InlineData("TLC_100t1", "TLC_100t12", "TLC_100t13")]
		[InlineData("TLC_100t1", "TLC_100t13", "TLC_100t14")]
		[InlineData("TLC_100t1", "TLC_100t14", "TLC_100t15")]
		[InlineData("TLC_100t1", "TLC_100t15", "TLC_100t16")]
		[InlineData("TLC_100t1", "TLC_100t16", "TLC_100t11")]
		[InlineData("TLC_100t2", "TLC_100t21", "TLC_100t22")]
		[InlineData("TLC_100t2", "TLC_100t22", "TLC_100t23")]
		[InlineData("TLC_100t2", "TLC_100t23", "TLC_100t24")]
		[InlineData("TLC_100t2", "TLC_100t24", "TLC_100t25")]
		[InlineData("TLC_100t2", "TLC_100t25", "TLC_100t26")]
		[InlineData("TLC_100t2", "TLC_100t26", "TLC_100t27")]
		[InlineData("TLC_100t2", "TLC_100t27", "TLC_100t21")]
		[InlineData("TLC_100t3", "TLC_100t31", "TLC_100t32")]
		[InlineData("TLC_100t3", "TLC_100t32", "TLC_100t33")]
		[InlineData("TLC_100t3", "TLC_100t33", "TLC_100t34")]
		[InlineData("TLC_100t3", "TLC_100t34", "TLC_100t35")]
		[InlineData("TLC_100t3", "TLC_100t35", "TLC_100t36")]
		[InlineData("TLC_100t3", "TLC_100t36", "TLC_100t37")]
		[InlineData("TLC_100t3", "TLC_100t37", "TLC_100t31")]
		public void Elise_OffersAndCombinesEveryNativeEffect(string rootId, string firstId, string secondId)
		{
			Game game = NewGameWithStartingDeck(CardClass.DRUID,
				"GAME_005", "CS2_168", "CS2_172", "CS2_118", "CS2_119", "CS2_151",
				"CS2_200", "CS2_201", "CS2_232", "EX1_561");
			CardPlayTestHelper.PlayFromHand(game, "TLC_100");
			CardPlayTestHelper.Pick(game, CardPlayTestHelper.ChoiceCards(game).Select((card, index) => new { card, index })
				.Single(x => x.card.Id == rootId).index);

			Card[] firstOffers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(rootId == "TLC_100t1" ? 6 : 7, firstOffers.Length);
			CardPlayTestHelper.Pick(game, firstOffers.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == firstId).index);

			Card[] secondOffers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(firstOffers.Length - 1, secondOffers.Length);
			CardPlayTestHelper.Pick(game, secondOffers.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == secondId).index);

			Location crafted = Assert.IsType<Location>(Assert.Single(game.Player1.HandZone));
			Assert.Equal(rootId, crafted.Card.Id);
			Assert.Equal(Cards.FromId(firstId).AssetId, crafted.Card[GameTag.MODULAR_ENTITY_PART_1]);
			Assert.Equal(Cards.FromId(secondId).AssetId, crafted.Card[GameTag.MODULAR_ENTITY_PART_2]);
			Assert.Contains(Cards.FromId(firstId).Text, crafted.Card.Text);
			Assert.Contains(Cards.FromId(secondId).Text, crafted.Card.Text);
			Assert.NotNull(crafted.Card.Power);
		}

		[Fact]
		public void Elise_RadiantUsesTheFriendlyEntityCopyPath()
		{
			Game game = NewGameWithStartingDeck(CardClass.DRUID,
				"GAME_005", "CS2_168", "CS2_172", "CS2_118", "CS2_119", "CS2_151",
				"CS2_200", "CS2_201", "CS2_232", "EX1_561");
			CardPlayTestHelper.PlayFromHand(game, "TLC_100");
			CardPlayTestHelper.Pick(game, CardPlayTestHelper.ChoiceCards(game).Select((card, index) => new { card, index })
				.Single(x => x.card.Id == "TLC_100t2").index);
			Card[] firstOffers = CardPlayTestHelper.ChoiceCards(game);
			CardPlayTestHelper.Pick(game, firstOffers.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == "TLC_100t27").index);
			Card[] secondOffers = CardPlayTestHelper.ChoiceCards(game);
			CardPlayTestHelper.Pick(game, secondOffers.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == "TLC_100t26").index);

			Location crafted = Assert.IsType<Location>(Assert.Single(game.Player1.HandZone));
			CardPlayTestHelper.Play(game, crafted);
			Location placed = Assert.Single(game.Player1.BoardZone.OfType<Location>());
			Minion source = CardPlayTestHelper.Board(game.Player1, "EX1_556");
			LocationAndEnchantFixture.Activate(game, placed, source);

			Minion copy = Assert.Single(game.Player1.BoardZone.OfType<Minion>(),
				minion => minion.Card.Id == "EX1_556" && minion.Id != source.Id);
			Assert.Equal(3, copy.AttackDamage);
			Assert.Equal(3, copy.Health);
			Assert.True(copy.Card.Deathrattle);
		}

		[Fact]
		public void Elise_DynamicTargetModeSurvivesTwoLocationsCloneAndCreationOrder()
		{
			Game game = NewGameWithStartingDeck(CardClass.DRUID,
				"GAME_005", "CS2_168", "CS2_172", "CS2_118", "CS2_119", "CS2_151",
				"CS2_200", "CS2_201", "CS2_232", "EX1_561");
			Minion source = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Location radiant = CraftEliseLocation(game, "TLC_100t2", "TLC_100t27", "TLC_100t26");
			Location armorRaptors = CraftEliseLocation(game, "TLC_100t2", "TLC_100t26", "TLC_100t25");

			Assert.True(radiant.NeedsTarget);
			Assert.False(armorRaptors.NeedsTarget);
			Game clone = game.Clone(resetRandomSeed: false);
			Location cloneRadiant = Assert.Single(clone.Player1.BoardZone.OfType<Location>(),
				location => location.NeedsTarget);
			Location cloneArmorRaptors = Assert.Single(clone.Player1.BoardZone.OfType<Location>(),
				location => !location.NeedsTarget);
			Minion cloneSource = clone.Player1.BoardZone.OfType<Minion>()
				.Single(minion => minion.Id == source.Id);

			// Activate in the opposite order from creation. The non-targeted card
			// must not inherit the radiant card's friendly-minion requirement.
			LocationAndEnchantFixture.Activate(clone, cloneArmorRaptors);
			LocationAndEnchantFixture.Activate(clone, cloneRadiant, cloneSource);

			Game reversed = NewGameWithStartingDeck(CardClass.DRUID,
				"GAME_005", "CS2_168", "CS2_172", "CS2_118", "CS2_119", "CS2_151",
				"CS2_200", "CS2_201", "CS2_232", "EX1_561");
			CardPlayTestHelper.Board(reversed.Player1, "CS2_182");
			Location reversedArmorRaptors = CraftEliseLocation(reversed, "TLC_100t2", "TLC_100t26", "TLC_100t25");
			Location reversedRadiant = CraftEliseLocation(reversed, "TLC_100t2", "TLC_100t27", "TLC_100t26");
			Assert.False(reversedArmorRaptors.NeedsTarget);
			Assert.True(reversedRadiant.NeedsTarget);
		}

		[Theory]
		[InlineData("TLC_100t2", "TLC_100t22", "TLC_100t26", 2)]
		[InlineData("TLC_100t3", "TLC_100t32", "TLC_100t36", 4)]
		public void Elise_NextSpellDamageExpiresAfterTheFirstSpell(string rootId, string spellDamageId,
			string armorId, int expectedSpellDamage)
		{
			Game game = NewGameWithStartingDeck(CardClass.DRUID,
				"GAME_005", "CS2_168", "CS2_172", "CS2_118", "CS2_119", "CS2_151",
				"CS2_200", "CS2_201", "CS2_232", "EX1_561");
			Location location = CraftEliseLocation(game, rootId, spellDamageId, armorId);
			game.Player1.BaseMana = 20;
			game.Player1.UsedMana = 0;
			LocationAndEnchantFixture.Activate(game, location);

			int before = game.Player2.Hero.Health;
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Assert.Equal(before - 6 - expectedSpellDamage, game.Player2.Hero.Health);
			before = game.Player2.Hero.Health;
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Assert.Equal(before - 6, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("TLC_100t2", "TLC_100t23", "TLC_100t26", 4)]
		[InlineData("TLC_100t3", "TLC_100t33", "TLC_100t36", 7)]
		public void Elise_DiscoverAppliesTheNativeCostReduction(string rootId, string discoverId,
			string armorId, int expectedReduction)
		{
			Game game = NewGameWithStartingDeck(CardClass.DRUID,
				"GAME_005", "CS2_168", "CS2_172", "CS2_118", "CS2_119", "CS2_151",
				"CS2_200", "CS2_201", "CS2_232", "EX1_561");
			Location location = CraftEliseLocation(game, rootId, discoverId, armorId);
			LocationAndEnchantFixture.Activate(game, location);
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			int index = offers.Select((card, choiceIndex) => new { card, choiceIndex })
				.OrderByDescending(x => x.card.Cost).First().choiceIndex;
			Card selectedCard = offers[index];
			IPlayable selected = CardPlayTestHelper.Pick(game, index);
			Assert.Equal(Math.Max(0, selectedCard.Cost - expectedReduction), selected.Cost);
		}

		[Theory]
		[InlineData("TLC_100t2", "TLC_100t24", "TLC_100t26", 2)]
		[InlineData("TLC_100t3", "TLC_100t34", "TLC_100t36", 4)]
		public void Elise_TemporaryAttackBuffExpiresAtTheEndOfTheTurn(string rootId, string attackId,
			string armorId, int expectedAttack)
		{
			Game game = NewGameWithStartingDeck(CardClass.DRUID,
				"GAME_005", "CS2_168", "CS2_172", "CS2_118", "CS2_119", "CS2_151",
				"CS2_200", "CS2_201", "CS2_232", "EX1_561");
			Minion minion = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			int heroAttack = game.Player1.Hero.AttackDamage;
			int minionAttack = minion.AttackDamage;
			Location location = CraftEliseLocation(game, rootId, attackId, armorId);
			LocationAndEnchantFixture.Activate(game, location);
			Assert.Equal(heroAttack + expectedAttack, game.Player1.Hero.AttackDamage);
			Assert.Equal(minionAttack + expectedAttack, minion.AttackDamage);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(heroAttack, game.Player1.Hero.AttackDamage);
			Assert.Equal(minionAttack, minion.AttackDamage);
		}

		[Theory]
		[InlineData("TLC_100t2", "TLC_100t21", "TLC_100t26", 3)]
		[InlineData("TLC_100t3", "TLC_100t31", "TLC_100t36", 5)]
		public void Elise_DeathrattleUsesTheNativeTierDamage(string rootId, string deathrattleId,
			string armorId, int expectedDamage)
		{
			Game game = NewGameWithStartingDeck(CardClass.DRUID,
				"GAME_005", "CS2_168", "CS2_172", "CS2_118", "CS2_119", "CS2_151",
				"CS2_200", "CS2_201", "CS2_232", "EX1_561");
			Location location = CraftEliseLocation(game, rootId, deathrattleId, armorId);
			int before = game.Player2.Hero.Health;
			LocationAndEnchantFixture.Activate(game, location);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			LocationAndEnchantFixture.Activate(game, location);
			Assert.Equal(before - expectedDamage, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("TLC_100t1", "TLC_100t16", "TLC_100t15", 3, 1)]
		[InlineData("TLC_100t2", "TLC_100t26", "TLC_100t25", 6, 2)]
		[InlineData("TLC_100t3", "TLC_100t36", "TLC_100t35", 12, 4)]
		public void Elise_UsesTheNativeTierAmounts(string rootId, string armorId, string raptorId,
			int expectedArmor, int expectedRaptors)
		{
			Game game = NewGameWithStartingDeck(CardClass.DRUID,
				"GAME_005", "CS2_168", "CS2_172", "CS2_118", "CS2_119", "CS2_151",
				"CS2_200", "CS2_201", "CS2_232", "EX1_561");
			CardPlayTestHelper.PlayFromHand(game, "TLC_100");
			CardPlayTestHelper.Pick(game, CardPlayTestHelper.ChoiceCards(game).Select((card, index) => new { card, index })
				.Single(x => x.card.Id == rootId).index);
			Card[] firstOffers = CardPlayTestHelper.ChoiceCards(game);
			CardPlayTestHelper.Pick(game, firstOffers.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == armorId).index);
			Card[] secondOffers = CardPlayTestHelper.ChoiceCards(game);
			CardPlayTestHelper.Pick(game, secondOffers.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == raptorId).index);

			Location crafted = Assert.IsType<Location>(Assert.Single(game.Player1.HandZone));
			Refill(game);
			CardPlayTestHelper.Play(game, crafted);
			Location placed = Assert.Single(game.Player1.BoardZone.OfType<Location>());
			int armorBefore = game.Player1.Hero.Armor;
			int raptorsBefore = game.Player1.BoardZone.Count(p => p.Card.Id == "CS2_172");
			LocationAndEnchantFixture.Activate(game, placed);

			Assert.Equal(armorBefore + expectedArmor, game.Player1.Hero.Armor);
			Assert.Equal(raptorsBefore + expectedRaptors,
				game.Player1.BoardZone.Count(p => p.Card.Id == "CS2_172"));
		}

		[Fact]
		public void Zephrys_DoesNotOfferWhenTheDeckHasDuplicates()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "ULD_003");
			Assert.Null(game.Player1.Choice);
		}

	}
}
