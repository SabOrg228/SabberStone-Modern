// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class SunkenOpeningTest
	{
		[Fact]
		public void GardensGrace_ReducesOnlyForHolyManaSpentAndGivesFourFourAndDivineShield()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable grace = CardPlayTestHelper.Hand(game, "TSC_061");

			CardPlayTestHelper.PlayFromHand(game, "CS1_112");
			CardPlayTestHelper.PlayFromHand(game, "CS2_087", friendly);
			CardPlayTestHelper.PlayFromHand(game, "EX1_277");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");

			Assert.Equal(6, grace.Cost);
			CardPlayTestHelper.Play(game, grace, friendly);

			Assert.Equal((11, 9), (friendly.AttackDamage, friendly.Health));
			Assert.True(friendly.HasDivineShield);
			Assert.Equal(0, game.Player1.RemainingMana);
		}

		[Fact]
		public void GardensGrace_CanTargetAnEnemyMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "TSC_061", enemy);

			Assert.Equal((8, 9), (enemy.AttackDamage, enemy.Health));
			Assert.True(enemy.HasDivineShield);
		}

		[Theory]
		[InlineData(2, 0)]
		[InlineData(3, 3)]
		public void SlitheringDeathscale_DealsThreeOnlyAfterThreeSpellsWhileHeld(int spells, int expectedDamage)
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable deathscale = CardPlayTestHelper.Hand(game, "TSC_064");
			for (int i = 0; i < spells; i++)
				CardPlayTestHelper.PlayFromHand(game, "GAME_005");

			CardPlayTestHelper.Play(game, deathscale);

			Assert.Equal(expectedDamage, enemy.Damage);
			Assert.Equal(expectedDamage, game.Player2.Hero.Damage);
		}

		[Theory]
		[InlineData(false, 6)]
		[InlineData(true, 12)]
		public void TwinbowTerrorcoil_DoublesNextSpellOnlyAfterSpellWasCastWhileHeld(bool castWhileHeld, int expectedDamage)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			IPlayable twinbow = CardPlayTestHelper.Hand(game, "TSC_071");
			if (castWhileHeld)
				CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.Play(game, twinbow);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);

			Assert.Equal(expectedDamage, game.Player2.Hero.Damage);
		}

		[Fact]
		public void TwinbowTerrorcoil_RepeatsAtTheSameLivingTarget()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable twinbow = CardPlayTestHelper.Hand(game, "TSC_071");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.Play(game, twinbow);

			CardPlayTestHelper.PlayFromHand(game, "CS2_024", target);

			Assert.Equal(6, target.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void TwinbowTerrorcoil_ConsumesItsNextCastOnASecret()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			IPlayable twinbow = CardPlayTestHelper.Hand(game, "TSC_071");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.Play(game, twinbow);
			CardPlayTestHelper.PlayFromHand(game, "EX1_287");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);

			Assert.Equal(6, game.Player2.Hero.Damage);
			Assert.Single(game.Player1.SecretZone);
		}

		[Fact]
		public void Queensguard_CountsBothCopiesOfASpellThatCastsTwice()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			IPlayable twinbow = CardPlayTestHelper.Hand(game, "TSC_071");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.Play(game, twinbow);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);

			Minion queensguard = FixtureGameBuilder.PlayMinion(game, "TSC_213");

			Assert.Equal(12, game.Player2.Hero.Damage);
			Assert.Equal((5, 6), (queensguard.AttackDamage, queensguard.Health));
		}

		[Fact]
		public void ConchsCall_DrawsANagaAndASpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "TSC_213");

			CardPlayTestHelper.PlayFromHand(game, "TSC_072");

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "TSC_213"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_029"));
		}

		[Fact]
		public void Queensguard_GainsOneOneForEachSpellCastThisTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");

			Minion queensguard = FixtureGameBuilder.PlayMinion(game, "TSC_213");

			Assert.Equal((4, 5), (queensguard.AttackDamage, queensguard.Health));
		}

		[Theory]
		[InlineData(0, 2, 3)]
		[InlineData(1, 3, 4)]
		[InlineData(2, 4, 5)]
		public void Queensguard_UsesTheExactResolvedSpellCount(int spells, int expectedAttack, int expectedHealth)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			for (int i = 0; i < spells; i++)
				CardPlayTestHelper.PlayFromHand(game, "GAME_005");

			Minion queensguard = FixtureGameBuilder.PlayMinion(game, "TSC_213");

			Assert.Equal((expectedAttack, expectedHealth), (queensguard.AttackDamage, queensguard.Health));
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(true, 2)]
		public void Glaiveshark_DamagesAllEnemiesOnlyAfterHeroAttacked(bool attacked, int expectedDamage)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			if (attacked)
			{
				CardPlayTestHelper.PlayFromHand(game, "CS2_080");
				CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			}

			FixtureGameBuilder.PlayMinion(game, "TSC_610");

			Assert.Equal(expectedDamage, enemy.Damage);
			Assert.Equal((attacked ? 4 : 0), game.Player2.Hero.Damage);
		}

		[Fact]
		public void Voidgill_DeathrattleBuffsOnlyMurlocsInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion voidgill = CardPlayTestHelper.Board(game.Player1, "TSC_614");
			Minion murloc = (Minion)CardPlayTestHelper.Hand(game, "EX1_507");
			Minion other = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");

			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "EX1_161"), voidgill);

			Assert.Equal((4, 4), (murloc.AttackDamage, murloc.Health));
			Assert.Equal((4, 5), (other.AttackDamage, other.Health));
		}

		[Fact]
		public void SpitelashSiren_AlternatesNagaAndSpellRefreshes()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "TSC_620");

			FixtureGameBuilder.PlayMinion(game, "TSC_213");
			Assert.Equal(6, game.Player1.RemainingMana);

			FixtureGameBuilder.PlayMinion(game, "TSC_213");
			Assert.Equal(4, game.Player1.RemainingMana);

			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Assert.Equal(7, game.Player1.RemainingMana);
		}

		[Fact]
		public void WrathspineEnchanter_CastsOneCopyOfEachSchoolFromHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion first = CardPlayTestHelper.Board(game.Player2, "EX1_563");
			Minion second = CardPlayTestHelper.Board(game.Player2, "EX1_563");
			first.Health = 30;
			second.Health = 30;
			CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.Hand(game, "CS2_024");
			CardPlayTestHelper.Hand(game, "EX1_238");

			FixtureGameBuilder.PlayMinion(game, "TSC_630");

			Assert.Equal(12, first.Damage + second.Damage + game.Player2.Hero.Damage);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_029"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_024"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "EX1_238"));
		}

		[Fact]
		public void PiranhaPoacher_AddsItsPiranhaAtTheEndOfItsOwnersTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(game, "TSC_633");

			CardPlayTestHelper.EndTurn(game);

			Minion piranha = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
			Assert.Equal("TSC_638t3", piranha.Card.Id);
			Assert.True(piranha.IsRush);
		}

		[Fact]
		public void IniStormcoil_OffersOnlyFriendlyMechsAndSummonsAnEnhancedCopy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion mech = CardPlayTestHelper.Board(game.Player1, "GVG_006");
			Minion nonMech = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable ini = CardPlayTestHelper.Hand(game, "TSC_649");

			Assert.Null(CardPlayTestHelper.PlayOption(game, ini, nonMech));
			CardPlayTestHelper.Play(game, ini, mech);

			Minion iniMinion = (Minion)ini;
			Minion copy = Assert.Single(game.Player1.BoardZone, minion => minion != mech && minion != nonMech && minion != iniMinion);
			Assert.Equal(mech.Card.Id, copy.Card.Id);
			Assert.True(copy.IsRush);
			Assert.True(copy.HasWindfury);
			Assert.True(copy.HasDivineShield);
		}
	}
}
