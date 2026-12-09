// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// family H: delayed effects and splits (Hatching Ceremony, Supply Run, Rhythm and Roots,
	/// Divergence, Fast Forward, Sandmaw). Public path: Options() -> Game.Process(); explicit decks, empty hands,
	/// 10 mana, Wild format (FixtureGameBuilder fixture).
	/// </summary>
	public class DelayedSplitTest
	{
		private const string Yeti = "CS2_182";            // Chillwind Yeti 4/5, 4 mana
		private const string Wisp = "CS2_231";            // 1/1, 0 mana
		private const string Ogre = "CS2_200";            // Boulderfist Ogre 6/7, 6 mana
		private const string Grizzly = "CS2_125";         // Ironfur Grizzly 3/3, 3 mana
		private const string Fireball = "CS2_029";        // spell, 4 mana

		private static Game NewGame(CardClass p1 = CardClass.MAGE)
		{
			Game g = FixtureGameBuilder.NewGame(p1, CardClass.PRIEST);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 20).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 20).ToArray());
			return g;
		}

		private static Minion[] Board(Controller c) => Enumerable.Range(0, c.BoardZone.Count).Select(i => c.BoardZone[i]).ToArray();

		private static (int cost, int attack, int health)[] Stats(Controller c, string id) =>
			c.HandZone.Where(p => p.Card.Id == id).Select(p => (p.Cost, ((Minion)p).AttackDamage, ((Minion)p).Health)).ToArray();

		// ---------------- DINO_405 Hatching Ceremony ----------------

		[Fact]
		public void HatchingCeremony_GivesMinionsPlusTwoPlusTwoAtTheEndOfTheSecondOwnTurn()
		{
			Game g = NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion wisp = CardPlayTestHelper.Board(g.Player1, Wisp);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "DINO_405");
			Assert.Equal(7, g.Player1.RemainingMana);
			Assert.Equal((4, 5), (yeti.AttackDamage, yeti.Health));
			CardPlayTestHelper.EndTurn(g);                                    // end of the play turn: the first step
			Assert.Equal((4, 5), (yeti.AttackDamage, yeti.Health));
			CardPlayTestHelper.EndTurn(g);
			Minion late = CardPlayTestHelper.Board(g.Player1, Wisp);          // played after the first step, before the last
			Assert.Equal((4, 5), (yeti.AttackDamage, yeti.Health));
			CardPlayTestHelper.EndTurn(g);                                    // end of the next own turn
			Assert.Equal((6, 7), (yeti.AttackDamage, yeti.Health));
			Assert.Equal((3, 3), (wisp.AttackDamage, wisp.Health));
			Assert.Equal((3, 3), (late.AttackDamage, late.Health));
			Assert.Equal((4, 5), (enemy.AttackDamage, enemy.Health));
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal((6, 7), (yeti.AttackDamage, yeti.Health));   // the effect is spent
		}

		// ---------------- CATA_820 Supply Run ----------------

		/// <summary>Player 1 draws the Shatter card on the next turn into an empty hand (the halves combine at once).</summary>
		private static Game DrawnSupplyRun(params string[] deckBelow)
		{
			Game g = MinionPlayFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(g.Player1, deckBelow.Concat(new[] { "CATA_820" }).ToArray());
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(new[] { "CATA_820" }, g.Player1.HandZone.Select(p => p.Card.Id).ToArray());
			return g;
		}

		[Fact]
		public void SupplyRun_DrawsThreeMinionsAndGivesMinionsInHandPlusTwoPlusTwo()
		{
			Game g = DrawnSupplyRun(Fireball, Fireball, Ogre, Yeti, Yeti, Wisp);
			IPlayable inHand = CardPlayTestHelper.Hand(g, Wisp);
			IPlayable spell = CardPlayTestHelper.Hand(g, Fireball);
			CardPlayTestHelper.Play(g, g.Player1.HandZone.First(p => p.Card.Id == "CATA_820"));
			Assert.Equal(6, g.Player1.RemainingMana);
			Assert.Equal(3, g.Player1.HandZone.Count(p => p is Minion && p != inHand));
			Assert.Equal(5, g.Player1.HandZone.Count);
			Assert.Equal(2, g.Player1.DeckZone.Count(p => p.Card.Id == Fireball));
			Assert.Equal(1, g.Player1.DeckZone.Count(p => p is Minion));
			foreach (IPlayable minion in g.Player1.HandZone.Where(p => p is Minion))
			{
				var m = (Minion)minion;
				Assert.Equal(m.Card.ATK + 2, m.AttackDamage);
				Assert.Equal(m.Card.Health + 2, m.Health);
			}
			Assert.Equal((3, 3), (((Minion)inHand).AttackDamage, ((Minion)inHand).Health));
			Assert.Equal(4, spell.Cost);
		}

		[Fact]
		public void SupplyRunHalves_DrawAndBuffSeparately()
		{
			Game g = MinionPlayFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(g.Player1, Fireball, Yeti, Yeti, Ogre);
			IPlayable ownYeti = CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.Hand(g, "CATA_820t");
			CardPlayTestHelper.Hand(g, "CATA_820t2");
			CardPlayTestHelper.Play(g, g.Player1.HandZone.First(p => p.Card.Id == "CATA_820t"));
			Assert.Equal(4, g.Player1.HandZone.Count(p => p is Minion));
			Assert.Equal((4, 5), (((Minion)ownYeti).AttackDamage, ((Minion)ownYeti).Health));
			Assert.Equal(1, g.Player1.DeckZone.Count);
			CardPlayTestHelper.Play(g, g.Player1.HandZone.First(p => p.Card.Id == "CATA_820t2"));
			Assert.Equal((6, 7), (((Minion)ownYeti).AttackDamage, ((Minion)ownYeti).Health));
			Assert.All(g.Player1.HandZone, p => Assert.Equal(p.Card.ATK + 2, ((Minion)p).AttackDamage));
		}

		// ---------------- ETC_387 Rhythm and Roots ----------------

		private static void PassRounds(Game g, int rounds)
		{
			for (int i = 0; i < rounds; i++)
				CardPlayTestHelper.PassRound(g);
		}

		[Fact]
		public void RhythmAndRoots_AncientsAppearAtTheStartOfTheSecondOwnTurn()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, "ETC_387", null, 1);
			Assert.Equal(6, g.Player1.RemainingMana);
			Assert.Empty(Board(g.Player1));
			CardPlayTestHelper.PassRound(g);
			Assert.Empty(Board(g.Player1));
			CardPlayTestHelper.PassRound(g);
			Minion[] board = Board(g.Player1);
			Assert.Equal(3, board.Length);
			Assert.All(board, m =>
			{
				Assert.Equal("ETC_387bt", m.Card.Id);
				Assert.Equal((5, 5), (m.AttackDamage, m.Health));
			});
			PassRounds(g, 4);
			Assert.Equal(3, Board(g.Player1).Length);
		}

		[Fact]
		public void RhythmAndRoots_GiantsAppearAtTheStartOfTheFourthOwnTurn()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, "ETC_387", null, 2);
			PassRounds(g, 3);
			Assert.Empty(Board(g.Player1));
			CardPlayTestHelper.PassRound(g);
			Minion[] board = Board(g.Player1);
			Assert.Equal(3, board.Length);
			Assert.All(board, m =>
			{
				Assert.Equal("ETC_387ct", m.Card.Id);
				Assert.Equal((8, 8), (m.AttackDamage, m.Health));
			});
		}

		[Fact]
		public void RhythmAndRoots_SummonsOnlyWhatFitsOnTheBoard()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, "ETC_387", null, 1);
			PassRounds(g, 1);
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.Board(g.Player1, Wisp);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(7, g.Player1.BoardZone.Count);
			Assert.Equal(2, Board(g.Player1).Count(m => m.Card.Id == "ETC_387bt"));
		}

		// ---------------- TIME_030 Divergence ----------------

		[Fact]
		public void Divergence_SplitsTheMinionIntoTwoHalvesWithTheOddPartOnTheSecondOne()
		{
			Game g = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Hand(g, Grizzly);
			CardPlayTestHelper.PlayFromHand(g, "TIME_030");
			Assert.Equal(5, g.Player1.RemainingMana);
			Assert.Equal(new[] { Grizzly, Grizzly }, g.Player1.HandZone.Select(p => p.Card.Id).ToArray());
			// the second half takes the original's slot, the first half stands to its right
			Assert.Equal((2, 2, 2), (g.Player1.HandZone[0].Cost, ((Minion)g.Player1.HandZone[0]).AttackDamage, ((Minion)g.Player1.HandZone[0]).Health));
			Assert.Equal((1, 1, 1), (g.Player1.HandZone[1].Cost, ((Minion)g.Player1.HandZone[1]).AttackDamage, ((Minion)g.Player1.HandZone[1]).Health));
		}

		[Fact]
		public void Divergence_HalvesTheCurrentStatsAndLeavesOtherCardsAlone()
		{
			Game g = NewGame(CardClass.WARLOCK);
			IPlayable spell = CardPlayTestHelper.Hand(g, Fireball);
			CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TIME_030");
			Assert.Same(spell, g.Player1.HandZone[0]);
			(int cost, int attack, int health)[] halves = Stats(g.Player1, Yeti);
			Assert.Equal(2, halves.Length);
			Assert.Contains((2, 2, 3), halves);
			Assert.Contains((2, 2, 2), halves);
			Assert.Equal(3, g.Player1.HandZone.Count);
		}

		[Fact]
		public void Divergence_PicksOneOfSeveralMinionsAndTheHalfIsPlayableAtItsHalfCost()
		{
			Game g = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Hand(g, Ogre);
			CardPlayTestHelper.Hand(g, Ogre);
			CardPlayTestHelper.PlayFromHand(g, "TIME_030");
			Assert.Equal(3, g.Player1.HandZone.Count);
			Assert.Equal(1, g.Player1.HandZone.Count(p => p.Cost == 6 && ((Minion)p).AttackDamage == 6 && ((Minion)p).Health == 7));
			IPlayable cheap = g.Player1.HandZone.First(p => p.Cost == 3 && ((Minion)p).Health == 3);
			int mana = g.Player1.RemainingMana;
			CardPlayTestHelper.Play(g, cheap);
			Assert.Equal(mana - 3, g.Player1.RemainingMana);
			Assert.Equal((3, 3), (((Minion)cheap).AttackDamage, ((Minion)cheap).Health));
		}

		[Fact]
		public void Divergence_WithoutMinionsInHandDoesNothing()
		{
			Game g = NewGame(CardClass.WARLOCK);
			IPlayable spell = CardPlayTestHelper.Hand(g, Fireball);
			CardPlayTestHelper.PlayFromHand(g, "TIME_030");
			Assert.Equal(new[] { spell }, g.Player1.HandZone.ToArray());
			Assert.Equal(5, g.Player1.RemainingMana);
		}

		// ---------------- TIME_770 Fast Forward ----------------

		[Fact]
		public void FastForward_DrawsTwoAndTheChosenCardCostsTwoLess()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(g.Player1, Fireball, Yeti, Ogre);
			CardPlayTestHelper.PlayFromHand(g, "TIME_770");
			Assert.Equal(6, g.Player1.RemainingMana);
			Assert.Equal(new[] { Ogre, Yeti }, CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).ToArray());
			Assert.Equal(1, g.Player1.DeckZone.Count);
			IPlayable ogre = g.Player1.HandZone.First(p => p.Card.Id == Ogre);
			IPlayable yeti = g.Player1.HandZone.First(p => p.Card.Id == Yeti);
			CardPlayTestHelper.Pick(g, 1);
			Assert.Null(g.Player1.Choice);
			Assert.Equal(6, ogre.Cost);
			Assert.Equal(2, yeti.Cost);
			Assert.Equal(2, g.Player1.HandZone.Count);
		}

		[Fact]
		public void FastForward_PickingTheFirstCardReducesThatOne()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(g.Player1, Fireball, Yeti, Ogre);
			CardPlayTestHelper.PlayFromHand(g, "TIME_770");
			IPlayable ogre = g.Player1.HandZone.First(p => p.Card.Id == Ogre);
			IPlayable yeti = g.Player1.HandZone.First(p => p.Card.Id == Yeti);
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(4, ogre.Cost);
			Assert.Equal(4, yeti.Cost);
			Assert.Equal(1, g.Player1.DeckZone.Count);
		}

		// ---------------- TIME_053 Sandmaw ----------------

		[Fact]
		public void Sandmaw_IsAThreeManaSevenTwoBeastElemental()
		{
			Game g = NewGame();
			IPlayable sandmaw = CardPlayTestHelper.PlayFromHand(g, "TIME_053");
			Assert.Equal(7, g.Player1.RemainingMana);
			var m = Assert.IsType<Minion>(sandmaw);
			Assert.Same(m, g.Player1.BoardZone[0]);
			Assert.Equal((7, 2), (m.AttackDamage, m.Health));
			Assert.True(m.Card.IsRace(Race.BEAST));
			Assert.True(m.Card.IsRace(Race.ELEMENTAL));
			Assert.Single(Board(g.Player1));
		}
	}
}
