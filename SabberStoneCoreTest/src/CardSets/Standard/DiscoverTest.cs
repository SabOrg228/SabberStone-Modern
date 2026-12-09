// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// family B: Discover, pools and long-lasting effects (Symphony of Sins, Alter Time, Vast Wisdom,
	/// Lifebinder's Gift, Infinitize the Maxitude, Spirit of the Badlands, Blood Draw, Marin the Manager,
	/// Tamsin's Phylactery, Amalgam of the Deep, Runes of Darkness, Soul Searching, Rangari Scout, Storm the Gates).
	/// Public path: Options() -> Game.Process(); explicit decks, empty hands, 10 mana, Wild format (FixtureGameBuilder fixture).
	/// Discover pools are checked against the whole Wild pool of the game, not a narrowed list.
	/// </summary>
	public class DiscoverTest
	{
		private const string Yeti = "CS2_182";             // Chillwind Yeti 4/5, 4 mana
		private const string LeperGnome = "EX1_029";       // Deathrattle: 2 damage to the enemy hero
		private const string Murloc = "CS2_168";           // Murloc Raider 2/1 Murloc
		private const string Crocolisk = "CS2_120";        // River Crocolisk 2/3 Beast
		private const string ZombieChow = "FP1_001";       // 2/3 Undead
		private const string WarGolem = "CS2_186";         // 7 mana 7/7

		private static readonly string[] Movements =
			{ "ETC_085t", "ETC_085t2", "ETC_085t3", "ETC_085t4", "ETC_085t6", "ETC_085t7", "ETC_085t8" };

		private static Game NewGame(CardClass p1, CardClass p2 = CardClass.PRIEST, int seed = 251952)
		{
			Game g = FixtureGameBuilder.NewGame(p1, p2, seed);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 20).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 20).ToArray());
			return g;
		}

		private static int Cost(Game g, IPlayable p)
		{
			g.AuraUpdate();
			return p.Cost;
		}

		private static Card[] Offers(Game g) => CardPlayTestHelper.ChoiceCards(g);

		private static void AssertDistinct(Card[] offers, int count = 3)
		{
			Assert.Equal(count, offers.Length);
			Assert.Equal(count, offers.Select(o => o.Id).Distinct().Count());
		}

		/// <summary>Native pool: Wild cards of the format, the hero class and neutrals.</summary>
		private static void AssertInPool(Game g, Card[] offers, System.Func<Card, bool> filter, CardClass hero)
		{
			HashSet<string> pool = new HashSet<string>(Cards.FormatTypeCards(g.FormatType)
				.Where(c => filter(c) && Cards.IsClassOrNeutral(c, hero)).Select(c => c.Id));
			foreach (Card o in offers)
				Assert.True(pool.Contains(o.Id), $"{o.Id} is not in the native pool");
		}

		private static List<Card> Hand(Game g) => g.Player1.HandZone.Select(p => p.Card).ToList();

		// ---------------- ETC_085 Symphony of Sins ----------------

		[Fact]
		public void SymphonyOfSins_Discover_OffersThreeDistinctMovements()
		{
			Game g = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(g, "ETC_085");
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			Assert.All(offers, o => Assert.Contains(o.Id, Movements));
			Assert.Equal(5, g.Player1.UsedMana);
		}

		[Fact]
		public void SymphonyOfSins_Pick_PlaysItAndShufflesTheOtherSixIntoTheDeck()
		{
			Game g = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(g, "ETC_085");
			Card pickedCard = Offers(g)[1];
			CardPlayTestHelper.Pick(g, 1);
			Assert.Null(g.Player1.Choice);
			foreach (string id in Movements)
				Assert.Equal(id == pickedCard.Id ? 0 : 1, CardPlayTestHelper.Count(g.Player1.DeckZone, id) + CardPlayTestHelper.Count(g.Player1.HandZone, id));
			Assert.Equal(6, Movements.Count(id => id != pickedCard.Id && CardPlayTestHelper.Count(g.Player1.DeckZone, id) == 1));
		}

		[Fact]
		public void MovementOfEnvy_RemovesTheTopSixCardsOfTheOpponentDeck()
		{
			Game g = NewGame(CardClass.WARLOCK);
			string[] ids = { "CS2_168", "CS2_118", "CS2_119", "CS2_201", "CS2_186", Yeti, LeperGnome, Crocolisk };
			CardPlayTestHelper.Deck(g.Player2, ids);
			CardPlayTestHelper.PlayFromHand(g, "ETC_085t");
			Assert.Equal(new[] { "CS2_168", "CS2_118" }, g.Player2.DeckZone.Select(p => p.Card.Id).ToArray());
			Assert.Equal(3, g.Player1.UsedMana);
		}

		[Fact]
		public void MovementOfPride_DrawsTheHighestCostMinionAndReducesItsCostBySix()
		{
			Game g = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(g.Player1, Yeti, WarGolem, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "ETC_085t2");
			Assert.Equal(new[] { WarGolem }, Hand(g).Select(c => c.Id).ToArray());
			Assert.Equal(1, Cost(g, g.Player1.HandZone[0]));
			Assert.Equal(2, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void MovementOfWrath_DealsSixToAllCharacters()
		{
			Game g = NewGame(CardClass.WARLOCK);
			Minion mine = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion theirs = CardPlayTestHelper.Board(g.Player2, WarGolem);
			CardPlayTestHelper.PlayFromHand(g, "ETC_085t3");
			Assert.Equal(6, g.Player1.Hero.Damage);
			Assert.Equal(6, g.Player2.Hero.Damage);
			Assert.True(mine.IsDead || mine.Zone is GraveyardZone);
			Assert.Equal(6, theirs.Damage);
		}

		[Fact]
		public void MovementOfGluttony_BuffsOneMinionInHandDeckAndBattlefieldByPlusSixPlusSix()
		{
			Game g = NewGame(CardClass.WARLOCK);
			Minion board1 = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion board2 = CardPlayTestHelper.Board(g.Player1, Yeti);
			IPlayable hand1 = CardPlayTestHelper.Hand(g, Yeti);
			IPlayable hand2 = CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "ETC_085t4");
			Assert.Equal(1, new[] { board1, board2 }.Count(m => m.AttackDamage == 10 && m.Health == 11));
			Assert.Equal(1, new[] { board1, board2 }.Count(m => m.AttackDamage == 4 && m.Health == 5));
			Assert.Equal(1, new[] { hand1, hand2 }.Count(m => ((Minion)m).AttackDamage == 10 && ((Minion)m).Health == 11));
			Assert.Equal(1, g.Player1.DeckZone.Count(m => ((Minion)m).AttackDamage == 10 && ((Minion)m).Health == 11));
			Assert.Equal(19, g.Player1.DeckZone.Count(m => ((Minion)m).AttackDamage == 4));
		}

		[Fact]
		public void MovementOfDesire_DealsSixToTheEnemyHeroAndHealsBySix()
		{
			Game g = NewGame(CardClass.WARLOCK);
			g.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(g, "ETC_085t6");
			Assert.Equal(6, g.Player2.Hero.Damage);
			Assert.Equal(4, g.Player1.Hero.Damage);
		}

		[Fact]
		public void MovementOfGreed_DrawsSixCards()
		{
			Game g = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(g, "ETC_085t7");
			Assert.Equal(6, g.Player1.HandZone.Count);
			Assert.Equal(14, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void MovementOfSloth_SummonsASixSixDemonWithTauntAndReborn()
		{
			Game g = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(g, "ETC_085t8");
			var demon = (Minion)g.Player1.BoardZone.Single();
			Assert.Equal("ETC_t8t", demon.Card.Id);
			Assert.Equal(6, demon.AttackDamage);
			Assert.Equal(6, demon.Health);
			Assert.True(demon.HasTaunt);
			Assert.Equal(1, demon[GameTag.REBORN]);
			Assert.True(demon.Card.IsRace(Race.DEMON));
		}

		// ---------------- TIME_857 Alter Time ----------------

		[Fact]
		public void AlterTime_TwoDiscoversOfArcaneSpellsFromThePast_EachCostsTwoLess()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "TIME_857");
			var standard = new HashSet<string>(Cards.AllStandard.Select(c => c.Id));
			System.Func<Card, bool> past = c => c.Type == CardType.SPELL && c[GameTag.SPELL_SCHOOL] == 1 && !standard.Contains(c.Id);
			Card[] first = Offers(g);
			AssertDistinct(first);
			AssertInPool(g, first, past, CardClass.MAGE);
			IPlayable a = CardPlayTestHelper.Pick(g, 0);
			Card[] second = Offers(g);
			AssertDistinct(second);
			AssertInPool(g, second, past, CardClass.MAGE);
			IPlayable b = CardPlayTestHelper.Pick(g, 2);
			Assert.Null(g.Player1.Choice);
			Assert.Equal(new[] { a, b }, g.Player1.HandZone.ToArray());
			Assert.Equal(System.Math.Max(0, a.Card.Cost - 2), Cost(g, a));
			Assert.Equal(System.Math.Max(0, b.Card.Cost - 2), Cost(g, b));
			Assert.Equal(4, g.Player1.UsedMana);
		}

		[Fact]
		public void AlterTime_PicksCostExactlyTwoLessAndUnpickedStayOut()
		{
			var standard = new HashSet<string>(Cards.AllStandard.Select(c => c.Id));
			System.Func<Card, bool> past = c => c.Type == CardType.SPELL && c[GameTag.SPELL_SCHOOL] == 1 && !standard.Contains(c.Id);
			bool exact = false;
			for (int seed = 251952; seed < 251952 + 60 && !exact; seed++)
			{
				Game g = NewGame(CardClass.MAGE, CardClass.PRIEST, seed);
				CardPlayTestHelper.PlayFromHand(g, "TIME_857");
				Card[] first = Offers(g);
				Assert.All(first, o => Assert.True(past(o) && Cards.IsClassOrNeutral(o, CardClass.MAGE), o.Id));
				int i1 = System.Array.FindIndex(first, c => c.Cost >= 2);
				if (i1 < 0)
					continue;
				IPlayable a = CardPlayTestHelper.Pick(g, i1);
				Card[] second = Offers(g);
				Assert.All(second, o => Assert.True(past(o) && Cards.IsClassOrNeutral(o, CardClass.MAGE), o.Id));
				int i2 = System.Array.FindIndex(second, c => c.Cost >= 2);
				if (i2 < 0)
					continue;
				IPlayable b = CardPlayTestHelper.Pick(g, i2);
				Assert.Equal(2, g.Player1.HandZone.Count);
				Assert.Equal(a.Card.Cost - 2, Cost(g, a));
				Assert.Equal(b.Card.Cost - 2, Cost(g, b));
				foreach (IPlayable p in g.Player1.HandZone)
					Assert.True(p.Id == a.Id || p.Id == b.Id);
				Assert.Equal(1, first.Count(o => o.Id == a.Card.Id));
				exact = true;
			}
			Assert.True(exact);
		}

		// ---------------- RLK_546 Vast Wisdom ----------------

		[Fact]
		public void VastWisdom_TwoDiscoversOfCheapSpells_SwapsTheirCosts()
		{
			bool checkedDifferent = false;
			for (int seed = 251952; seed < 251952 + 40 && !checkedDifferent; seed++)
			{
				Game g = NewGame(CardClass.MAGE, CardClass.PRIEST, seed);
				CardPlayTestHelper.PlayFromHand(g, "RLK_546");
				Card[] first = Offers(g);
				AssertDistinct(first);
				AssertInPool(g, first, c => c.Type == CardType.SPELL && c.Cost <= 3, CardClass.MAGE);
				IPlayable a = CardPlayTestHelper.Pick(g, 0);
				Card[] second = Offers(g);
				AssertDistinct(second);
				AssertInPool(g, second, c => c.Type == CardType.SPELL && c.Cost <= 3, CardClass.MAGE);
				int index = System.Array.FindIndex(second, c => c.Cost != a.Card.Cost);
				if (index < 0)
					continue;
				IPlayable b = CardPlayTestHelper.Pick(g, index);
				Assert.Equal(b.Card.Cost, Cost(g, a));
				Assert.Equal(a.Card.Cost, Cost(g, b));
				Assert.Equal(2, g.Player1.UsedMana);
				checkedDifferent = true;
			}
			Assert.True(checkedDifferent);
		}

		[Fact]
		public void VastWisdom_EqualCosts_StayEqual()
		{
			for (int seed = 251952; seed < 251952 + 80; seed++)
			{
				Game g = NewGame(CardClass.MAGE, CardClass.PRIEST, seed);
				CardPlayTestHelper.PlayFromHand(g, "RLK_546");
				IPlayable a = CardPlayTestHelper.Pick(g, 0);
				int index = System.Array.FindIndex(Offers(g), c => c.Cost == a.Card.Cost);
				if (index < 0)
					continue;
				IPlayable b = CardPlayTestHelper.Pick(g, index);
				Assert.Equal(a.Card.Cost, Cost(g, a));
				Assert.Equal(a.Card.Cost, Cost(g, b));
				return;
			}
			Assert.Fail("no seed offered equal costs");
		}

		// ---------------- TTN_955 Lifebinder's Gift ----------------

		[Fact]
		public void LifebindersGift_FirstOption_GetsTwoRandomNatureSpells()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, "TTN_955", null, 1);
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.Equal(4, p.Card[GameTag.SPELL_SCHOOL]);
			});
		}

		[Fact]
		public void LifebindersGift_SecondOption_ReducesTheCostOfSpellsInHandByOne()
		{
			Game g = NewGame(CardClass.DRUID);
			IPlayable fireball = CardPlayTestHelper.Hand(g, "CS2_029");
			IPlayable bolt = CardPlayTestHelper.Hand(g, "CS2_024");
			IPlayable yeti = CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TTN_955", null, 2);
			Assert.Equal(3, Cost(g, fireball));
			Assert.Equal(1, Cost(g, bolt));
			Assert.Equal(4, Cost(g, yeti));
			Assert.Equal(3, g.Player1.HandZone.Count);
		}

		// ---------------- ETC_206 Infinitize the Maxitude ----------------

		[Fact]
		public void Infinitize_DiscoversASpellThatCostsOneLess()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "ETC_206");
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			AssertInPool(g, offers, c => c.Type == CardType.SPELL, CardClass.MAGE);
			int index = System.Array.FindIndex(offers, c => c.Cost >= 1);
			IPlayable picked = CardPlayTestHelper.Pick(g, index);
			Assert.Equal(picked.Card.Cost - 1, Cost(g, picked));
		}

		[Fact]
		public void Infinitize_FinaleReturnsItToTheHandAtTheEndOfTheTurn()
		{
			Game g = NewGame(CardClass.MAGE);
			g.Player1.BaseMana = 2;
			IPlayable spell = CardPlayTestHelper.PlayFromHand(g, "ETC_206");
			CardPlayTestHelper.Pick(g, 0);
			int hand = g.Player1.HandZone.Count;
			Assert.Equal(0, CardPlayTestHelper.Count(g.Player1.HandZone, "ETC_206"));
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(hand + 1, g.Player1.HandZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.HandZone, "ETC_206"));
			Assert.Equal(2, Cost(g, g.Player1.HandZone.Single(p => p.Card.Id == "ETC_206")));
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.HandZone, "ETC_206"));   // the enchantment ended with that turn
		}

		[Fact]
		public void Infinitize_WithoutFinale_DoesNotReturn()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "ETC_206");
			CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(0, CardPlayTestHelper.Count(g.Player1.HandZone, "ETC_206"));
		}

		// ---------------- WW_337 Spirit of the Badlands ----------------

		private static Game GameWithDeck(List<Card> deck)
		{
			var g = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.PALADIN,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = deck,
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			g.StartGame();
			g.Player1.BaseMana = 10;
			CardPlayTestHelper.Clear(g.Player1.HandZone);
			return g;
		}

		private static List<Card> UniqueDeck() => Cards.AllWild
			.Where(c => c.Type == CardType.MINION && c.Collectible && c.Cost <= 3 && c.Class == CardClass.NEUTRAL)
			.OrderBy(c => c.Id).Take(30).ToList();

		[Fact]
		public void SpiritOfTheBadlands_DeckWithoutDuplicates_GetsAMirage()
		{
			List<Card> deck = UniqueDeck();
			Assert.Equal(30, deck.Count);
			Game g = GameWithDeck(deck);
			CardPlayTestHelper.PlayFromHand(g, "WW_337");
			Assert.Equal(new[] { "WW_337t" }, Hand(g).Select(c => c.Id).ToArray());
		}

		[Fact]
		public void SpiritOfTheBadlands_DeckWithADuplicate_GetsNothing()
		{
			List<Card> deck = UniqueDeck();
			deck[29] = deck[0];
			Game g = GameWithDeck(deck);
			CardPlayTestHelper.PlayFromHand(g, "WW_337");
			Assert.Empty(g.Player1.HandZone);
		}

		[Fact]
		public void Mirage_AtTheStartOfEveryOwnTurn_TurnsIntoAMinionOfTheDeck()
		{
			Game g = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(g.Player1, Yeti, WarGolem);
			IPlayable mirage = CardPlayTestHelper.Hand(g, "WW_337t");
			Assert.Equal(0, Cost(g, mirage));
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal("WW_337t", mirage.Card.Id);   // the opponent's turn start does not count
			CardPlayTestHelper.EndTurn(g);
			IPlayable changed = g.IdEntityDic[mirage.Id];   // Mirage is not a minion: the change creates a new entity under the same id
			Assert.Contains(changed.Card.Id, new[] { Yeti, WarGolem });
			Assert.Equal(CardType.MINION, changed.Card.Type);
			Assert.Contains(g.Player1.HandZone, p => ReferenceEquals(p, changed));
		}

		[Fact]
		public void Mirage_WithoutMinionsInTheDeck_StaysAMirage()
		{
			Game g = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(g.Player1, "CS2_029", "CS2_029");
			IPlayable mirage = CardPlayTestHelper.Hand(g, "WW_337t");
			CardPlayTestHelper.PassRound(g);
			Assert.Equal("WW_337t", mirage.Card.Id);
		}

		[Fact]
		public void Mirage_OncePlayedAsAMinion_StopsTransforming()
		{
			Game g = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(g.Player1, Yeti, Yeti);
			IPlayable mirage = CardPlayTestHelper.Hand(g, "WW_337t");
			CardPlayTestHelper.PassRound(g);
			mirage = g.IdEntityDic[mirage.Id];   // Mirage is not a minion: the change creates a new entity under the same id
			Assert.Equal(Yeti, mirage.Card.Id);
			CardPlayTestHelper.Play(g, mirage);
			Assert.Contains(g.Player1.BoardZone, m => m.Id == mirage.Id);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(Yeti, g.IdEntityDic[mirage.Id].Card.Id);
		}

		// ---------------- TIME_612 Blood Draw ----------------

		[Fact]
		public void BloodDraw_CostsHealthInsteadOfMana_AndDiscoversASpell()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(g, "TIME_612");
			Assert.Equal(3, g.Player1.Hero.Damage);
			Assert.Equal(0, g.Player1.UsedMana);
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			AssertInPool(g, offers, c => c.Type == CardType.SPELL, CardClass.DEATHKNIGHT);
			IPlayable picked = CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(picked.Card.Cost, Cost(g, picked));
		}

		[Fact]
		public void BloodDraw_EnoughHealth_PaysExactlyItsCostInHealthAndNotMana()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			int cost = Cards.FromId("TIME_612").Cost;
			g.Player1.Hero.Damage = 10;
			int health = g.Player1.Hero.Health;
			IPlayable draw = CardPlayTestHelper.Hand(g, "TIME_612");
			Assert.NotNull(CardPlayTestHelper.PlayOption(g, draw));
			CardPlayTestHelper.Play(g, draw);
			Assert.Equal(health - cost, g.Player1.Hero.Health);
			Assert.Equal(10 + cost, g.Player1.Hero.Damage);
			Assert.Equal(0, g.Player1.UsedMana);
			Assert.NotNull(g.Player1.Choice);
			Assert.Equal(3, Offers(g).Length);
			Assert.All(g.Player1.Options(), o => Assert.Equal(PlayerTaskType.CHOOSE, o.PlayerTaskType));
		}

		[Fact]
		public void BloodDraw_NeedsMoreHealthThanItsCost()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			IPlayable draw = CardPlayTestHelper.Hand(g, "TIME_612");
			g.Player1.Hero.Damage = 28;   // 2 Health left, the cost is 3
			Assert.Null(CardPlayTestHelper.PlayOption(g, draw));
			g.Player1.Hero.Damage = 26;   // 4 Health left
			Assert.NotNull(CardPlayTestHelper.PlayOption(g, draw));
		}

		// ---------------- VAC_702 Marin the Manager ----------------

		[Fact]
		public void Marin_ChoosesOneTreasureAndShufflesTheOtherThreeIntoTheDeck()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(g, "VAC_702");
			Card[] offers = Offers(g);
			Assert.Equal(new[] { "VAC_702t", "VAC_702t2", "VAC_702t3", "VAC_702t4" }, offers.Select(o => o.Id).OrderBy(i => i).ToArray());
			string picked = offers[2].Id;
			CardPlayTestHelper.Pick(g, 2);
			Assert.Equal(new[] { picked }, Hand(g).Select(c => c.Id).ToArray());
			Assert.Equal(23, g.Player1.DeckZone.Count);
			foreach (string id in new[] { "VAC_702t", "VAC_702t2", "VAC_702t3", "VAC_702t4" })
				Assert.Equal(id == picked ? 0 : 1, CardPlayTestHelper.Count(g.Player1.DeckZone, id));
		}

		[Fact]
		public void ZarogsCrown_DiscoversALegendaryMinionAndSummonsTwoCopies()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(g, "VAC_702t");
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			AssertInPool(g, offers, c => c.Type == CardType.MINION && c.Rarity == Rarity.LEGENDARY, CardClass.WARRIOR);
			IPlayable picked = CardPlayTestHelper.Pick(g, 1);
			Assert.Equal(new[] { picked }, g.Player1.HandZone.ToArray());
			Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id == picked.Card.Id));
		}

		[Fact]
		public void TolinsGoblet_DrawsACardAndFillsTheHandWithCopiesOfIt()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(g.Player1, Yeti, WarGolem);
			CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "VAC_702t2");
			Assert.Equal(10, g.Player1.HandZone.Count);
			Assert.Equal(9, CardPlayTestHelper.Count(g.Player1.HandZone, WarGolem));
			Assert.Equal(1, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void WondrousWand_DrawsThreeCardsThatCostOne()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(g.Player1, Yeti, Yeti, WarGolem, WarGolem, "CS2_029");
			CardPlayTestHelper.PlayFromHand(g, "VAC_702t3");
			Assert.Equal(3, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p => Assert.Equal(1, Cost(g, p)));
			Assert.Equal(2, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void GoldenKobold_ReplacesTheHandWithLegendaryMinionsThatCostOneLess()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.Hand(g, "CS2_029");
			CardPlayTestHelper.Hand(g, Yeti);
			FixtureGameBuilder.PlayMinion(g, "VAC_702t4");
			var kobold = (Minion)g.Player1.BoardZone.Single();
			Assert.True(kobold.HasTaunt);
			Assert.Equal(6, kobold.AttackDamage);
			Assert.Equal(3, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.MINION, p.Card.Type);
				Assert.Equal(Rarity.LEGENDARY, p.Card.Rarity);
				Assert.Equal(System.Math.Max(0, p.Card.Cost - 1), Cost(g, p));
			});
		}

		// ---------------- AV_317 Tamsin's Phylactery ----------------

		[Fact]
		public void TamsinsPhylactery_OffersOnlyDeadFriendlyDeathrattleMinions()
		{
			Game g = NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, LeperGnome));
			FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, Yeti));
			CardPlayTestHelper.Board(g.Player2, "FP1_013");   // an enemy Deathrattle minion that never died
			g.Player2.Hero.Damage = 0;
			CardPlayTestHelper.PlayFromHand(g, "AV_317");
			Assert.Equal(new[] { LeperGnome }, Offers(g).Select(c => c.Id).ToArray());
		}

		[Fact]
		public void TamsinsPhylactery_PickGoesToTheHandAndFriendlyMinionsGainItsDeathrattle()
		{
			Game g = NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, LeperGnome));
			FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, "FP1_007"));   // Nerubian Egg (Deathrattle)
			g.Player2.Hero.Damage = 0;
			Minion a = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion b = CardPlayTestHelper.Board(g.Player1, Yeti);
			IPlayable inHand = CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "AV_317");
			Card[] offers = Offers(g);
			AssertDistinct(offers, 2);
			int gnome = System.Array.FindIndex(offers, c => c.Id == LeperGnome);
			CardPlayTestHelper.Pick(g, gnome);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.HandZone, LeperGnome));
			FixtureGameBuilder.Kill(g, a);
			Assert.Equal(2, g.Player2.Hero.Damage);
			FixtureGameBuilder.Kill(g, b);
			Assert.Equal(4, g.Player2.Hero.Damage);
			Assert.NotNull(inHand);
		}

		[Fact]
		public void TamsinsPhylactery_NoDeadDeathrattleMinion_NothingHappens()
		{
			Game g = NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, Yeti));
			CardPlayTestHelper.PlayFromHand(g, "AV_317");
			Assert.Null(g.Player1.Choice);
		}

		// ---------------- TSC_069 Amalgam of the Deep ----------------

		private static bool Shares(Card a, Card b) => System.Enum.GetValues(typeof(Race)).Cast<Race>()
			.Any(r => r != Race.INVALID && r != Race.ALL && a.IsRace(r) && b.IsRace(r));

		[Fact]
		public void Amalgam_ChosenMurloc_DiscoversAMurlocTypeMinion()
		{
			Game g = NewGame(CardClass.PALADIN);
			Minion murloc = CardPlayTestHelper.Board(g.Player1, Murloc);
			CardPlayTestHelper.PlayFromHand(g, "TSC_069", murloc);
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			AssertInPool(g, offers, c => c.Type == CardType.MINION && Shares(c, murloc.Card), CardClass.PALADIN);
			Assert.All(offers, o => Assert.True(o.IsRace(Race.MURLOC)));
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(1, g.Player1.HandZone.Count);
		}

		[Fact]
		public void Amalgam_ChosenBeast_OffersBeastsNotMurlocs()
		{
			Game g = NewGame(CardClass.PALADIN);
			Minion beast = CardPlayTestHelper.Board(g.Player1, Crocolisk);
			CardPlayTestHelper.PlayFromHand(g, "TSC_069", beast);
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			Assert.All(offers, o => Assert.True(o.IsRace(Race.BEAST)));
		}

		[Fact]
		public void Amalgam_ChosenMinionWithoutAType_DiscoversNothing()
		{
			Game g = NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TSC_069", yeti);
			Assert.Null(g.Player1.Choice);
			Assert.Empty(g.Player1.HandZone);
			Assert.Equal(2, g.Player1.BoardZone.Count);
		}

		[Fact]
		public void Amalgam_NoOtherMinion_IsJustPlayed()
		{
			Game g = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(g, "TSC_069");
			Assert.Null(g.Player1.Choice);
			Assert.Single(g.Player1.BoardZone);
		}

		// ---------------- YOG_511 Runes of Darkness ----------------

		[Fact]
		public void RunesOfDarkness_ThreeCorpses_PickedWeaponGetsPlusOnePlusOne()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			g.Player1.GainCorpses(3);
			CardPlayTestHelper.PlayFromHand(g, "YOG_511");
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			AssertInPool(g, offers, c => c.Type == CardType.WEAPON, CardClass.DEATHKNIGHT);
			IPlayable picked = CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(0, g.Player1.Corpses);
			Assert.Equal(picked.Card.ATK + 1, ((Weapon)picked).AttackDamage);
			Assert.Equal(picked.Card[GameTag.DURABILITY] + 1, ((Weapon)picked).Durability);
		}

		[Fact]
		public void RunesOfDarkness_TwoCorpses_NothingIsSpentAndTheWeaponIsPlain()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			g.Player1.GainCorpses(2);
			CardPlayTestHelper.PlayFromHand(g, "YOG_511");
			IPlayable picked = CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(2, g.Player1.Corpses);
			Assert.Equal(picked.Card.ATK, ((Weapon)picked).AttackDamage);
			Assert.Equal(picked.Card[GameTag.DURABILITY], ((Weapon)picked).Durability);
		}

		// ---------------- WORK_070 Soul Searching ----------------

		[Fact]
		public void SoulSearching_DiscoversFromTheDeckAndCopiesItForFiveCorpses()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Deck(g.Player1, Yeti, Yeti, WarGolem, LeperGnome);
			g.Player1.GainCorpses(5);
			CardPlayTestHelper.PlayFromHand(g, "WORK_070");
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			Assert.Equal(new[] { Yeti, WarGolem, LeperGnome }.OrderBy(i => i), offers.Select(o => o.Id).OrderBy(i => i));
			CardPlayTestHelper.Pick(g, System.Array.FindIndex(offers, o => o.Id == WarGolem));
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p => Assert.Equal(WarGolem, p.Card.Id));
			Assert.Equal(3, g.Player1.DeckZone.Count);
			Assert.Equal(0, g.Player1.Corpses);
			Assert.Equal(2, g.Player1.UsedMana);
		}

		[Fact]
		public void SoulSearching_FourCorpses_NoCopy()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Deck(g.Player1, Yeti, WarGolem, LeperGnome);
			g.Player1.GainCorpses(4);
			CardPlayTestHelper.PlayFromHand(g, "WORK_070");
			CardPlayTestHelper.Pick(g, 0);
			Assert.Single(g.Player1.HandZone);
			Assert.Equal(4, g.Player1.Corpses);
		}

		// ---------------- GDB_841 Rangari Scout ----------------

		[Fact]
		public void RangariScout_AfterADiscover_GetsACopyWithItsEnchantments()
		{
			Game g = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(g.Player1, "GDB_841");
			CardPlayTestHelper.PlayFromHand(g, "ETC_206");   // not a Hunter card: the pool is the native pool of the game
			Card[] offers = Offers(g);
			int index = System.Array.FindIndex(offers, c => c.Cost >= 1);
			IPlayable picked = CardPlayTestHelper.Pick(g, index);
			Assert.Equal(2, g.Player1.HandZone.Count);
			IPlayable copy = g.Player1.HandZone.Single(p => !ReferenceEquals(p, picked));
			Assert.Equal(picked.Card.Id, copy.Card.Id);
			Assert.Equal(picked.Card.Cost - 1, Cost(g, picked));
			Assert.Equal(picked.Card.Cost - 1, Cost(g, copy));
			Assert.NotEqual(picked.Id, copy.Id);
		}

		[Fact]
		public void RangariScout_TwoScouts_TwoCopies()
		{
			Game g = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(g.Player1, "GDB_841");
			CardPlayTestHelper.Board(g.Player1, "GDB_841");
			CardPlayTestHelper.PlayFromHand(g, "ETC_206");
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(3, g.Player1.HandZone.Count);
		}

		[Fact]
		public void RangariScout_FullHand_NoCopy()
		{
			Game g = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(g.Player1, "GDB_841");
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "ETC_206");
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(10, g.Player1.HandZone.Count);   // the pick fills the hand, the copy is burned
		}

		[Fact]
		public void RangariScout_InHandOrSilenced_DoesNothing()
		{
			Game g = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Hand(g, "GDB_841");
			Minion silenced = CardPlayTestHelper.Board(g.Player1, "GDB_841");
			silenced.IsSilenced = true;
			CardPlayTestHelper.PlayFromHand(g, "ETC_206");
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(2, g.Player1.HandZone.Count);   // the Scout card and the pick
		}

		[Fact]
		public void RangariScout_NonDiscoverChoice_DoesNothing()
		{
			Game g = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(g.Player1, "GDB_841");
			CardPlayTestHelper.PlayFromHand(g, "VAC_702");   // "choose a treasure" is not a Discover
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(1, g.Player1.HandZone.Count);
		}

		[Fact]
		public void RangariScout_DeckDiscover_CopiesTheDrawnCard()
		{
			Game g = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(g.Player1, "GDB_841");
			CardPlayTestHelper.Deck(g.Player1, Yeti, WarGolem);
			CardPlayTestHelper.PlayFromHand(g, "WORK_070");
			CardPlayTestHelper.Pick(g, System.Array.FindIndex(Offers(g), o => o.Id == WarGolem));
			Assert.Equal(2, g.Player1.HandZone.Count(p => p.Card.Id == WarGolem));
			Assert.Equal(1, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void RangariScout_CopyIsIsolatedFromTheOriginalAndTheClone()
		{
			Game g = NewGame(CardClass.HUNTER, seed: 251954);
			CardPlayTestHelper.Board(g.Player1, "GDB_841");
			CardPlayTestHelper.PlayFromHand(g, "ETC_206");
			CardPlayTestHelper.Pick(g, 0);
			Game clone = g.Clone();
			IPlayable a = g.Player1.HandZone[0], b = g.Player1.HandZone[1];
			Assert.NotEqual(a.Id, b.Id);
			Assert.Equal(Cost(g, a), Cost(g, b));
			a.Cost += 5;   // changing one copy must not touch the other nor the clone
			Assert.Equal(Cost(g, b) + 5, Cost(g, a));
			Assert.Equal(Cost(clone, clone.Player1.HandZone[0]), Cost(clone, clone.Player1.HandZone[1]));
			Assert.NotEqual(Cost(clone, clone.Player1.HandZone[0]), Cost(g, a));
		}

		// ---------------- TLC_EVENT_400 Storm the Gates ----------------

		[Fact]
		public void StormTheGates_ProgressOnlyFromBeastsAndUndead_NotFromOtherMinionsOrSpells()
		{
			Game g = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g, "TLC_EVENT_400");
			FixtureGameBuilder.PlayMinion(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "EX1_277");     // Arcane Missiles
			FixtureGameBuilder.PlayMinion(g, ZombieChow);
			FixtureGameBuilder.PlayMinion(g, ZombieChow);
			Assert.Single(g.Player1.SecretZone);   // two of three: Yeti and the spell did not count
			Assert.Null(g.Player1.Choice);
			FixtureGameBuilder.PlayMinion(g, ZombieChow);          // Undead counts: the third
			Assert.Empty(g.Player1.SecretZone);
			Assert.NotNull(g.Player1.Choice);
			Assert.All(g.Player1.Options(), o => Assert.Equal(PlayerTaskType.CHOOSE, o.PlayerTaskType));
		}

		[Fact]
		public void StormTheGates_ThreeBeastsOrUndead_CraftsAZombeastThatCostsThreeLess()
		{
			Game g = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g, "TLC_EVENT_400");
			Assert.Single(g.Player1.SecretZone);
			FixtureGameBuilder.PlayMinion(g, Yeti);               // neither Beast nor Undead: no progress
			Refill(g);
			FixtureGameBuilder.PlayMinion(g, Crocolisk);
			FixtureGameBuilder.PlayMinion(g, ZombieChow);
			Assert.Single(g.Player1.SecretZone);
			Assert.Null(g.Player1.Choice);
			FixtureGameBuilder.PlayMinion(g, Crocolisk);
			Assert.Empty(g.Player1.SecretZone);
			Card[] first = Offers(g);
			AssertDistinct(first);
			Assert.All(first, o =>
			{
				Assert.True(o.IsRace(Race.BEAST));
				Assert.NotNull(o.Power);
				Assert.True(o.Class == CardClass.HUNTER || o.Class == CardClass.NEUTRAL);
			});
			Card a = first[0];
			CardPlayTestHelper.Pick(g, 0);
			Card[] second = Offers(g);
			AssertDistinct(second);
			Assert.All(second, o =>
			{
				Assert.True(o.IsRace(Race.BEAST));
				Assert.Null(o.Power);
			});
			Card b = second[1];
			int handBefore = g.Player1.HandZone.Count;
			CardPlayTestHelper.Pick(g, 1);
			Assert.Equal(handBefore + 1, g.Player1.HandZone.Count);
			IPlayable zombeast = g.Player1.HandZone.Last();
			Assert.Equal("Zombeast", zombeast.Card.Name);
			Assert.Equal(System.Math.Max(0, a.Cost + b.Cost - 3), Cost(g, zombeast));
			Assert.Equal(a.ATK + b.ATK, ((Minion)zombeast).AttackDamage);
			Assert.Equal(a.Health + b.Health, ((Minion)zombeast).Health);
		}

		private static void Refill(Game g) => g.CurrentPlayer.UsedMana = 0;
	}
}
