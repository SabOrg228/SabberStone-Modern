// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// eleven Start of Game cards. Start of Game resolves once, after both mulligans, for the cards in the
	/// deck and in the hand (Game.MainBegin); every test starts a game with explicit decks, then plays through
	/// Options() -> Game.Process. Shuffle is off: the first cards of the deck list are the starting hand (3 cards
	/// plus the draw of turn 1 for the first player).
	/// </summary>
	public class StartOfGameTest
	{
		private const string Yeti = "CS2_182";        // 4/5, 4 mana
		private const string Croc = "CS2_120";        // 2/3, 2 mana
		private const string Raptor = "CS2_172";      // 3/2, 2 mana
		private const string Boar = "CS2_171";        // 1/1, 1 mana
		private const string Murloc = "CS2_168";      // 2/1, 1 mana
		private const string Engineer = "EX1_015";    // 1/1, Battlecry: draw a card
		private const string Fireball = "CS2_029";    // fire, 4 mana
		private const string WildGrowth = "CS2_013";  // nature, 2 mana
		private const string MindBlast = "DS1_233";   // shadow, 2 mana
		private const string Sylvanas = "EX1_016";    // legendary minion
		private const string Deathwing = "NEW1_030";  // legendary minion
		private const string Mukla = "EX1_014";       // legendary minion
		private const string WarAxe = "CS2_106";      // Fiery War Axe 3/2, 2 mana

		private const string Hogger = "JAIL_384", Ysera = "EDR_000", Benedictus = "SW_448", MugZee = "JAIL_800",
			Chef = "JAIL_860", Scythe = "RLK_214", Soul = "RLK_214t", Hamuul = "EDR_845", Moldara = "GDB_234",
			Spore = "GDB_234t", CThun = "DMF_254", Broxigar = "TIME_020", Godfrey = "JAIL_509";

		private static List<Card> Deck(params (string id, int count)[] parts) =>
			parts.SelectMany(p => Enumerable.Repeat(Cards.FromId(p.id), p.count)).ToList();

		/// <summary>A deck of 30: the listed cards first, the rest Yetis.</summary>
		private static List<Card> Deck30(params string[] first) =>
			first.Select(Cards.FromId).Concat(Enumerable.Repeat(Cards.FromId(Yeti), 30 - first.Length)).ToList();

		private static Game Start(List<Card> deck1, List<Card> deck2 = null, CardClass p1 = CardClass.WARRIOR, bool mulligan = false)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = p1,
				Player2HeroClass = CardClass.MAGE,
				Player1Deck = deck1,
				Player2Deck = deck2 ?? Deck((Yeti, 30)),
				FillDecks = false,
				Shuffle = false,
				SkipMulligan = !mulligan,
				Logging = false
			});
			game.StartGame();
			if (mulligan)
			{
				Assert.True(game.Process(ChooseTask.Mulligan(game.Player1, new List<int>())));
				Assert.True(game.Process(ChooseTask.Mulligan(game.Player2, new List<int>())));
				game.NextStep = Step.MAIN_BEGIN; // the host ends the mulligan
			}
			return game;
		}

		private static int Count(Controller c, string id) =>
			c.DeckZone.Count(p => p.Card.Id == id) + c.HandZone.Count(p => p.Card.Id == id);

		private static void Ready(Game game)
		{
			game.CurrentPlayer.BaseMana = 10;
			game.CurrentPlayer.UsedMana = 0;
		}

		/// <summary>The card in the hand; if the start-of-turn draw has not brought it yet, moved there from the deck.</summary>
		private static IPlayable FromDeckToHand(Controller c, string id)
		{
			IPlayable inHand = c.HandZone.FirstOrDefault(p => p.Card.Id == id);
			if (inHand != null)
				return inHand;
			IPlayable card = c.DeckZone.First(p => p.Card.Id == id);
			c.DeckZone.Remove(card);
			c.HandZone.Add(card);
			return card;
		}

		private static string HeroPowerId(Controller c) => c.Hero.HeroPower.Card.Id;

		// ---------------- JAIL_384 Chainbreaker Hogger ----------------

		[Fact]
		public void Hogger_FromTheDeck_DuplicatesOtherLegendaryCardsInTheDeckOnly()
		{
			// hand: four Yetis and Mukla (a legendary in the hand is not duplicated); deck: Hogger, Sylvanas, Deathwing
			List<Card> deck = Deck30(Mukla, Yeti, Yeti, Yeti);
			deck[10] = Cards.FromId(Hogger);
			deck[11] = Cards.FromId(Sylvanas);
			deck[12] = Cards.FromId(Deathwing);
			Game game = Start(deck);
			Controller p1 = game.Player1;
			Assert.Equal(2, Count(p1, Sylvanas));
			Assert.Equal(2, Count(p1, Deathwing));
			Assert.Equal(1, Count(p1, Mukla));
			Assert.Equal(1, Count(p1, Hogger));
			Assert.Equal(32, p1.DeckZone.Count + p1.HandZone.Count);
			Assert.Equal(30, game.Player2.DeckZone.Count + game.Player2.HandZone.Count(p => p.Card.Id != "GAME_005"));
		}

		[Fact]
		public void Hogger_FromTheStartingHand_StillDuplicates()
		{
			Game game = Start(Deck30(Hogger, Yeti, Yeti, Yeti, Yeti, Sylvanas));
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == Hogger);
			Assert.Equal(2, Count(game.Player1, Sylvanas));
			Assert.Equal(1, Count(game.Player1, Hogger));
		}

		[Fact]
		public void Hogger_WithoutOtherLegendaries_ChangesNothing()
		{
			Game game = Start(Deck30(Hogger));
			Assert.Equal(30, game.Player1.DeckZone.Count + game.Player1.HandZone.Count);
		}

		[Fact]
		public void Hogger_CloneAfterStart_DoesNotDuplicateAgain()
		{
			Game game = Start(Deck30(Yeti, Yeti, Yeti, Yeti, Hogger, Sylvanas));
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(2, Count(clone.Player1, Sylvanas));
			Assert.Equal(game.Player1.DeckZone.Count, clone.Player1.DeckZone.Count);
		}

		// ---------------- EDR_000 Ysera, Emerald Aspect ----------------

		[Fact]
		public void Ysera_FromTheDeck_BothPlayersMaximumManaIsFifteen_AfterTheMulligan()
		{
			Game game = Start(Deck30(Yeti, Yeti, Yeti, Yeti, Ysera), mulligan: true);
			Assert.Equal(15, game.Player1[GameTag.MAXRESOURCES]);
			Assert.Equal(15, game.Player2[GameTag.MAXRESOURCES]);
			// crystals grow past ten on the next turns
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(11, game.Player1.BaseMana);
			Assert.Equal(11, game.Player1.RemainingMana);
			Assert.Equal(15, game.Player2[GameTag.MAXRESOURCES]);
		}

		[Fact]
		public void Ysera_FromTheStartingHand_BattlecryGainsThreeManaCrystals()
		{
			Game game = Start(Deck30(Ysera));
			Controller p1 = game.Player1;
			Assert.Equal(15, p1[GameTag.MAXRESOURCES]);
			Assert.Equal(15, game.Player2[GameTag.MAXRESOURCES]);
			IPlayable ysera = p1.HandZone.First(p => p.Card.Id == Ysera);
			p1.BaseMana = 10;
			p1.UsedMana = 0;
			CardPlayTestHelper.Play(game, ysera);
			Assert.Equal(13, p1.BaseMana);
			Assert.Equal(4, p1.RemainingMana);
		}

		[Fact]
		public void Ysera_TwoCopies_AddTenAndNoYseraKeepsTheCapAtTen()
		{
			Game two = Start(Deck30(Yeti, Yeti, Yeti, Yeti, Ysera, Ysera));
			Assert.Equal(20, two.Player1[GameTag.MAXRESOURCES]);
			Assert.Equal(20, two.Player2[GameTag.MAXRESOURCES]);
			Game none = Start(Deck30());
			Assert.Equal(10, none.Player1[GameTag.MAXRESOURCES]);
			none.Player1.BaseMana = 10;
			CardPlayTestHelper.PassRound(none);
			Assert.Equal(10, none.Player1.BaseMana);
		}

		[Fact]
		public void Ysera_TemporaryManaAboveTenStillGrows()
		{
			Game game = Start(Deck30(Yeti, Yeti, Yeti, Yeti, Ysera));
			Controller p1 = game.Player1;
			p1.BaseMana = 12;
			p1.UsedMana = 0;
			IPlayable coin = SabberStoneCore.Actions.Generic.DrawCard(p1, Cards.FromId("GAME_005"));
			CardPlayTestHelper.Play(game, coin);
			Assert.Equal(13, p1.RemainingMana);
		}

		[Fact]
		public void Ysera_CloneKeepsTheRaisedMaximum()
		{
			Game game = Start(Deck30(Yeti, Yeti, Yeti, Yeti, Ysera));
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(15, clone.Player1[GameTag.MAXRESOURCES]);
			Assert.Equal(15, clone.Player2[GameTag.MAXRESOURCES]);
		}

		// ---------------- SW_448 Darkbishop Benedictus ----------------

		[Fact]
		public void Benedictus_AllSpellsInTheDeckShadow_EntersShadowform()
		{
			Game game = Start(Deck30(Yeti, Yeti, Yeti, Yeti, Benedictus, MindBlast, MindBlast), p1: CardClass.PRIEST);
			Assert.Equal("EX1_625t", HeroPowerId(game.Player1));
			Ready(game);
			int before = game.Player2.Hero.Health;
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Equal(before - 2, game.Player2.Hero.Health);
		}

		[Fact]
		public void Benedictus_ANonShadowSpellInTheDeck_StaysWithTheHeroPower()
		{
			Game game = Start(Deck30(Yeti, Yeti, Yeti, Yeti, Benedictus, MindBlast, Fireball), p1: CardClass.PRIEST);
			Assert.NotEqual("EX1_625t", HeroPowerId(game.Player1));
		}

		[Fact]
		public void Benedictus_FromTheStartingHand_EntersShadowform()
		{
			Game game = Start(Deck30(Benedictus, Yeti, Yeti, Yeti, Yeti, MindBlast), p1: CardClass.PRIEST);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == Benedictus);
			Assert.Equal("EX1_625t", HeroPowerId(game.Player1));
		}

		[Fact]
		public void Benedictus_CloneAfterStart_KeepsShadowformWithoutRepeating()
		{
			Game game = Start(Deck30(Yeti, Yeti, Yeti, Yeti, Benedictus), p1: CardClass.PRIEST);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal("EX1_625t", HeroPowerId(clone.Player1));
			Assert.Equal(HeroPowerId(game.Player2), HeroPowerId(clone.Player2));
		}

		// ---------------- JAIL_800 Mug'Zee ----------------

		[Fact]
		public void MugZee_NoOtherMinions_GetsMugsHeroPower_Passive()
		{
			Game game = Start(Deck(("CS2_029", 29), (MugZee, 1)), p1: CardClass.SHAMAN);
			Assert.Equal("JAIL_800hp1", HeroPowerId(game.Player1));
			Ready(game);
			Assert.Empty(CardPlayTestHelper.HeroPowerOptions(game));
		}

		[Fact]
		public void MugZee_NoSpells_GetsZeesHeroPower_FromTheStartingHand()
		{
			Game game = Start(Deck30(MugZee), p1: CardClass.SHAMAN);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == MugZee);
			Assert.Equal("JAIL_800hp2", HeroPowerId(game.Player1));
			Ready(game);
			Assert.Empty(CardPlayTestHelper.HeroPowerOptions(game));
		}

		[Fact]
		public void MugZee_MinionsAndSpellsInTheDeck_KeepsTheHeroPower()
		{
			Game game = Start(Deck30(Yeti, Yeti, Yeti, Yeti, MugZee, Fireball), p1: CardClass.SHAMAN);
			Assert.DoesNotContain("JAIL_800", HeroPowerId(game.Player1));
		}

		[Fact]
		public void MugZee_ZeesMight_EveryFifthMinionTriggersItsBattlecryTwice()
		{
			Game game = Start(Deck30(MugZee), p1: CardClass.SHAMAN);
			Controller p1 = game.Player1;
			for (int i = 1; i <= 6; i++)
			{
				Ready(game);
				bool engineer = i >= 5;
				int hand = p1.HandZone.Count;
				CardPlayTestHelper.PlayFromHand(game, engineer ? Engineer : Yeti);
				// Novice Engineer draws once; the fifth minion played draws twice (the played card passes through the hand).
				if (i == 5)
					Assert.Equal(hand + 2, p1.HandZone.Count);
				else if (i == 6)
					Assert.Equal(hand + 1, p1.HandZone.Count);
			}
		}

		[Fact]
		public void MugZee_MugsMagic_FirstMinionEachTurnCostsTwoLess_FromTurnThree()
		{
			Game game = Start(Deck(("CS2_029", 29), (MugZee, 1)), p1: CardClass.SHAMAN);
			Controller p1 = game.Player1;
			// turns 1 and 2: no discount
			IPlayable early = CardPlayTestHelper.Hand(game, Yeti);
			Assert.Equal(4, early.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, early.Cost);
			CardPlayTestHelper.PassRound(game);
			// turn 3
			Ready(game);
			Assert.Equal(2, early.Cost);
			IPlayable second = CardPlayTestHelper.Hand(game, Yeti);
			game.AuraUpdate(); // a card put into the hand directly takes the aura at the next update
			Assert.Equal(2, second.Cost);
			CardPlayTestHelper.Play(game, early);
			Assert.Equal(2, p1.UsedMana);
			Assert.Equal(4, second.Cost);
			// the next turn the first minion is cheaper again
			CardPlayTestHelper.PassRound(game);
			Ready(game);
			Assert.Equal(2, second.Cost);
		}

		// ---------------- JAIL_860 Chef Neth'rek ----------------

		[Fact]
		public void Chef_AllCardsCostThreeOrLess_ManaIsTenAfterFiveTurns()
		{
			Game game = Start(Deck(("CS2_168", 29), (Chef, 1)));
			Controller p1 = game.Player1;
			for (int turn = 2; turn <= 5; turn++)
			{
				CardPlayTestHelper.PassRound(game);
				Assert.Equal(turn, p1.BaseMana);
			}
			CardPlayTestHelper.PassRound(game);
			// the fifth turn has ended: ten crystals instead of six
			Assert.Equal(10, p1.BaseMana);
			Assert.Equal(10, p1.RemainingMana);
			// the opponent's crystals are not touched
			Assert.Equal(5, game.Player2.BaseMana);
		}

		[Fact]
		public void Chef_FromTheStartingHand_WorksToo()
		{
			Game game = Start(Deck(("CS2_168", 29), (Chef, 1)).AsEnumerable().Reverse().ToList());
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == Chef);
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.PassRound(game);
			Assert.Equal(10, game.Player1.BaseMana);
		}

		[Fact]
		public void Chef_ACardCostingFourInTheDeck_DoesNothing()
		{
			Game game = Start(Deck(("CS2_168", 28), (Yeti, 1), (Chef, 1)));
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.PassRound(game);
			Assert.Equal(6, game.Player1.BaseMana);
		}

		[Fact]
		public void Chef_CloneAfterStart_KeepsCountingTheTurns()
		{
			Game game = Start(Deck(("CS2_168", 29), (Chef, 1)));
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.PassRound(game);
			Game clone = game.Clone(resetRandomSeed: false);
			for (int i = 0; i < 2; i++)
				CardPlayTestHelper.PassRound(clone);
			Assert.Equal(10, clone.Player1.BaseMana);
			Assert.Equal(4, game.Player1.BaseMana);
		}

		// ---------------- RLK_214 Souleater's Scythe ----------------

		private static List<Card> ScytheDeck() =>
			Deck30(Scythe, Fireball, Fireball, Fireball).Take(4)
				.Concat(Deck((Yeti, 6), (Croc, 6), (Raptor, 6), (Boar, 6), (Fireball, 2))).ToList();

		[Fact]
		public void Scythe_FromTheStartingHand_ConsumesThreeDifferentMinionsAndLeavesSouls()
		{
			Game game = Start(ScytheDeck(), p1: CardClass.DEMONHUNTER);
			Controller p1 = game.Player1;
			Assert.Contains(p1.HandZone, p => p.Card.Id == Scythe);
			Assert.Equal(30, p1.DeckZone.Count + p1.HandZone.Count);
			Assert.Equal(3, Count(p1, Soul));
			List<IPlayable> consumed = p1.SetasideZone.Where(p => p.Card.Type == CardType.MINION).ToList();
			Assert.Equal(3, consumed.Count);
			Assert.Equal(3, consumed.Select(p => p.Card.Id).Distinct().Count());
		}

		[Fact]
		public void Scythe_Soul_DiscoversOneOfTheConsumedMinions()
		{
			Game game = Start(ScytheDeck(), p1: CardClass.DEMONHUNTER);
			Controller p1 = game.Player1;
			string[] consumed = p1.SetasideZone.Where(p => p.Card.Type == CardType.MINION)
				.Select(p => p.Card.Id).OrderBy(x => x).ToArray();
			IPlayable soul = FromDeckToHand(p1, Soul);
			Ready(game);
			Assert.Equal(1, soul.Cost);
			int hand = p1.HandZone.Count;
			CardPlayTestHelper.Play(game, soul);
			Assert.Equal(consumed, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(x => x).ToArray());
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Contains(picked.Card.Id, consumed);
			Assert.Equal(hand, p1.HandZone.Count);
			Assert.Contains(p1.HandZone, p => p.Card == picked.Card);
		}

		[Fact]
		public void Scythe_FewerThanThreeKindsOfMinions_ConsumesWhatThereIs()
		{
			List<Card> deck = Deck30(Scythe, Fireball, Fireball, Fireball).Take(4)
				.Concat(Deck((Yeti, 13), (Croc, 13))).ToList();
			Game game = Start(deck, p1: CardClass.DEMONHUNTER);
			Controller p1 = game.Player1;
			Assert.Equal(2, Count(p1, Soul));
			Assert.Equal(2, p1.SetasideZone.Count(p => p.Card.Type == CardType.MINION));
		}

		[Fact]
		public void Scythe_CloneAfterStart_DoesNotConsumeAgain()
		{
			Game game = Start(ScytheDeck(), p1: CardClass.DEMONHUNTER);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(3, Count(clone.Player1, Soul));
			Assert.Equal(3, clone.Player1.SetasideZone.Count(p => p.Card.Type == CardType.MINION));
		}

		// ---------------- EDR_845 Hamuul Runetotem ----------------

		[Fact]
		public void Hamuul_EverySpellNature_ImbuesAtStart_AndAgainEveryThreeSpells()
		{
			Game game = Start(Deck30(WildGrowth, WildGrowth, WildGrowth, Hamuul, WildGrowth, WildGrowth, WildGrowth, WildGrowth),
				p1: CardClass.DRUID);
			Controller p1 = game.Player1;
			Assert.Equal(1, p1[GameTag.IMBUE_COUNT]);
			Assert.Equal("EDR_847p", HeroPowerId(p1));
			Ready(game);
			for (int i = 0; i < 2; i++)
			{
				CardPlayTestHelper.Play(game, p1.HandZone.First(p => p.Card.Id == WildGrowth));
				Assert.Equal(1, p1[GameTag.IMBUE_COUNT]);
			}
			CardPlayTestHelper.Play(game, p1.HandZone.First(p => p.Card.Id == WildGrowth));
			Assert.Equal(2, p1[GameTag.IMBUE_COUNT]);
			Ready(game);
			for (int i = 0; i < 3; i++)
			{
				CardPlayTestHelper.PlayFromHand(game, WildGrowth);
				Ready(game);
			}
			Assert.Equal(3, p1[GameTag.IMBUE_COUNT]);
		}

		[Fact]
		public void Hamuul_ANonNatureSpellInTheDeck_DoesNothing()
		{
			Game game = Start(Deck30(Yeti, Yeti, Yeti, Yeti, Hamuul, WildGrowth, Fireball), p1: CardClass.DRUID);
			Controller p1 = game.Player1;
			Assert.Equal(0, p1[GameTag.IMBUE_COUNT]);
			Ready(game);
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.PlayFromHand(game, WildGrowth);
			Assert.Equal(0, p1[GameTag.IMBUE_COUNT]);
		}

		[Fact]
		public void Hamuul_CloneKeepsTheSpellCount()
		{
			Game game = Start(Deck30(Yeti, Yeti, Yeti, Yeti, Hamuul), p1: CardClass.DRUID);
			Ready(game);
			CardPlayTestHelper.PlayFromHand(game, WildGrowth);
			CardPlayTestHelper.PlayFromHand(game, WildGrowth);
			Game clone = game.Clone(resetRandomSeed: false);
			Ready(clone);
			CardPlayTestHelper.PlayFromHand(clone, WildGrowth);
			Assert.Equal(2, clone.Player1[GameTag.IMBUE_COUNT]);
			Assert.Equal(1, game.Player1[GameTag.IMBUE_COUNT]);
		}

		// ---------------- GDB_234 Spore Empress Moldara ----------------

		[Fact]
		public void Moldara_ShufflesSevenSporesIntoTheDeck_BattlecryCastsOne()
		{
			Game game = Start(Deck30(Moldara));
			Controller p1 = game.Player1;
			Assert.Equal(37, p1.DeckZone.Count + p1.HandZone.Count);
			Assert.Equal(7, Count(p1, Spore));
			Ready(game);
			CardPlayTestHelper.Play(game, p1.HandZone.First(p => p.Card.Id == Moldara));
			Assert.Equal(2, p1.BoardZone.Count);
			Minion summoned = p1.BoardZone.First(m => m.Card.Id != Moldara);
			Assert.Equal(CardType.MINION, summoned.Card.Type);
			Assert.Equal(5, summoned.Card.Cost);
		}

		[Fact]
		public void Moldara_FutureSporesSummonTheSameMinion_AlsoInAClone()
		{
			Game game = Start(Deck30(Moldara));
			Controller p1 = game.Player1;
			Ready(game);
			CardPlayTestHelper.Play(game, p1.HandZone.First(p => p.Card.Id == Moldara));
			Card first = p1.BoardZone.First(m => m.Card.Id != Moldara).Card;

			Game clone = game.Clone(resetRandomSeed: false);

			IPlayable spore = FromDeckToHand(p1, Spore);
			Ready(game);
			CardPlayTestHelper.Play(game, spore);
			Assert.Equal(first, p1.BoardZone.Last().Card);
			Assert.Equal(3, p1.BoardZone.Count);

			IPlayable cloneSpore = FromDeckToHand(clone.Player1, Spore);
			Ready(clone);
			CardPlayTestHelper.Play(clone, cloneSpore);
			Assert.Equal(first, clone.Player1.BoardZone.Last().Card);
		}

		[Fact]
		public void Moldara_FromTheDeck_AlsoShufflesSeven()
		{
			List<Card> deck = Deck30(Yeti, Yeti, Yeti, Yeti);
			deck[20] = Cards.FromId(Moldara);
			Game game = Start(deck);
			Assert.Equal(7, Count(game.Player1, Spore));
		}

		// ---------------- DMF_254 C'Thun, the Shattered ----------------

		[Fact]
		public void CThun_BreaksIntoFourPieces_InTheDeck()
		{
			Game game = Start(Deck30(CThun));
			Controller p1 = game.Player1;
			Assert.DoesNotContain(p1.HandZone, p => p.Card.Id == CThun);
			Assert.DoesNotContain(p1.DeckZone, p => p.Card.Id == CThun);
			foreach (string piece in new[] { "DMF_254t3", "DMF_254t4", "DMF_254t5", "DMF_254t7" })
				Assert.Equal(1, Count(p1, piece));
			Assert.Equal(33, p1.DeckZone.Count + p1.HandZone.Count);
		}

		[Fact]
		public void CThun_FromTheDeck_AlsoBreaks()
		{
			List<Card> deck = Deck30(Yeti, Yeti, Yeti, Yeti);
			deck[15] = Cards.FromId(CThun);
			Game game = Start(deck);
			Assert.Equal(0, Count(game.Player1, CThun));
			Assert.Equal(1, Count(game.Player1, "DMF_254t3"));
		}

		[Fact]
		public void CThun_PlayingAllFourPieces_BringsCThunBackToTheHand()
		{
			Game game = Start(Deck30(CThun));
			Controller p1 = game.Player1;
			Controller p2 = game.Player2;
			int enemyHealth = p2.Hero.Health;

			Ready(game);
			CardPlayTestHelper.Play(game, FromDeckToHand(p1, "DMF_254t3")); // Eye: 7 damage split among enemies
			Assert.Equal(enemyHealth - 7, p2.Hero.Health);
			Assert.Equal(0, Count(p1, CThun));

			Ready(game);
			Minion enemy = CardPlayTestHelper.Board(p2, Yeti);
			CardPlayTestHelper.Play(game, FromDeckToHand(p1, "DMF_254t4")); // Heart: 3 damage to all minions
			Assert.Equal(3, enemy.Damage);

			Ready(game);
			CardPlayTestHelper.Play(game, FromDeckToHand(p1, "DMF_254t5")); // Body: a 6/6 Taunt
			Minion body = p1.BoardZone.Single();
			Assert.Equal("DMF_254t5t", body.Card.Id);
			Assert.True(body.HasTaunt);
			Assert.Equal(6, body.AttackDamage);
			Assert.Equal(0, Count(p1, CThun));

			Ready(game);
			CardPlayTestHelper.Play(game, FromDeckToHand(p1, "DMF_254t7"), enemy); // Maw: destroy a minion
			Assert.Empty(p2.BoardZone);
			Assert.Equal(1, Count(p1, CThun));
		}

		[Fact]
		public void CThun_Battlecry_ThirtyDamageSplitAmongAllEnemies()
		{
			Game game = Start(Deck30());
			Controller p1 = game.Player1;
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Yeti);
			Ready(game);
			CardPlayTestHelper.PlayFromHand(game, CThun);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Equal(5, game.Player2.Hero.Health); // the Yeti soaks 5, the hero 25
			Assert.Single(p1.BoardZone);
		}

		// ---------------- TIME_020 Broxigar ----------------

		[Fact]
		public void Broxigar_FromTheDeck_Disappears_WithAxeAndPortalInTheDeck()
		{
			List<Card> deck = Deck30(Yeti, Yeti, Yeti, Yeti);
			deck[14] = Cards.FromId(Broxigar);
			Game game = Start(deck);
			Controller p1 = game.Player1;
			Assert.Equal(0, Count(p1, Broxigar));
			Assert.Contains(p1.SetasideZone, p => p.Card.Id == Broxigar);
			Assert.Equal(1, Count(p1, "TIME_020t1"));
			Assert.Equal(1, Count(p1, "TIME_020t2"));
		}

		[Fact]
		public void Broxigar_FromTheStartingHand_Disappears()
		{
			Game game = Start(Deck30(Broxigar));
			Controller p1 = game.Player1;
			Assert.DoesNotContain(p1.HandZone, p => p.Card.Id == Broxigar);
			Assert.Contains(p1.SetasideZone, p => p.Card.Id == Broxigar);
		}

		[Fact]
		public void Broxigar_Portal_SummonsADemonForTheOpponent_WhoseDeathDrawsAndShufflesTheNextPortal()
		{
			Game game = Start(Deck30(Broxigar));
			Controller p1 = game.Player1;
			Ready(game);
			IPlayable portal = FromDeckToHand(p1, "TIME_020t2");
			Assert.Equal(0, portal.Cost);
			CardPlayTestHelper.Play(game, portal);
			Minion demon = Assert.Single(game.Player2.BoardZone);
			Assert.Equal("TIME_020t2t", demon.Card.Id);
			Assert.Equal(1, demon.AttackDamage);
			Assert.Equal(1, demon.Health);
			Assert.Empty(p1.BoardZone);

			// P1 hero kills it with a weapon: the opponent of the demon's side draws and gets the next Portal
			Ready(game);
			CardPlayTestHelper.PlayFromHand(game, WarAxe);
			int hand = p1.HandZone.Count;
			int deck = p1.DeckZone.Count;
			CardPlayTestHelper.Attack(game, p1.Hero, demon);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Equal(hand + 1, p1.HandZone.Count);
			Assert.Equal(deck - 1 + 1, p1.DeckZone.Count);
			Assert.Equal(1, p1.DeckZone.Count(p => p.Card.Id == "TIME_020t3"));
		}

		[Theory]
		[InlineData("TIME_020t3", "TIME_020t3t", 2)]
		[InlineData("TIME_020t4", "TIME_020t4t", 3)]
		public void Broxigar_LaterPortals_SummonStrongerDemons(string portalId, string demonId, int attack)
		{
			Game game = Start(Deck30(Broxigar));
			Controller p1 = game.Player1;
			Ready(game);
			CardPlayTestHelper.PlayFromHand(game, portalId);
			Minion demon = Assert.Single(game.Player2.BoardZone);
			Assert.Equal(demonId, demon.Card.Id);
			Assert.Equal(attack, demon.AttackDamage);
			Assert.Equal(1, demon.Health);
		}

		[Fact]
		public void Broxigar_FourSuccessivePortals_ReturnsWithCharge()
		{
			Game game = Start(Deck30(Broxigar), p1: CardClass.DEMONHUNTER);
			Controller player = game.Player1;
			Ready(game);
			for (int n = 1; n <= 4; n++)
			{
				string portal = "TIME_020t" + (n + 1);
				Assert.Equal(1, Count(player, portal));
				Assert.Contains(player.SetasideZone, p => p.Card.Id == Broxigar);
				CardPlayTestHelper.Play(game, FromDeckToHand(player, portal));
				Minion demon = Assert.Single(game.Player2.BoardZone);
				Assert.Equal(portal + "t", demon.Card.Id);
				Assert.Equal(n, demon.AttackDamage);
				Assert.Equal(1, demon.Health);
				CardPlayTestHelper.PlayFromHand(game, "CS2_008", demon);
				Assert.Empty(game.Player2.BoardZone);
			}
			IPlayable back = Assert.Single(player.HandZone, p => p.Card.Id == Broxigar);
			Assert.Equal(2, back.Cost);
			CardPlayTestHelper.Play(game, back);
			CardPlayTestHelper.Attack(game, Assert.Single(player.BoardZone), game.Player2.Hero);
			Assert.Equal(18, game.Player2.Hero.Health);
		}

		[Fact]
		public void Broxigar_FinalPortal_ItsDemonDying_BringsBroxigarBackToTheHand()
		{
			Game game = Start(Deck30(Broxigar));
			Controller p1 = game.Player1;
			Assert.Contains(p1.SetasideZone, p => p.Card.Id == Broxigar);
			Ready(game);
			CardPlayTestHelper.PlayFromHand(game, "TIME_020t5");
			Minion demon = Assert.Single(game.Player2.BoardZone);
			Assert.Equal("TIME_020t5t", demon.Card.Id);
			Assert.Equal(4, demon.AttackDamage);
			Assert.Equal(0, Count(p1, Broxigar));

			Ready(game);
			CardPlayTestHelper.PlayFromHand(game, WarAxe);
			CardPlayTestHelper.Attack(game, p1.Hero, demon);
			IPlayable back = Assert.Single(p1.HandZone, p => p.Card.Id == Broxigar);
			Assert.Equal(2, back.Cost);
			Assert.DoesNotContain(p1.SetasideZone, p => p.Card.Id == Broxigar);
		}

		[Fact]
		public void Broxigar_Axe_AfterTheHeroKillsAMinion_DrawsAPortal()
		{
			Game game = Start(Deck30(Broxigar));
			Controller p1 = game.Player1;
			Ready(game);
			// put the First Portal back on top of the deck
			IPlayable portal = p1.DeckZone.First(p => p.Card.Id == "TIME_020t2");
			p1.DeckZone.Remove(portal);
			p1.DeckZone.Add(portal);
			IPlayable axe = FromDeckToHand(p1, "TIME_020t1");
			Assert.Equal(3, axe.Cost);
			CardPlayTestHelper.Play(game, axe);
			Assert.NotNull(p1.Hero.Weapon);
			Assert.Equal(3, p1.Hero.Weapon.AttackDamage);
			Assert.Equal(2, p1.Hero.Weapon.Durability);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Boar);
			int hand = p1.HandZone.Count;
			p1.Hero.Damage = 5;
			CardPlayTestHelper.Attack(game, p1.Hero, enemy);
			Assert.Equal(hand + 1, p1.HandZone.Count);
			Assert.Contains(p1.HandZone, p => p.Card.Id == "TIME_020t2");
			Assert.Equal(27, p1.Hero.Health); // Lifesteal heals 3, the Boar hits for 1
		}

		[Fact]
		public void Broxigar_Axe_AttackingTheEnemyHero_DrawsNothing()
		{
			Game game = Start(Deck30(Broxigar));
			Controller p1 = game.Player1;
			Ready(game);
			CardPlayTestHelper.Play(game, FromDeckToHand(p1, "TIME_020t1"));
			int hand = p1.HandZone.Count;
			CardPlayTestHelper.Attack(game, p1.Hero, game.Player2.Hero);
			Assert.Equal(hand, p1.HandZone.Count);
		}

		[Fact]
		public void Broxigar_CloneAfterStart_KeepsHimAside()
		{
			Game game = Start(Deck30(Broxigar));
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Contains(clone.Player1.SetasideZone, p => p.Card.Id == Broxigar);
			Assert.Equal(0, Count(clone.Player1, Broxigar));
		}

		// ---------------- JAIL_509 Godfrey the Betrayer ----------------

		private static void FillHand(Game game)
		{
			Controller p1 = game.Player1;
			while (p1.HandZone.Count < 10)
				p1.HandZone.Add(Entity.FromCard(p1, Cards.FromId(Murloc)));
		}

		[Fact]
		public void Godfrey_OverdrawnCard_ReturnsWhenThereIsSpace_AtOneLess()
		{
			List<Card> deck = Deck30(Yeti, Yeti, Yeti, Yeti);
			deck[10] = Cards.FromId(Godfrey);
			Game game = Start(deck);
			Controller p1 = game.Player1;
			FillHand(game);
			// the top of the deck is the next draw; make it a Yeti
			Assert.Equal(Yeti, p1.DeckZone.TopCard.Card.Id);
			int graveyard = p1.GraveyardZone.Count;
			CardPlayTestHelper.PassRound(game);
			// the draw of the new turn found a full hand: the card is burned and kept aside
			Assert.Equal(10, p1.HandZone.Count);
			Assert.Equal(graveyard + 1, p1.GraveyardZone.Count);
			Assert.Contains(p1.SetasideZone, p => p.Card.Id == Yeti);

			Ready(game);
			IPlayable murloc = p1.HandZone.First(p => p.Card.Id == Murloc);
			CardPlayTestHelper.Play(game, murloc);
			Assert.Equal(10, p1.HandZone.Count);
			IPlayable back = p1.HandZone.Last();
			Assert.Equal(Yeti, back.Card.Id);
			Assert.Equal(3, back.Cost);
			Assert.DoesNotContain(p1.SetasideZone, p => p.Card.Id == Yeti);
		}

		[Fact]
		public void Godfrey_ReturnsInOrder_AsSpaceAppears()
		{
			List<Card> deck = Deck30(Yeti, Yeti, Yeti, Yeti);
			deck[10] = Cards.FromId(Godfrey);
			Game game = Start(deck);
			Controller p1 = game.Player1;
			FillHand(game);
			CardPlayTestHelper.PassRound(game);
			FillHand(game);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, p1.SetasideZone.Count(p => p.Card.Id == Yeti));
			Ready(game);
			CardPlayTestHelper.Play(game, p1.HandZone.First(p => p.Card.Id == Murloc));
			Assert.Equal(10, p1.HandZone.Count);
			Assert.Equal(1, p1.SetasideZone.Count(p => p.Card.Id == Yeti));
			CardPlayTestHelper.Play(game, p1.HandZone.First(p => p.Card.Id == Murloc));
			Assert.Equal(0, p1.SetasideZone.Count(p => p.Card.Id == Yeti));
			Assert.Equal(2, p1.HandZone.Count(p => p.Card.Id == Yeti && p.Cost == 3));
		}

		[Fact]
		public void Godfrey_FromTheStartingHand_Works_WithoutHimOverdrawnCardsStayBurned()
		{
			Game with = Start(Deck30(Godfrey));
			Assert.Contains(with.Player1.HandZone, p => p.Card.Id == Godfrey);
			FillHand(with);
			CardPlayTestHelper.PassRound(with);
			Assert.Contains(with.Player1.SetasideZone, p => p.Card.Id == Yeti);

			Game without = Start(Deck30());
			FillHand(without);
			CardPlayTestHelper.PassRound(without);
			Assert.DoesNotContain(without.Player1.SetasideZone, p => p.Card.Id == Yeti);
		}

		[Fact]
		public void Godfrey_CloneKeepsTheStoredCards()
		{
			List<Card> deck = Deck30(Yeti, Yeti, Yeti, Yeti);
			deck[10] = Cards.FromId(Godfrey);
			Game game = Start(deck);
			FillHand(game);
			CardPlayTestHelper.PassRound(game);
			Game clone = game.Clone(resetRandomSeed: false);
			Controller c1 = clone.Player1;
			Ready(clone);
			CardPlayTestHelper.Play(clone, c1.HandZone.First(p => p.Card.Id == Murloc));
			Assert.Equal(3, c1.HandZone.Last().Cost);
			Assert.Contains(game.Player1.SetasideZone, p => p.Card.Id == Yeti);
		}
	}
}
