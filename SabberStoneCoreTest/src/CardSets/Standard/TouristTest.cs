// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// the Tourists of the Island Vacation set that need no new subsystem (Tourist itself is a
	/// deck-building rule, the cards are minions in play). Every effect goes through Options() -> PLAY_CARD -> Game.Process.
	/// </summary>
	public class TouristTest
	{
		private const string Aranna = "VAC_501";     // 5 mana 5/6, damage your hero takes on your turn goes to a random enemy
		private const string Turbulus = "WORK_013";  // 3 mana 3/3, battlecry: +1/+1 to other Battlecry minions in hand, deck, board
		private const string Gilly = "VAC_413";      // 5 mana 4/6, end of turn: a 2/3 Crocolisk; deathrattle: hand minions +2/+3
		private const string Hamm = "VAC_340";       // 6 mana 3/3 Taunt, end of turn: eat a minion of the enemy deck, +2/+2
		private const string Buttons = "VAC_437";    // 4 mana 4/4, battlecry: draw a spell of each spell school
		private const string Archer = "CS2_189";     // Elven Archer 1/1 Battlecry

		// ---------------- VAC_501 Aranna ----------------

		[Fact]
		public void Aranna_DamageToYourHeroOnYourTurn_GoesToARandomEnemy()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, Aranna);

			LocationAndEnchantFixture.DealToOwnHero(game, 3);

			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Equal(3, game.Player2.Hero.Damage + enemy.Damage);
		}

		[Fact]
		public void Aranna_OnlyTheEnemyHero_TakesIt()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, Aranna);
			LocationAndEnchantFixture.DealToOwnHero(game, 2);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Aranna_TargetsAreRandom_BothTheHeroAndMinionsAreReachable()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);   // 4/5
			FixtureGameBuilder.PlayMinion(game, Aranna);
			LocationAndEnchantFixture.DealToOwnHero(game, 10);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.True(game.Player2.Hero.Damage > 0, "the enemy hero was never chosen");
			Assert.True(enemy.Damage > 0, "the enemy minion was never chosen");
			Assert.Equal(10, game.Player2.Hero.Damage + enemy.Damage);
		}

		[Fact]
		public void Aranna_OnTheOpponentsTurn_DamageStaysOnYourHero()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, Aranna);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, game.Player1.Hero);
			Assert.Equal(1, game.Player1.Hero.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Aranna_Silenced_NoRedirect()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST);
			Minion aranna = FixtureGameBuilder.PlayMinion(game, Aranna);
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", aranna);   // Silence
			LocationAndEnchantFixture.DealToOwnHero(game, 2);
			Assert.Equal(2, game.Player1.Hero.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Aranna_YourMinionsStillTakeTheirDamage()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, Aranna);
			Minion mine = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, mine);
			Assert.Equal(1, mine.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Aranna_Redirect_SurvivesCloning()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, Aranna);
			Game clone = game.Clone();
			LocationAndEnchantFixture.DealToOwnHero(clone, 2);
			Assert.Equal(0, clone.Player1.Hero.Damage);
			Assert.Equal(2, clone.Player2.Hero.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		// ---------------- WORK_013 Turbulus ----------------

		[Fact]
		public void Turbulus_Battlecry_GivesPlusOnePlusOneToOtherBattlecryMinionsInHandDeckAndBoard()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.HUNTER);
			var inHand = (Minion)CardPlayTestHelper.Hand(game, Archer);
			IPlayable yetiInHand = CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, Archer, MinionPlayFixture.Yeti);
			Minion onBoard = CardPlayTestHelper.Board(game.Player1, Archer);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Archer);

			var turbulus = FixtureGameBuilder.PlayMinion(game, Turbulus);

			Assert.Equal(2, inHand.AttackDamage);
			Assert.Equal(2, inHand.Health);
			var inDeck = (Minion)deck[0];
			Assert.Equal(2, inDeck.AttackDamage);
			Assert.Equal(2, inDeck.Health);
			Assert.Equal(2, onBoard.AttackDamage);
			Assert.Equal(2, onBoard.Health);

			var yeti = (Minion)yetiInHand;
			Assert.Equal(4, yeti.AttackDamage);
			var deckYeti = (Minion)deck[1];
			Assert.Equal(4, deckYeti.AttackDamage);
			Assert.Equal(1, enemy.AttackDamage);
			Assert.Equal(3, turbulus.AttackDamage);
			Assert.Equal(3, turbulus.Health);
		}

		[Fact]
		public void Turbulus_OtherTurbulusCopies_AreBattlecryMinionsToo()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.HUNTER);
			var other = (Minion)CardPlayTestHelper.Hand(game, Turbulus);
			FixtureGameBuilder.PlayMinion(game, Turbulus);
			Assert.Equal(4, other.AttackDamage);
			Assert.Equal(4, other.Health);
		}

		[Fact]
		public void Turbulus_TheBuffStaysWhenTheCardIsDrawn()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.HUNTER);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, Archer);
			FixtureGameBuilder.PlayMinion(game, Turbulus);
			CardPlayTestHelper.PassRound(game);
			var drawn = (Minion)deck[0];
			Assert.Same(game.Player1.HandZone, drawn.Zone);
			Assert.Equal(2, drawn.AttackDamage);
			Assert.Equal(2, drawn.Health);
		}

		// ---------------- VAC_413 Ranger Gilly ----------------

		[Fact]
		public void Gilly_EndOfYourTurn_GetsACrocolisk()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, Gilly);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "VAC_413t"));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "VAC_413t"));
			var croc = (Minion)game.Player1.HandZone.Single(p => p.Card.Id == "VAC_413t");
			Assert.Equal(2, croc.AttackDamage);
			Assert.Equal(3, croc.Health);
			CardPlayTestHelper.EndTurn(game);   // the opponent's end of turn adds nothing
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "VAC_413t"));
		}

		[Fact]
		public void Gilly_Deathrattle_GivesAllMinionsInHandPlusTwoPlusThree()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			Minion gilly = FixtureGameBuilder.PlayMinion(game, Gilly);
			var yeti = (Minion)CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			int cost = fireball.Cost;
			FixtureGameBuilder.Kill(game, gilly);
			Assert.Equal(6, yeti.AttackDamage);
			Assert.Equal(8, yeti.Health);
			Assert.Equal(cost, fireball.Cost);
		}

		[Fact]
		public void Gilly_Deathrattle_AlsoBuffsTheCrocolisks()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			Minion gilly = FixtureGameBuilder.PlayMinion(game, Gilly);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			var croc = (Minion)game.Player1.HandZone.Single(p => p.Card.Id == "VAC_413t");
			FixtureGameBuilder.Kill(game, gilly);
			Assert.Equal(4, croc.AttackDamage);
			Assert.Equal(6, croc.Health);
		}

		// ---------------- VAC_340 Hamm ----------------

		[Fact]
		public void Hamm_EndOfYourTurn_EatsAMinionOfTheEnemyDeck_AndGainsPlusTwoPlusTwo()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			List<IPlayable> enemyDeck = CardPlayTestHelper.Deck(game.Player2, MinionPlayFixture.Yeti, "CS2_029", "CS2_029");
			Minion hamm = FixtureGameBuilder.PlayMinion(game, Hamm);
			Assert.True(hamm.HasTaunt);

			CardPlayTestHelper.EndTurn(game);

			Assert.True(enemyDeck[0].Zone is GraveyardZone);
			Assert.Equal(5, hamm.AttackDamage);
			Assert.Equal(5, hamm.Health);
			Assert.Equal(0, game.Player2.DeckZone.Count(p => p is Minion));
		}

		[Fact]
		public void Hamm_NoMinionInTheEnemyDeck_GainsNothing()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_029", "CS2_029");
			Minion hamm = FixtureGameBuilder.PlayMinion(game, Hamm);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, hamm.AttackDamage);
			Assert.Equal(3, hamm.Health);
		}

		[Fact]
		public void Hamm_YourOwnDeckAndTheOpponentsEndOfTurn_AreLeftAlone()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			List<IPlayable> mine = CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, "CS2_029", "CS2_029");
			CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_029", "CS2_029");
			Minion hamm = FixtureGameBuilder.PlayMinion(game, Hamm);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Deck(game.Player2, MinionPlayFixture.Yeti, "CS2_029", "CS2_029");
			CardPlayTestHelper.EndTurn(game);
			Assert.Same(game.Player1.DeckZone, mine[0].Zone);
			Assert.Equal(3, hamm.AttackDamage);
		}

		[Fact]
		public void Hamm_EatsOneMinionPerTurn()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			List<IPlayable> enemyDeck = CardPlayTestHelper.Deck(game.Player2, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti, MinionPlayFixture.Raider, "CS2_029", "CS2_029");
			Minion hamm = FixtureGameBuilder.PlayMinion(game, Hamm);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, enemyDeck.Count(p => p.Zone is GraveyardZone));
			Assert.Equal(5, hamm.AttackDamage);
		}

		// ---------------- VAC_437 Buttons ----------------

		private static Card SpellOfSchool(int school, int skip = 0) =>
			Cards.AllWild.Where(c => c.Type == CardType.SPELL && c.Implemented && c[GameTag.SPELL_SCHOOL] == school &&
				c.Cost <= 10 && !c.IsSecret && !c.IsQuest && c[GameTag.TOPDECK] == 0).Skip(skip).First();

		[Fact]
		public void Buttons_Battlecry_DrawsASpellOfEachSpellSchool()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.SHAMAN);
			var ids = new List<string>();
			for (int school = 1; school <= 7; school++)
				ids.Add(SpellOfSchool(school).Id);
			ids.Add(SpellOfSchool(2, 1).Id);   // a second Fire spell stays in the deck
			ids.Add(MinionPlayFixture.Yeti);
			CardPlayTestHelper.Deck(game.Player1, ids.ToArray());

			FixtureGameBuilder.PlayMinion(game, Buttons);

			Card[] hand = game.Player1.HandZone.Select(p => p.Card).ToArray();
			Assert.Equal(7, hand.Length);
			Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7 }, hand.Select(c => c[GameTag.SPELL_SCHOOL]).OrderBy(s => s).ToArray());
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void Buttons_AMissingSchool_IsSkipped()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.SHAMAN);
			var ids = new List<string>();
			for (int school = 1; school <= 6; school++)
				ids.Add(SpellOfSchool(school).Id);
			CardPlayTestHelper.Deck(game.Player1, ids.ToArray());

			FixtureGameBuilder.PlayMinion(game, Buttons);

			Assert.Equal(6, game.Player1.HandZone.Count);
			Assert.Equal(0, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void Buttons_MinionsAndSchoollessSpellsAreNotDrawn()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.SHAMAN);
			Card plain = Cards.AllWild.First(c => c.Type == CardType.SPELL && c.Implemented && c[GameTag.SPELL_SCHOOL] == 0 &&
				!c.IsSecret && !c.IsQuest && c[GameTag.TOPDECK] == 0 && c.Cost <= 10);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, plain.Id);

			FixtureGameBuilder.PlayMinion(game, Buttons);

			Assert.Equal(0, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void Buttons_EmptyDeck_DoesNothing()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion buttons = FixtureGameBuilder.PlayMinion(game, Buttons);
			Assert.Equal(0, game.Player1.HandZone.Count);
			Assert.Same(game.Player1.BoardZone, buttons.Zone);
		}
	}
}
