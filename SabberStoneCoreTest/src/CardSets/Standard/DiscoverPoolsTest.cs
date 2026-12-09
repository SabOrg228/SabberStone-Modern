// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// family F: Discover and pools (Void Scripture, Gelbin's Triumph, Taste of Chaos, Planted Evidence,
	/// Fading Memory, Meeting Stone, Agency Espionage, School Teacher, Onyx Magescribe, Bloodsail Recruiter, Ghost Writer,
	/// Malorne the Waywatcher, Timelooper Toki). Public path: Options() -> Game.Process(); explicit decks, empty hands,
	/// 10 mana, Wild format (FixtureGameBuilder fixture). Pools are checked against the whole Wild pool of the game.
	/// </summary>
	public class DiscoverPoolsTest
	{
		private const string Yeti = "CS2_182";   // Chillwind Yeti 4/5, 4 mana
		private const GameTag AuraSpell = (GameTag)3429;
		private const GameTag WildGod = (GameTag)4065;
		private const GameTag ExtraTurn = (GameTag)101003;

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
		private static void AssertInPool(Game g, Card[] offers, Func<Card, bool> filter, CardClass hero, bool anyClass = false)
		{
			var pool = new HashSet<string>(Cards.FormatTypeCards(g.FormatType)
				.Where(c => filter(c) && (anyClass || Cards.IsClassOrNeutral(c, hero))).Select(c => c.Id));
			foreach (Card o in offers)
				Assert.True(pool.Contains(o.Id), $"{o.Id} is not in the native pool");
		}

		private static int Entities(Game g, string id) => g.IdEntityDic.Values.Count(p => p.Card.Id == id);

		// ---------------- YOG_507 Void Scripture ----------------

		/// <summary>A game where Void Scripture offers a spell that needs no target and costs 1..8; the offers are returned.</summary>
		private static Game ScriptureOffering(out Card[] offers, out int index, int minCost = 1)
		{
			for (int seed = 1; seed < 200; seed++)
			{
				Game g = NewGame(CardClass.MAGE, CardClass.PRIEST, seed);
				CardPlayTestHelper.Board(g.Player2, Yeti);
				CardPlayTestHelper.PlayFromHand(g, "YOG_507");
				offers = Offers(g);
				index = Array.FindIndex(offers, o => !o.MustHaveTargetToPlay && o.Cost >= minCost && o.Cost <= 8);
				if (index >= 0)
					return g;
			}
			throw new InvalidOperationException("no suitable Discover");
		}

		[Fact]
		public void VoidScripture_OffersThreeSpellsOfTheNativePool()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "YOG_507");
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			AssertInPool(g, offers, c => c.Type == CardType.SPELL, CardClass.MAGE);
			Assert.Equal(2, g.Player1.UsedMana);
		}

		[Fact]
		public void VoidScripture_EnoughMana_PicksIntoHandAndCastsACopy()
		{
			Game g = ScriptureOffering(out Card[] offers, out int i);
			Card picked = offers[i];
			Assert.Equal(1, Entities(g, picked.Id));   // the offered card itself
			IPlayable p = CardPlayTestHelper.Pick(g, i);
			Assert.Contains(p, g.Player1.HandZone);
			Assert.Equal(2, Entities(g, picked.Id));   // plus the cast copy
		}

		[Fact]
		public void VoidScripture_ExactlyEnoughMana_StillCasts()
		{
			Game g = ScriptureOffering(out Card[] offers, out int i);
			Card picked = offers[i];
			g.Player1.UsedMana = g.Player1.BaseMana - picked.Cost;   // Mana left == Cost
			CardPlayTestHelper.Pick(g, i);
			Assert.Equal(2, Entities(g, picked.Id));
		}

		[Fact]
		public void VoidScripture_NotEnoughMana_OnlyKeepsThePick()
		{
			Game g = ScriptureOffering(out Card[] offers, out int i);
			Card picked = offers[i];
			g.Player1.UsedMana = g.Player1.BaseMana - picked.Cost + 1;   // one Mana short
			IPlayable p = CardPlayTestHelper.Pick(g, i);
			Assert.Contains(p, g.Player1.HandZone);
			Assert.Equal(1, Entities(g, picked.Id));
		}

		// ---------------- CATA_621 Gelbin's Triumph ----------------

		private static IEnumerable<string> PaladinAuras(Game g) =>
			Cards.FormatTypeCards(g.FormatType).Where(c => c.Type == CardType.SPELL && c[AuraSpell] > 0 && Cards.IsClassCard(c, CardClass.PALADIN))
				.Select(c => c.Id);

		[Fact]
		public void GelbinsTriumph_PoolIsTheImplementedPaladinAuras()
		{
			Game g = NewGame(CardClass.PALADIN);
			Assert.Equal("BE_146 CATA_480 END_011 GDB_140 JAIL_327 LEG_TTN_908 TIME_700 TOY_808 TTN_851 TTN_854 VAC_922 WW_341",
				string.Join(" ", PaladinAuras(g).OrderBy(x => x, StringComparer.Ordinal)));
		}

		[Fact]
		public void GelbinsTriumph_GetsAPaladinAuraWithTheMarker()
		{
			var seen = new HashSet<string>();
			for (int seed = 1; seed <= 40; seed++)
			{
				Game g = NewGame(CardClass.PALADIN, CardClass.PRIEST, seed);
				CardPlayTestHelper.PlayFromHand(g, "CATA_621");
				Assert.Single(g.Player1.HandZone);
				IPlayable aura = g.Player1.HandZone[0];
				Assert.Contains(aura.Card.Id, PaladinAuras(g));
				Assert.Equal(1, aura[ExtraTurn]);
				Assert.Equal(1, g.Player1.UsedMana);
				seen.Add(aura.Card.Id);
			}
			Assert.True(seen.Count > 1, "always the same Aura");
		}

		private static Enchantment CounterOf(Controller c, IPlayable aura) =>
			c.AppliedEnchantments.Single(e => e.Creator == aura);

		[Theory]
		[InlineData("TTN_851")]       // Start() of ticks at the end of enemy turns
		[InlineData("CATA_480")]      // inline counter of 
		[InlineData("VAC_922")]       // own counter of 
		[InlineData("BE_146")]        
		[InlineData("GDB_140")]
		public void GelbinsAura_StartsTheCounterOneTurnLonger(string id)
		{
			Game plain = NewGame(CardClass.PALADIN);
			Enchantment normal = CounterOf(plain.Player1, CardPlayTestHelper.PlayFromHand(plain, id));
			Game marked = NewGame(CardClass.PALADIN);
			IPlayable aura = CardPlayTestHelper.Hand(marked, id);
			aura[ExtraTurn] = 1;
			CardPlayTestHelper.Play(marked, aura);
			Enchantment extra = CounterOf(marked.Player1, aura);
			Assert.Equal(normal[GameTag.TAG_SCRIPT_DATA_NUM_1] + 1, extra[GameTag.TAG_SCRIPT_DATA_NUM_1]);
		}

		private static int RoundsAlive(string id, bool marked, string enchantment)
		{
			Game g = NewGame(CardClass.PALADIN);
			IPlayable aura = CardPlayTestHelper.Hand(g, id);
			if (marked)
				aura[ExtraTurn] = 1;
			CardPlayTestHelper.Play(g, aura);
			int rounds = 0;
			while (g.Player1.AppliedEnchantments.Any(e => e.Card.Id == enchantment) && rounds < 10)
			{
				CardPlayTestHelper.PassRound(g);
				rounds++;
			}
			return rounds;
		}

		[Fact]
		public void GelbinsAura_SandfuryLastsFourOwnTurnsInsteadOfThree()
		{
			Assert.Equal(3, RoundsAlive("CATA_480", false, "CATA_480_objective"));
			Assert.Equal(4, RoundsAlive("CATA_480", true, "CATA_480_objective"));
		}

		[Fact]
		public void GelbinsAura_ResistanceAuraLastsThreeEnemyTurnsInsteadOfTwo()
		{
			Assert.Equal(2, RoundsAlive("TTN_851", false, "TTN_851e"));
			Assert.Equal(3, RoundsAlive("TTN_851", true, "TTN_851e"));
		}

		[Fact]
		public void GelbinsAura_ProducedByTheCardCarriesTheExtraTurnWhenPlayed()
		{
			Game g = NewGame(CardClass.PALADIN, CardClass.PRIEST, 7);
			CardPlayTestHelper.PlayFromHand(g, "CATA_621");
			IPlayable aura = g.Player1.HandZone[0];
			string id = aura.Card.Id;
			g.Player1.BaseMana = 10;
			CardPlayTestHelper.Play(g, aura);
			Enchantment e = CounterOf(g.Player1, aura);
			Game plain = NewGame(CardClass.PALADIN);
			Enchantment normal = CounterOf(plain.Player1, CardPlayTestHelper.PlayFromHand(plain, id));
			Assert.Equal(normal[GameTag.TAG_SCRIPT_DATA_NUM_1] + 1, e[GameTag.TAG_SCRIPT_DATA_NUM_1]);
		}

		[Fact]
		public void GelbinsAura_MarkerSurvivesCloning()
		{
			Game g = NewGame(CardClass.PALADIN);
			IPlayable aura = CardPlayTestHelper.Hand(g, "TTN_851");
			aura[ExtraTurn] = 1;
			Game clone = g.Clone();
			IPlayable copy = clone.IdEntityDic[aura.Id];
			Assert.Equal(1, copy[ExtraTurn]);
			CardPlayTestHelper.Play(clone, copy);
			Assert.Equal(3, CounterOf(clone.Player1, copy)[GameTag.TAG_SCRIPT_DATA_NUM_1]);
		}

		// ---------------- ETC_394 Taste of Chaos ----------------

		[Fact]
		public void TasteOfChaos_NoFinale_DealsTwoAndDiscoversNothing()
		{
			Game g = NewGame(CardClass.DEMONHUNTER);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "ETC_394", yeti);
			Assert.Equal(2, yeti.Damage);
			Assert.Null(g.Player1.Choice);
		}

		[Fact]
		public void TasteOfChaos_Finale_DiscoversAFelSpell()
		{
			Game g = NewGame(CardClass.DEMONHUNTER);
			g.Player1.BaseMana = 1;
			Minion yeti = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "ETC_394", yeti);
			Assert.Equal(2, yeti.Damage);
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			Assert.All(offers, o => Assert.Equal(7, o[GameTag.SPELL_SCHOOL]));
			AssertInPool(g, offers, c => c.Type == CardType.SPELL && c[GameTag.SPELL_SCHOOL] == 7, CardClass.DEMONHUNTER);
			IPlayable p = CardPlayTestHelper.Pick(g, 1);
			Assert.Contains(p, g.Player1.HandZone);
		}

		// ---------------- REV_313 Planted Evidence ----------------

		[Fact]
		public void PlantedEvidence_DiscoversASpellThatCostsTwoLessOnlyThisTurn()
		{
			// With 251952 the third option became Ironbark (BT_132), which costs (0) with 7
			// Mana Crystals (the card's own rule); 251953 fits.
			Game g = NewGame(CardClass.DRUID, CardClass.PRIEST, 251953);
			CardPlayTestHelper.PlayFromHand(g, "REV_313");
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			AssertInPool(g, offers, c => c.Type == CardType.SPELL, CardClass.DRUID);
			IPlayable p = CardPlayTestHelper.Pick(g, 2);
			Assert.Equal(Math.Max(0, p.Card.Cost - 2), Cost(g, p));
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(p.Card.Cost, Cost(g, p));
		}

		[Fact]
		public void PlantedEvidence_OnlyThePickIsCheaper()
		{
			Game g = NewGame(CardClass.DRUID);
			IPlayable other = CardPlayTestHelper.Hand(g, "CS2_029");   // Fireball
			CardPlayTestHelper.PlayFromHand(g, "REV_313");
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(4, Cost(g, other));
		}

		// ---------------- TIME_040 Fading Memory ----------------

		[Fact]
		public void FadingMemory_DeathrattleGetsAFiveCostMinionFromThePast_OnlyWhenItDies()
		{
			Game g = NewGame(CardClass.MAGE);
			Minion memory = (Minion)CardPlayTestHelper.PlayFromHand(g, "TIME_040");
			Assert.Equal(6, memory.AttackDamage);
			Assert.Equal(3, memory.Health);
			Assert.Equal(0, g.Player1.HandZone.Count);
			FixtureGameBuilder.Kill(g, memory);
			Assert.Single(g.Player1.HandZone);
			Card got = g.Player1.HandZone[0].Card;
			Assert.Equal(CardType.MINION, got.Type);
			Assert.Equal(5, got.Cost);
			Assert.DoesNotContain(got, Cards.AllStandard.ToHashSet());
			Assert.Contains(got, Cards.AllWild);
		}

		// ---------------- WC_028 Meeting Stone ----------------

		private static readonly string[] Adventurers =
			{ "WC_034t", "WC_034t2", "WC_034t3", "WC_034t4", "WC_034t5", "WC_034t6", "WC_034t7", "WC_034t8" };

		[Fact]
		public void MeetingStone_AddsAnAdventurerAtTheEndOfItsOwnersTurnOnly()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(g.Player1, "WC_028");
			CardPlayTestHelper.EndTurn(g);
			Assert.Single(g.Player1.HandZone);
			IPlayable adventurer = g.Player1.HandZone[0];
			Assert.Contains(adventurer.Card.Id, Adventurers);
			Assert.Equal(2, ((Minion)adventurer).AttackDamage);
			Assert.Equal(2, ((Minion)adventurer).Health);
			Assert.Equal(2, adventurer.Card.Cost);
			CardPlayTestHelper.EndTurn(g);   // the opponent's turn end adds nothing (the owner draws for the new turn)
			Assert.Equal(1, g.Player1.HandZone.Count(p => Adventurers.Contains(p.Card.Id)));
			Assert.Equal(2, g.Player1.HandZone.Count);
		}

		[Fact]
		public void MeetingStone_AllEightAdventurersAreReachable()
		{
			var seen = new HashSet<string>();
			for (int seed = 1; seed <= 60 && seen.Count < 8; seed++)
			{
				Game g = NewGame(CardClass.MAGE, CardClass.PRIEST, seed);
				CardPlayTestHelper.Board(g.Player1, "WC_028");
				CardPlayTestHelper.EndTurn(g);
				seen.Add(g.Player1.HandZone[0].Card.Id);
			}
			Assert.Equal(Adventurers.OrderBy(x => x), seen.OrderBy(x => x));
		}

		[Fact]
		public void MeetingStone_Adventurers_HaveTheirBonusEffect()
		{
			var expected = new Dictionary<string, Func<Minion, bool>>
			{
				{ "WC_034t", m => m.Poisonous }, { "WC_034t2", m => m.HasTaunt }, { "WC_034t3", m => m.HasDivineShield },
				{ "WC_034t4", m => m.HasWindfury }, { "WC_034t5", m => m.SpellPower == 1 }, { "WC_034t6", m => m.HasStealth },
				{ "WC_034t7", m => m.HasLifeSteal }, { "WC_034t8", m => m.IsRush }
			};
			Game g = NewGame(CardClass.MAGE);
			foreach (KeyValuePair<string, Func<Minion, bool>> kv in expected)
			{
				var m = (Minion)Entity.FromCard(g.Player1, Cards.FromId(kv.Key));
				Assert.True(kv.Value(m), kv.Key);
			}
		}

		// ---------------- WORK_004 Agency Espionage ----------------

		[Fact]
		public void AgencyEspionage_ShufflesOneCardOfEachOtherClassCostingOneAndDrawsOneOfThem()
		{
			CardClass[] all =
			{
				CardClass.DEATHKNIGHT, CardClass.DRUID, CardClass.HUNTER, CardClass.MAGE, CardClass.PALADIN, CardClass.PRIEST,
				CardClass.ROGUE, CardClass.SHAMAN, CardClass.WARLOCK, CardClass.WARRIOR, CardClass.DEMONHUNTER
			};
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g, "WORK_004");
			Assert.Equal(4, g.Player1.UsedMana);
			Assert.Single(g.Player1.HandZone);
			Assert.Equal(29, g.Player1.DeckZone.Count);   // 20 + 10 shuffled - 1 drawn
			List<IPlayable> spies = g.Player1.DeckZone.Where(p => p.Card.Id != Yeti).Concat(g.Player1.HandZone).ToList();
			Assert.Equal(10, spies.Count);
			Assert.Equal(all.Where(k => k != CardClass.ROGUE).OrderBy(k => k), spies.Select(p => p.Card.Class).OrderBy(k => k));
			Assert.All(spies, p => Assert.Equal(1, Cost(g, p)));
			Assert.Contains(g.Player1.HandZone[0], spies);
		}

		// ---------------- TSC_052 School Teacher ----------------

		[Fact]
		public void SchoolTeacher_DiscoversASpellUpToThreeAndAddsANagalingThatCastsIt()
		{
			Game g = NewGame(CardClass.MAGE);
			var teacher = (Minion)CardPlayTestHelper.PlayFromHand(g, "TSC_052");
			Assert.Equal(5, teacher.AttackDamage);
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			AssertInPool(g, offers, c => c.Type == CardType.SPELL && c.Cost <= 3, CardClass.MAGE);
			Assert.All(offers, o => Assert.True(o.Cost <= 3));
			Card taught = offers[1];
			CardPlayTestHelper.Pick(g, 1);
			Assert.Null(g.Player1.Choice);
			Assert.Single(g.Player1.HandZone);   // the taught spell is not given, only the Nagaling
			var nagaling = (Minion)g.Player1.HandZone[0];
			Assert.Equal("TSC_052t", nagaling.Card.Id);
			Assert.Equal(1, nagaling.AttackDamage);
			Assert.Equal(1, nagaling.Health);
			Assert.Equal(1, nagaling.Card.Cost);
			Assert.DoesNotContain(g.IdEntityDic.Values, p => p.Card.Id == taught.Id && p[GameTag.CREATOR] == nagaling.Id);
			CardPlayTestHelper.Play(g, nagaling);
			Assert.Contains(g.IdEntityDic.Values, p => p.Card.Id == taught.Id && p[GameTag.CREATOR] == nagaling.Id);
		}

		[Fact]
		public void Nagaling_TeachesWhateverWasPicked()
		{
			Game a = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(a, "TSC_052");
			Card first = Offers(a)[0];
			CardPlayTestHelper.Pick(a, 0);
			Game b = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(b, "TSC_052");
			Card third = Offers(b)[2];
			CardPlayTestHelper.Pick(b, 2);
			var na = (Minion)a.Player1.HandZone[0];
			var nb = (Minion)b.Player1.HandZone[0];
			CardPlayTestHelper.Play(a, na);
			CardPlayTestHelper.Play(b, nb);
			Assert.Contains(a.IdEntityDic.Values, p => p.Card.Id == first.Id && p[GameTag.CREATOR] == na.Id);
			Assert.Contains(b.IdEntityDic.Values, p => p.Card.Id == third.Id && p[GameTag.CREATOR] == nb.Id);
		}

		// ---------------- SCH_230 Onyx Magescribe ----------------

		[Fact]
		public void OnyxMagescribe_SpellburstAddsTwoSpellsOfYourClassOnce()
		{
			Game g = NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(g, "SCH_230");
			Assert.Equal(0, g.Player1.HandZone.Count);
			CardPlayTestHelper.PlayFromHand(g, "EX1_277");   // Arcane Missiles
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.True(Cards.IsClassCard(p.Card, CardClass.MAGE), p.Card.Id);
				Assert.Contains(p.Card, Cards.AllWild);
			});
			CardPlayTestHelper.PlayFromHand(g, "EX1_277");   // Spellburst is used up
			Assert.Equal(2, g.Player1.HandZone.Count);
		}

		[Fact]
		public void OnyxMagescribe_NoSpell_NoCards()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "SCH_230");
			CardPlayTestHelper.PlayFromHand(g, Yeti);
			Assert.Equal(0, g.Player1.HandZone.Count);
		}

		// ---------------- VAC_430 Bloodsail Recruiter ----------------

		[Fact]
		public void BloodsailRecruiter_DiscoversAPirate()
		{
			Game g = NewGame(CardClass.ROGUE);
			var recruiter = (Minion)CardPlayTestHelper.PlayFromHand(g, "VAC_430");
			Assert.Equal(4, recruiter.AttackDamage);
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			Assert.All(offers, o => Assert.True(o.Type == CardType.MINION && o.IsRace(Race.PIRATE), o.Id));
			AssertInPool(g, offers, c => c.Type == CardType.MINION && c.IsRace(Race.PIRATE), CardClass.ROGUE);
			IPlayable p = CardPlayTestHelper.Pick(g, 0);
			Assert.Contains(p, g.Player1.HandZone);
		}

		// ---------------- ETC_088 Ghost Writer ----------------

		[Fact]
		public void GhostWriter_NoFinale_DiscoversOneSpell()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "ETC_088");
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			AssertInPool(g, offers, c => c.Type == CardType.SPELL, CardClass.MAGE);
			CardPlayTestHelper.Pick(g, 0);
			Assert.Null(g.Player1.Choice);
			Assert.Single(g.Player1.HandZone);
		}

		[Fact]
		public void GhostWriter_Finale_DiscoversAnotherSpell()
		{
			Game g = NewGame(CardClass.MAGE);
			g.Player1.BaseMana = 5;
			CardPlayTestHelper.PlayFromHand(g, "ETC_088");
			Card[] first = Offers(g);
			AssertDistinct(first);
			IPlayable a = CardPlayTestHelper.Pick(g, 0);
			Card[] second = Offers(g);
			AssertDistinct(second);
			AssertInPool(g, second, c => c.Type == CardType.SPELL, CardClass.MAGE);
			IPlayable b = CardPlayTestHelper.Pick(g, 2);
			Assert.Null(g.Player1.Choice);
			Assert.Equal(new[] { a, b }, g.Player1.HandZone.ToArray());
			Assert.All(g.Player1.HandZone, p => Assert.Equal(CardType.SPELL, p.Card.Type));
		}

		// ---------------- EDR_888 Malorne the Waywatcher ----------------

		[Fact]
		public void Malorne_DiscoversALegendaryWildGodOfAnyClass()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, "EDR_888");
			Card[] offers = Offers(g);
			AssertDistinct(offers);
			Assert.All(offers, o => Assert.True(o[WildGod] > 0 && o.Rarity == Rarity.LEGENDARY, o.Id));
			AssertInPool(g, offers, c => c[WildGod] > 0, CardClass.DRUID, anyClass: true);
			IPlayable p = CardPlayTestHelper.Pick(g, 0);
			Assert.Contains(p, g.Player1.HandZone);
		}

		[Fact]
		public void Malorne_ImbuedFourTimes_SetsTheHeroPowerCostToOne()
		{
			Game g = NewGame(CardClass.DRUID);
			g.Player1[GameTag.IMBUE_COUNT] = 4;
			Assert.Equal(2, Cost(g, g.Player1.Hero.HeroPower));
			CardPlayTestHelper.PlayFromHand(g, "EDR_888");
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(1, Cost(g, g.Player1.Hero.HeroPower));
		}

		[Fact]
		public void Malorne_ImbuedThreeTimes_LeavesTheHeroPowerAlone()
		{
			Game g = NewGame(CardClass.DRUID);
			g.Player1[GameTag.IMBUE_COUNT] = 3;
			CardPlayTestHelper.PlayFromHand(g, "EDR_888");
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(2, Cost(g, g.Player1.Hero.HeroPower));
		}

		// ---------------- TIME_861 Timelooper Toki ----------------

		private static readonly HashSet<Card> Standard = Cards.AllStandard.ToHashSet();
		private const GameTag OriginalTokiId = (GameTag)101006;

		/// <summary>Plays the first playable option of the card, answering any Discover with the first pick.</summary>
		private static bool TryPlay(Game g, IPlayable card)
		{
			g.Player1.UsedMana = 0;
			PlayerTask task = g.Player1.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, card));
			if (task == null)
				return false;
			Assert.True(g.Process(task));
			for (int i = 0; i < 6 && g.Player1.Choice != null; i++)
				CardPlayTestHelper.Pick(g, 0);
			return true;
		}

		private static Game TokiGame(int seed)
		{
			Game g = NewGame(CardClass.MAGE, CardClass.PRIEST, seed);
			CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.Board(g.Player1, Yeti);
			IPlayable toki = CardPlayTestHelper.PlayFromHand(g, "TIME_861");
			g.Player1[OriginalTokiId] = toki.Id;
			return g;
		}

		private static int ReturnedTokiCount(Game g) =>
			g.Player1.HandZone.Count(p => p.Card.Id == "TIME_861" && p[GameTag.DISPLAYED_CREATOR] == g.Player1[OriginalTokiId]);

		[Fact]
		public void TimelooperToki_GivesThreeSpellsFromThePast()
		{
			Game g = TokiGame(251952);
			Assert.Equal(3, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.DoesNotContain(p.Card, Standard);
				Assert.Contains(p.Card, Cards.AllWild);
			});
		}

		[Fact]
		public void TimelooperToki_PlayingAllThreeSpellsGivesAnotherToki_TwoDoNot()
		{
			bool done = false;
			for (int seed = 1; seed < 80 && !done; seed++)
			{
				Game g = TokiGame(seed);
				IPlayable[] spells = g.Player1.HandZone.ToArray();
				if (spells.Length != 3)
					continue;
				if (!TryPlay(g, spells[0]) || !TryPlay(g, spells[1]))
					continue;
				if (spells.Take(2).Any(s => s.Zone is HandZone))
					continue;
				Assert.Equal(0, ReturnedTokiCount(g));
				if (!TryPlay(g, spells[2]) || spells[2].Zone is HandZone)
					continue;
				Assert.Equal(1, ReturnedTokiCount(g));
				done = true;
			}
			Assert.True(done, "no seed with three playable spells");
		}

		[Fact]
		public void TimelooperToki_OrdinarySpellsDoNotCount()
		{
			bool done = false;
			for (int seed = 1; seed < 80 && !done; seed++)
			{
				Game g = TokiGame(seed);
				IPlayable[] spells = g.Player1.HandZone.ToArray();
				if (spells.Length != 3 || !TryPlay(g, spells[0]) || !TryPlay(g, spells[1]) || spells.Take(2).Any(s => s.Zone is HandZone))
					continue;
				IPlayable fireball = CardPlayTestHelper.Hand(g, "CS2_029");
				g.Player1.UsedMana = 0;
				CardPlayTestHelper.Play(g, fireball, g.Player2.Hero);
				Assert.Equal(0, ReturnedTokiCount(g));
				done = true;
			}
			Assert.True(done, "no seed with two playable spells");
		}
	}
}
