// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class StarshipTest
	{
		[Fact]
		public void LockOnSetsHealthToOneAndDiscountsOneLaunch()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			C65Ship.Build(game, C65Ship.Capacitor);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", target);

			CardPlayTestHelper.PlayFromHand(game, "SC_407", target);

			Assert.Equal(1, target.Health);
			Assert.Equal(1, target.BaseHealth);
			Assert.Equal(2, C65Ship.Discount(game.Player1));
			C65Ship.Launch(game, usedMana: 3);
			Assert.Equal(6, game.Player1.UsedMana);
			Assert.Equal(0, C65Ship.Discount(game.Player1));
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void GhostDestroysOnlyTheCheapestEnemyHandCardWhileBuilding(bool building)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			if (building)
				C65Ship.Build(game, C65Ship.Capacitor);
			IPlayable cheap = CardPlayTestHelper.Hand(game, "CS2_231", game.Player2);
			IPlayable expensive = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);

			Minion ghost = FixtureGameBuilder.PlayMinion(game, "SC_408");

			Assert.True(ghost.HasStealth);
			Assert.Equal(!building, cheap.Zone == game.Player2.HandZone);
			Assert.Same(game.Player2.HandZone, expensive.Zone);
		}

		[Theory]
		[InlineData(false, false, 0)]
		[InlineData(true, false, 5)]
		[InlineData(true, true, 5)]
		public void SiegeTankDealsTenAndOnlyItsDeployedFormSpillsExcess(bool launch, bool shield, int spill)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			IPlayable tank = CardPlayTestHelper.Hand(game, "SC_413");
			if (launch)
			{
				C65Ship.Build(game, C65Ship.Capacitor);
				C65Ship.Launch(game);
			}
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			target.HasDivineShield = shield;
			Assert.Equal(launch ? "SC_413t" : "SC_413", tank.Card.Id);

			CardPlayTestHelper.Play(game, tank);

			Assert.Same(shield ? (object)game.Player2.BoardZone : game.Player2.GraveyardZone, target.Zone);
			Assert.False(target.HasDivineShield);
			if (shield)
				Assert.Equal(5, target.Health);
			Assert.Equal(spill, game.Player2.Hero.Damage);
		}

		[Theory]
		[InlineData(false, 5)]
		[InlineData(true, 10)]
		public void ThorDealsFiveAndRepeatsOncePerLaunch(bool launch, int damage)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			if (launch)
			{
				C65Ship.Build(game, C65Ship.Capacitor);
				C65Ship.Launch(game);
				CardPlayTestHelper.PassRound(game);
			}
			IPlayable thor = CardPlayTestHelper.Hand(game, "SC_414");

			CardPlayTestHelper.Play(game, thor, game.Player2.Hero);

			Assert.Equal(launch ? "SC_414t" : "SC_414", thor.Card.Id);
			Assert.Equal(damage, game.Player2.Hero.Damage);
		}

		[Fact]
		public void LaunchProgressIsLocalToTheClonedGameAndAppliesWhenDrawing()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			C65Ship.Build(game, C65Ship.Capacitor);
			CardPlayTestHelper.Deck(game.Player1, "SC_413");
			Game clone = game.Clone(resetRandomSeed: false);

			C65Ship.Launch(clone);
			CardPlayTestHelper.PassRound(clone);
			CardPlayTestHelper.PassRound(game);

			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "SC_413");
			Assert.Single(clone.Player1.HandZone, p => p.Card.Id == "SC_413t");
		}

		[Fact]
		public void PlayingAnotherDarkTemplarMergesThemAfterTheBattlecry()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion firstTarget = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion secondTarget = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "SC_752", firstTarget);
			Assert.Same(game.Player2.GraveyardZone, firstTarget.Zone);
			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "SC_752");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "SC_752", secondTarget);

			Assert.Same(game.Player2.GraveyardZone, secondTarget.Zone);
			Minion archon = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("SC_671t1", archon.Card.Id);
			Assert.Equal(8, archon.Health);
			Assert.Equal(8, archon.AttackDamage);
			Minion witness = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, witness.Health);
			Assert.Equal(8, game.Player2.Hero.Damage);
		}

		[Fact]
		public void CarrierSummonsFourInterceptorsThatAttackTheLoneEnemy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			game.Player1.TemporaryMana = 2;
			FixtureGameBuilder.PlayMinion(game, "SC_756");

			CardPlayTestHelper.EndTurn(game);

			Minion[] interceptors = game.Player1.BoardZone.Where(m => m.Card.Id == "SC_756t").ToArray();
			Assert.Equal(4, interceptors.Length);
			Assert.All(interceptors, m =>
			{
				Assert.Equal(4, m.AttackDamage);
				Assert.Equal(1, m.Health);
			});
			Assert.Equal(16, game.Player2.Hero.Damage);
		}
	}
}
