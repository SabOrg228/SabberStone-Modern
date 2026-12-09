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
	public class ZilliaxTest
	{
		private const string Zilliax = "TOY_330";

		private static Game NewGame(params string[] moduleIds)
		{
			var deck = TestUtils.VanillaDeck();
			deck[0] = Cards.FromId(Zilliax);
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.WARRIOR,
				Player2HeroClass = CardClass.MAGE,
				Player1Deck = deck,
				Player2Deck = TestUtils.VanillaDeck(),
				Player1DeckRuleChoices = new Dictionary<string, List<Card>>
				{
					[Zilliax] = moduleIds.Select(Cards.FromId).ToList()
				},
				FillDecks = false,
				Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = game.Player2.BaseMana = 10;
			return game;
		}

		private static Minion InHand(Game game)
		{
			Controller player = game.Player1;
			var card = player.HandZone.FirstOrDefault(playable => playable.Card.Id == Zilliax);
			if (card == null)
			{
				card = player.DeckZone.Single(playable => playable.Card.Id == Zilliax);
				player.HandZone.Add(player.DeckZone.Remove(card));
			}
			return Assert.IsType<Minion>(card);
		}

		[Fact]
		public void CombinesTheChosenStatsAndKeywordsBeforeTheOpeningHand()
		{
			var game = NewGame("TOY_330t96", "TOY_330t99");
			var zilliax = InHand(game);
			Assert.Equal(9, zilliax.Cost);
			Assert.Equal(5, zilliax.AttackDamage);
			Assert.Equal(7, zilliax.Health);
			Assert.Equal(104948, zilliax.Card[GameTag.MODULAR_ENTITY_PART_1]);
			Assert.Equal(104951, zilliax.Card[GameTag.MODULAR_ENTITY_PART_2]);
			Assert.True(zilliax.IsRace(Race.MECHANICAL));

			CardPlayTestHelper.Play(game, zilliax);

			Assert.Same(zilliax, Assert.Single(game.Player1.BoardZone));
			Assert.Equal(1, game.Player1.RemainingMana);
			Assert.True(zilliax.HasTaunt);
			Assert.True(zilliax.HasDivineShield);
			Assert.True(zilliax.IsRush);
			Assert.True(zilliax.HasLifeSteal);
			Assert.True(zilliax.Poisonous);
			Assert.True(zilliax.CantBeTargetedBySpells);
			Assert.DoesNotContain(Cards.FormatTypeCards(FormatType.FT_WILD), card => card.Id == Zilliax);
		}

		[Fact]
		public void PylonAndTickingBothWorkInTheirOwnZones()
		{
			var game = NewGame("TOY_330t95", "TOY_330t98");
			var zilliax = InHand(game);
			Assert.Equal(7, zilliax.Cost);
			var other = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.Equal(6, zilliax.Cost);

			CardPlayTestHelper.Play(game, zilliax);

			Assert.Equal(4, game.Player1.RemainingMana);
			Assert.Equal(3, zilliax.AttackDamage);
			Assert.Equal(5, zilliax.Health);
			Assert.Equal(2, other.AttackDamage);
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", zilliax);
			Assert.Equal(1, other.AttackDamage);
		}

		[Fact]
		public void PowerAndHaywireResolveOnDifferentTurnsInAClone()
		{
			var game = NewGame("TOY_330t94", "TOY_330t93");
			var zilliax = InHand(game);
			Assert.Equal(4, zilliax.Cost);
			CardPlayTestHelper.Play(game, zilliax);
			Assert.Equal(5, zilliax.AttackDamage);
			Assert.Equal(7, zilliax.Health);
			var clone = game.Clone(resetRandomSeed: false);

			CardPlayTestHelper.EndTurn(clone);
			Assert.Equal(27, clone.Player1.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
			CardPlayTestHelper.EndTurn(clone);

			Assert.Equal(10, Assert.Single(clone.Player1.BoardZone).AttackDamage);
			Assert.Equal(5, zilliax.AttackDamage);
		}

		[Fact]
		public void TwinAndRecursiveKeepTheConfiguredCardWhenCopiedAndShuffled()
		{
			var game = NewGame("TOY_330t97", "TOY_330t92");
			var zilliax = InHand(game);
			Assert.Equal(5, zilliax.Cost);
			CardPlayTestHelper.Play(game, zilliax);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, minion =>
			{
				Assert.Equal(Zilliax, minion.Card.Id);
				Assert.Equal(4, minion.AttackDamage);
				Assert.Equal(4, minion.Health);
			});
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "CS2_029", zilliax);

			Assert.Contains(zilliax, game.Player1.GraveyardZone);
			var shuffled = Assert.Single(game.Player1.DeckZone, playable => playable.Card.Id == Zilliax);
			Assert.Equal(5, shuffled.Cost);
			Assert.Equal(104949, shuffled.Card[GameTag.MODULAR_ENTITY_PART_1]);
			Assert.Equal(104944, shuffled.Card[GameTag.MODULAR_ENTITY_PART_2]);
		}

		[Fact]
		public void DeckRequiresTwoDifferentFunctionalModules()
		{
			Assert.Throws<ArgumentException>(() => NewGame());
			Assert.Throws<ArgumentException>(() => NewGame("TOY_330t97", "TOY_330t97"));
			Assert.Throws<ArgumentException>(() => NewGame("TOY_330t97", "CS2_231"));
		}

		[Fact]
		public void UnconfiguredTemplateOffersNoPlayOption()
		{
			var game = NewGame("TOY_330t97", "TOY_330t92");
			var template = CardPlayTestHelper.Hand(game, Zilliax);
			Assert.Null(CardPlayTestHelper.PlayOption(game, template));
		}
	}
}
