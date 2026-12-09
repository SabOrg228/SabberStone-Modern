// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
	/// Hard queue, family A: Discover and pools. Public path: Options() -> Game.Process(); explicit decks, empty hands,
	/// 10 mana, Wild format (shared NewGame fixture). Discover offers are checked against the whole Wild pool of the game.
	/// </summary>
	public class StitchensewDiscoverTest
	{
		private const string Yeti = "CS2_182";            // Chillwind Yeti 4/5
		private const string Crocolisk = "CS2_120";       // River Crocolisk 2/3 Beast
		private const string ZombieChow = "FP1_001";      // Zombie Chow 2/3 Undead
		private const string Naturalize = "EX1_161";
		private const string Fireball = "CS2_029";
		private const string ArcaneExplosion = "CS2_025";  // 2 mana

		private static readonly string[] Lackeys = { "DAL_613", "DAL_614", "DAL_615", "DAL_739", "DAL_741", "ULD_616", "DRG_052" };
		private static readonly string[] BasicConcoctions = { "RLK_570t1", "RLK_570t2", "RLK_570t3", "RLK_570t4", "RLK_570t5" };

		private static Game NewGame(CardClass p1, CardClass p2 = CardClass.PRIEST, int seed = 251952)
		{
			Game g = FixtureGameBuilder.NewGame(p1, p2, seed);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 20).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 20).ToArray());
			return g;
		}

		private static Card[] Offers(Game g) => CardPlayTestHelper.ChoiceCards(g);

		private static IEnumerable<Card> Wild(Game g) => Cards.FormatTypeCards(g.FormatType);

		private static void AssertInPool(Game g, Card[] offers, Func<Card, bool> filter, CardClass hero)
		{
			var pool = new HashSet<string>(Wild(g).Where(c => filter(c) && Cards.IsClassOrNeutral(c, hero)).Select(c => c.Id));
			Assert.NotEmpty(offers);
			foreach (Card o in offers)
				Assert.True(pool.Contains(o.Id), $"{o.Id} is not in the pool");
		}

		private static int Cost(Game g, IPlayable p)
		{
			g.AuraUpdate();
			return p.Cost;
		}

		private static IPlayable OnlyHandCard(Game g)
		{
			Assert.Single(g.Player1.HandZone);
			return g.Player1.HandZone[0];
		}

		// ---------------- TOY_830 Dr. Stitchensew ----------------

		[Fact]
		public void Stitchensew_DiscoversA5A3AndA1CostMinionAndKeepsThemOutOfTheHand()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(g, "TOY_830");
			foreach (int cost in new[] { 5, 3, 1 })
			{
				Card[] offers = Offers(g);
				Assert.Equal(3, offers.Select(o => o.Id).Distinct().Count());
				AssertInPool(g, offers, c => c.Type == CardType.MINION && c.Cost == cost, CardClass.DEATHKNIGHT);
				CardPlayTestHelper.Pick(g, 0);
			}
			Assert.Null(g.Player1.Choice);
			Assert.Empty(g.Player1.HandZone);
		}

		[Fact]
		public void Stitchensew_Deathrattle_SummonsTheFiveCostMinionWhichSummonsTheThreeCostOne()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT, seed: 251953);
			var doctor = (Minion)CardPlayTestHelper.PlayFromHand(g, "TOY_830");
			var picks = new List<string>();
			for (int i = 0; i < 3; i++)
			{
				picks.Add(Offers(g)[0].Id);
				CardPlayTestHelper.Pick(g, 0);
			}
			FixtureGameBuilder.Kill(g, doctor);
			Minion five = g.Player1.BoardZone.FirstOrDefault(m => m.Card.Id == picks[0]);
			Assert.NotNull(five);
			Assert.Equal(5, five.Card.Cost);
			FixtureGameBuilder.Kill(g, five);
			Minion three = g.Player1.BoardZone.FirstOrDefault(m => m.Card.Id == picks[1]);
			Assert.NotNull(three);
			FixtureGameBuilder.Kill(g, three);
			Assert.Contains(g.Player1.BoardZone, m => m.Card.Id == picks[2]);
		}

		// ---------------- TTN_076 Mechagnome Guide ----------------

		[Fact]
		public void MechagnomeGuide_DiscoversASpellAtItsCost_ForgedOneCostsThreeLess()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "TTN_076");
			AssertInPool(g, Offers(g), c => c.Type == CardType.SPELL, CardClass.MAGE);
			IPlayable plain = CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(plain.Card.Cost, Cost(g, plain));

			CardPlayTestHelper.PlayFromHand(g, "TTN_076t");
			IPlayable forged = CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(Math.Max(0, forged.Card.Cost - 3), Cost(g, forged));
		}

		[Fact]
		public void MechagnomeGuide_ForgesIntoTheForgedForm()
		{
			Card guide = Cards.FromId("TTN_076");
			Assert.True(guide[GameTag.FORGE] > 0);
			Card forged = Cards.FromAssetId(guide[GameTag.FORGES_INTO] > 0 ? guide[GameTag.FORGES_INTO]
				: guide[GameTag.COLLECTION_RELATED_CARD_DATABASE_ID]);
			Assert.Equal("TTN_076t", forged.Id);
			Assert.True(forged.Implemented);
		}

		// ---------------- RLK_834 Nerubian Vizier ----------------

		[Fact]
		public void NerubianVizier_WithoutUndeadDeath_TheSpellKeepsItsCost()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "RLK_834");
			AssertInPool(g, Offers(g), c => c.Type == CardType.SPELL, CardClass.MAGE);
			IPlayable spell = CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(spell.Card.Cost, Cost(g, spell));
		}

		[Fact]
		public void NerubianVizier_AfterAFriendlyUndeadDiedThisTurn_TheSpellCostsTwoLess()
		{
			Game g = NewGame(CardClass.MAGE);
			FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, ZombieChow));
			CardPlayTestHelper.PlayFromHand(g, "RLK_834");
			IPlayable spell = CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(Math.Max(0, spell.Card.Cost - 2), Cost(g, spell));
		}

		[Fact]
		public void NerubianVizier_UndeadDiedOnTheOwnersPreviousTurn_DoesNotCount()
		{
			Game g = NewGame(CardClass.MAGE);
			FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, ZombieChow));
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, "RLK_834");
			IPlayable spell = CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(spell.Card.Cost, Cost(g, spell));
		}

		// ---------------- RLK_917 Flight of the Bronze ----------------

		[Fact]
		public void FlightOfTheBronze_DiscoversADragon_Manathirst7SummonsATauntDrake()
		{
			Game g = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(g, "RLK_917");
			AssertInPool(g, Offers(g), c => c.Type == CardType.MINION && c.IsRace(Race.DRAGON), CardClass.PALADIN);
			IPlayable dragon = CardPlayTestHelper.Pick(g, 0);
			Assert.True(dragon.Card.IsRace(Race.DRAGON));
			Minion drake = Assert.Single(g.Player1.BoardZone);
			Assert.Equal("RLK_917t", drake.Card.Id);
			Assert.True(drake.HasTaunt);
			Assert.Equal(5, drake.AttackDamage);
			Assert.Equal(5, drake.Health);
		}

		[Fact]
		public void FlightOfTheBronze_BelowSevenManaCrystals_NoDrake()
		{
			Game g = NewGame(CardClass.PALADIN);
			g.Player1.BaseMana = 6;
			CardPlayTestHelper.PlayFromHand(g, "RLK_917");
			CardPlayTestHelper.Pick(g, 0);
			Assert.Empty(g.Player1.BoardZone);
		}

		// ---------------- TOY_514 Thistle Tea Set ----------------

		[Fact]
		public void ThistleTeaSet_DiscoversAnotherClassSpell_AndGetsACopy()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g, "TOY_514");
			Card[] offers = Offers(g);
			Assert.Equal(3, offers.Select(o => o.Id).Distinct().Count());
			Assert.All(offers, o =>
			{
				Assert.Equal(CardType.SPELL, o.Type);
				Assert.NotEqual(CardClass.NEUTRAL, o.Class);
				Assert.False(Cards.IsClassCard(o, CardClass.ROGUE), o.Id);
			});
			Card picked = Offers(g)[1];
			CardPlayTestHelper.Pick(g, 1);
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p => Assert.Equal(picked.Id, p.Card.Id));
			Assert.NotSame(g.Player1.HandZone[0], g.Player1.HandZone[1]);
		}

		// ---------------- BAR_081 Southsea Scoundrel ----------------

		[Fact]
		public void SouthseaScoundrel_DiscoversAnOpponentDeckCard_AndTheyDrawTheirs()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(g.Player2, Yeti, Crocolisk, Fireball, ZombieChow);
			CardPlayTestHelper.PlayFromHand(g, "BAR_081");
			Card[] offers = Offers(g);
			Assert.Equal(3, offers.Select(o => o.Id).Distinct().Count());
			Assert.All(offers, o => Assert.Contains(o.Id, new[] { Yeti, Crocolisk, Fireball, ZombieChow }));
			string picked = offers[0].Id;
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(picked, OnlyHandCard(g).Card.Id);
			Assert.Equal(picked, Assert.Single(g.Player2.HandZone).Card.Id);
			Assert.Equal(3, g.Player2.DeckZone.Count);
			Assert.Equal(0, CardPlayTestHelper.Count(g.Player2.DeckZone, picked));
		}

		// ---------------- BAR_541 Runed Orb ----------------

		[Fact]
		public void RunedOrb_DealsTwoDamage_AndDiscoversASpell()
		{
			Game g = NewGame(CardClass.MAGE);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, Yeti);
			IPlayable orb = CardPlayTestHelper.Hand(g, "BAR_541");
			CardPlayTestHelper.Play(g, orb, yeti);
			Assert.Equal(2, yeti.Damage);
			AssertInPool(g, Offers(g), c => c.Type == CardType.SPELL, CardClass.MAGE);
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(CardType.SPELL, OnlyHandCard(g).Card.Type);
		}

		// ---------------- ETC_083 Demonic Dynamics ----------------

		[Fact]
		public void DemonicDynamics_DiscoversTwoDemons_WithoutFinaleNoBuff()
		{
			Game g = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(g, "ETC_083");
			for (int i = 0; i < 2; i++)
			{
				AssertInPool(g, Offers(g), c => c.Type == CardType.MINION && c.IsRace(Race.DEMON), CardClass.WARLOCK);
				CardPlayTestHelper.Pick(g, 0);
			}
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p => Assert.Equal(p.Card.ATK, ((Minion)p).AttackDamage));
		}

		[Fact]
		public void DemonicDynamics_Finale_GivesBothPlusOnePlusTwo()
		{
			Game g = NewGame(CardClass.WARLOCK);
			g.Player1.BaseMana = 2;
			CardPlayTestHelper.PlayFromHand(g, "ETC_083");
			CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(2, g.Player1.HandZone.Count);
			foreach (Minion m in g.Player1.HandZone.Cast<Minion>())
			{
				Assert.Equal(m.Card.ATK + 1, m.AttackDamage);
				Assert.Equal(m.Card.Health + 2, m.Health);
			}
		}

		// ---------------- TTN_484 False Disciple ----------------

		[Fact]
		public void FalseDisciple_DiscoversALegendaryPriestMinionFromThePast()
		{
			Game g = NewGame(CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(g, "TTN_484");
			var standard = new HashSet<string>(Cards.AllStandard.Select(c => c.Id));
			Card[] offers = Offers(g);
			Assert.Equal(3, offers.Select(o => o.Id).Distinct().Count());
			Assert.All(offers, o =>
			{
				Assert.Equal(CardType.MINION, o.Type);
				Assert.Equal(Rarity.LEGENDARY, o.Rarity);
				Assert.True(Cards.IsClassCard(o, CardClass.PRIEST), o.Id);
				Assert.DoesNotContain(o.Id, standard);
			});
			CardPlayTestHelper.Pick(g, 0);
			Assert.Single(g.Player1.HandZone);
		}

		// ---------------- WW_358 Farm Hand ----------------

		[Fact]
		public void FarmHand_DiscoversAnUndead_QuickdrawCostsTwoLess()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Deck(g.Player1, Yeti, "WW_358");
			CardPlayTestHelper.PassRound(g);   // Farm Hand is drawn at the start of this turn
			IPlayable farmHand = Assert.Single(g.Player1.HandZone);
			Assert.Equal("WW_358", farmHand.Card.Id);
			CardPlayTestHelper.Play(g, farmHand);
			AssertInPool(g, Offers(g), c => c.Type == CardType.MINION && c.IsRace(Race.UNDEAD), CardClass.DEATHKNIGHT);
			IPlayable undead = CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(Math.Max(0, undead.Card.Cost - 2), Cost(g, undead));
		}

		[Fact]
		public void FarmHand_HeldSinceAnEarlierTurn_NoDiscount()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			IPlayable farmHand = CardPlayTestHelper.Hand(g, "WW_358");
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.Play(g, farmHand);
			IPlayable undead = CardPlayTestHelper.Pick(g, 0);
			Assert.True(undead.Card.IsRace(Race.UNDEAD));
			Assert.Equal(undead.Card.Cost, Cost(g, undead));
		}

		// ---------------- BAR_037 Warsong Wrangler ----------------

		[Fact]
		public void WarsongWrangler_DiscoversABeastFromTheDeck_AllCopiesGetPlusTwoPlusOne()
		{
			Game g = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(g.Player1, Yeti, Crocolisk, Crocolisk, Yeti);
			Minion onBoard = CardPlayTestHelper.Board(g.Player1, Crocolisk);
			IPlayable inHand = CardPlayTestHelper.Hand(g, Crocolisk);
			CardPlayTestHelper.PlayFromHand(g, "BAR_037");
			Card[] offers = Offers(g);
			Assert.Equal(new[] { Crocolisk }, offers.Select(o => o.Id).ToArray());
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.DeckZone, Crocolisk));
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.HandZone, Crocolisk));
			IEnumerable<IPlayable> all = g.Player1.HandZone.Concat(g.Player1.DeckZone).Concat(g.Player1.BoardZone)
				.Where(p => p.Card.Id == Crocolisk);
			Assert.Equal(4, all.Count());
			foreach (Minion m in all.Cast<Minion>())
			{
				Assert.Equal(4, m.AttackDamage);
				Assert.Equal(4, m.Health);
			}
			Assert.Equal(2, g.Player1.DeckZone.Count(p => p.Card.Id == Yeti && ((Minion)p).AttackDamage == 4));
		}

		// ---------------- BT_115 Marshspawn ----------------

		[Fact]
		public void Marshspawn_WithoutASpellLastTurn_NoDiscover()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, "BT_115");
			Assert.Null(g.Player1.Choice);
		}

		[Fact]
		public void Marshspawn_AfterASpellLastTurn_DiscoversASpell()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, Fireball, g.Player2.Hero);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, "BT_115");
			AssertInPool(g, Offers(g), c => c.Type == CardType.SPELL, CardClass.SHAMAN);
			IPlayable picked = CardPlayTestHelper.Pick(g, 0);
			Assert.Contains(picked, g.Player1.HandZone);
			Assert.Equal(CardType.SPELL, picked.Card.Type);
		}

		// ---------------- MIS_700 Whack-A-Gnoll ----------------

		[Fact]
		public void WhackAGnoll_DiscoversAPaladinWeaponFromThePast_WithPlusOnePlusOne()
		{
			Game g = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(g, "MIS_700");
			var standard = new HashSet<string>(Cards.AllStandard.Select(c => c.Id));
			Card[] offers = Offers(g);
			Assert.NotEmpty(offers);
			Assert.All(offers, o =>
			{
				Assert.Equal(CardType.WEAPON, o.Type);
				Assert.True(Cards.IsClassCard(o, CardClass.PALADIN), o.Id);
				Assert.DoesNotContain(o.Id, standard);
			});
			var weapon = (Weapon)CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(weapon.Card.ATK + 1, weapon.AttackDamage);
			Assert.Equal(weapon.Card[GameTag.DURABILITY] + 1, weapon.Durability);
		}

		// ---------------- RLK_569 Potion Belt ----------------

		[Fact]
		public void PotionBelt_DiscoversTwoBasicConcoctions_WhichMixInTheHand()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g, "RLK_569");
			Assert.All(Offers(g), o => Assert.Contains(o.Id, BasicConcoctions));
			CardPlayTestHelper.Pick(g, 0);
			Assert.All(Offers(g), o => Assert.Contains(o.Id, BasicConcoctions));
			CardPlayTestHelper.Pick(g, 0);
			Assert.Null(g.Player1.Choice);
			IPlayable mixed = OnlyHandCard(g);
			Assert.StartsWith("RLK_570t", mixed.Card.Id);
			Assert.DoesNotContain(mixed.Card.Id, BasicConcoctions);
		}

		// ---------------- YOP_018 Keywarden Ivory ----------------

		private static int ClassCount(Card c)
		{
			int bits = c[GameTag.MULTIPLE_CLASSES], n = 0;
			for (; bits != 0; bits &= bits - 1) n++;
			return n;
		}

		[Fact]
		public void KeywardenIvory_DiscoversADualClassSpell_SpellburstGetsAnotherCopy()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "YOP_018");
			Card[] offers = Offers(g);
			Assert.Equal(3, offers.Select(o => o.Id).Distinct().Count());
			Assert.All(offers, o =>
			{
				Assert.Equal(CardType.SPELL, o.Type);
				Assert.Equal(2, ClassCount(o));
			});
			string picked = offers[0].Id;
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.HandZone, picked));
			CardPlayTestHelper.PlayFromHand(g, ArcaneExplosion);
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.HandZone, picked));
			CardPlayTestHelper.PlayFromHand(g, ArcaneExplosion);
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.HandZone, picked));
		}

		// ---------------- YOD_023 Boom Squad ----------------

		[Fact]
		public void BoomSquad_OffersALackeyAMechAndADragon()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(g, "YOD_023");
			Card[] offers = Offers(g);
			Assert.Equal(3, offers.Length);
			Assert.Contains(offers[0].Id, Lackeys);
			Assert.True(offers[1].IsRace(Race.MECHANICAL), offers[1].Id);
			Assert.True(offers[2].IsRace(Race.DRAGON), offers[2].Id);
			AssertInPool(g, offers.Skip(1).ToArray(), c => c.Type == CardType.MINION, CardClass.WARRIOR);
			CardPlayTestHelper.Pick(g, 2);
			Assert.True(OnlyHandCard(g).Card.IsRace(Race.DRAGON));
		}

		// ---------------- TIME_860 Faceless Enigma ----------------

		[Fact]
		public void FacelessEnigma_PickedSecretIsMine_TheOtherGoesToTheOpponent()
		{
			Game g = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(g, "TIME_860");
			Card[] offers = Offers(g);
			Assert.Equal(2, offers.Length);
			Assert.NotEqual(offers[0].Id, offers[1].Id);
			Assert.All(offers, o => Assert.True(o.IsSecret, o.Id));
			CardPlayTestHelper.Pick(g, 1);
			Assert.Equal(offers[1].Id, Assert.Single(g.Player1.SecretZone).Card.Id);
			Assert.Equal(offers[0].Id, Assert.Single(g.Player2.SecretZone).Card.Id);
			Assert.Empty(g.Player1.HandZone);
		}
	}
}
