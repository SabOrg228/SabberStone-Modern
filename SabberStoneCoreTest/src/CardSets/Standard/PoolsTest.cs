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
	public class PoolsTest
	{
		private static Game NewGame(int seed = 1)
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.PRIEST, seed);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat("CS2_182", 20).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat("CS2_182", 20).ToArray());
			return g;
		}

		private static string Canonical(string id) => id.StartsWith("CORE_") || id.StartsWith("VAN_") ? id.Substring(id.IndexOf('_') + 1) : id;

		// Fixed lists and hand order: card panels for Dreamplanner Zephrys and Harth Stonebrew.
		private static readonly string[][] Tours =
		{
			"EX1_066 EX1_619 EX1_622 CS2_093 CS2_026 EX1_246 CS1_112 EX1_259 EX1_334 CS2_012 EX1_626 CS2_022 EX1_197 EX1_303 EX1_309 EX1_407 NEW1_007 CS2_028 NEW1_004 CS2_032 EX1_312".Split(' '),
			"EX1_144 EX1_295 EX1_250 EX1_164 CS2_077 EX1_110 EX1_354 EX1_016 NEW1_008 EX1_559 EX1_411 EX1_198 EX1_573 EX1_323 EX1_298 EX1_383 CS1_113 EX1_572 EX1_105".Split(' '),
			"EX1_238 EX1_308 EX1_124 CS2_024 DS1_233 CS2_045 CS2_039 EX1_241 CS2_011 CS2_029 EX1_408 CS2_046 EX1_567 EX1_116 EX1_384 NEW1_010 EX1_414 EX1_543 EX1_279".Split(' ')
		};

		private static readonly string[][] Hands =
		{
			"RLK_730 RLK_741 RLK_720 RLK_706 RLK_051 LEG_RLK_125 RLK_087 LEG_RLK_071".Split(' '),
			"RLK_512 RLK_713 TSC_052 RLK_063 RLK_015 RLK_025 RLK_223 RLK_042".Split(' '),
			"TSC_069 RLK_707 RLK_062 RLK_970 RLK_958 RLK_225 RLK_018 RLK_061".Split(' '),
			"TOY_400t3 TOY_401t TOY_400t7 TOY_401t2 TOY_400t6 TOY_400t4 TOY_400t5 TOY_400t8".Split(' '),
			"LOOT_541 LOOT_392 ICC_832 EX1_161 GIL_198 LOOT_051 ICC_054 LOOT_054".Split(' '),
			"LOOT_080 LOOT_079 EX1_533 EX1_610 KAR_004 ICC_828 KAR_006 EX1_611".Split(' '),
			"EX1_561 EX1_295 CS2_026 NEW1_021 CS2_031 CS2_029 CS2_024 EX1_559".Split(' '),
			"BT_334 BT_026 BT_024 SCH_248 YOP_011 BT_011 BT_025 BT_020".Split(' '),
			"DRG_660 BT_198 DRG_099 DRG_050 DRG_242 DRG_303 DRG_300 DRG_246".Split(' '),
			"EX1_049 BRM_007 EX1_145 EX1_050 LOE_077 GVG_069 EX1_144 NEW1_004".Split(' '),
			"LOOT_373 ICC_466 LOOT_358 UNG_205 LOOT_516 GIL_622 GIL_820 UNG_025".Split(' '),
			"LOOT_420 LOOT_161 ICC_831 EX1_564 EX1_310 LOOT_368 ICC_041 LOOT_017".Split(' '),
			"EX1_400 BRM_019 EX1_607 CS2_108 EX1_604 FP1_021 BRM_028 EX1_084".Split(' ')
		};

		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		[InlineData(2)]
		public void Dreamplanner_OffersAllToursAndGeneratesTwoFromTheirFixedPools(int tour)
		{
			var seen = new HashSet<string>();
			for (int seed = 1; seed <= 100; seed++)
			{
				Game g = NewGame(seed);
				CardPlayTestHelper.PlayFromHand(g, "WORK_027");
				Assert.Equal(new[] { "WORK_027t1", "WORK_027t2", "WORK_027t3" }, CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id));
				CardPlayTestHelper.Pick(g, tour);
				Assert.Null(g.Player1.Choice);
				Assert.Equal(2, g.Player1.HandZone.Count);
				foreach (IPlayable p in g.Player1.HandZone)
				{
					Assert.Contains(Canonical(p.Card.Id), Tours[tour]);
					Assert.True(p.Card.Implemented, p.Card.Id);
					seen.Add(Canonical(p.Card.Id));
				}
			}
			Assert.Equal(Tours[tour].OrderBy(x => x), seen.OrderBy(x => x));
		}

		[Fact]
		public void Harth_ReplacesAnyHandWithEightCardsInTheExactOrder_AndCanRollEveryHand()
		{
			var seen = new HashSet<int>();
			for (int seed = 1; seed <= 200; seed++)
			{
				Game g = NewGame(seed);
				IPlayable old = CardPlayTestHelper.Hand(g, "CS2_231");
				CardPlayTestHelper.PlayFromHand(g, "GIFT_01");
				Assert.DoesNotContain(old, g.Player1.HandZone);
				Assert.Equal(8, g.Player1.HandZone.Count);
				string[] ids = g.Player1.HandZone.Select(p => Canonical(p.Card.Id)).ToArray();
				int hand = Array.FindIndex(Hands, h => h.SequenceEqual(ids));
				Assert.InRange(hand, 0, Hands.Length - 1);
				seen.Add(hand);
				Assert.All(g.Player1.HandZone, p => Assert.True(p.Card.Implemented, p.Card.Id));
			}
			Assert.Equal(13, seen.Count);
		}

		[Fact]
		public void Harth_IsOncePerPlayerForTheWholeGame_AndCloneDoesNotChangeTheOriginal()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "GIFT_01");
			Game clone = g.Clone(resetRandomSeed: false);
			CardPlayTestHelper.Clear(clone.Player1.HandZone);
			IPlayable kept = CardPlayTestHelper.Hand(clone, "CS2_231");
			clone.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(clone, "GIFT_01");
			Assert.Same(kept, Assert.Single(clone.Player1.HandZone));
			Assert.Equal(8, g.Player1.HandZone.Count);
		}

		[Fact]
		public void HarthsSaroniteChainGang_CopiesTheHandBuffedMinion()
		{
			Game g = NewGame();
			IPlayable gang = CardPlayTestHelper.Hand(g, "CORE_ICC_466");
			CardPlayTestHelper.PlayFromHand(g, "CFM_753");
			CardPlayTestHelper.Play(g, gang);
			Minion[] copies = g.Player1.BoardZone.Where(p => p.Card.Id == "CORE_ICC_466").ToArray();
			Assert.Equal(2, copies.Length);
			Assert.All(copies, minion =>
			{
				Assert.Equal(3, minion.AttackDamage);
				Assert.Equal(4, minion.Health);
				Assert.True(minion.HasTaunt);
			});
		}

		[Fact]
		public void ExtravagantToursJaraxxus_IsTheEightCostHeroWithBloodFuryAndInferno()
		{
			Game g = NewGame();
			g.Player1.Hero.Damage = 4;
			IPlayable jaraxxus = CardPlayTestHelper.Hand(g, "CORE_EX1_323");
			Assert.Equal(8, jaraxxus.Cost);
			CardPlayTestHelper.Play(g, jaraxxus);
			Assert.Same(jaraxxus, g.Player1.Hero);
			Assert.Equal(26, g.Player1.Hero.Health);
			Assert.Equal(5, g.Player1.Hero.Armor);
			Assert.Equal(3, g.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(8, g.Player1.Hero.Weapon.Durability);
			CardPlayTestHelper.UseHeroPower(g);
			Minion infernal = Assert.Single(g.Player1.BoardZone);
			Assert.Equal(6, infernal.AttackDamage);
			Assert.Equal(6, infernal.Health);
		}

		[Theory]
		[InlineData(1, "LOE_077 EX1_559 EX1_350 EX1_383 AT_072")]
		[InlineData(2, "BAR_080 EX1_110 EX1_016 RLK_593 EX1_414")]
		public void Champions_ChoosesTheFactionAndGivesTwoDiscountedChampions(int choice, string expected)
		{
			var seen = new HashSet<string>();
			for (int seed = 1; seed <= 30; seed++)
			{
				Game g = NewGame(seed);
				CardPlayTestHelper.PlayFromHand(g, "WON_113", chooseOne: choice);
				Assert.Equal(2, g.Player1.HandZone.Count);
				foreach (IPlayable p in g.Player1.HandZone)
				{
					Assert.Contains(Canonical(p.Card.Id), expected.Split(' '));
					Assert.Equal(Math.Max(0, p.Card.Cost - 2), p.Cost);
					seen.Add(Canonical(p.Card.Id));
				}
			}
			Assert.Equal(expected.Split(' ').OrderBy(x => x), seen.OrderBy(x => x));
		}

		[Fact]
		public void Liadrin_ReturnsEveryFriendlyTargetedSpellIncludingRepeatedCasts()
		{
			Game g = NewGame();
			Minion own = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(g, "CS2_092", own);
			CardPlayTestHelper.PlayFromHand(g, "CS2_092", own);
			CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
			g.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(g, "BT_334");
			Assert.Equal(new[] { "CS2_092", "CS2_092" }, g.Player1.HandZone.Select(p => p.Card.Id));
		}

		[Fact]
		public void Obliterate_DestroysTheTargetAndDealsExactlyThreeToItsHero()
		{
			Game g = NewGame();
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(g, "LEG_RLK_125", enemy);
			Assert.IsType<GraveyardZone>(enemy.Zone);
			Assert.Equal(27, g.Player1.Hero.Health);
		}

		[Fact]
		public void FirstEditionTwinSlice_GivesOneAttackTwiceForZeroMana_AndExpires()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TOY_400t3");
			Assert.Equal(1, g.Player1.Hero.AttackDamage);
			IPlayable second = Assert.Single(g.Player1.HandZone);
			Assert.Equal("TOY_400t3t", second.Card.Id);
			Assert.Equal(0, second.Cost);
			CardPlayTestHelper.Play(g, second);
			Assert.Equal(2, g.Player1.Hero.AttackDamage);
			Assert.Equal(0, g.Player1.UsedMana);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(0, g.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void FirstEditionSkull_CostsFiveAndDiscountsThreeDrawnCards()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TOY_401t");
			Assert.Equal(5, g.Player1.UsedMana);
			Assert.Equal(3, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p => Assert.Equal(1, p.Cost));
		}

		[Fact]
		public void FirstEditionEyeBeam_CostsZeroAtTheHandEdgeAndHealsThree()
		{
			Game g = NewGame();
			g.Player1.Hero.Damage = 5;
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(g, "TOY_400t8", enemy);
			Assert.Equal(0, g.Player1.UsedMana);
			Assert.Equal(2, enemy.Health);
			Assert.Equal(28, g.Player1.Hero.Health);
		}

		[Fact]
		public void FirstEditionAltruis_DamagesAllEnemiesAfterAnEdgeCard()
		{
			Game g = NewGame();
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			Minion altruis = (Minion)CardPlayTestHelper.PlayFromHand(g, "TOY_401t2");
			Assert.Equal(3, g.Player1.UsedMana);
			Assert.Equal(3, altruis.AttackDamage);
			CardPlayTestHelper.PlayFromHand(g, "CS2_231");
			Assert.Equal(4, enemy.Health);
			Assert.Equal(29, g.Player2.Hero.Health);
		}

		[Fact]
		public void FirstEditionPriestess_DealsExactlySixAtItsOwnersTurnEnd()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TOY_400t5");
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(24, g.Player2.Hero.Health);
		}

		[Fact]
		public void FirstEditionAntaen_AwakensAfterTwoOwnTurnsAndDealsTen()
		{
			Game g = NewGame();
			Minion antaen = (Minion)CardPlayTestHelper.PlayFromHand(g, "TOY_400t4");
			Assert.Equal(1, antaen[GameTag.DORMANT]);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(1, antaen[GameTag.DORMANT]);
			Assert.Equal(30, g.Player2.Hero.Health);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(0, antaen[GameTag.DORMANT]);
			Assert.Equal(20, g.Player2.Hero.Health);
		}

		[Fact]
		public void FirstEditionWarglaives_HasFourDurabilityAndCanAttackAgainAfterAMinion()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TOY_400t7");
			Assert.Equal(4, g.Player1.Hero.Weapon.Durability);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_231");
			CardPlayTestHelper.Attack(g, g.Player1.Hero, enemy);
			CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
			Assert.Equal(27, g.Player2.Hero.Health);
			Assert.Equal(2, g.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void FirstEditionMetamorphosis_DealsFiveTwiceThenRestoresTheSamePower()
		{
			Game g = NewGame();
			HeroPower original = g.Player1.Hero.HeroPower;
			CardPlayTestHelper.PlayFromHand(g, "TOY_400t6");
			Assert.Equal(5, g.Player1.UsedMana);
			CardPlayTestHelper.UseHeroPower(g, g.Player2.Hero);
			Assert.Equal(25, g.Player2.Hero.Health);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.UseHeroPower(g, g.Player2.Hero);
			Assert.Equal(20, g.Player2.Hero.Health);
			Assert.Same(original, g.Player1.Hero.HeroPower);
		}

		[Theory]
		[InlineData("DRG_660", 1, 0)]
		[InlineData("DRG_660t2", 2, 0)]
		[InlineData("DRG_660t3", 4, 5)]
		public void Galakrond_DestroysTheStatedNumber_AndHasAWorkingPriestPower(string id, int kills, int attack)
		{
			Game g = NewGame();
			for (int i = 0; i < 5; i++) CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(g, id);
			Assert.Equal(5 - kills, g.Player2.BoardZone.Count);
			Assert.Equal(5, g.Player1.Hero.Armor);
			Assert.Equal(attack, g.Player1.Hero.AttackDamage);
			Assert.Equal("DRG_238p5", g.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.UseHeroPower(g);
			IPlayable added = Assert.Single(g.Player1.HandZone);
			Assert.True(Cards.IsClassCard(added.Card, CardClass.PRIEST), added.Card.Id);
			Assert.Equal(CardType.MINION, added.Card.Type);
			Assert.True(added.Card.Implemented);
		}
	}
}
