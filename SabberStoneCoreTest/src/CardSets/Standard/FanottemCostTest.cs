// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// cards whose cost depends on the game state, and "your next X costs less" discounts.
	/// </summary>
	public class FanottemCostTest
	{
		// ---------------- JAM_030 Fanottem, Lord of the Opera ----------------

		[Fact]
		public void Fanottem_CostEqualsCardsInDeck()
		{
			Game game = DrawAndTargetFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 6);
			IPlayable card = CardPlayTestHelper.Hand(game, "JAM_030");
			game.AuraUpdate();
			Assert.Equal(6, card.Cost);
			CardPlayTestHelper.ClearDeck(game.Player1);
			game.AuraUpdate();
			Assert.Equal(0, card.Cost);
			Minion fanottem = (Minion)card;
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(10, game.Player1.RemainingMana);
			Assert.True(fanottem.HasTaunt);
			Assert.True(fanottem.HasLifeSteal);
		}

		// ---------------- TID_077 Lightray ----------------

		[Fact]
		public void Lightray_CostsOneLessForEachPaladinCardPlayed()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PALADIN);
			IPlayable card = CardPlayTestHelper.Hand(game, "TID_077");
			game.AuraUpdate();
			Assert.Equal(9, card.Cost);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_087"), yeti); // Blessing of Might (Paladin)
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_087"), yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_120")); // neutral minion
			Assert.Equal(7, card.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(7, card.Cost);
		}

		// ---------------- JAM_028 Blood Treant ----------------

		[Fact]
		public void BloodTreant_CostsHealthInsteadOfMana()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.DRUID);
			IPlayable card = CardPlayTestHelper.Hand(game, "JAM_028");
			Assert.Equal(5, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(25, game.Player1.Hero.Health);
			Assert.Equal(10, game.Player1.RemainingMana);
			Assert.Single(game.Player1.BoardZone);
		}

		[Fact]
		public void BloodTreant_PlayableWithoutMana()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.DRUID);
			game.Player1.UsedMana = 10;
			Assert.True(DrawAndTargetFixture.Playable(game, CardPlayTestHelper.Hand(game, "JAM_028")));
		}

		// ---------------- TOY_519 Everything Must Go! ----------------

		[Fact]
		public void EverythingMustGo_CostsLessPerCardDrawnThisTurn_AndSummonsTwoFourCostMinions()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.ROGUE);
			DiscardFixture.FillDeck(game.Player1, 5);
			IPlayable card = CardPlayTestHelper.Hand(game, "TOY_519");
			game.AuraUpdate();
			int start = card.Cost;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_023")); // Arcane Intellect: draw 2
			Assert.Equal(start - 2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(4, m.Card.Cost));
		}

		[Fact]
		public void EverythingMustGo_BaseCost()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.ROGUE);
			game.Player1.NumCardsDrawnThisTurn = 0;
			IPlayable card = CardPlayTestHelper.Hand(game, "TOY_519");
			game.AuraUpdate();
			Assert.Equal(8, card.Cost);
		}

		// ---------------- YOD_032 Frenzied Felwing ----------------

		[Fact]
		public void FrenziedFelwing_CostsLessPerDamageToTheOpponentThisTurn()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.MAGE);
			IPlayable card = CardPlayTestHelper.Hand(game, "YOD_032");
			game.AuraUpdate();
			Assert.Equal(4, card.Cost);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_024"), game.Player2.Hero); // Frostbolt: 3
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, card.Cost);
		}

		// ---------------- GDB_320 Eredar Brute ----------------

		[Fact]
		public void EredarBrute_CostsLessPerEnemyMinion()
		{
			Game game = DrawAndTargetFixture.NewGame();
			IPlayable card = CardPlayTestHelper.Hand(game, "GDB_320");
			game.AuraUpdate();
			Assert.Equal(7, card.Cost);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			game.AuraUpdate();
			Assert.Equal(5, card.Cost);
		}

		// ---------------- TOY_907 Safety Goggles ----------------

		[Fact]
		public void SafetyGoggles_CostsZeroWithoutArmor_AndGainsSix()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.WARRIOR);
			IPlayable card = CardPlayTestHelper.Hand(game, "TOY_907");
			game.AuraUpdate();
			Assert.Equal(0, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(6, game.Player1.Hero.Armor);
			Assert.Equal(10, game.Player1.RemainingMana);
			IPlayable second = CardPlayTestHelper.Hand(game, "TOY_907");
			game.AuraUpdate();
			Assert.Equal(2, second.Cost);
		}

		// ---------------- GDB_333 Space Pirate ----------------

		[Fact]
		public void SpacePirate_Deathrattle_NextWeaponCostsOneLess()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.WARRIOR);
			IPlayable axe = CardPlayTestHelper.Hand(game, "CS2_106");
			IPlayable axe2 = CardPlayTestHelper.Hand(game, "CS2_106");
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			int axeCost = axe.Cost;
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "GDB_333"));
			Assert.Equal(axeCost - 1, axe.Cost);
			Assert.Equal(4, yeti.Cost);
			CardPlayTestHelper.Play(game, axe);
			Assert.Equal(axeCost, axe2.Cost);
		}

		// ---------------- REV_374 Shadowborn ----------------

		[Fact]
		public void Shadowborn_Deathrattle_ReducesTheHighestCostShadowSpell()
		{
			Game game = DrawAndTargetFixture.NewGame();
			IPlayable pain = CardPlayTestHelper.Hand(game, "CS2_234");      // Shadow Word: Pain
			IPlayable mindControl = CardPlayTestHelper.Hand(game, "CS1_113"); // Mind Control (Shadow, 10)
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			int painCost = pain.Cost, mcCost = mindControl.Cost, fireballCost = fireball.Cost;
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "REV_374"));
			Assert.Equal(mcCost - 3, mindControl.Cost);
			Assert.Equal(painCost, pain.Cost);
			Assert.Equal(fireballCost, fireball.Cost);
		}

		// ---------------- REV_939 Serrated Bone Spike ----------------

		[Fact]
		public void SerratedBoneSpike_Kill_NextCardThisTurnCostsTwoLess()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.ROGUE);
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable yeti2 = CardPlayTestHelper.Hand(game, "CS2_182");
			Minion raptor = CardPlayTestHelper.Board(game.Player2, "CS2_172"); // 3/2
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "REV_939"), raptor);
			Assert.True(DrawAndTargetFixture.Dead(raptor));
			Assert.Equal(2, yeti.Cost);
			CardPlayTestHelper.Play(game, yeti);
			Assert.Equal(4, yeti2.Cost);
		}

		[Fact]
		public void SerratedBoneSpike_TargetSurvives_NoDiscount()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.ROGUE);
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "REV_939"), enemy);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(4, yeti.Cost);
		}

		[Fact]
		public void SerratedBoneSpike_DiscountEndsWithTheTurn()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.ROGUE);
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "REV_939"), CardPlayTestHelper.Board(game.Player2, "CS2_172"));
			Assert.Equal(2, yeti.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, yeti.Cost);
		}

		// ---------------- ETC_106 Frequency Oscillator ----------------

		[Fact]
		public void FrequencyOscillator_NextMechCostsOneLess()
		{
			Game game = DrawAndTargetFixture.NewGame();
			IPlayable golem = CardPlayTestHelper.Hand(game, "EX1_556");
			IPlayable golem2 = CardPlayTestHelper.Hand(game, "EX1_556");
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			int golemCost = golem.Cost;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "ETC_106"));
			Assert.Equal(golemCost - 1, golem.Cost);
			Assert.Equal(4, yeti.Cost);
			CardPlayTestHelper.Play(game, yeti);
			Assert.Equal(golemCost - 1, golem.Cost);
			CardPlayTestHelper.Play(game, golem);
			Assert.Equal(golemCost, golem2.Cost);
		}

		// ---------------- BAR_074 Far Watch Post ----------------

		[Fact]
		public void FarWatchPost_OpponentsDrawnCardCostsOneMore()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player2, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BAR_074"));
			CardPlayTestHelper.EndTurn(game);
			IPlayable drawn = game.Player2.HandZone.Single(p => p.Card.Id == "CS2_182");
			Assert.Equal(5, drawn.Cost);
		}

		[Fact]
		public void FarWatchPost_CannotAttack_AndDoesNotTaxOwnDraws()
		{
			Game game = DrawAndTargetFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 3);
			Minion post = CardPlayTestHelper.Board(game.Player1, "BAR_074");
			Assert.DoesNotContain(game.Player1.Options(), o => ReferenceEquals(o.Source, post) &&
			                                                   o.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.MINION_ATTACK);
			CardPlayTestHelper.PassRound(game);
			Assert.All(game.Player1.HandZone, p => Assert.Equal(4, p.Cost));
		}

		[Fact]
		public void FarWatchPost_TaxStopsAtTen()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player2, "CS1_113"); // Mind Control, 10
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BAR_074"));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(10, game.Player2.HandZone.Single(p => p.Card.Id == "CS1_113").Cost);
		}
	}
}
