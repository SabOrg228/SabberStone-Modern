// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>subsystem A: Zerg and Protoss (tags 3457 / 3469).</summary>
	public class StarCraftTest
	{
		private const GameTag Zerg = (GameTag)3457, Protoss = (GameTag)3469;
		private const string Zergling = "SC_010";      // 1-Cost Zerg minion
		private const string Infestor = "SC_002";
		private const string Sentry = "SC_764";        // 2-Cost Protoss minion
		private const string VoidRay = "SC_783";       // 3-Cost Protoss minion
		private const string ShieldBattery = "SC_759"; // 2-Cost Protoss spell
		private const string Zealot = "SC_751t";

		private static void Refill(Game g) => g.CurrentPlayer.UsedMana = 0;

		[Fact]
		public void Factions_AreTheCardTags()
		{
			Assert.Equal(1, Cards.FromId(Zergling)[Zerg]);
			Assert.Equal(1, Cards.FromId(Sentry)[Protoss]);
			Assert.Equal(1, Cards.FromId(ShieldBattery)[Protoss]);
		}

		[Fact]
		public void Infestor_Deathrattle_ZergHavePlusOneAttackForTheRestOfTheGame()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion zergling = CardPlayTestHelper.Board(g.Player1, Zergling);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			Minion infestor = FixtureGameBuilder.PlayMinion(g, Infestor);
			FixtureGameBuilder.Kill(g, infestor);
			Assert.Equal(2, zergling.AttackDamage);
			Assert.Equal(4, yeti.AttackDamage);
			Refill(g);
			Minion later = FixtureGameBuilder.PlayMinion(g, Zergling);
			Assert.Equal(2, later.AttackDamage);
		}

		[Fact]
		public void HiveQueen_EndOfTurnLarva_TransformsIntoAZergMinionNextTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(g, "SC_003");
			CardPlayTestHelper.EndTurn(g);
			IPlayable larva = g.Player1.HandZone.Single();
			Assert.Equal("SC_003t", larva.Card.Id);
			CardPlayTestHelper.EndTurn(g);
			Assert.NotEqual("SC_003t", larva.Card.Id);
			Assert.Equal(1, larva.Card[Zerg]);
			Assert.Equal(CardType.MINION, larva.Card.Type);
		}

		[Fact]
		public void Hydralisk_HitsOncePlusOncePerOtherZerg()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(g.Player1, Zergling);
			CardPlayTestHelper.Board(g.Player1, Zergling);
			FixtureGameBuilder.PlayMinion(g, "SC_008");
			Assert.Equal(30 - 2 * 3, g.Player2.Hero.Health);
		}

		[Fact]
		public void Roach_DrawnGivesACopy_AndGrowsNextToAnotherZerg()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(g.Player1, "SC_012");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(2, g.Player1.HandZone.Count(p => p.Card.Id == "SC_012"));
			Refill(g);
			var first = (Minion)g.Player1.HandZone.First(p => p.Card.Id == "SC_012");
			CardPlayTestHelper.Play(g, first);
			Assert.Equal(2, first.AttackDamage);
			var second = (Minion)g.Player1.HandZone.First(p => p.Card.Id == "SC_012");
			CardPlayTestHelper.Play(g, second);
			Assert.Equal(3, second.AttackDamage);
			Assert.Equal(4, second.Health);
		}

		[Fact]
		public void NydusWorm_DrawsTwoZergCardsThatCostOneLess()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(g.Player1, Zergling, BoardAndWeaponFixture.Yeti, "SC_008", BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(g, "SC_015");
			Assert.Equal(new[] { "SC_008", Zergling }, g.Player1.HandZone.Select(p => p.Card.Id).OrderBy(x => x).ToArray());
			Assert.Equal(0, g.Player1.HandZone.Single(p => p.Card.Id == Zergling).Cost);
			Assert.Equal(2, g.Player1.HandZone.Single(p => p.Card.Id == "SC_008").Cost);
		}

		[Fact]
		public void Viper_StealsAMinionFromHand_OtherZergGainRebornAndAttackIt()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Clear(g.Player2.HandZone);
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Croc, g.Player2); // 2/3
			Minion zergling = CardPlayTestHelper.Board(g.Player1, Zergling);
			FixtureGameBuilder.PlayMinion(g, "SC_018");
			Assert.Empty(g.Player2.HandZone);
			Minion croc = g.Player2.BoardZone.Single();
			Assert.Equal(BoardAndWeaponFixture.Croc, croc.Card.Id);
			Assert.Equal(3 - 1, croc.Health);
			// The 1/1 Zergling died attacking and came back through Reborn.
			Minion back = g.Player1.BoardZone.GetAll().Single(m => m.Card.Id == Zergling);
			Assert.NotSame(zergling, back);
		}

		[Fact]
		public void Mutalisk_HitsTheNeighbours_AndTheHeroForAMissingNeighbour()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion left = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion target = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion muta = CardPlayTestHelper.Board(g.Player1, "SC_022");
			CardPlayTestHelper.Attack(g, muta, target);
			Assert.Equal(5 - 5, HealthOrZero(target));
			Assert.Equal(5 - 5, HealthOrZero(left));
			Assert.Equal(30 - 5, g.Player2.Hero.Health);
		}

		private static int HealthOrZero(Minion m) => m.Zone.Type == Zone.PLAY ? m.Health : 0;

		[Fact]
		public void ChronoBoost_DrawsTwoProtossCards_AndSummonsAChargingZealot()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(g.Player1, Sentry, BoardAndWeaponFixture.Yeti, ShieldBattery, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(g, "SC_750");
			Assert.Equal(new[] { ShieldBattery, Sentry }, g.Player1.HandZone.Select(p => p.Card.Id).OrderBy(x => x).ToArray());
			Minion zealot = g.Player1.BoardZone.Single();
			Assert.Equal(Zealot, zealot.Card.Id);
			Assert.Equal(3, zealot.AttackDamage);
			Assert.Equal(4, zealot.Health);
			Assert.True(zealot.HasCharge);
		}

		[Fact]
		public void PhotonCannon_KillingAMinionMakesProtossMinionsCheaperThisGame()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			IPlayable sentry = CardPlayTestHelper.Hand(g, Sentry);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "SC_753", yeti);
			Assert.Equal(2, sentry.Cost);
			Minion croc = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(g, "SC_753", croc);
			Assert.Equal(1, sentry.Cost);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(1, sentry.Cost);
		}

		[Fact]
		public void Sentry_Deathrattle_ProtossMinionsCostOneLessThisGame()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			IPlayable voidRay = CardPlayTestHelper.Hand(g, VoidRay);
			Minion sentry = FixtureGameBuilder.PlayMinion(g, Sentry);
			FixtureGameBuilder.Kill(g, sentry);
			Assert.Equal(2, voidRay.Cost);
		}

		[Fact]
		public void ConstructPylons_NextProtossCardThisTurnOnly()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			IPlayable voidRay = CardPlayTestHelper.Hand(g, VoidRay);
			IPlayable battery = CardPlayTestHelper.Hand(g, ShieldBattery);
			CardPlayTestHelper.PlayFromHand(g, "SC_755");
			Assert.Equal(1, voidRay.Cost);
			Assert.Equal(0, battery.Cost);
			CardPlayTestHelper.Play(g, battery);
			Assert.Equal(3, voidRay.Cost);
			CardPlayTestHelper.PlayFromHand(g, "SC_755");
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(3, voidRay.Cost);
		}

		[Fact]
		public void ShieldBattery_SixArmor_NextProtossSpellCostsTwoLess()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			IPlayable voidRay = CardPlayTestHelper.Hand(g, VoidRay);
			IPlayable cannon = CardPlayTestHelper.Hand(g, "SC_753");
			CardPlayTestHelper.PlayFromHand(g, ShieldBattery);
			Assert.Equal(6, g.Player1.Hero.Armor);
			Assert.Equal(3, voidRay.Cost);
			Assert.Equal(0, cannon.Cost);
		}

		[Fact]
		public void Hallucination_CopyOfAProtossMinionTakesDoubleDamage()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion ray = CardPlayTestHelper.Board(g.Player1, VoidRay);
			CardPlayTestHelper.PlayFromHand(g, "SC_757", ray);
			Minion copy = g.Player1.BoardZone.GetAll().Last();
			Assert.Equal(VoidRay, copy.Card.Id);
			Assert.NotSame(ray, copy);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, copy);
			Assert.False(copy.HasDivineShield);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, copy);
			Assert.Equal(2 - 2, HealthOrZero(copy));
		}

		[Fact]
		public void Mothership_BattlecryAndDeathrattle_TwoProtossMinionsEach()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			var mother = (Minion)CardPlayTestHelper.Hand(g, "SC_762");
			CardPlayTestHelper.PlayFromHand(g, "SC_755"); // 12 -> 10 mana
			Assert.Equal(10, mother.Cost);
			CardPlayTestHelper.Play(g, mother);
			Refill(g);
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p => Assert.True(p.Card.Type == CardType.MINION && p.Card[Protoss] == 1, p.Card.Id));
			FixtureGameBuilder.Kill(g, mother);
			Assert.Equal(4, g.Player1.HandZone.Count(p => p.Card.Type == CardType.MINION && p.Card[Protoss] == 1));
		}

		[Fact]
		public void VoidRay_GainsTwoTwoOnlyWhenPlayedForZero()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion full = FixtureGameBuilder.PlayMinion(g, VoidRay);
			Assert.Equal(3, full.AttackDamage);
			Assert.Equal(2, full.Health);
			IPlayable cheap = CardPlayTestHelper.Hand(g, VoidRay);
			Minion sentry = FixtureGameBuilder.PlayMinion(g, Sentry);
			FixtureGameBuilder.Kill(g, sentry);
			Assert.Equal(2, cheap.Cost);
			CardPlayTestHelper.PlayFromHand(g, "SC_755");
			Assert.Equal(0, cheap.Cost);
			CardPlayTestHelper.Play(g, cheap);
			Assert.Equal(3 + 2, ((Minion)cheap).AttackDamage);
			Assert.Equal(2 + 2, ((Minion)cheap).Health);
		}
	}
}
