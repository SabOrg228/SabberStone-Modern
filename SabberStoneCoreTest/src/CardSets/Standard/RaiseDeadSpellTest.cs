// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Spells (damage / draw / control / mana). Every effect goes through the public
	/// path: Options() -> PLAY_CARD -> Game.Process.
	/// </summary>
	public class RaiseDeadSpellTest
	{
		private static bool Playable(Game game, IPlayable card) =>
			game.CurrentPlayer.Options().Any(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, card));

		// ---------------- SCH_514 Raise Dead ----------------

		[Fact]
		public void RaiseDead_ReturnsTwoDeadMinions_AndDamagesYourHero()
		{
			Game game = DiscardFixture.NewGame();
			Minion a = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion b = CardPlayTestHelper.Board(game.Player1, "CS2_172");
			FixtureGameBuilder.Kill(game, a);
			FixtureGameBuilder.Kill(game, b);
			IPlayable card = CardPlayTestHelper.Hand(game, "SCH_514");
			Assert.Equal(0, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(27, game.Player1.Hero.Health);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_172"));
		}

		[Fact]
		public void RaiseDead_OnlyOneMinionDied_ReturnsOne()
		{
			Game game = DiscardFixture.NewGame();
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_182"));
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "SCH_514"));
			Assert.Single(game.Player1.HandZone);
			Assert.Equal("CS2_182", game.Player1.HandZone[0].Card.Id);
		}

		[Fact]
		public void RaiseDead_EnemyDeadMinionsAreNotReturned()
		{
			Game game = DiscardFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "EX1_161"), enemy); // Naturalize on an enemy minion
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "SCH_514"));
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- CATA_526 Broxigar's Last Stand ----------------

		[Fact]
		public void BroxigarsLastStand_DrawsACardForEachMinionThatDied()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			DiscardFixture.FillDeck(game.Player1, 6);
			CardPlayTestHelper.Board(game.Player1, "CS2_231"); // 1/1
			CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion yeti = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "CATA_526");
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, yeti.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void BroxigarsLastStand_NothingDies_DrawsNothing()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			DiscardFixture.FillDeck(game.Player1, 6);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CATA_526"));
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- DEEP_003 Shimmer Shot ----------------

		[Fact]
		public void ShimmerShot_SummonsAMinionWithCostEqualToTheDamage()
		{
			Game game = DiscardFixture.NewGame(CardClass.HUNTER, CardClass.MAGE);
			IPlayable card = CardPlayTestHelper.Hand(game, "DEEP_003");
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.Play(game, card, game.Player2.Hero);
			Assert.Equal(29, game.Player2.Hero.Health);
			Assert.Single(game.Player1.BoardZone);
			Assert.Equal(1, game.Player1.BoardZone[0].Card.Cost);
		}

		[Fact]
		public void ShimmerShot_WithSpellDamage_SummonsAMinionOfThatCost()
		{
			Game game = DiscardFixture.NewGame(CardClass.HUNTER, CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "CS2_142"); // Kobold Geomancer, Spell Damage +1
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "DEEP_003"), game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Equal(2, game.Player1.BoardZone[1].Card.Cost);
		}

		// ---------------- RLK_818 Ricochet Shot ----------------

		[Fact]
		public void RicochetShot_DamagesThreeDifferentEnemiesForOne()
		{
			Game game = DiscardFixture.NewGame(CardClass.HUNTER, CardClass.MAGE);
			var enemies = new[] { CardPlayTestHelper.Board(game.Player2, "CS2_182"), CardPlayTestHelper.Board(game.Player2, "CS2_182"),
				CardPlayTestHelper.Board(game.Player2, "CS2_182"), CardPlayTestHelper.Board(game.Player2, "CS2_182") };
			IPlayable card = CardPlayTestHelper.Hand(game, "RLK_818");
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.Play(game, card);
			int damaged = enemies.Count(m => m.Damage == 1) + (game.Player2.Hero.Health == 29 ? 1 : 0);
			int total = enemies.Sum(m => m.Damage) + (30 - game.Player2.Hero.Health);
			Assert.Equal(3, damaged);
			Assert.Equal(3, total);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void RicochetShot_FewerThanThreeEnemies_HitsEachOnce()
		{
			Game game = DiscardFixture.NewGame(CardClass.HUNTER, CardClass.MAGE);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "RLK_818"));
			Assert.Equal(1, yeti.Damage);
			Assert.Equal(29, game.Player2.Hero.Health);
		}

		// ---------------- TTN_932 Chaotic Consumption ----------------

		[Fact]
		public void ChaoticConsumption_DestroysTheFriendlyTargetAndAnEnemyMinion()
		{
			Game game = DiscardFixture.NewGame();
			Minion mine = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "TTN_932");
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.Play(game, card, mine);
			Assert.True(mine.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
			Assert.True(theirs.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
		}

		[Fact]
		public void ChaoticConsumption_NotPlayableWithoutAnEnemyMinion()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "TTN_932");
			Assert.False(Playable(game, card));
		}

		[Fact]
		public void ChaoticConsumption_CannotTargetAnEnemyMinion()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "TTN_932");
			Assert.Null(CardPlayTestHelper.PlayOption(game, card, theirs));
		}

		// ---------------- TIME_873 Unleash the Crocolisks ----------------

		[Fact]
		public void UnleashTheCrocolisks_GainsArmorAndSummonsTwoBeastsForTheOpponent()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			IPlayable card = CardPlayTestHelper.Hand(game, "TIME_873");
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(10, game.Player1.Hero.Armor);
			Assert.Empty(game.Player1.BoardZone);
			Assert.Equal(2, game.Player2.BoardZone.Count);
			Assert.All(game.Player2.BoardZone, m =>
			{
				Assert.Equal("TIME_873t", m.Card.Id);
				Assert.Equal(2, m.AttackDamage);
				Assert.Equal(3, m.Health);
				Assert.True(m.IsRace(Race.BEAST));
			});
		}

		// ---------------- SW_085 Dark Alley Pact ----------------

		[Fact]
		public void DarkAlleyPact_SummonsATauntFiendWithStatsEqualToHandSize()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable card = CardPlayTestHelper.Hand(game, "SW_085");
			Assert.Equal(4, card.Cost);
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Hand(game, "CS2_231");
			CardPlayTestHelper.Play(game, card);
			var fiend = (Minion)game.Player1.BoardZone.Single();
			Assert.Equal("SW_085t", fiend.Card.Id);
			Assert.True(fiend.HasTaunt);
			Assert.Equal(3, fiend.AttackDamage);
			Assert.Equal(3, fiend.Health);
		}

		// ---------------- DINO_402 Bat Mask ----------------

		[Fact]
		public void BatMask_SetsTheTargetToOneOneAndFillsTheBoardWithCopies()
		{
			Game game = DiscardFixture.NewGame(CardClass.DEMONHUNTER, CardClass.MAGE);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player1, "CS2_231");
			IPlayable card = CardPlayTestHelper.Hand(game, "DINO_402");
			Assert.Equal(8, card.Cost);
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.Play(game, card, yeti);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(1, yeti.AttackDamage);
			Assert.Equal(1, yeti.Health);
			Assert.Equal(6, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_182") + CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_231") - 1);
			foreach (Minion m in game.Player1.BoardZone.Where(m => m.Card.Id == "CS2_182"))
			{
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
			}
		}

		// ---------------- EDR_570 Ominous Nightmares ----------------

		[Fact]
		public void OminousNightmares_FirstChoice_DamagesAllMinions()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			Minion mine = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "EDR_570");
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.Play(game, card, null, 1);
			Assert.Equal(1, mine.Damage);
			Assert.Equal(1, theirs.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void OminousNightmares_SecondChoice_BuffsADamagedMinion()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			Minion hurt = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			hurt.Damage = 2;
			Minion healthy = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "EDR_570");
			Assert.Null(CardPlayTestHelper.PlayOption(game, card, healthy, 2));
			CardPlayTestHelper.Play(game, card, hurt, 2);
			Assert.Equal(6, hurt.AttackDamage);
			Assert.Equal(5, hurt.Health); // 5 max Health - 2 Damage + 2
			Assert.Equal(4, healthy.AttackDamage);
		}

		// ---------------- WON_014 Invigorate ----------------

		[Fact]
		public void Invigorate_FirstChoice_GainsAnEmptyManaCrystal()
		{
			Game game = DiscardFixture.NewGame(CardClass.DRUID, CardClass.MAGE);
			game.Player1.BaseMana = 5;
			IPlayable card = CardPlayTestHelper.Hand(game, "WON_014");
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card, null, 1);
			Assert.Equal(6, game.Player1.BaseMana);
			Assert.Equal(3, game.Player1.RemainingMana);
		}

		[Fact]
		public void Invigorate_SecondChoice_DrawsACard()
		{
			Game game = DiscardFixture.NewGame(CardClass.DRUID, CardClass.MAGE);
			game.Player1.BaseMana = 5;
			DiscardFixture.FillDeck(game.Player1, 3);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "WON_014"), null, 2);
			Assert.Equal(5, game.Player1.BaseMana);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- CATA_496 Cursed Chains ----------------

		[Fact]
		public void CursedChains_TakesAnEnemyMinion_ItCannotAttackThisTurn()
		{
			Game game = DiscardFixture.NewGame();
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "CATA_496");
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card, theirs);
			Assert.Same(game.Player1.BoardZone, theirs.Zone);
			Assert.Equal(game.Player1, theirs.Controller);
			Assert.DoesNotContain(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
			                                                   ReferenceEquals(o.Source, theirs));
		}

		[Fact]
		public void CursedChains_ReturnsAtTheEndOfTheOpponentsTurn()
		{
			Game game = DiscardFixture.NewGame();
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CATA_496"), theirs);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(game.Player1, theirs.Controller);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(game.Player2, theirs.Controller);
			Assert.Same(game.Player2.BoardZone, theirs.Zone);
		}

		// ---------------- ETC_069 Crescendo ----------------

		[Fact]
		public void Crescendo_TakesFatigueDamageAndDealsThatMuchToAllEnemies()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "ETC_069");
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(29, game.Player1.Hero.Health);
			Assert.Equal(29, game.Player2.Hero.Health);
			Assert.Equal(1, theirs.Damage);
			Assert.Equal(1, game.Player1.Hero.Fatigue);

			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "ETC_069"));
			Assert.Equal(27, game.Player1.Hero.Health);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(3, theirs.Damage);
			Assert.Equal(2, game.Player1.Hero.Fatigue);
		}

		[Fact]
		public void Crescendo_FatigueCounterContinuesIntoTheNextDraw()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "ETC_069"));
			int health = game.Player1.Hero.Health;
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			// the turn draw from the empty deck is the second Fatigue: 2 damage
			Assert.Equal(health - 2, game.Player1.Hero.Health);
		}

		// ---------------- GDB_125 Healthstone ----------------

		[Fact]
		public void Healthstone_RestoresTheDamageYourHeroTookThisTurn()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 5);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "YOP_033")); // Backfire: 3 damage to your hero
			Assert.Equal(27, game.Player1.Hero.Health);
			IPlayable card = CardPlayTestHelper.Hand(game, "GDB_125");
			Assert.Equal(0, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void Healthstone_DoesNotHealDamageFromEarlierTurns()
		{
			Game game = DiscardFixture.NewGame();
			game.Player1.Hero.Damage = 5;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "GDB_125"));
			Assert.Equal(25, game.Player1.Hero.Health);
		}
	}
}
