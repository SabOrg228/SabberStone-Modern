// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using SabberStoneBasicAI.Search;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCoreTest.Basic
{
	public class TradeableMechanicsTest
	{
		private const GameTag TradeableTag = (GameTag)1720;

		private static PlayerTask FindTradeTask(Controller player, string cardId = null)
		{
			return player.Options().FirstOrDefault(o =>
				o.PlayerTaskType.ToString() == "TRADE" &&
				(cardId == null || o.Source?.Card?.Id == cardId));
		}

		private static Game CreateTestGame(int seed = 42)
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.ROGUE,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = true,
				FillDecksPredictably = true,
				RandomSeed = seed
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			return game;
		}

		[Fact]
		public void EX1_002_Tradeable_CanTradeAndPreservesBattlecryPlay()
		{
			var card = Cards.FromId("EX1_002");
			Assert.NotNull(card);
			Assert.True(card.Tags.ContainsKey(TradeableTag) && card.Tags[TradeableTag] == 1,
				"EX1_002 must have TRADEABLE tag");

			var game = CreateTestGame();

			// 1. Trade verification
			var tradeCard = Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);
			int initialDeckCount = game.CurrentPlayer.DeckZone.Count;
			int initialHandCount = game.CurrentPlayer.HandZone.Count;
			int initialMana = game.CurrentPlayer.RemainingMana;

			var tradeTask = FindTradeTask(game.CurrentPlayer, "EX1_002");
			Assert.NotNull(tradeTask);
			game.Process(tradeTask);

			Assert.Equal(initialMana - 1, game.CurrentPlayer.RemainingMana);
			Assert.Equal(initialHandCount, game.CurrentPlayer.HandZone.Count);
			Assert.Equal(initialDeckCount, game.CurrentPlayer.DeckZone.Count);
			Assert.DoesNotContain(tradeCard, game.CurrentPlayer.HandZone);
			Assert.Contains(tradeCard, game.CurrentPlayer.DeckZone);

			// 2. Battlecry play preservation: The Black Knight destroys an enemy minion with Taunt
			game.CurrentPlayer.BaseMana = 10;
			// Player2 cannot play a card on Player1's turn: the minion is put on its board directly. Before
			// 2026-11-05 it stayed in hand and the battlecry destroyed it there (rnilva d9ad4081).
			var tauntMinion = (ICharacter)Entity.FromCard(game.Player2, Cards.FromName("Sen'jin Shieldmasta"),
				zone: game.Player2.BoardZone);

			IPlayable blackKnight = Generic.DrawCard(game.CurrentPlayer, card);
			game.Process(PlayCardTask.MinionTarget(game.CurrentPlayer, blackKnight, tauntMinion));

			Assert.True(tauntMinion.IsDead, "The Black Knight must destroy the enemy minion with Taunt");
		}

		[Fact]
		public void EX1_005_Tradeable_CanTradeAndPreservesBattlecryPlay()
		{
			var card = Cards.FromId("EX1_005");
			Assert.NotNull(card);
			Assert.True(card.Tags.ContainsKey(TradeableTag) && card.Tags[TradeableTag] == 1,
				"EX1_005 must have TRADEABLE tag");

			var game = CreateTestGame();

			// 1. Trade verification
			// Clear the starting hand first. Deck fill draws from the whole card
			// table, so registering new cards can pull a second EX1_005 into hand;
			// FindTradeTask then picks the wrong entity and the assertions below
			// check a card that was never traded. The fixture owns exactly one
			// EX1_005 once the hand is emptied.
			game.CurrentPlayer.HandZone.GetAll().ToList()
				.ForEach(p => game.CurrentPlayer.HandZone.Remove(p));
			var tradeCard = Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);
			Assert.Single(game.CurrentPlayer.HandZone.GetAll(), p => p.Card.Id == "EX1_005");
			int initialDeckCount = game.CurrentPlayer.DeckZone.Count;
			int initialHandCount = game.CurrentPlayer.HandZone.Count;
			int initialMana = game.CurrentPlayer.RemainingMana;

			var tradeTask = FindTradeTask(game.CurrentPlayer, "EX1_005");
			Assert.NotNull(tradeTask);
			game.Process(tradeTask);

			Assert.Equal(initialMana - 1, game.CurrentPlayer.RemainingMana);
			Assert.Equal(initialHandCount, game.CurrentPlayer.HandZone.Count);
			Assert.Equal(initialDeckCount, game.CurrentPlayer.DeckZone.Count);
			Assert.DoesNotContain(tradeCard, game.CurrentPlayer.HandZone);
			Assert.Contains(tradeCard, game.CurrentPlayer.DeckZone);

			// 2. Battlecry play preservation: Big Game Hunter destroys a minion with 7+ Attack
			game.CurrentPlayer.BaseMana = 10;
			// Put on Player2's board directly; see EX1_002 above.
			var bigMinion = (ICharacter)Entity.FromCard(game.Player2, Cards.FromName("War Golem"),
				zone: game.Player2.BoardZone);

			IPlayable bgh = Generic.DrawCard(game.CurrentPlayer, card);
			game.Process(PlayCardTask.MinionTarget(game.CurrentPlayer, bgh, bigMinion));

			Assert.True(bigMinion.IsDead, "Big Game Hunter must destroy the minion with 7 or more Attack");
		}

		[Fact]
		public void Trade_AvailableInOptions_OnlyWhenTradeable_AndManaAndDeckPresent()
		{
			var game = CreateTestGame();
			var tradeableCardDef = Cards.FromId("EX1_002");
			var nonTradeableCardDef = Cards.FromId("CS2_172"); // Bloodfen Raptor

			// Add non-tradeable card to hand
			Entity.FromCard(game.CurrentPlayer, nonTradeableCardDef, zone: game.CurrentPlayer.HandZone);
			Assert.Null(FindTradeTask(game.CurrentPlayer, "CS2_172"));

			// Add tradeable card to hand with 0 mana
			game.CurrentPlayer.BaseMana = 0;
			var tradeableCard = Entity.FromCard(game.CurrentPlayer, tradeableCardDef, zone: game.CurrentPlayer.HandZone);
			Assert.Null(FindTradeTask(game.CurrentPlayer, "EX1_002"));

			// With 1 mana and non-empty deck: trade task must be present
			game.CurrentPlayer.BaseMana = 1;
			Assert.NotNull(FindTradeTask(game.CurrentPlayer, "EX1_002"));
		}

		[Fact]
		public void Trade_DeductsExactTradeCost_NotCardCost()
		{
			var game = CreateTestGame();
			var card = Cards.FromId("EX1_002"); // Cost 6
			Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);

			game.CurrentPlayer.BaseMana = 3;
			var tradeTask = FindTradeTask(game.CurrentPlayer, "EX1_002");
			Assert.NotNull(tradeTask);

			game.Process(tradeTask);
			Assert.Equal(2, game.CurrentPlayer.RemainingMana);
		}

		[Fact]
		public void Trade_ShufflesIntoDeck_AndDrawsReplacement()
		{
			var game = CreateTestGame();
			var card = Cards.FromId("EX1_002");
			var tradeCard = Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);

			var topDeckCard = game.CurrentPlayer.DeckZone.Last();
			int initialHandCount = game.CurrentPlayer.HandZone.Count;
			int initialDeckCount = game.CurrentPlayer.DeckZone.Count;

			var tradeTask = FindTradeTask(game.CurrentPlayer, "EX1_002");
			Assert.NotNull(tradeTask);

			game.Process(tradeTask);

			// Replacement card drawn from top of deck
			Assert.Contains(topDeckCard, game.CurrentPlayer.HandZone);
			Assert.DoesNotContain(topDeckCard, game.CurrentPlayer.DeckZone);

			// Traded card inserted into deck
			Assert.Contains(tradeCard, game.CurrentPlayer.DeckZone);
			Assert.DoesNotContain(tradeCard, game.CurrentPlayer.HandZone);

			// Counts invariant
			Assert.Equal(initialHandCount, game.CurrentPlayer.HandZone.Count);
			Assert.Equal(initialDeckCount, game.CurrentPlayer.DeckZone.Count);
		}

		[Fact]
		public void Trade_FullHand_DoesNotBurnDrawnCard()
		{
			var game = CreateTestGame();
			var card = Cards.FromId("EX1_002");

			// Fill hand to 10 cards
			while (game.CurrentPlayer.HandZone.Count < 9)
			{
				Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_172"), zone: game.CurrentPlayer.HandZone);
			}
			var tradeCard = Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);
			Assert.Equal(10, game.CurrentPlayer.HandZone.Count);

			int initialGraveyardCount = game.CurrentPlayer.GraveyardZone.Count;
			var topDeckCard = game.CurrentPlayer.DeckZone.Last();

			var tradeTask = FindTradeTask(game.CurrentPlayer, "EX1_002");
			Assert.NotNull(tradeTask);

			game.Process(tradeTask);

			// Hand is still exactly 10 cards, topDeckCard is safely in hand (not burned)
			Assert.Equal(10, game.CurrentPlayer.HandZone.Count);
			Assert.Contains(topDeckCard, game.CurrentPlayer.HandZone);
			Assert.Equal(initialGraveyardCount, game.CurrentPlayer.GraveyardZone.Count);
		}

		[Fact]
		public void Trade_EmptyDeck_CannotTrade()
		{
			var game = CreateTestGame();
			var card = Cards.FromId("EX1_002");
			Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);

			// Empty player's deck
			while (game.CurrentPlayer.DeckZone.Count > 0)
			{
				game.CurrentPlayer.DeckZone.Remove(0);
			}
			Assert.Empty(game.CurrentPlayer.DeckZone);

			// First verify tag exists so this test fails in RED
			Assert.True(card.Tags.ContainsKey(TradeableTag) && card.Tags[TradeableTag] == 1,
				"EX1_002 must have TRADEABLE tag");

			// Even with mana, cannot trade when deck is empty
			var tradeTask = FindTradeTask(game.CurrentPlayer, "EX1_002");
			Assert.Null(tradeTask);
		}

		[Fact]
		public void Trade_OffTurn_CannotTrade()
		{
			var game = CreateTestGame();
			var card = Cards.FromId("EX1_002");
			Entity.FromCard(game.Player1, card, zone: game.Player1.HandZone);

			// Verify tag exists so this test fails in RED
			Assert.True(card.Tags.ContainsKey(TradeableTag) && card.Tags[TradeableTag] == 1,
				"EX1_002 must have TRADEABLE tag");

			// Pass turn to Player 2
			game.Process(EndTurnTask.Any(game.Player1));
			Assert.Equal(2, game.CurrentPlayer.PlayerId);

			// Player 1 cannot trade during Player 2's turn
			var tradeTask = FindTradeTask(game.Player1, "EX1_002");
			Assert.Null(tradeTask);
		}

		[Fact]
		public void Trade_RNG_IsDeterministicAndReproducible()
		{
			var card = Cards.FromId("EX1_002");
			Assert.True(card.Tags.ContainsKey(TradeableTag) && card.Tags[TradeableTag] == 1,
				"EX1_002 must have TRADEABLE tag");

			var game1 = CreateTestGame(seed: 12345);
			var game2 = CreateTestGame(seed: 12345);

			Entity.FromCard(game1.CurrentPlayer, card, zone: game1.CurrentPlayer.HandZone);
			Entity.FromCard(game2.CurrentPlayer, card, zone: game2.CurrentPlayer.HandZone);

			var task1 = FindTradeTask(game1.CurrentPlayer, "EX1_002");
			var task2 = FindTradeTask(game2.CurrentPlayer, "EX1_002");
			Assert.NotNull(task1);
			Assert.NotNull(task2);

			game1.Process(task1);
			game2.Process(task2);

			// Verify identical deck card order
			var deck1Ids = game1.CurrentPlayer.DeckZone.Select(c => c.Card.Id).ToList();
			var deck2Ids = game2.CurrentPlayer.DeckZone.Select(c => c.Card.Id).ToList();
			Assert.Equal(deck1Ids, deck2Ids);
		}

		[Fact]
		public void Trade_Clone_PreservesStateWithoutSharedMutableState()
		{
			var card = Cards.FromId("EX1_002");
			Assert.True(card.Tags.ContainsKey(TradeableTag) && card.Tags[TradeableTag] == 1,
				"EX1_002 must have TRADEABLE tag");

			var game = CreateTestGame();
			Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);

			var clone = game.Clone();

			var cloneTradeTask = FindTradeTask(clone.CurrentPlayer, "EX1_002");
			Assert.NotNull(cloneTradeTask);
			clone.Process(cloneTradeTask);

			// Original game is unaffected
			Assert.Equal(10, game.CurrentPlayer.RemainingMana);
			Assert.Equal(9, clone.CurrentPlayer.RemainingMana);
			Assert.Contains(game.CurrentPlayer.HandZone, c => c.Card.Id == "EX1_002");
		}

		[Fact]
		public void Trade_ActionKey_SerializationRoundTrip()
		{
			var card = Cards.FromId("EX1_002");
			Assert.True(card.Tags.ContainsKey(TradeableTag) && card.Tags[TradeableTag] == 1,
				"EX1_002 must have TRADEABLE tag");

			var game = CreateTestGame();
			Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);

			var tradeTask = FindTradeTask(game.CurrentPlayer, "EX1_002");
			Assert.NotNull(tradeTask);

			var actionKey = ActionKey.From(tradeTask);
			Assert.NotNull(actionKey);
			string actionId = actionKey.ToActionId();
			Assert.StartsWith("v1|TRADE|", actionId);

			var parsedKey = ActionKey.FromActionId(actionId);
			Assert.NotNull(parsedKey);
			Assert.True(parsedKey.Equals(actionKey));

			var resolvedTask = parsedKey.Resolve(game.CurrentPlayer.Options());
			Assert.NotNull(resolvedTask);
			Assert.Equal(tradeTask.ToString(), resolvedTask.ToString());
			Assert.Equal(actionKey, ActionKey.From(resolvedTask));
		}

		[Fact]
		public void Trade_Spell_CanTradeWithoutCastingSpell_AndPreservesPlaySpell()
		{
			var game = CreateTestGame();
			var spellCard = Cards.FromName("Arcane Intellect");
			spellCard.Tags[TradeableTag] = 1;
			try
			{
				var spell = Entity.FromCard(game.CurrentPlayer, spellCard, zone: game.CurrentPlayer.HandZone);
				var tradeTask = FindTradeTask(game.CurrentPlayer, spellCard.Id);
				Assert.NotNull(tradeTask);

				int initialMana = game.CurrentPlayer.RemainingMana;
				int initialHand = game.CurrentPlayer.HandZone.Count;
				int initialDeck = game.CurrentPlayer.DeckZone.Count;

				game.Process(tradeTask);

				// 1 mana deducted, not spell cost (3)
				Assert.Equal(initialMana - 1, game.CurrentPlayer.RemainingMana);
				// Hand size unchanged: 1 card left hand, 1 card drawn (NOT 2 cards from Arcane Intellect)
				Assert.Equal(initialHand, game.CurrentPlayer.HandZone.Count);
				Assert.Equal(initialDeck, game.CurrentPlayer.DeckZone.Count);
				Assert.Contains(spell, game.CurrentPlayer.DeckZone);
				Assert.DoesNotContain(spell, game.CurrentPlayer.HandZone);

				// When drawn back, it can be played as a regular spell and its effect executes
				game.CurrentPlayer.BaseMana = 10;
				var drawnSpell = Generic.DrawCard(game.CurrentPlayer, spellCard);
				int handBeforeCast = game.CurrentPlayer.HandZone.Count;
				game.Process(PlayCardTask.Any(game.CurrentPlayer, drawnSpell));

				// Arcane Intellect draws 2 cards, so net change is +1 (played 1 card, drew 2)
				Assert.Equal(handBeforeCast + 1, game.CurrentPlayer.HandZone.Count);
			}
			finally
			{
				spellCard.Tags.Remove(TradeableTag);
			}
		}

		[Fact]
		public void Trade_Weapon_CanTradeWithoutEquippingWeapon_AndPreservesPlayWeapon()
		{
			var game = CreateTestGame();
			var weaponCard = Cards.FromName("Fiery War Axe");
			weaponCard.Tags[TradeableTag] = 1;
			try
			{
				var weapon = Entity.FromCard(game.CurrentPlayer, weaponCard, zone: game.CurrentPlayer.HandZone);
				var tradeTask = FindTradeTask(game.CurrentPlayer, weaponCard.Id);
				Assert.NotNull(tradeTask);

				int initialMana = game.CurrentPlayer.RemainingMana;
				int initialHand = game.CurrentPlayer.HandZone.Count;
				int initialDeck = game.CurrentPlayer.DeckZone.Count;

				game.Process(tradeTask);

				// 1 mana deducted, not weapon cost (3)
				Assert.Equal(initialMana - 1, game.CurrentPlayer.RemainingMana);
				Assert.Equal(initialHand, game.CurrentPlayer.HandZone.Count);
				Assert.Equal(initialDeck, game.CurrentPlayer.DeckZone.Count);
				Assert.Contains(weapon, game.CurrentPlayer.DeckZone);
				Assert.DoesNotContain(weapon, game.CurrentPlayer.HandZone);

				// Hero must NOT have weapon equipped
				Assert.Null(game.CurrentPlayer.Hero.Weapon);

				// When drawn back, it can be played and equipped as a regular weapon
				game.CurrentPlayer.BaseMana = 10;
				var drawnWeapon = Generic.DrawCard(game.CurrentPlayer, weaponCard);
				game.Process(PlayCardTask.Any(game.CurrentPlayer, drawnWeapon));

				Assert.NotNull(game.CurrentPlayer.Hero.Weapon);
				Assert.Equal("Fiery War Axe", game.CurrentPlayer.Hero.Weapon.Card.Name);
			}
			finally
			{
				weaponCard.Tags.Remove(TradeableTag);
			}
		}

		[Fact]
		public void Trade_Triggers_OnTradeTrigger_FiresSelfTriggerWhenTraded()
		{
			var game = CreateTestGame();
			game.Player1.Hero.Damage = 10;
			Assert.Equal(20, game.Player1.Hero.Health);

			var card = Cards.FromId("EX1_002");
			var tradeCard = (Playable)Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);

			bool triggerFired = false;
			var selfTrigger = new Trigger(TriggerType.TRADE)
			{
				TriggerSource = TriggerSource.SELF,
				SingleTask = new HealTask(5, EntityType.HERO)
			};
			selfTrigger.Activate(tradeCard, TriggerActivation.HAND);
			game.TriggerManager.TradeTrigger += _ => triggerFired = true;

			var tradeTask = FindTradeTask(game.CurrentPlayer, "EX1_002");
			Assert.NotNull(tradeTask);

			game.Process(tradeTask);

			Assert.True(triggerFired, "Trade trigger must fire when card is traded");
			Assert.Equal(25, game.Player1.Hero.Health);
		}

		[Fact]
		public void Trade_Triggers_OnTradeTrigger_FiresBoardWatcherWhenFriendlyCardTraded()
		{
			var game = CreateTestGame();
			var card = Cards.FromId("EX1_002");
			Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);

			// Board watcher minion (like Auctioneer Jaxon)
			var watcher = (Minion)Entity.FromCard(game.CurrentPlayer, Cards.FromName("Wisp"));
			game.CurrentPlayer.BoardZone.Add(watcher);

			int friendlyTradeCount = 0;
			new Trigger(TriggerType.TRADE)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				SingleTask = new DamageTask(1, EntityType.OP_HERO)
			}.Activate(watcher);

			game.TriggerManager.TradeTrigger += sender =>
			{
				if (sender.Controller == game.CurrentPlayer)
					friendlyTradeCount++;
			};

			int opHeroHealthBefore = game.Player2.Hero.Health;
			var tradeTask = FindTradeTask(game.CurrentPlayer, "EX1_002");
			Assert.NotNull(tradeTask);

			game.Process(tradeTask);

			Assert.Equal(1, friendlyTradeCount);
			Assert.Equal(opHeroHealthBefore - 1, game.Player2.Hero.Health);
		}

		[Fact]
		public void Trade_PreservesEnchantmentsAndModifiedCost()
		{
			var game = CreateTestGame();
			var card = Cards.FromId("EX1_002");
			var tradeCard = (Playable)Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);

			// Modify cost (e.g. hand discount)
			tradeCard.Cost = 2;
			Assert.Equal(2, tradeCard.Cost);

			var tradeTask = FindTradeTask(game.CurrentPlayer, "EX1_002");
			Assert.NotNull(tradeTask);

			game.Process(tradeTask);

			// Traded card in deck still has modified cost
			Assert.Equal(2, tradeCard.Cost);

			// Draw card back to hand
			game.CurrentPlayer.HandZone.Add(game.CurrentPlayer.DeckZone.Draw(tradeCard));
			Assert.Equal(2, tradeCard.Cost);
		}

		[Fact]
		public void Trade_DoesNotTriggerShuffleIntoDeck()
		{
			var game = CreateTestGame();
			var card = Cards.FromId("EX1_002");
			Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);

			bool shuffleTriggerFired = false;
			game.TriggerManager.ShuffleIntoDeckTrigger += _ => shuffleTriggerFired = true;

			var tradeTask = FindTradeTask(game.CurrentPlayer, "EX1_002");
			Assert.NotNull(tradeTask);

			game.Process(tradeTask);

			Assert.False(shuffleTriggerFired, "Trading a card must not raise ShuffleIntoDeckTrigger");
		}

		[Fact]
		public void Trade_DoesNotCountAsPlayCardOrActivateCombo()
		{
			var game = CreateTestGame();
			var card = Cards.FromId("EX1_002");
			Entity.FromCard(game.CurrentPlayer, card, zone: game.CurrentPlayer.HandZone);

			bool playCardTriggerFired = false;
			game.TriggerManager.PlayCardTrigger += _ => playCardTriggerFired = true;

			Assert.False(game.CurrentPlayer.IsComboActive);

			var tradeTask = FindTradeTask(game.CurrentPlayer, "EX1_002");
			Assert.NotNull(tradeTask);

			game.Process(tradeTask);

			Assert.False(playCardTriggerFired, "Trading a card must not raise PlayCardTrigger");
			Assert.False(game.CurrentPlayer.IsComboActive, "Trading a card must not activate Combo");

			// Play a Combo card (e.g. Eviscerate)
			var eviscerateCard = Cards.FromName("Eviscerate");
			var eviscerate = Generic.DrawCard(game.CurrentPlayer, eviscerateCard);
			var target = (Minion)Entity.FromCard(game.Player2, Cards.FromName("War Golem"));
			game.Player2.BoardZone.Add(target);

			int targetHealthBefore = target.Health;
			game.Process(PlayCardTask.SpellTarget(game.CurrentPlayer, eviscerate, target));

			// Eviscerate deals 2 damage without Combo (4 with Combo)
			Assert.Equal(targetHealthBefore - 2, target.Health);
		}
	}
}
