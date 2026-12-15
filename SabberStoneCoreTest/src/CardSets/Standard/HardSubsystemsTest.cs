// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Nozdormu the Eternal, Irida Sinseeker, Bob the Bartender, Dragon Soul, Shattered, Timethief Rafaam.
	/// Public path: Options() -> Game.Process; Start of Game through Game.StartGame with explicit decks.
	/// </summary>
	public class HardSubsystemsTest
	{
		private const string Yeti = "CS2_182";

		private static Game Start(List<Card> deck1, List<Card> deck2, bool fill = false)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = deck1,
				Player2Deck = deck2,
				FillDecks = fill,
				Shuffle = false,
				SkipMulligan = true,
				Logging = false
			});
			game.StartGame();
			return game;
		}

		private static List<Card> Deck30(params string[] first) =>
			first.Select(Cards.FromId).Concat(Enumerable.Repeat(Cards.FromId(Yeti), 30 - first.Length)).ToList();

		private static IEnumerable<IPlayable> DeckAndHand(Controller c) => c.DeckZone.Concat(c.HandZone);

		private static void Refill(Game g) => g.CurrentPlayer.UsedMana = 0;

		// ---------------- CS3_035 Nozdormu the Eternal ----------------

		[Fact]
		public void Nozdormu_InBothDecks_TurnsBecomeShort()
		{
			Game g = Start(Deck30("CS3_035"), Deck30("CS3_035"));
			Assert.Equal(25, g.Player1.TimeOut);
			Assert.Equal(25, g.Player2.TimeOut);
		}

		[Fact]
		public void Nozdormu_InOneDeck_TurnsStayLong()
		{
			Game g = Start(Deck30("CS3_035"), Deck30());
			Assert.Equal(75, g.Player1.TimeOut);
			Assert.Equal(75, g.Player2.TimeOut);
		}

		// ---------------- JAIL_719 Irida Sinseeker ----------------

		[Fact]
		public void Irida_SendsTheDeckToTheVoid_TwoCardsComeBackEachTurn()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(g.Player1, Yeti, Yeti, Yeti, Yeti, Yeti, Yeti);
			FixtureGameBuilder.PlayMinion(g, "JAIL_719");
			Assert.Single(g.Player1.DeckZone);
			Assert.Equal(5, g.Player1.SetasideZone.Count(p => p.Card.Id == Yeti));
			Assert.Empty(g.Player1.HandZone);

			CardPlayTestHelper.PassRound(g);
			// two cards from the Void plus the turn draw of the last deck card
			Assert.Equal(3, g.Player1.HandZone.Count);
			Assert.Empty(g.Player1.DeckZone);
			Assert.Equal(3, g.Player1.SetasideZone.Count(p => p.Card.Id == Yeti));

			CardPlayTestHelper.PassRound(g);
			Assert.Equal(5, g.Player1.HandZone.Count);
			Assert.Equal(1, g.Player1.SetasideZone.Count(p => p.Card.Id == Yeti));
		}

		// ---------------- BG31_BOB Bob the Bartender ----------------

		private static Game Bob(out Minion enemy)
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.Deck(g.Player1, "CS2_200", "CS2_029");
			FixtureGameBuilder.PlayMinion(g, "BG31_BOB");
			Assert.Equal(new[] { "BG31_BOBt", "BG31_BOBt2", "BG31_BOBt3", "BG31_BOBt4" },
				CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id));
			return g;
		}

		[Fact]
		public void Bob_FreezeTheShop_FreezesEnemyMinions()
		{
			Game g = Bob(out Minion enemy);
			CardPlayTestHelper.Pick(g, 0);
			Assert.True(enemy.IsFrozen);
		}

		[Fact]
		public void Bob_RecruitAMinion_CopiesAnEnemyMinion_OpponentGetsThreeCoins()
		{
			Game g = Bob(out Minion _);
			CardPlayTestHelper.Pick(g, 1);
			CardPlayTestHelper.Pick(g);
			Assert.Equal(Yeti, Assert.Single(g.Player1.HandZone).Card.Id);
			Assert.Equal(3, g.Player2.HandZone.Count(p => p.Card.Id == "GAME_005"));
		}

		[Fact]
		public void Bob_RefreshTheTavern_DiscoversAThreeCostMinion_RefreshesThreeMana()
		{
			Game g = Bob(out Minion _);
			Assert.Equal(6, g.Player1.UsedMana);
			CardPlayTestHelper.Pick(g, 2);
			Assert.Equal(3, g.Player1.UsedMana);
			Card[] offered = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offered.Length);
			Assert.All(offered, c => { Assert.Equal(CardType.MINION, c.Type); Assert.Equal(3, c.Cost); });
			IPlayable picked = CardPlayTestHelper.Pick(g, 0);
			Assert.Same(picked, Assert.Single(g.Player1.HandZone));
		}

		[Fact]
		public void Bob_FindATriple_DrawsAMinionAndTwoCopies()
		{
			Game g = Bob(out Minion _);
			CardPlayTestHelper.Pick(g, 3);
			Assert.Equal(3, g.Player1.HandZone.Count(p => p.Card.Id == "CS2_200"));
			Assert.Equal("CS2_029", Assert.Single(g.Player1.DeckZone).Card.Id);
		}

		// ---------------- CATA_EVENT_110 Dragon Soul, Shattered ----------------

		[Fact]
		public void DragonSoul_StartOfGame_BreaksIntoSixEssences()
		{
			Game g = Start(Deck30("CATA_EVENT_110"), Deck30());
			Assert.Equal(0, DeckAndHand(g.Player1).Count(p => p.Card.Id == "CATA_EVENT_110"));
			Assert.Contains(g.Player1.SetasideZone, p => p.Card.Id == "CATA_EVENT_110");
			foreach (string id in new[] { "t2", "t3", "t4", "t5", "t6", "t7" })
				Assert.Equal(1, DeckAndHand(g.Player1).Count(p => p.Card.Id == "CATA_EVENT_110" + id));
			Assert.Equal(29 + 6, DeckAndHand(g.Player1).Count());
		}

		[Fact]
		public void Essence_AdjoiningEssencesAreCastTogether_ANonAdjoiningOneStays()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable red = CardPlayTestHelper.Hand(g, "CATA_EVENT_110t2");
			IPlayable black = CardPlayTestHelper.Hand(g, "CATA_EVENT_110t5");
			IPlayable yeti = CardPlayTestHelper.Hand(g, Yeti);
			IPlayable storm = CardPlayTestHelper.Hand(g, "CATA_EVENT_110t7");
			CardPlayTestHelper.Play(g, black);
			Assert.Equal(12, g.Player1.Hero.Armor);
			Assert.Equal(8, g.Player2.Hero.Damage); // the Red one, cast at the only enemy
			Assert.True(red.Zone is GraveyardZone);
			Assert.Equal(new[] { yeti, storm }, g.Player1.HandZone.ToArray());
			Assert.Equal(6, g.Player1.UsedMana); // only the played Essence is paid
		}

		[Fact]
		public void Essence_AChainOfThree_CastsTheWholeRun()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.Hand(g, "CATA_EVENT_110t5");
			IPlayable green = CardPlayTestHelper.Hand(g, "CATA_EVENT_110t6");
			CardPlayTestHelper.Hand(g, "CATA_EVENT_110t7");
			CardPlayTestHelper.Play(g, green);
			Assert.Equal("CATA_EVENT_110t6t", Assert.Single(g.Player1.BoardZone).Card.Id);
			Assert.Equal(12, g.Player1.Hero.Armor);
			Assert.Equal(4, enemy.Damage);
			Assert.Empty(g.Player1.HandZone);
		}

		// ---------------- TIME_005 Timethief Rafaam ----------------

		[Fact]
		public void Rafaam_DeckIsFortyWithTenRafaams()
		{
			// A random fill can include another card that adds its own starting deck contents.
			List<Card> deck = Deck30("TIME_005");
			deck.Add(Cards.FromId(Yeti));
			Game g = Start(deck, Deck30(), fill: true);
			Assert.Equal(40, DeckAndHand(g.Player1).Count());
			Assert.Equal(1, DeckAndHand(g.Player1).Count(p => p.Card.Id == "TIME_005"));
			for (int i = 1; i <= 9; i++)
				Assert.Equal(1, DeckAndHand(g.Player1).Count(p => p.Card.Id == "TIME_005t" + i));
		}

		[Fact]
		public void Rafaam_AfterTheOtherNine_DestroysTheEnemyHero()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			for (int i = 1; i <= 9; i++)
			{
				Refill(g);
				CardPlayTestHelper.PlayFromHand(g, "TIME_005t" + i);
				if (g.Player1.Choice != null)
					CardPlayTestHelper.Pick(g, 0);
				foreach (Minion m in g.Player1.BoardZone.ToList())
				{
					Refill(g);
					FixtureGameBuilder.Kill(g, m);
				}
			}
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, "TIME_005");
			Assert.Equal(PlayState.WON, g.Player1.PlayState);
			Assert.Equal(PlayState.LOST, g.Player2.PlayState);
		}

		[Fact]
		public void Rafaam_WithOneMissing_TheEnemyHeroStays()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			for (int i = 1; i <= 8; i++)
			{
				Refill(g);
				CardPlayTestHelper.PlayFromHand(g, "TIME_005t" + i);
				if (g.Player1.Choice != null)
					CardPlayTestHelper.Pick(g, 0);
				foreach (Minion m in g.Player1.BoardZone.ToList())
				{
					Refill(g);
					FixtureGameBuilder.Kill(g, m);
				}
			}
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, "TIME_005");
			Assert.Equal(PlayState.PLAYING, g.Player2.PlayState);
		}

		[Theory]
		[InlineData(true, 10)]
		[InlineData(false, 5)]
		public void WarchiefRafaam_ArmorDependsOnAnotherRafaamInHand(bool holding, int armor)
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			if (holding)
				CardPlayTestHelper.Hand(g, "TIME_005t1");
			FixtureGameBuilder.PlayMinion(g, "TIME_005t4");
			Assert.Equal(armor, g.Player1.Hero.Armor);
		}

		[Fact]
		public void MindflayerRafaam_HoldingARafaam_SummonsACopy()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Hand(g, "TIME_005t1");
			FixtureGameBuilder.PlayMinion(g, "TIME_005t5");
			Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id == "TIME_005t5"));
		}

		[Fact]
		public void CalamitousRafaam_SixDamageToEveryMinionThatIsNotRafaam()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion tiny = CardPlayTestHelper.Board(g.Player1, "TIME_005t1");
			Minion own = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_200");
			FixtureGameBuilder.PlayMinion(g, "TIME_005t6");
			Assert.Equal(0, tiny.Damage);
			Assert.True(own.Zone is GraveyardZone);
			Assert.Equal(6, enemy.Damage);
		}

		[Fact]
		public void ArchmageRafaam_SheepsEveryMinionThatIsNotRafaam()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(g.Player1, "TIME_005t1");
			CardPlayTestHelper.Board(g.Player2, Yeti);
			FixtureGameBuilder.PlayMinion(g, "TIME_005t9");
			Assert.Equal("TIME_005t9t", Assert.Single(g.Player2.BoardZone).Card.Id);
			Assert.Equal(new[] { "TIME_005t1", "TIME_005t9" }, g.Player1.BoardZone.Select(m => m.Card.Id).OrderBy(id => id));
		}

		[Fact]
		public void GreenRafaam_BuffsOtherRafaamsInHandAndOnBoard()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion tiny = CardPlayTestHelper.Board(g.Player1, "TIME_005t1");
			IPlayable warchief = CardPlayTestHelper.Hand(g, "TIME_005t4");
			Minion yeti = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion green = FixtureGameBuilder.PlayMinion(g, "TIME_005t2");
			Assert.Equal(3, tiny.AttackDamage);
			Assert.Equal(3, tiny.Health);
			Assert.Equal(7, ((Minion)warchief).AttackDamage);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(2, green.AttackDamage);
		}

		[Fact]
		public void MurlocRafaam_NextRafaamCostsThreeLess_OnlyOnce()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(g, "TIME_005t8");
			IPlayable warchief = CardPlayTestHelper.Hand(g, "TIME_005t4");
			IPlayable yeti = CardPlayTestHelper.Hand(g, Yeti);
			IPlayable archmage = CardPlayTestHelper.Hand(g, "TIME_005t9");
			g.DeathProcessingAndAuraUpdate(); // hand fixtures join the aura on its next update
			Assert.Equal(2, warchief.Cost);
			Assert.Equal(4, yeti.Cost);
			Assert.Equal(6, archmage.Cost);
			CardPlayTestHelper.Play(g, warchief);
			Assert.Equal(9, archmage.Cost);
		}

		[Fact]
		public void GiantRafaam_CostsOneLessPerRafaamPlayed()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			IPlayable giant = CardPlayTestHelper.Hand(g, "TIME_005t7");
			Assert.Equal(8, giant.Cost);
			FixtureGameBuilder.PlayMinion(g, "TIME_005t1");
			FixtureGameBuilder.PlayMinion(g, "TIME_005t2");
			Assert.Equal(6, giant.Cost);
		}

		[Fact]
		public void TinyRafaam_BattlecryAndDeathrattle_DrawARafaam()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(g.Player1, "TIME_005t4", Yeti, "TIME_005t6", Yeti);
			Minion tiny = FixtureGameBuilder.PlayMinion(g, "TIME_005t1");
			Assert.Single(g.Player1.HandZone, p => IsRafaamId(p.Card.Id));
			FixtureGameBuilder.Kill(g, tiny);
			Assert.Equal(2, g.Player1.HandZone.Count(p => IsRafaamId(p.Card.Id)));
			Assert.Equal(new[] { Yeti, Yeti }, g.Player1.DeckZone.Select(p => p.Card.Id));
		}

		[Fact]
		public void ExplorerRafaam_DiscoversARafaamFromTheDeck()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(g.Player1, "TIME_005t4", Yeti, "TIME_005t6", Yeti);
			FixtureGameBuilder.PlayMinion(g, "TIME_005t3");
			Card[] offered = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(new[] { "TIME_005t4", "TIME_005t6" }, offered.Select(c => c.Id).OrderBy(id => id));
			CardPlayTestHelper.Pick(g, 0);
			Assert.Single(g.Player1.HandZone, p => IsRafaamId(p.Card.Id));
			Assert.Equal(3, g.Player1.DeckZone.Count);
		}

		// ---------------- gate finding: ---------------

		/// <summary>A worgen from the starting hand transforms (ChangeEntityBlock queues an aura Add) and The Fins Beyond Time
		/// takes it out of the game in the same end of turn (Remove runs first by priority). Mana Wraith's aura used to keep the
		/// removed id, and the clone lost the entity (KeyNotFoundException in Aura.ToString during Hash).</summary>
		[Fact]
		public void FinsBeyondTime_WorgenTransformsAndLeaves_ManaWraithDoesNotKeepIt()
		{
			Game g = Start(Enumerable.Repeat(Cards.FromId("GIL_202"), 30).ToList(), Deck30());
			Assert.Equal(4, g.Player1.HandZone.Count(p => p.Card.Id == "GIL_202")); // three opening cards and the turn draw
			g.Player1.BaseMana = 10;
			Refill(g);
			CardPlayTestHelper.Board(g.Player1, "EX1_616");              // Mana Wraith: minions cost (1) more
			CardPlayTestHelper.PlayFromHand(g, "TIME_706");             // the hand becomes copies of the starting hand
			IPlayable[] worgens = g.Player1.HandZone.ToArray();
			Assert.All(worgens, w => Assert.Equal("GIL_202", w.Card.Id));

			CardPlayTestHelper.EndTurn(g);

			Assert.All(worgens, w => Assert.Null(w.Zone));
			Assert.Equal(g.Hash(), g.Clone().Hash());
		}

		private static bool IsRafaamId(string id) => id == "TIME_005" || id.StartsWith("TIME_005t") && id.Length == 10;
	}
}
