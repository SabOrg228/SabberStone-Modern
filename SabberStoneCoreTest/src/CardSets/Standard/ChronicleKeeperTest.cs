// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Battlecries and spells. Every check goes through Options() -> Game.Process().</summary>
	public class ChronicleKeeperTest
	{
		private const string Flamestrike = "CS2_032";   // 7 mana spell

		[Fact]
		public void ChronicleKeeper_WithADragonInHandGainsTauntAndDivineShield()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Dragon);
			Minion keeper = FixtureGameBuilder.PlayMinion(g, "TIME_062");
			Assert.True(keeper.HasTaunt);
			Assert.True(keeper.HasDivineShield);
		}

		[Fact]
		public void ChronicleKeeper_WithoutADragonStaysPlain()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			Minion keeper = FixtureGameBuilder.PlayMinion(g, "TIME_062");
			Assert.False(keeper.HasTaunt);
			Assert.False(keeper.HasDivineShield);
		}

		[Fact]
		public void WeaverOfTheCycle_DealsThreeOnlyWhileHoldingAFivePlusSpell()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(g, Flamestrike);
			CardPlayTestHelper.PlayFromHand(g, "EDR_472", enemy);
			Assert.Equal(2, enemy.Health);

			Game g2 = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion enemy2 = CardPlayTestHelper.Board(g2.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(g2, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(g2, "EDR_472", enemy2);
			Assert.Equal(5, enemy2.Health);
		}

		[Fact]
		public void CuriousExplorer_DeathrattleReducesAnOpponentHandMinionByTwo()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			IPlayable inHand = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti, g.Player2);
			IPlayable spell = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Fireball, g.Player2);
			CardPlayTestHelper.ClearDeck(g.Player2);
			Minion explorer = FixtureGameBuilder.PlayMinion(g, "TLC_244");
			FixtureGameBuilder.Kill(g, explorer);
			Assert.Equal(2, inHand.Cost);
			Assert.Equal(4, spell.Cost);
		}

		[Fact]
		public void ReadyTheFleet_BuffsTheTargetAndMinionsSharingATypeWithIt()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion raptor = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Raptor);
			Minion croc = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TLC_441", raptor);
			Assert.Equal(4, raptor.AttackDamage);
			Assert.Equal(4, raptor.Health);
			Assert.Equal(3, croc.AttackDamage);
			Assert.Equal(5, croc.Health);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
		}

		[Fact]
		public void RavasaurMatriarch_KindredDealsItsAttackToTheTarget()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			FixtureGameBuilder.PlayMinion(g, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.PassRound(g);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TLC_825", enemy);
			Assert.Contains(enemy, g.Player2.GraveyardZone);
		}

		[Fact]
		public void RavasaurMatriarch_WithoutKindredDealsNothing()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TLC_825", enemy);
			Assert.Equal(5, enemy.Health);
		}

		[Fact]
		public void ChillspineStegodon_HitsTwoEnemyMinionsForTwo_KindredFreezesThem()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(g, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.PassRound(g);
			Minion a = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion c = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(g, "DINO_413");
			Minion[] hit = new[] { a, b, c }.Where(m => m.Health == 3).ToArray();
			Assert.Equal(2, hit.Length);
			Assert.All(hit, m => Assert.True(m.IsFrozen));
			Assert.False(new[] { a, b, c }.Single(m => m.Health == 5).IsFrozen);
		}

		[Fact]
		public void ChillspineStegodon_WithoutKindredDoesNotFreeze()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion a = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(g, "DINO_413");
			Assert.Equal(3, a.Health);
			Assert.Equal(3, b.Health);
			Assert.False(a.IsFrozen);
			Assert.False(b.IsFrozen);
		}

		[Fact]
		public void AwakeningTremors_GivesThreeOneCostWorms()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g, "TTN_081");
			var worms = g.Player1.HandZone.Where(p => p.Card.Id == "TTN_081t").ToArray();
			Assert.Equal(3, worms.Length);
			Assert.All(worms, w => Assert.Equal(1, w.Cost));
		}

		[Fact]
		public void PatchworkPals_GivesAllThreeCompanionsCostingOneLess()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g, "TOY_353");
			var hand = g.Player1.HandZone.ToArray();
			Assert.Equal(new[] { "NEW1_032", "NEW1_033", "NEW1_034" }, hand.Select(p => p.Card.Id).OrderBy(i => i).ToArray());
			Assert.All(hand, p => Assert.Equal(p.Card.Cost - 1, p.Cost));
		}

		[Fact]
		public void Teamwork_SummonsFourAndGetsFourRecruits()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(g, "MEND_900");
			Assert.Equal(4, g.Player1.BoardZone.Count(m => m.Card.Id == "CS2_101t"));
			Assert.Equal(4, g.Player1.HandZone.Count(p => p.Card.Id == "CS2_101t"));
		}

		[Fact]
		public void TwilightMistress_ReturnsAllEnemyMinionsToTheirHand()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion own = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Raptor);
			FixtureGameBuilder.PlayMinion(g, "CATA_201");
			Assert.Empty(g.Player2.BoardZone);
			Assert.Equal(2, g.Player2.HandZone.Count);
			Assert.Contains(own, g.Player1.BoardZone);
		}

		[Fact]
		public void ShadowWordSteal_MovesTheEnemyMinionToYourHand()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			int handBefore = g.Player2.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(g, "DEEP_021", enemy);
			Assert.Empty(g.Player2.BoardZone);
			Assert.Equal(handBefore, g.Player2.HandZone.Count);
			IPlayable stolen = Assert.Single(g.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, stolen.Card.Id);
			Assert.Equal(g.Player1, stolen.Controller);
		}

		[Fact]
		public void Tenwu_ReturnsAFriendlyMinionThatCostsOneThisTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "DMF_071", yeti);
			IPlayable back = Assert.Single(g.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, back.Card.Id);
			Assert.Equal(1, back.Cost);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(4, back.Cost);
		}

		[Fact]
		public void ReservedSpot_OnlyMinionGetsBuffAndCostsTwoLess()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			IPlayable only = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "WORK_021");
			Assert.Equal(8, ((Minion)only).AttackDamage);
			Assert.Equal(9, ((Minion)only).Health);
			Assert.Equal(2, only.Cost);
		}

		[Fact]
		public void ReservedSpot_OneOfSeveralMinionsGetsTheBuffWithoutDiscount()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			IPlayable a = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			IPlayable b = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "WORK_021");
			Minion[] hand = new[] { (Minion)a, (Minion)b };
			Assert.Equal(1, hand.Count(m => m.AttackDamage == 8 && m.Health == 9));
			Assert.Equal(1, hand.Count(m => m.AttackDamage == 4 && m.Health == 5));
			Assert.All(hand, m => Assert.Equal(4, m.Cost));
		}

		[Fact]
		public void ApexisBlast_SummonsAFiveCostMinionOnlyWithoutMinionsInDeck()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(g, "BT_291", g.Player2.Hero);
			Assert.Equal(25, g.Player2.Hero.Health);
			Minion summoned = Assert.Single(g.Player1.BoardZone);
			Assert.Equal(5, summoned.Card.Cost);

			Game g2 = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(g2.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g2, "BT_291", g2.Player2.Hero);
			Assert.Empty(g2.Player1.BoardZone);
		}

		[Fact]
		public void LightningRod_DamagesFriendlyForTwoThenRandomEnemyForFour()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion own = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TIME_212", own);
			Assert.Equal(3, own.Health);
			Assert.Equal(1, enemy.Health);
		}

		[Fact]
		public void WhispersOfTheDeep_SilencesAndSplitsItsAttackAmongEnemyMinions()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion own = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Senjin);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TSC_211", own);
			Assert.True(own.IsSilenced);
			Assert.Equal(5 - 3, enemy.Health);
		}

		[Fact]
		public void KabalOutfitter_BattlecryAndDeathrattleBuffAnotherFriendlyMinion()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion other = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			Minion outfitter = FixtureGameBuilder.PlayMinion(g, "BAR_915");
			Assert.Equal(5, other.AttackDamage);
			Assert.Equal(6, other.Health);
			Assert.Equal(3, outfitter.AttackDamage);
			FixtureGameBuilder.Kill(g, outfitter);
			Assert.Equal(6, other.AttackDamage);
			Assert.Equal(7, other.Health);
		}

		[Fact]
		public void MinecartCruiser_OverloadsTwoUnlessAnElementalWasPlayedLastTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(g, "WW_326");
			Assert.Equal(2, g.Player1.OverloadOwed);

			Game g2 = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(g2, BoardAndWeaponFixture.Elemental);
			CardPlayTestHelper.PassRound(g2);
			FixtureGameBuilder.PlayMinion(g2, "WW_326");
			Assert.Equal(0, g2.Player1.OverloadOwed);
		}

		[Fact]
		public void Misfire_RandomTargetsDealSixDamageInTotal()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion[] yetis = { CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti), CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti), CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti) };
			IPlayable misfire = CardPlayTestHelper.Hand(g, "WW_348");
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.Play(g, misfire);
			Assert.Null(g.Player1.Choice);
			Assert.Equal(15 - 6, yetis.Sum(y => y.Health));
		}

		[Fact]
		public void Misfire_QuickdrawLetsThePlayerPickEveryTarget()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion[] yetis = { CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti), CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti), CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti) };
			CardPlayTestHelper.PlayFromHand(g, "WW_348");
			CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.Pick(g, 1);
			CardPlayTestHelper.Pick(g, 2);
			Assert.Equal(5 - 3, yetis[0].Health);
			Assert.Equal(5 - 2, yetis[1].Health);
			Assert.Equal(5 - 1, yetis[2].Health);
		}
	}
}
