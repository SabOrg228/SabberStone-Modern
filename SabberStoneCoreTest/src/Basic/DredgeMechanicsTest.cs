// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	public class DredgeMechanicsTest
	{
		private static Game CreateGame(int baseMana = 10, CardClass heroClass1 = CardClass.WARRIOR, CardClass heroClass2 = CardClass.MAGE)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = heroClass1,
				Player2HeroClass = heroClass2,
				FillDecks = false,
				Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = baseMana;
			game.Player2.BaseMana = baseMana;
			return game;
		}

		private static void PopulateDeck(Controller controller, params string[] cardNames)
		{
			while (controller.DeckZone.Count > 0)
			{
				controller.DeckZone.Remove(controller.DeckZone[0]);
			}
			foreach (string name in cardNames)
			{
				Card card = Cards.FromName(name);
				IPlayable entity = Entity.FromCard(controller, card);
				controller.DeckZone.Add(entity); // Added to end (top)
			}
		}

		private static IPlayable PlayCardFromHand(Game game, string cardId, ICharacter target = null)
		{
			var card = Cards.FromId(cardId);
			Assert.NotNull(card);
			IPlayable entity = Generic.DrawCard(game.CurrentPlayer, card);
			PlayerTask play = game.CurrentPlayer.Options().FirstOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				task.Source != null && task.Source.Id == entity.Id &&
				(target == null || (task.Target != null && task.Target.Id == target.Id)));
			Assert.NotNull(play);
			Assert.True(game.Process(play));
			return entity;
		}

		private static Minion AddMinion(Controller controller, string cardName)
		{
			var minion = (Minion)Entity.FromCard(controller, Cards.FromName(cardName));
			controller.BoardZone.Add(minion);
			return minion;
		}

		[Fact]
		public void Dredge_PresentsBottomThreeCardsInBottomToTopOrder()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			// In DeckZone: index 0 is bottom, last index is top
			// Order: Wisp (bottom, idx 0), Bloodfen Raptor (idx 1), River Crocolisk (idx 2), Boulderfist Ogre (idx 3), War Golem (top, idx 4)
			PopulateDeck(p1, "Wisp", "Bloodfen Raptor", "River Crocolisk", "Boulderfist Ogre", "War Golem");

			var dredgeTask = new DredgeTask();
			dredgeTask.Process(in game, in p1, p1.Hero, null);

			Assert.NotNull(p1.Choice);
			Assert.Equal(ChoiceType.GENERAL, p1.Choice.ChoiceType);
			Assert.Equal(ChoiceAction.DREDGE, p1.Choice.ChoiceAction);
			Assert.Equal(3, p1.Choice.Choices.Count);

			// Choice order should be bottom-most first: Wisp, Bloodfen Raptor, River Crocolisk
			Assert.Equal("Wisp", game.IdEntityDic[p1.Choice.Choices[0]].Card.Name);
			Assert.Equal("Bloodfen Raptor", game.IdEntityDic[p1.Choice.Choices[1]].Card.Name);
			Assert.Equal("River Crocolisk", game.IdEntityDic[p1.Choice.Choices[2]].Card.Name);
		}

		[Fact]
		public void Dredge_PutOnTop_PlacesChosenCardOnTopOfDeckWithoutShufflingOthers()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			// Deck: [0: Wisp, 1: Raptor, 2: Crocolisk, 3: Ogre, 4: Golem]
			PopulateDeck(p1, "Wisp", "Bloodfen Raptor", "River Crocolisk", "Boulderfist Ogre", "War Golem");

			var dredgeTask = new DredgeTask();
			dredgeTask.Process(in game, in p1, p1.Hero, null);

			// Pick Raptor (index 1 from bottom)
			int raptorId = p1.Choice.Choices[1];
			Assert.Equal("Bloodfen Raptor", game.IdEntityDic[raptorId].Card.Name);

			PlayerTask pickTask = ChooseTask.Pick(p1, raptorId);
			Assert.True(game.Process(pickTask));

			// Choice should now be resolved
			Assert.Null(p1.Choice);

			// Raptor should now be on TOP of deck (index 4)
			Assert.Equal(5, p1.DeckZone.Count);
			Assert.Equal("Bloodfen Raptor", p1.DeckZone.TopCard.Card.Name);

			// Remaining cards must retain relative order: [0: Wisp, 1: Crocolisk, 2: Ogre, 3: Golem, 4: Raptor]
			Assert.Equal("Wisp", p1.DeckZone[0].Card.Name);
			Assert.Equal("River Crocolisk", p1.DeckZone[1].Card.Name);
			Assert.Equal("Boulderfist Ogre", p1.DeckZone[2].Card.Name);
			Assert.Equal("War Golem", p1.DeckZone[3].Card.Name);
			Assert.Equal("Bloodfen Raptor", p1.DeckZone[4].Card.Name);
		}

		[Fact]
		public void Dredge_NextDrawYieldsDredgedCard()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			PopulateDeck(p1, "Wisp", "Bloodfen Raptor", "River Crocolisk", "Boulderfist Ogre");

			var dredgeTask = new DredgeTask();
			dredgeTask.Process(in game, in p1, p1.Hero, null);

			// Pick Wisp (bottom-most, index 0)
			int wispId = p1.Choice.Choices[0];
			Assert.True(game.Process(ChooseTask.Pick(p1, wispId)));

			// Draw card: must be Wisp!
			IPlayable drawn = Generic.Draw(p1);
			Assert.NotNull(drawn);
			Assert.Equal("Wisp", drawn.Card.Name);
			Assert.Equal(drawn.Id, wispId);
		}

		[Fact]
		public void Dredge_FewerThanThreeCards_TwoCardsInDeck()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			// Deck with only 2 cards: [0: Wisp, 1: Boulderfist Ogre]
			PopulateDeck(p1, "Wisp", "Boulderfist Ogre");

			var dredgeTask = new DredgeTask();
			dredgeTask.Process(in game, in p1, p1.Hero, null);

			Assert.NotNull(p1.Choice);
			Assert.Equal(2, p1.Choice.Choices.Count);
			Assert.Equal("Wisp", game.IdEntityDic[p1.Choice.Choices[0]].Card.Name);
			Assert.Equal("Boulderfist Ogre", game.IdEntityDic[p1.Choice.Choices[1]].Card.Name);

			// Pick Wisp (was bottom, index 0)
			Assert.True(game.Process(ChooseTask.Pick(p1, p1.Choice.Choices[0])));

			// Wisp is now on top; Ogre is at bottom: [0: Ogre, 1: Wisp]
			Assert.Equal("Wisp", p1.DeckZone.TopCard.Card.Name);
			Assert.Equal("Boulderfist Ogre", p1.DeckZone[0].Card.Name);
		}

		[Fact]
		public void Dredge_FewerThanThreeCards_OneCardInDeck()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			PopulateDeck(p1, "Wisp");

			var dredgeTask = new DredgeTask();
			dredgeTask.Process(in game, in p1, p1.Hero, null);

			Assert.NotNull(p1.Choice);
			Assert.Single(p1.Choice.Choices);
			Assert.Equal("Wisp", game.IdEntityDic[p1.Choice.Choices[0]].Card.Name);

			Assert.True(game.Process(ChooseTask.Pick(p1, p1.Choice.Choices[0])));
			Assert.Equal("Wisp", p1.DeckZone.TopCard.Card.Name);
		}

		[Fact]
		public void Dredge_EmptyDeck_DoesNothing()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;
			while (p1.DeckZone.Count > 0)
			{
				p1.DeckZone.Remove(p1.DeckZone[0]);
			}

			var dredgeTask = new DredgeTask();
			dredgeTask.Process(in game, in p1, p1.Hero, null);

			Assert.Null(p1.Choice);
			Assert.Equal(0, p1.DeckZone.Count);
		}

		[Fact]
		public void Dredge_CloneIsolation()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;
			PopulateDeck(p1, "Wisp", "Bloodfen Raptor", "River Crocolisk", "Boulderfist Ogre");

			var dredgeTask = new DredgeTask();
			dredgeTask.Process(in game, in p1, p1.Hero, null);

			Game clone = game.Clone();
			Assert.NotNull(clone.Player1.Choice);
			Assert.Equal(ChoiceAction.DREDGE, clone.Player1.Choice.ChoiceAction);
			Assert.Equal(3, clone.Player1.Choice.Choices.Count);

			// Pick in clone: Wisp
			int cloneWispId = clone.Player1.Choice.Choices[0];
			Assert.True(clone.Process(ChooseTask.Pick(clone.Player1, cloneWispId)));
			Assert.Equal("Wisp", clone.Player1.DeckZone.TopCard.Card.Name);

			// Original game must be untouched
			Assert.NotNull(game.Player1.Choice);
			Assert.NotEqual("Wisp", game.Player1.DeckZone.TopCard.Card.Name);

			// Pick in original: Crocolisk
			int origCrocId = game.Player1.Choice.Choices[2];
			Assert.True(game.Process(ChooseTask.Pick(game.Player1, origCrocId)));
			Assert.Equal("River Crocolisk", game.Player1.DeckZone.TopCard.Card.Name);
		}

		[Fact]
		public void TSC_909_TuskarrrrTrawler_BattlecryDredge()
		{
			Game game = CreateGame(baseMana: 2);
			Controller p1 = game.Player1;
			PopulateDeck(p1, "Wisp", "Bloodfen Raptor", "River Crocolisk", "Boulderfist Ogre");

			var trawler = (Minion)PlayCardFromHand(game, "TSC_909");
			Assert.Equal(2, trawler.AttackDamage);
			Assert.Equal(3, trawler.Health);

			// Dredge choice should be active
			Assert.NotNull(p1.Choice);
			Assert.Equal(3, p1.Choice.Choices.Count);

			// Pick Raptor (index 1)
			int raptorId = p1.Choice.Choices[1];
			Assert.True(game.Process(ChooseTask.Pick(p1, raptorId)));

			Assert.Equal("Bloodfen Raptor", p1.DeckZone.TopCard.Card.Name);
		}

		[Fact]
		public void TSC_911_ExcavationSpecialist_DredgeAndCostReduction()
		{
			Game game = CreateGame(baseMana: 4);
			Controller p1 = game.Player1;
			PopulateDeck(p1, "Boulderfist Ogre", "River Crocolisk", "War Golem");

			PlayCardFromHand(game, "TSC_911");

			Assert.NotNull(p1.Choice);
			int ogreId = p1.Choice.Choices[0]; // Boulderfist Ogre (base cost 6)
			Assert.Equal("Boulderfist Ogre", game.IdEntityDic[ogreId].Card.Name);

			Assert.True(game.Process(ChooseTask.Pick(p1, ogreId)));

			// Ogre is now on top and costs 5 (reduced by 1)
			IPlayable topCard = p1.DeckZone.TopCard;
			Assert.Equal("Boulderfist Ogre", topCard.Card.Name);
			Assert.Equal(5, topCard.Cost);

			// Draw into hand: cost should still be 5
			IPlayable drawn = Generic.Draw(p1);
			Assert.Equal(5, drawn.Cost);
		}

		[Fact]
		public void TSC_637_ScaldingGeyser_DamageThenDredge()
		{
			Game game = CreateGame(baseMana: 1, heroClass1: CardClass.SHAMAN);
			Controller p1 = game.Player1;
			Minion enemyMinion = AddMinion(game.Player2, "River Crocolisk"); // 2/3
			PopulateDeck(p1, "Wisp", "Boulderfist Ogre");

			PlayCardFromHand(game, "TSC_637", enemyMinion);

			// Minion took 2 damage (3 - 2 = 1 health left)
			Assert.Equal(1, enemyMinion.Health);

			// Dredge choice active
			Assert.NotNull(p1.Choice);
			Assert.Equal(2, p1.Choice.Choices.Count);
			Assert.True(game.Process(ChooseTask.Pick(p1, p1.Choice.Choices[0])));
			Assert.Equal("Wisp", p1.DeckZone.TopCard.Card.Name);
		}

		[Fact]
		public void TSC_916_GoneFishin_DredgeAndComboDraw()
		{
			// Without combo: Dredge only
			Game gameNoCombo = CreateGame(baseMana: 1, heroClass1: CardClass.ROGUE);
			Controller p1NoCombo = gameNoCombo.Player1;
			PopulateDeck(p1NoCombo, "Wisp", "Boulderfist Ogre");
			int handCountBefore = p1NoCombo.HandZone.Count;

			PlayCardFromHand(gameNoCombo, "TSC_916");
			Assert.NotNull(p1NoCombo.Choice);
			Assert.True(gameNoCombo.Process(ChooseTask.Pick(p1NoCombo, p1NoCombo.Choice.Choices[0])));
			Assert.Equal("Wisp", p1NoCombo.DeckZone.TopCard.Card.Name);
			Assert.Equal(handCountBefore, p1NoCombo.HandZone.Count); // No card drawn

			// With combo: Dredge and immediately draw the dredged card into hand
			Game gameCombo = CreateGame(baseMana: 2, heroClass1: CardClass.ROGUE);
			Controller p1Combo = gameCombo.Player1;
			PopulateDeck(p1Combo, "Wisp", "Boulderfist Ogre");

			// Play Wisp first to activate Combo
			PlayCardFromHand(gameCombo, "CS2_231");
			Assert.True(p1Combo.IsComboActive);

			PlayCardFromHand(gameCombo, "TSC_916");
			Assert.NotNull(p1Combo.Choice);
			int wispDredgedId = p1Combo.Choice.Choices[0];
			Assert.True(gameCombo.Process(ChooseTask.Pick(p1Combo, wispDredgedId)));

			// The dredged card (Wisp) must have been drawn into hand!
			Assert.Contains(p1Combo.HandZone, p => p.Id == wispDredgedId);
		}

		[Fact]
		public void TSC_942_Obsidiansmith_DredgeAndBuffMinionOrWeapon()
		{
			// Dredge minion: gets +1/+1
			Game gameMinion = CreateGame(baseMana: 2, heroClass1: CardClass.WARRIOR);
			Controller p1 = gameMinion.Player1;
			PopulateDeck(p1, "Wisp", "Shield Block"); // Wisp is Minion, Shield Block is Spell

			PlayCardFromHand(gameMinion, "TSC_942");
			Assert.NotNull(p1.Choice);
			int wispId = p1.Choice.Choices[0]; // Minion
			Assert.True(gameMinion.Process(ChooseTask.Pick(p1, wispId)));

			IPlayable topMinion = p1.DeckZone.TopCard;
			Assert.Equal("Wisp", topMinion.Card.Name);
			Assert.Equal(2, topMinion[GameTag.ATK]);    // 1 + 1 = 2
			Assert.Equal(2, topMinion[GameTag.HEALTH]); // 1 + 1 = 2

			// Dredge spell: does NOT get buff
			Game gameSpell = CreateGame(baseMana: 2, heroClass1: CardClass.WARRIOR);
			Controller p1Spell = gameSpell.Player1;
			PopulateDeck(p1Spell, "Shield Block", "Wisp");

			PlayCardFromHand(gameSpell, "TSC_942");
			Assert.NotNull(p1Spell.Choice);
			int spellId = p1Spell.Choice.Choices[0]; // Shield Block (spell)
			Assert.True(gameSpell.Process(ChooseTask.Pick(p1Spell, spellId)));

			IPlayable topSpell = p1Spell.DeckZone.TopCard;
			Assert.Equal("Shield Block", topSpell.Card.Name);
			Assert.Equal(0, topSpell[GameTag.ATK]);
		}

		[Fact]
		public void TID_714_IgneousLavagorger_DredgeAndGainArmorEqualToCost()
		{
			Game game = CreateGame(baseMana: 4, heroClass1: CardClass.WARRIOR);
			Controller p1 = game.Player1;
			PopulateDeck(p1, "Boulderfist Ogre", "Wisp"); // Ogre costs 6, Wisp costs 0

			Assert.Equal(0, p1.Hero.Armor);

			var lavagorger = (Minion)PlayCardFromHand(game, "TID_714");
			Assert.True(lavagorger.HasTaunt);
			Assert.Equal(3, lavagorger.AttackDamage);
			Assert.Equal(5, lavagorger.Health);

			Assert.NotNull(p1.Choice);
			int ogreId = p1.Choice.Choices[0]; // 6 mana cost
			Assert.True(game.Process(ChooseTask.Pick(p1, ogreId)));

			// Hero should have gained 6 Armor
			Assert.Equal(6, p1.Hero.Armor);
		}

		[Fact]
		public void NX2_018_RottingNecromancer_DredgeUndeadDealsDamageToEnemyHero()
		{
			// Dredge Undead: deals 5 damage to enemy hero
			Game gameUndead = CreateGame(baseMana: 4, heroClass1: CardClass.PRIEST);
			Controller p1 = gameUndead.Player1;
			Controller p2 = gameUndead.Player2;
			p2.Hero.Health = 30; // Reset health from start-of-game empty-deck fatigue
			// Rotting Necromancer is an Undead card
			PopulateDeck(p1, "Rotting Necromancer", "Boulderfist Ogre");

			PlayCardFromHand(gameUndead, "NX2_018");
			Assert.NotNull(p1.Choice);
			int undeadId = p1.Choice.Choices[0]; // Rotting Necromancer is Undead
			Assert.True(gameUndead.Process(ChooseTask.Pick(p1, undeadId)));

			// Enemy hero takes 5 damage (30 - 5 = 25)
			Assert.Equal(25, p2.Hero.Health);

			// Dredge Non-Undead: deals 0 damage
			Game gameNonUndead = CreateGame(baseMana: 4, heroClass1: CardClass.PRIEST);
			Controller p1No = gameNonUndead.Player1;
			Controller p2No = gameNonUndead.Player2;
			p2No.Hero.Health = 30; // Reset health from start-of-game empty-deck fatigue
			PopulateDeck(p1No, "Boulderfist Ogre", "Rotting Necromancer");

			PlayCardFromHand(gameNonUndead, "NX2_018");
			Assert.NotNull(p1No.Choice);
			int ogreId = p1No.Choice.Choices[0]; // Ogre is not Undead
			Assert.True(gameNonUndead.Process(ChooseTask.Pick(p1No, ogreId)));

			// Enemy hero undamaged
			Assert.Equal(30, p2No.Hero.Health);
		}

		[Fact]
		public void TID_700_DisarmingElemental_DredgeForOpponentAndSetCostToSix()
		{
			Game game = CreateGame(baseMana: 4, heroClass1: CardClass.PRIEST);
			Controller p1 = game.Player1;
			Controller p2 = game.Player2;

			// Opponent deck: [0: Wisp (0 cost), 1: Raptor (2 cost), 2: Ogre (6 cost)]
			PopulateDeck(p2, "Wisp", "Bloodfen Raptor", "Boulderfist Ogre");

			PlayCardFromHand(game, "TID_700");

			// Player 1 (the casting player) chooses from OPPONENT'S deck
			Assert.NotNull(p1.Choice);
			Assert.Equal(3, p1.Choice.Choices.Count);
			Assert.Equal(p2.Id, game.IdEntityDic[p1.Choice.Choices[0]].Controller.Id);

			// Pick Wisp (was 0 cost)
			int wispId = p1.Choice.Choices[0];
			Assert.True(game.Process(ChooseTask.Pick(p1, wispId)));

			// Opponent's top card is now Wisp, and its cost is set to 6!
			IPlayable topCard = p2.DeckZone.TopCard;
			Assert.Equal("Wisp", topCard.Card.Name);
			Assert.Equal(6, topCard.Cost);
		}
	}
}
