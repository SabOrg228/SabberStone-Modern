// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Hard queue, family C: cost modifiers and counters. Public path: Options() -> Game.Process(); explicit decks,
	/// empty hands, 10 mana, Wild format (shared NewGame fixture).
	/// </summary>
	public class CostCountersTest
	{
		private const string Yeti = "CS2_182";             // 4/5, 4 mana
		private const string Wisp = "CS2_231";             // 0 mana 1/1
		private const string Moonfire = "CS2_008";         // Druid, 0 mana, 1 damage
		private const string Fireball = "CS2_029";         // Mage, 4 mana
		private const string Frostbolt = "CS2_024";        // Mage, 2 mana
		private const string Flamestrike = "CS2_032";      // Mage, 7 mana
		private const string Backstab = "CS2_072";         // Rogue, 0 mana
		private const string LightningBolt = "EX1_238";    // Shaman, Nature, 1 mana
		private const string Coin = "GAME_005";

		private static Game NewGame(CardClass p1)
		{
			Game g = FixtureGameBuilder.NewGame(p1, CardClass.PRIEST);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 10).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 10).ToArray());
			return g;
		}

		private static int Cost(Game g, IPlayable p)
		{
			g.AuraUpdate();
			return p.Cost;
		}

		// ---------------- VAC_700 Snatch and Grab ----------------

		[Fact]
		public void SnatchAndGrab_CostsOneLessPerOtherClassCardPlayed_DestroysTwoRandomEnemyMinions()
		{
			Game g = NewGame(CardClass.ROGUE);
			IPlayable snatch = CardPlayTestHelper.Hand(g, "VAC_700");
			Assert.Equal(8, Cost(g, snatch));
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(g, Backstab, CardPlayTestHelper.Board(g.Player2, Yeti));
			CardPlayTestHelper.PlayFromHand(g, Wisp);
			Assert.Equal(6, Cost(g, snatch));
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Board(g.Player2, Yeti);
			Assert.Equal(4, g.Player2.BoardZone.Count);
			CardPlayTestHelper.Play(g, snatch);
			Assert.Equal(2, g.Player2.BoardZone.Count);
			Assert.Equal(2, g.Player2.GraveyardZone.Count(p => p.Card.Id == Yeti));
		}

		// ---------------- AV_135 Stormpike Marshal ----------------

		[Fact]
		public void StormpikeMarshal_AfterFiveDamageOnTheOpponentsTurn_CostsOne()
		{
			Game g = NewGame(CardClass.WARRIOR);
			IPlayable marshal = CardPlayTestHelper.Hand(g, "AV_135");
			Assert.Equal(4, Cost(g, marshal));
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, Fireball, g.Player1.Hero);
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player1.Hero);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(1, Cost(g, marshal));
			CardPlayTestHelper.Play(g, marshal);
			Assert.Equal(1, g.Player1.UsedMana);
		}

		[Fact]
		public void StormpikeMarshal_DamageOnTheOwnersTurnDoesNotCount()
		{
			Game g = NewGame(CardClass.WARRIOR);
			IPlayable marshal = CardPlayTestHelper.Hand(g, "AV_135");
			CardPlayTestHelper.PlayFromHand(g, Fireball, g.Player1.Hero);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, Frostbolt, g.Player1.Hero);
			Assert.Equal(9, g.Player1.Hero.Damage);
			Assert.Equal(4, Cost(g, marshal));
		}

		// ---------------- BAR_552 Scabbs Cutterbutter ----------------

		[Fact]
		public void Scabbs_Combo_TheNextTwoCardsThisTurnCostTwoLess()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g, Coin);
			CardPlayTestHelper.PlayFromHand(g, "BAR_552");
			IPlayable yeti1 = CardPlayTestHelper.Hand(g, Yeti), yeti2 = CardPlayTestHelper.Hand(g, Yeti), yeti3 = CardPlayTestHelper.Hand(g, Yeti);
			Assert.Equal(2, Cost(g, yeti1));
			CardPlayTestHelper.Play(g, yeti1);
			Assert.Equal(2, Cost(g, yeti2));
			CardPlayTestHelper.Play(g, yeti2);
			Assert.Equal(4, Cost(g, yeti3));
		}

		[Fact]
		public void Scabbs_WithoutCombo_NoDiscount_AndTheDiscountEndsWithTheTurn()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g, "BAR_552");
			IPlayable yeti = CardPlayTestHelper.Hand(g, Yeti);
			Assert.Equal(4, Cost(g, yeti));

			Game g2 = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g2, Coin);
			CardPlayTestHelper.PlayFromHand(g2, "BAR_552");
			IPlayable later = CardPlayTestHelper.Hand(g2, Yeti);
			CardPlayTestHelper.PassRound(g2);
			Assert.Equal(4, Cost(g2, later));
		}

		// ---------------- ETC_742 Rolling Stone ----------------

		[Fact]
		public void RollingStone_LastCardCostOne_GainsPlusOne()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, LightningBolt, g.Player2.Hero);
			var stone = (Minion)CardPlayTestHelper.PlayFromHand(g, "ETC_742");
			Assert.Equal(3, stone.AttackDamage);
			Assert.Equal(3, stone.Health);
			Assert.True(stone.IsRush);
		}

		[Fact]
		public void RollingStone_LastCardCostOther_NoBuff()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, Wisp);
			var stone = (Minion)CardPlayTestHelper.PlayFromHand(g, "ETC_742");
			Assert.Equal(2, stone.AttackDamage);
		}

		// ---------------- TTN_831 Crash of Thunder ----------------

		[Fact]
		public void CrashOfThunder_CostsOneLessPerNatureSpellThisTurn_HitsAllEnemies()
		{
			Game g = NewGame(CardClass.SHAMAN);
			IPlayable crash = CardPlayTestHelper.Hand(g, "TTN_831");
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			Minion mine = CardPlayTestHelper.Board(g.Player1, Yeti);
			Assert.Equal(5, Cost(g, crash));
			CardPlayTestHelper.PlayFromHand(g, LightningBolt, g.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(g, LightningBolt, g.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player2.Hero);
			Assert.Equal(3, Cost(g, crash));
			CardPlayTestHelper.Play(g, crash);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(0, mine.Damage);
			Assert.Equal(3 + 3 + 3 + 1, g.Player2.Hero.Damage);
		}

		// ---------------- AV_114 Shivering Sorceress ----------------

		[Fact]
		public void ShiveringSorceress_ReducesTheHighestCostSpellByOne()
		{
			Game g = NewGame(CardClass.MAGE);
			IPlayable frostbolt = CardPlayTestHelper.Hand(g, Frostbolt);
			IPlayable flamestrike = CardPlayTestHelper.Hand(g, Flamestrike);
			IPlayable yeti = CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "AV_114");
			Assert.Equal(6, Cost(g, flamestrike));
			Assert.Equal(2, Cost(g, frostbolt));
			Assert.Equal(4, Cost(g, yeti));
		}

		// ---------------- GDB_237 Alien Encounters ----------------

		[Fact]
		public void AlienEncounters_CostsOneLessPerCardDiscoveredThisGame_SummonsTwoTauntBeasts()
		{
			Game g = NewGame(CardClass.HUNTER);
			IPlayable encounters = CardPlayTestHelper.Hand(g, "GDB_237");
			Assert.Equal(5, Cost(g, encounters));
			CardPlayTestHelper.PlayFromHand(g, "BAR_541", g.Player2.Hero);   // Runed Orb: Discover a spell
			CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, "BAR_541", g.Player2.Hero);
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(3, Cost(g, encounters));
			CardPlayTestHelper.Play(g, encounters);
			Assert.Equal(2, g.Player1.BoardZone.Count);
			Assert.All(g.Player1.BoardZone, m =>
			{
				Assert.Equal("GDB_237t", m.Card.Id);
				Assert.True(m.HasTaunt);
				Assert.Equal(2, m.AttackDamage);
				Assert.Equal(5, m.Health);
			});
		}

		// ---------------- VAC_332 Sea Shill ----------------

		[Fact]
		public void SeaShill_TheNextOtherClassCardCostsTwoLess_OnlyOnce()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g, "VAC_332");
			IPlayable yeti = CardPlayTestHelper.Hand(g, Yeti);
			IPlayable fireball = CardPlayTestHelper.Hand(g, Fireball);
			IPlayable frostbolt = CardPlayTestHelper.Hand(g, Frostbolt);
			Assert.Equal(4, Cost(g, yeti));
			Assert.Equal(2, Cost(g, fireball));
			Assert.Equal(0, Cost(g, frostbolt));
			CardPlayTestHelper.Play(g, fireball, g.Player2.Hero);
			Assert.Equal(2, Cost(g, frostbolt));
		}

		[Fact]
		public void SeaShill_DiscountLastsIntoTheNextTurn()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g, "VAC_332");
			IPlayable fireball = CardPlayTestHelper.Hand(g, Fireball);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(2, Cost(g, fireball));
		}

		// ---------------- ETC_201 Bunch of Bananas ----------------

		[Fact]
		public void BunchOfBananas_GivesPlusOne_AndComesBackThreeTimes()
		{
			Game g = NewGame(CardClass.HUNTER);
			Minion wisp = CardPlayTestHelper.Board(g.Player1, Wisp);
			CardPlayTestHelper.PlayFromHand(g, "ETC_201", wisp);
			Assert.Equal(2, wisp.AttackDamage);
			Assert.Equal(2, wisp.Health);
			IPlayable second = Assert.Single(g.Player1.HandZone);
			Assert.Equal("ETC_201t", second.Card.Id);
			CardPlayTestHelper.Play(g, second, wisp);
			IPlayable last = Assert.Single(g.Player1.HandZone);
			Assert.Equal("ETC_201t2", last.Card.Id);
			CardPlayTestHelper.Play(g, last, wisp);
			Assert.Empty(g.Player1.HandZone);
			Assert.Equal(4, wisp.AttackDamage);
			Assert.Equal(4, wisp.Health);
		}

		// ---------------- YOG_529 Forbidden Fruit ----------------

		[Fact]
		public void ForbiddenFruit_Attack_SpendsAllManaForThatMuchAttackThisTurn()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, "YOG_529", null, 1);
			Assert.Equal(10, g.Player1.Hero.AttackDamage);
			Assert.Equal(0, g.Player1.RemainingMana);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(0, g.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void ForbiddenFruit_Armor_GainsTwiceTheManaSpent()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, Wisp);
			g.Player1.UsedMana = 3;
			CardPlayTestHelper.PlayFromHand(g, "YOG_529", null, 2);
			Assert.Equal(14, g.Player1.Hero.Armor);
			Assert.Equal(0, g.Player1.RemainingMana);
			Assert.Equal(0, g.Player1.Hero.AttackDamage);
		}

		// ---------------- WW_383 Dryscale Deputy ----------------

		[Fact]
		public void DryscaleDeputy_TheNextSpellDrawnGivesACopy_OnlyOnce()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(g.Player1, Frostbolt, Fireball, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "WW_383");
			CardPlayTestHelper.PassRound(g);   // draws the Yeti
			Assert.Equal(new[] { Yeti }, g.Player1.HandZone.Select(p => p.Card.Id).ToArray());
			CardPlayTestHelper.PassRound(g);   // draws the Fireball and gets a copy
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.HandZone, Fireball));
			CardPlayTestHelper.PassRound(g);   // draws the Frostbolt, no copy
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.HandZone, Frostbolt));
		}
	}
}
