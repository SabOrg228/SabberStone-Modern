// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Hard queue, family B: Corpses and cards put into the deck. Public path: Options() -> Game.Process(); explicit
	/// decks, empty hands, 10 mana, Wild format (shared NewGame fixture). The bottom of the deck is DeckZone[0].
	/// </summary>
	public class CorpsesDeckTest
	{
		private const string Yeti = "CS2_182";              // 4/5
		private const string Wisp = "CS2_231";              // 1/1
		private const string Murloc = "CS2_168";            // Murloc Raider 2/1 Murloc
		private const string Moonfire = "CS2_008";          // 1 damage
		private const string BlessingOfMight = "CS2_087";   // +3 Attack
		private const string Barrel = "WW_044t";

		private static Game NewGame(CardClass p1 = CardClass.DEATHKNIGHT)
		{
			Game g = FixtureGameBuilder.NewGame(p1, CardClass.PRIEST);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 10).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 10).ToArray());
			return g;
		}

		// ---------------- VAC_427 Corpsicle ----------------

		[Fact]
		public void Corpsicle_WithThreeCorpses_DealsThreeAndReturnsAtTheEndOfTheTurn()
		{
			Game g = NewGame();
			g.Player1.GainCorpses(3);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "VAC_427"), yeti);
			Assert.Equal(3, yeti.Damage);
			Assert.Equal(0, g.Player1.Corpses);
			Assert.Empty(g.Player1.HandZone);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.HandZone, "VAC_427"));
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.HandZone, "VAC_427"));
		}

		[Fact]
		public void Corpsicle_WithTwoCorpses_DoesNotReturn()
		{
			Game g = NewGame();
			g.Player1.GainCorpses(2);
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "VAC_427"), g.Player2.Hero);
			Assert.Equal(3, g.Player2.Hero.Damage);
			Assert.Equal(2, g.Player1.Corpses);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(0, CardPlayTestHelper.Count(g.Player1.HandZone, "VAC_427"));
		}

		// ---------------- WW_357 Maw and Paw ----------------

		[Fact]
		public void MawAndPaw_GainsFiveCorpsesAtTheEnd_SpendsThemForPlusFiveHealthAtTheStart()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "WW_357");
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(5, g.Player1.Corpses);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(0, g.Player1.Corpses);
			Assert.Equal(35, g.Player1.Hero.Health);
		}

		[Fact]
		public void MawAndPaw_FewerThanFiveCorpsesAtTheStart_NoHealth()
		{
			Game g = NewGame();
			Minion maw = (Minion)CardPlayTestHelper.PlayFromHand(g, "WW_357");
			CardPlayTestHelper.EndTurn(g);
			g.Player1.TrySpendCorpses(1);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(4, g.Player1.Corpses);
			Assert.Equal(30, g.Player1.Hero.Health);
		}

		// ---------------- GDB_113 Airlock Breach ----------------

		[Fact]
		public void AirlockBreach_WithFiveCorpses_DoesItTwice()
		{
			Game g = NewGame();
			g.Player1.GainCorpses(5);
			CardPlayTestHelper.PlayFromHand(g, "GDB_113");
			Assert.Equal(2, g.Player1.BoardZone.Count);
			Assert.All(g.Player1.BoardZone, m =>
			{
				Assert.Equal("GDB_113t", m.Card.Id);
				Assert.True(m.HasTaunt);
				Assert.Equal(5, m.AttackDamage);
				Assert.Equal(5, m.Health);
			});
			Assert.Equal(40, g.Player1.Hero.Health);
			Assert.Equal(0, g.Player1.Corpses);
		}

		[Fact]
		public void AirlockBreach_WithFourCorpses_DoesItOnce()
		{
			Game g = NewGame();
			g.Player1.GainCorpses(4);
			CardPlayTestHelper.PlayFromHand(g, "GDB_113");
			Assert.Single(g.Player1.BoardZone);
			Assert.Equal(35, g.Player1.Hero.Health);
			Assert.Equal(4, g.Player1.Corpses);
		}

		// ---------------- LEG_RLK_744 Stitched Giant ----------------

		[Fact]
		public void StitchedGiant_CostsOneLessForEachCorpseSpentThisGame()
		{
			Game g = NewGame();
			IPlayable giant = CardPlayTestHelper.Hand(g, "LEG_RLK_744");
			g.AuraUpdate();
			Assert.Equal(9, giant.Cost);
			g.Player1.GainCorpses(6);
			Assert.True(g.Player1.TrySpendCorpses(4));
			g.AuraUpdate();
			Assert.Equal(5, giant.Cost);
			CardPlayTestHelper.Play(g, giant);
			Assert.Equal(5, g.Player1.UsedMana);
		}

		// ---------------- WW_809 Bovine Skeleton ----------------

		[Fact]
		public void BovineSkeleton_WithThreeAttack_DiesWithoutASummon()
		{
			Game g = NewGame(CardClass.HUNTER);
			var cow = (Minion)CardPlayTestHelper.PlayFromHand(g, "WW_809");
			FixtureGameBuilder.Kill(g, cow);
			Assert.Empty(g.Player1.BoardZone);
		}

		[Fact]
		public void BovineSkeleton_WithFourOrMoreAttack_SummonsANewOne()
		{
			Game g = NewGame(CardClass.HUNTER);
			var cow = (Minion)CardPlayTestHelper.PlayFromHand(g, "WW_809");
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, BlessingOfMight), cow);
			Assert.Equal(6, cow.AttackDamage);
			FixtureGameBuilder.Kill(g, cow);
			Minion next = Assert.Single(g.Player1.BoardZone);
			Assert.Equal("WW_809", next.Card.Id);
			Assert.Equal(3, next.AttackDamage);
		}

		// ---------------- WW_043 Sludge on Wheels / WW_041 Disposal Assistant ----------------

		[Fact]
		public void SludgeOnWheels_WhenDamaged_GetsABarrelAndPutsOneOnTheBottomOfTheDeck()
		{
			Game g = NewGame(CardClass.WARLOCK);
			var sludge = (Minion)CardPlayTestHelper.PlayFromHand(g, "WW_043");
			Assert.True(sludge.IsRush);
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, Moonfire), sludge);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.HandZone, Barrel));
			Assert.Equal(Barrel, g.Player1.DeckZone[0].Card.Id);
			Assert.Equal(11, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void DisposalAssistant_BattlecryAndDeathrattle_PutABarrelOnTheBottom()
		{
			Game g = NewGame(CardClass.WARLOCK);
			var assistant = (Minion)CardPlayTestHelper.PlayFromHand(g, "WW_041");
			Assert.Equal(Barrel, g.Player1.DeckZone[0].Card.Id);
			Assert.Equal(11, g.Player1.DeckZone.Count);
			FixtureGameBuilder.Kill(g, assistant);
			Assert.Equal(12, g.Player1.DeckZone.Count);
			Assert.Equal(Barrel, g.Player1.DeckZone[0].Card.Id);
			Assert.Equal(Barrel, g.Player1.DeckZone[1].Card.Id);
		}

		// ---------------- WW_332 Snake Oil Seller ----------------

		[Fact]
		public void SnakeOilSeller_Deathrattle_ShufflesTwoSnakeOilsIntoTheOpponentDeck()
		{
			Game g = NewGame();
			var seller = (Minion)CardPlayTestHelper.PlayFromHand(g, "WW_332");
			FixtureGameBuilder.Kill(g, seller);
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player2.DeckZone, "WW_331t"));
			Assert.Equal(0, CardPlayTestHelper.Count(g.Player1.DeckZone, "WW_331t"));
		}

		// ---------------- TSC_039 Azsharan Scavenger ----------------

		[Fact]
		public void AzsharanScavenger_PutsASunkenScavengerOnTheBottom()
		{
			Game g = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(g, "TSC_039");
			Assert.Equal("TSC_039t", g.Player1.DeckZone[0].Card.Id);
		}

		[Fact]
		public void SunkenScavenger_GivesOtherMurlocsPlusOneWhereverTheyAre()
		{
			Game g = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(g.Player1, Murloc, Yeti);
			Minion board = CardPlayTestHelper.Board(g.Player1, Murloc);
			IPlayable hand = CardPlayTestHelper.Hand(g, Murloc);
			var scavenger = (Minion)CardPlayTestHelper.PlayFromHand(g, "TSC_039t");
			foreach (Minion m in new[] { board, (Minion)hand, (Minion)g.Player1.DeckZone[0] })
			{
				Assert.Equal(3, m.AttackDamage);
				Assert.Equal(2, m.Health);
			}
			Assert.Equal(2, scavenger.AttackDamage);
			Assert.Equal(4, ((Minion)g.Player1.DeckZone[1]).AttackDamage);
		}

		// ---------------- TSC_927 Azsharan Gardens ----------------

		[Fact]
		public void AzsharanGardens_BuffsTheHandAndPutsSunkenGardensOnTheBottom()
		{
			Game g = NewGame(CardClass.DRUID);
			var inHand = (Minion)CardPlayTestHelper.Hand(g, Wisp);
			Minion onBoard = CardPlayTestHelper.Board(g.Player1, Wisp);
			CardPlayTestHelper.PlayFromHand(g, "TSC_927");
			Assert.Equal(2, inHand.AttackDamage);
			Assert.Equal(2, inHand.Health);
			Assert.Equal(1, onBoard.AttackDamage);
			Assert.Equal("TSC_927t", g.Player1.DeckZone[0].Card.Id);
		}

		[Fact]
		public void SunkenGardens_BuffsMinionsInHandDeckAndBattlefield()
		{
			Game g = NewGame(CardClass.DRUID);
			var inHand = (Minion)CardPlayTestHelper.Hand(g, Wisp);
			Minion onBoard = CardPlayTestHelper.Board(g.Player1, Wisp);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Wisp);
			CardPlayTestHelper.PlayFromHand(g, "TSC_927t");
			Assert.Equal(2, inHand.AttackDamage);
			Assert.Equal(2, onBoard.Health);
			Assert.All(g.Player1.DeckZone, p => Assert.Equal(5, ((Minion)p).AttackDamage));
			Assert.Equal(1, enemy.AttackDamage);
		}

		// ---------------- TLC_518 Interrogation ----------------

		[Fact]
		public void Interrogation_ShufflesThreeNinjas_ADrawnNinjaIsSummoned()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g, "TLC_518");
			Assert.Equal(3, CardPlayTestHelper.Count(g.Player1.DeckZone, "TLC_513t2"));
			Assert.Equal(13, g.Player1.DeckZone.Count);
			CardPlayTestHelper.Deck(g.Player1, Yeti, "TLC_513t2");
			CardPlayTestHelper.PassRound(g);
			Minion ninja = Assert.Single(g.Player1.BoardZone);
			Assert.Equal("TLC_513t2", ninja.Card.Id);
			Assert.True(ninja.HasStealth);
			Assert.Equal(3, ninja.AttackDamage);
			Assert.Empty(g.Player1.HandZone);
		}

		// ---------------- TTN_906 X-21 Repairbot ----------------

		[Fact]
		public void X21Repairbot_Deathrattle_ReturnsTheMagnetizedMechsToTheHand()
		{
			Game g = NewGame(CardClass.PALADIN);
			var bot = (Minion)CardPlayTestHelper.PlayFromHand(g, "TTN_906");
			IPlayable venomizer = CardPlayTestHelper.Hand(g, "BOT_035");
			PlayerTask magnetize = g.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				ReferenceEquals(o.Source, venomizer) && ((PlayCardTask)o).ZonePosition == 0);
			Assert.True(g.Process(magnetize));
			Assert.Single(g.Player1.BoardZone);
			Assert.True(bot.Poisonous);
			FixtureGameBuilder.Kill(g, bot);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.HandZone, "BOT_035"));
		}

		[Fact]
		public void X21Repairbot_WithoutMagnetizedMechs_ReturnsNothing()
		{
			Game g = NewGame(CardClass.PALADIN);
			var bot = (Minion)CardPlayTestHelper.PlayFromHand(g, "TTN_906");
			FixtureGameBuilder.Kill(g, bot);
			Assert.Empty(g.Player1.HandZone);
		}
	}
}
