// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Shatter. A card with tag 4239 splits when it enters the hand: the first half goes to the
	/// leftmost slot, the second half to the right end, both at the cost of the original. When the two halves become
	/// neighbours in the hand they combine back into the original (Shatter = 0). Every effect goes through
	/// Options() -> Game.Process; the card enters the hand through the opening draw of the next turn.
	/// </summary>
	public class ShatterTest
	{
		/// <summary>
		/// Player 1 holds <paramref name="fillers"/> one-cost minions; the Shatter card is on top of the deck and
		/// is drawn at the start of the next turn.
		/// </summary>
		private static Game Drawn(CardClass cls, string shatterId, int fillers = 3)
		{
			Game game = MinionPlayFixture.NewGame(cls);
			for (int i = 0; i < fillers; i++)
				CardPlayTestHelper.Hand(game, MinionPlayFixture.Raider);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Raider, MinionPlayFixture.Raider, shatterId);
			CardPlayTestHelper.PassRound(game);
			return game;
		}

		private static string[] Hand(Game game) => game.Player1.HandZone.Select(p => p.Card.Id).ToArray();

		private static IPlayable InHand(Game game, string id) => game.Player1.HandZone.First(p => p.Card.Id == id);

		private static void PlayRaiders(Game game, int count)
		{
			for (int i = 0; i < count; i++)
				CardPlayTestHelper.Play(game, InHand(game, MinionPlayFixture.Raider));
		}

		// ---------------- subsystem ----------------

		[Fact]
		public void ShatterCard_EnteringTheHand_SplitsIntoTwoHalves_AtBothEnds()
		{
			Game game = Drawn(CardClass.PALADIN, "CATA_479");
			Assert.Equal(new[] { "CATA_479t", MinionPlayFixture.Raider, MinionPlayFixture.Raider, MinionPlayFixture.Raider, "CATA_479t2" }, Hand(game));
			Assert.All(game.Player1.HandZone.Where(p => p.Card.Id.StartsWith("CATA_479t")), half =>
			{
				Assert.Equal(CardType.SPELL, half.Card.Type);
				Assert.Equal(4, half.Cost);
			});
		}

		[Fact]
		public void ShatterCard_DrawnIntoAnEmptyHand_SplitsAndCombinesAtOnce()
		{
			// the halves stand next to each other (no replay shows a hand of fewer than 3 cards at a split)
			Game game = Drawn(CardClass.PALADIN, "CATA_479", 0);
			Assert.Equal(new[] { "CATA_479" }, Hand(game));
			Assert.Equal(0, game.Player1.HandZone[0][GameTag.SHATTER]);
		}

		[Fact]
		public void ShatterCard_DrawnIntoAHandWithRoomForOnlyOne_KeepsTheFirstHalf()
		{
			Game game = Drawn(CardClass.PALADIN, "CATA_479", 9);
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Equal("CATA_479t", game.Player1.HandZone[0].Card.Id);
			Assert.DoesNotContain("CATA_479t2", Hand(game));
			Assert.DoesNotContain("CATA_479", Hand(game));
		}

		[Fact]
		public void Halves_WhenTheyBecomeNeighbours_CombineIntoTheOriginalAtTheLeftPosition()
		{
			Game game = Drawn(CardClass.PALADIN, "CATA_479");
			PlayRaiders(game, 2);
			Assert.Equal(new[] { "CATA_479t", MinionPlayFixture.Raider, "CATA_479t2" }, Hand(game));
			PlayRaiders(game, 1);
			Assert.Equal(new[] { "CATA_479" }, Hand(game));
			IPlayable combined = game.Player1.HandZone[0];
			Assert.Equal(0, combined[GameTag.SHATTER]);
			Assert.Equal(4, combined.Cost);
		}

		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		public void ShatterCard_InTheOpeningHand_SplitsAfterTheDeal_BeforeTheTurnDraw(int dealtAt)
		{
			// the server deals the whole opening hand, then splits at MAIN_START_TRIGGERS (replays of CATA_479): the left half
			// goes to the left end, the right half after the dealt cards. The same card sits at both ends of the deck,
			// so it is dealt at the same place whichever end is the top. Dealt first, it must not combine at once
			// with its own right half in the empty hand.
			List<Card> deck = Enumerable.Repeat(Cards.FromId(MinionPlayFixture.Raider), 30).ToList();
			deck[dealtAt] = deck[29 - dealtAt] = Cards.FromId("CATA_479");
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.PALADIN,
				Player1Deck = deck,
				Player2HeroClass = CardClass.PALADIN,
				Player2Deck = deck,
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			game.StartGame();
			// three dealt cards, then the split, then the turn draw (a Raider)
			Assert.Equal(new[] { "CATA_479t", MinionPlayFixture.Raider, MinionPlayFixture.Raider, "CATA_479t2", MinionPlayFixture.Raider }, Hand(game));
			// the second player's opening hand (four cards and the Coin) splits at the same moment, on the opponent's turn
			string[] second = game.Player2.HandZone.Select(p => p.Card.Id).ToArray();
			Assert.Equal(new[] { "CATA_479t", MinionPlayFixture.Raider, MinionPlayFixture.Raider, MinionPlayFixture.Raider, "GAME_005", "CATA_479t2" }, second);
		}

		[Fact]
		public void Halves_WhenTheCardBetweenThemIsDiscarded_Combine()
		{
			Game game = Drawn(CardClass.PALADIN, "CATA_479", 1);
			Assert.Equal(new[] { "CATA_479t", MinionPlayFixture.Raider, "CATA_479t2" }, Hand(game));
			IPlayable middle = game.Player1.HandZone[1];
			Generic.AddEnchantmentBlock(game, Cards.FromId("GBL_999e"), middle, middle);  // Temporary: discarded at turn end
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(new[] { "CATA_479" }, Hand(game));
		}

		[Fact]
		public void CombinedCard_DoesNotSplitAgain()
		{
			Game game = Drawn(CardClass.PALADIN, "CATA_479");
			Assert.Contains("CATA_479t", Hand(game));
			PlayRaiders(game, 3);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(new[] { "CATA_479", MinionPlayFixture.Raider }, Hand(game));
		}

		[Fact]
		public void Halves_PlayingOneHalf_LeavesTheOtherAlone()
		{
			Game game = Drawn(CardClass.PALADIN, "CATA_479");
			CardPlayTestHelper.Play(game, InHand(game, "CATA_479t2"));
			PlayRaiders(game, 3);
			Assert.Equal(new[] { "CATA_479t" }, Hand(game));
		}

		[Fact]
		public void Combined_PlayingTheOriginal_SummonsTheDrakes_ThenBuffsEveryMinion()
		{
			Game game = Drawn(CardClass.PALADIN, "CATA_479");
			PlayRaiders(game, 3);
			CardPlayTestHelper.Play(game, game.Player1.HandZone[0]);
			Minion[] drakes = game.Player1.BoardZone.Where(m => m.Card.Id == "CATA_479t3").ToArray();
			Assert.Equal(2, drakes.Length);
			Assert.All(game.Player1.BoardZone, m => Assert.True(m.HasDivineShield));
			Assert.All(drakes, d => Assert.Equal(5, d.AttackDamage));
		}

		[Fact]
		public void Split_SurvivesCloning_AndTheCloneCombines()
		{
			Game game = Drawn(CardClass.PALADIN, "CATA_479");
			Game clone = game.Clone();
			Assert.Equal(Hand(game), clone.Player1.HandZone.Select(p => p.Card.Id).ToArray());
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Play(clone, clone.Player1.HandZone.First(p => p.Card.Id == MinionPlayFixture.Raider));
			Assert.Equal(new[] { "CATA_479" }, clone.Player1.HandZone.Select(p => p.Card.Id).ToArray());
			Assert.Equal(5, game.Player1.HandZone.Count);
		}

		// ---------------- CATA_479 Flight Maneuvers ----------------

		[Fact]
		public void FlightManeuvers_FirstHalf_SummonsTwoDrakes()
		{
			Game game = Drawn(CardClass.PALADIN, "CATA_479");
			CardPlayTestHelper.Play(game, InHand(game, "CATA_479t"));
			Minion[] board = game.Player1.BoardZone.ToArray();
			Assert.Equal(new[] { "CATA_479t3", "CATA_479t3" }, board.Select(m => m.Card.Id).ToArray());
			Assert.All(board, d =>
			{
				Assert.Equal(4, d.AttackDamage);
				Assert.Equal(2, d.Health);
			});
		}

		[Fact]
		public void FlightManeuvers_SecondHalf_GivesMinionsAttackAndDivineShield()
		{
			Game game = Drawn(CardClass.PALADIN, "CATA_479");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, InHand(game, "CATA_479t2"));
			Assert.Equal(5, yeti.AttackDamage);
			Assert.True(yeti.HasDivineShield);
		}

		// ---------------- CATA_134 Wildwood Circle ----------------

		[Fact]
		public void WildwoodCircle_FirstHalf_SummonsTwoTreants()
		{
			Game game = Drawn(CardClass.DRUID, "CATA_134");
			CardPlayTestHelper.Play(game, InHand(game, "CATA_134t"));
			Minion[] board = game.Player1.BoardZone.ToArray();
			Assert.Equal(new[] { "CATA_134t3", "CATA_134t3" }, board.Select(m => m.Card.Id).ToArray());
			Assert.All(board, t =>
			{
				Assert.Equal(2, t.AttackDamage);
				Assert.Equal(2, t.Health);
			});
		}

		[Fact]
		public void WildwoodCircle_SecondHalf_GivesMinionsATreantDeathrattle()
		{
			Game game = Drawn(CardClass.DRUID, "CATA_134");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, InHand(game, "CATA_134t2"));
			FixtureGameBuilder.Kill(game, yeti);
			Minion treant = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("CATA_134t3", treant.Card.Id);
		}

		[Fact]
		public void WildwoodCircle_Combined_SummonsTreants_ThatAlsoGetTheDeathrattle()
		{
			Game game = Drawn(CardClass.DRUID, "CATA_134");
			PlayRaiders(game, 3);
			CardPlayTestHelper.Play(game, game.Player1.HandZone[0]);
			Minion treant = game.Player1.BoardZone.First(m => m.Card.Id == "CATA_134t3");
			FixtureGameBuilder.Kill(game, treant);
			// one Treant died: the other one is left, and the dying one summoned a new one
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "CATA_134t3"));
		}

		// ---------------- CATA_489 Arcane Flow ----------------

		[Fact]
		public void ArcaneFlow_FirstHalf_DealsFourDamageToATarget()
		{
			Game game = Drawn(CardClass.MAGE, "CATA_489");
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, InHand(game, "CATA_489t"), yeti);
			Assert.Equal(4, yeti.Damage);
		}

		[Fact]
		public void ArcaneFlow_SecondHalf_DealsTwoDamageToAllEnemies()
		{
			Game game = Drawn(CardClass.MAGE, "CATA_489");
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion own = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, InHand(game, "CATA_489t2"));
			Assert.Equal(2, yeti.Damage);
			Assert.Equal(2, game.Player2.Hero.Damage);
			Assert.Equal(0, own.Damage);
			Assert.Equal(0, game.Player1.Hero.Damage);
		}

		[Fact]
		public void ArcaneFlow_Combined_DealsFourToTheTarget_ThenTwoToAllEnemies()
		{
			Game game = Drawn(CardClass.MAGE, "CATA_489");
			Minion golem = CardPlayTestHelper.Board(game.Player2, "CS2_186");  // War Golem 7/7
			PlayRaiders(game, 3);
			CardPlayTestHelper.Play(game, game.Player1.HandZone[0], golem);
			Assert.Equal(6, golem.Damage);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		// ---------------- CATA_202 Stolen Power ----------------

		[Fact]
		public void StolenPower_GetsARandomShatterCardOfAnotherClass_AlreadyCombined()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CATA_202");
			IPlayable card = Assert.Single(game.Player1.HandZone);
			// adds CATA_306 (Schism), a valid Priest Shatter card to the full Wild pool.
			// registers CATA_820 (Supply Run), a Hunter Shatter card, so it joins the pool of another class.
			Assert.Contains(card.Card.Id, new[] { "CATA_134", "CATA_306", "CATA_479", "CATA_489", "CATA_820" });
			Assert.NotEqual(CardClass.ROGUE, card.Card.Class);
			Assert.Equal(0, card[GameTag.SHATTER]);
		}
	}
}
