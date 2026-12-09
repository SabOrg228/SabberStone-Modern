// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class ReturnOfTheLichKingTest
	{
		[Fact]
		public void REV_931_ConquerorsBanner_DrawsOnlyOwnCardsCostingMore()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_201");
			CardPlayTestHelper.Deck(game.Player2, "CS2_168", "CS2_168", "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "REV_931");

			Assert.Equal(3, game.Player1.HandZone.Count(p => p.Card.Id == "CS2_182" || p.Card.Id == "CS2_201"));
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CS2_168");
			Assert.Empty(game.Player1.DeckZone);
		}

		[Fact]
		public void REV_934_DecimatorOlgra_GainsForDamagedMinionsAndAttacksAllEnemies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			friendly.Damage = 1;
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			enemy.Damage = 1;
			Minion olgra = (Minion)CardPlayTestHelper.PlayFromHand(game, "REV_934");

			Assert.Equal(5, olgra.AttackDamage);
			Assert.Equal(9, olgra.BaseHealth);
			Assert.Equal(5, olgra.Health);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Equal(25, game.Player2.Hero.Health);
			Assert.Equal(1, friendly.Damage);
		}

		[Fact]
		public void REV_940_NecrolordDraka_EquipsDaggerAndCountsOtherCardsThisTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "REV_940");

			Assert.Equal(4, game.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(3, game.Player1.Hero.Weapon.Durability);
			Assert.Equal("REV_940t", game.Player1.Hero.Weapon.Card.Id);
		}

		[Fact]
		public void REV_950_DivineToll_GivesEveryFriendlyRayItsExactBuff()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "REV_950");

			Assert.Equal(friendly.Card.ATK + 10, friendly.AttackDamage);
			Assert.Equal(friendly.Card.Health + 10, friendly.Health);
		}

		[Fact]
		public void REV_950_DivineToll_DealsTenWhenEveryRayHitsOneEnemy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "REV_950");

			Assert.Single(game.Player2.GraveyardZone, p => p.Card.Id == "CS2_182");
		}

		[Fact]
		public void REV_951_Countess_AddsThreeInvitationsToADeckWithoutNeutrals()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_087", "CS2_089");
			CardPlayTestHelper.PlayFromHand(game, "REV_951");

			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.HandZone, "REV_951t"));
			Assert.All(game.Player1.HandZone.Where(p => p.Card.Id == "REV_951t"), invitation => Assert.Equal(2, invitation.Cost));
		}

		[Fact]
		public void REV_951_Countess_DoesNotAddInvitationsWhenTheDeckHasANeutral()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_087", "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "REV_951");

			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "REV_951t");
		}

		[Fact]
		public void RLK_123_BoneFlinger_DealsTwoAfterAFriendlyUndeadDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion undead = CardPlayTestHelper.Board(game.Player1, "RLK_650");
			FixtureGameBuilder.Kill(game, undead);
			CardPlayTestHelper.PlayFromHand(game, "RLK_123", game.Player2.Hero);

			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void RLK_206_MarkOfScorn_DrawsTheTopCardAndHitsTheLowestHealthEnemy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_008");
			Minion lower = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion higher = CardPlayTestHelper.Board(game.Player2, "AT_020");
			CardPlayTestHelper.PlayFromHand(game, "RLK_206");

			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_008");
			Assert.Equal(4, lower.Damage);
			Assert.Equal(0, higher.Damage);
		}

		[Fact]
		public void RLK_220_TenaciousSanlayn_DealsTwoToTheEnemyHeroAndLifesteals()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion sanlayn = (Minion)CardPlayTestHelper.PlayFromHand(game, "RLK_220");
			game.Player1.Hero.Damage = 4;
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, sanlayn, game.Player2.Hero);

			Assert.Equal(6, game.Player2.Hero.Damage);
			Assert.Equal(0, game.Player1.Hero.Damage);
		}

		[Fact]
		public void RLK_535_SavageYmirjar_RushesAndDiscardsExactlyTwoCards()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Hand(game, "CS2_168");
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_120");
			Minion ymirjar = (Minion)CardPlayTestHelper.PlayFromHand(game, "RLK_535");

			Assert.Equal(7, ymirjar.AttackDamage);
			Assert.Equal(7, ymirjar.Health);
			Assert.True(ymirjar.IsRush);
			string[] fillers = { "CS2_168", "CS2_182", "CS2_120" };
			Assert.Equal(2, game.Player1.GraveyardZone.Count(p => fillers.Contains(p.Card.Id)));
			Assert.Single(game.Player1.HandZone, p => fillers.Contains(p.Card.Id));
		}

		[Fact]
		public void RLK_537_TwistedTether_DestroysAMinionAndTransfersItsStatsToAnUndead()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable undead = CardPlayTestHelper.Hand(game, "RLK_123");
			CardPlayTestHelper.PlayFromHand(game, "RLK_537", target);

			Assert.Contains(target, game.Player2.GraveyardZone);
			Assert.Equal(6, ((Minion)undead).AttackDamage);
			Assert.Equal(8, ((Minion)undead).Health);
		}

		[Fact]
		public void RLK_545_EnergyShaper_TransformsSpellsKeepingTheirOriginalCosts()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable moonfire = CardPlayTestHelper.Hand(game, "CS2_008");
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			IPlayable minion = CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "RLK_545");

			Assert.Equal(CardType.SPELL, moonfire.Card.Type);
			Assert.Equal(3, moonfire.Card.Cost);
			Assert.Equal(0, moonfire.Cost);
			Assert.Equal(CardType.SPELL, fireball.Card.Type);
			Assert.Equal(7, fireball.Card.Cost);
			Assert.Equal(4, fireball.Cost);
			Assert.Equal("CS2_182", minion.Card.Id);
			Assert.Equal(CardType.MINION, minion.Card.Type);
		}

		[Fact]
		public void RLK_548_ArcaneWyrm_AddsAnArcaneBolt()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "RLK_548");

			IPlayable bolt = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "RLK_843");
			Assert.Equal(CardType.SPELL, bolt.Card.Type);
			Assert.Equal(1, bolt.Cost);
		}
	}
}
