// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class AnomaliesTest
	{
		private static readonly string[] Active = "TTN_002t14 TTN_002t43 TTN_002t41 TTN_002t15 TTN_002t20 TTN_002t32 TTN_002t30 TTN_002t5 TTN_002t9 TTN_002t44 TTN_002t22 TTN_002t24 TTN_002t50 TTN_002t36 TTN_002t45 TTN_002t1 TTN_002t21 TTN_002t11 TTN_002t35".Split(' ');

		private static Game Start(int seed, bool both)
		{
			var first = Enumerable.Repeat(Cards.FromId("CS2_231"), 20).Concat(new[] { Cards.FromId("YOG_530") }).ToList();
			var second = Enumerable.Repeat(Cards.FromId("CS2_231"), 20).ToList();
			if (both) second.Add(Cards.FromId("YOG_530"));
			var g = new Game(new GameConfig
			{
				RandomSeed = seed, StartPlayer = 1, Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.PRIEST,
				Player1Deck = first, Player2Deck = second, FormatType = FormatType.FT_WILD, FillDecks = false, Shuffle = false
			});
			g.StartGame();
			return g;
		}

		[Fact]
		public void Chogall_InBothDecksAlwaysChoosesOneSharedAnomaly_FromAllNineteenActiveOnes()
		{
			var seen = new HashSet<string>();
			for (int seed = 1; seed <= 200; seed++)
			{
				Game g = Start(seed, true);
				string[] ids = g.IdEntityDic.Values.Where(p => Active.Contains(p.Card.Id)).Select(p => p.Card.Id).Distinct().ToArray();
				seen.Add(Assert.Single(ids));
				Assert.DoesNotContain(g.IdEntityDic.Values, p => p.Card.Id == "TTN_002t29");
			}
			Assert.Equal(Active.OrderBy(x => x), seen.OrderBy(x => x));
		}

		[Fact]
		public void Chogall_InOneDeckCanEitherActivateOrLeaveTheGameUnchanged()
		{
			var seen = new HashSet<bool>();
			for (int seed = 1; seed <= 30; seed++)
			{
				Game g = Start(seed, false);
				seen.Add(g.IdEntityDic.Values.Any(p => Active.Contains(p.Card.Id)));
			}
			Assert.Equal(2, seen.Count);
		}

		[Theory]
		[InlineData("TTN_002t14", "OG_134", 1)]
		[InlineData("TTN_002t50", "TTN_922", 1)]
		[InlineData("TTN_002t36", "OG_123", 2)]
		public void StartingCards_AreAddedToBothPlayers(string anomaly, string card, int count)
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(g, anomaly);
			Assert.Equal(count, CardPlayTestHelper.Count(g.Player1.HandZone, card));
			Assert.Equal(count, CardPlayTestHelper.Count(g.Player2.HandZone, card));
			Assert.All(g.Player1.HandZone, p => Assert.True(p.Card.Implemented, p.Card.Id));
		}

		[Fact]
		public void StartingHealthAndMana_AffectBothPlayersExactly()
		{
			Game g = FixtureGameBuilder.NewGame();
			g.Player1.BaseMana = 2;
			g.Player2.BaseMana = 2;
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t24");
			Assert.Equal(35, g.Player1.Hero.Health);
			Assert.Equal(35, g.Player2.Hero.Health);
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t11");
			Assert.Equal(3, g.Player1.BaseMana);
			Assert.Equal(3, g.Player2.BaseMana);
		}

		[Fact]
		public void FastTrack_ReducesEachExistingHandCardButNotFutureCards()
		{
			Game g = FixtureGameBuilder.NewGame();
			IPlayable own = CardPlayTestHelper.Hand(g, "CS2_182"), enemy = CardPlayTestHelper.Hand(g, "CS2_182", g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t32");
			Assert.Equal(3, own.Cost);
			Assert.Equal(3, enemy.Cost);
			Assert.Equal(4, CardPlayTestHelper.Hand(g, "CS2_182").Cost);
		}

		[Fact]
		public void GiftOfGluttony_DrawsExactlyTwoForEachPlayer()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t5");
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.Equal(2, g.Player2.HandZone.Count);
		}

		[Fact]
		public void SeeingDouble_CopiesBothOriginalHandsWithoutCopyingTheNewCopiesAgain()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Hand(g, "CS2_182");
			CardPlayTestHelper.Hand(g, "CS2_231", g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t22");
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.HandZone, "CS2_231"));
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player2.HandZone, "CS2_182"));
		}

		[Theory]
		[InlineData("TTN_002t43", "CS2_182", 3, 4)]
		[InlineData("TTN_002t45", "CS2_029", 3, 4)]
		public void FirstCardDiscount_IsSpentOnlyOnTheMatchingTypeAndResetsEachTurn(string anomaly, string id, int firstCost, int secondCost)
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(g, anomaly);
			CardPlayTestHelper.PassRound(g);
			IPlayable first = CardPlayTestHelper.Hand(g, id), second = CardPlayTestHelper.Hand(g, id);
			g.AuraUpdate();
			Assert.Equal(firstCost, first.Cost);
			CardPlayTestHelper.Play(g, first, id == "CS2_029" ? g.Player2.Hero : null);
			Assert.Equal(secondCost, second.Cost);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(firstCost, second.Cost);
		}

		[Fact]
		public void LightInTheDark_DiscountsBothCurrentAndReplacementHeroPowers()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t9");
			g.AuraUpdate();
			Assert.Equal(1, g.Player1.Hero.HeroPower.Cost);
			Assert.Equal(1, g.Player2.Hero.HeroPower.Cost);
			CardPlayTestHelper.PlayFromHand(g, "TOY_400t6");
			g.AuraUpdate();
			Assert.Equal(0, g.Player1.Hero.HeroPower.Cost);
		}

		[Fact]
		public void ArmyOfTheCorrupted_KeepsTheDiscountAfterObjection()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t43");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, "MAW_006");
			CardPlayTestHelper.EndTurn(g);
			IPlayable first = CardPlayTestHelper.Hand(g, "CS2_182"), second = CardPlayTestHelper.Hand(g, "CS2_182");
			Assert.Equal(3, first.Cost);
			CardPlayTestHelper.Play(g, first);
			Assert.Empty(g.Player1.BoardZone);
			Assert.Equal(3, second.Cost);
			CardPlayTestHelper.Play(g, second);
			Assert.Same(second, Assert.Single(g.Player1.BoardZone));
			Assert.Equal(4, CardPlayTestHelper.Hand(g, "CS2_182").Cost);
		}

		[Theory]
		[InlineData("TTN_002t15", 1, 0)]
		[InlineData("TTN_002t20", 0, 1)]
		public void UnspentMana_TurnEndRewardsHaveTheExactAmount(string anomaly, int drawn, int coins)
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(g, anomaly);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(drawn + coins, g.Player1.HandZone.Count);
			Assert.Equal(coins, CardPlayTestHelper.Count(g.Player1.HandZone, "GAME_005"));
		}

		[Fact]
		public void Fortifications_GivesExactlyOneHealthToOneMinionAtTurnEnd()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion first = CardPlayTestHelper.Board(g.Player1, "CS2_182"), second = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t30");
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(11, first.Health + second.Health);
			Assert.Equal(4, first.AttackDamage);
		}

		[Fact]
		public void Fortifications_ExcludesDormantMinions()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion dormant = CardPlayTestHelper.Board(g.Player1, "BT_850");
			Minion active = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			int health = dormant.Health;
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t30");
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(health, dormant.Health);
			Assert.Equal(6, active.Health);
		}

		[Fact]
		public void TwistReality_ShufflesOneCopyOfOnlyTheFirstCardEachOwnTurn()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t21");
			CardPlayTestHelper.PassRound(g);
			int before = g.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(g, "CS2_231");
			CardPlayTestHelper.PlayFromHand(g, "CS2_182");
			Assert.Equal(before + 1, g.Player1.DeckZone.Count);
			Assert.Single(g.Player1.DeckZone, p => p.Card.Id == "CS2_231");
		}

		[Fact]
		public void TwistReality_UsesTheFirstNonCounteredCard()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t21");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, "EX1_287");
			CardPlayTestHelper.EndTurn(g);
			int count = g.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(g, "CS2_029", g.Player2.Hero);
			Assert.Equal(0, g.Player2.Hero.Damage);
			Assert.Equal(count, g.Player1.DeckZone.Count);
			CardPlayTestHelper.PlayFromHand(g, "CS2_231");
			Assert.Equal(count + 1, g.Player1.DeckZone.Count);
			Assert.Single(g.Player1.DeckZone, p => p.Card.Id == "CS2_231");
		}

		[Fact]
		public void OpportunityKnocks_DrawsAnAffordableCardOnTheFirstDrawOfTheTurn()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t44");
			CardPlayTestHelper.Deck(g.Player1, "CS2_231", "CS2_182", "CS2_182");
			g.Player1.BaseMana = 1;
			CardPlayTestHelper.PassRound(g);
			Assert.Single(g.Player1.HandZone, p => p.Card.Id == "CS2_231");
			Assert.Equal(2, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void OpportunityKnocks_RespectsTheTopCardWhenSeveralCardsAreAffordable()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t44");
			CardPlayTestHelper.Deck(g.Player1, "CS2_231", "CS2_231", "CS2_182");
			IPlayable top = g.Player1.DeckZone.TopCard;
			g.Player1.BaseMana = 3;
			CardPlayTestHelper.PassRound(g);
			Assert.Same(top, Assert.Single(g.Player1.HandZone));
		}

		[Fact]
		public void GoldenCards_AppliesToBothHandsAndFutureGeneratedCards()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Hand(g, "CS2_182");
			CardPlayTestHelper.Hand(g, "CS2_182", g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t35");
			Assert.All(g.Player1.HandZone, p => Assert.Equal(1, p[GameTag.PREMIUM]));
			Assert.All(g.Player2.HandZone, p => Assert.Equal(1, p[GameTag.PREMIUM]));
			CardPlayTestHelper.PlayFromHand(g, "GIFT_01");
			Assert.All(g.Player1.HandZone, p => Assert.Equal(1, p[GameTag.PREMIUM]));
		}

		[Fact]
		public void SurgingInspiration_UpgradesBothHeroPowers()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t1");
			Assert.Equal("AT_132_MAGE", g.Player1.Hero.HeroPower.Card.Id);
			Assert.Equal("AT_132_PRIEST", g.Player2.Hero.HeroPower.Card.Id);
		}

		[Fact]
		public void ControlTheMakers_GivesOneAttackOnlyOnTheOwnersTurn_AndCloneIsIndependent()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TTN_002t41");
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(1, g.Player1.Hero.AttackDamage);
			Assert.Equal(0, g.Player2.Hero.AttackDamage);
			Game clone = g.Clone(resetRandomSeed: false);
			CardPlayTestHelper.EndTurn(clone);
			Assert.Equal(0, clone.Player1.Hero.AttackDamage);
			Assert.Equal(1, clone.Player2.Hero.AttackDamage);
			Assert.Equal(1, g.Player1.Hero.AttackDamage);
		}
	}
}
