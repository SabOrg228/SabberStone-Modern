// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Damage / destroy / armor / discard cards and cost / aura cards.
	/// Every effect goes through the public path: Options() -> PLAY_CARD / ACTIVATE_LOCATION / attack -> Game.Process.
	/// </summary>
	public class MiscTest
	{
		private const string Ogre = "CS2_200";           // Boulderfist Ogre 6/7
		private const string Illidari = "BT_036t";       // Illidari 1/1 Rush (replay facts)
		private const string LightningBolt = "EX1_238";  // Shaman, Overload (1)
		private const string Flamestrike = "CS2_032";    // 7-cost spell
		private const string TwistingNether = "EX1_312"; // 8-cost spell
		private const string TreeOfLife = "GVG_033";     // 9-cost spell
		private const string Pyroblast = "EX1_279";      // 10-cost spell
		private const string UltimateInfestation = "ICC_085"; // 10-cost spell (Mind Control CS1_113 costs 9 in 255130)

		private static Minion Tank(Controller c, string id = Ogre)
		{
			Minion m = CardPlayTestHelper.Board(c, id);
			m.BaseHealth = 20;
			return m;
		}

		// ---------------- CS3_022 Fogsail Freebooter ----------------

		[Fact]
		public void FogsailFreebooter_WithWeapon_DealsTwoToTheTarget()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			var freebooter = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS3_022", yeti);
			Assert.Equal(2, yeti.Damage);
			Assert.Equal(2, freebooter.AttackDamage);
			Assert.Equal(2, freebooter.Health);
		}

		[Fact]
		public void FogsailFreebooter_WithWeapon_CanHitTheEnemyHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);
			CardPlayTestHelper.PlayFromHand(game, "CS3_022", game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void FogsailFreebooter_WithoutWeapon_DealsNoDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "CS3_022");
			Assert.Equal(0, yeti.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		// ---------------- ETC_356 Altered Chord ----------------

		[Fact]
		public void AlteredChord_NotOverloaded_CostsFive_AndDealsSixWithLifesteal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			game.Player1.Hero.Damage = 10;
			Minion tank = Tank(game.Player2);
			IPlayable chord = CardPlayTestHelper.Hand(game, "ETC_356");
			game.AuraUpdate();
			Assert.Equal(5, chord.Cost);
			CardPlayTestHelper.Play(game, chord, tank);
			Assert.Equal(6, tank.Damage);
			Assert.Equal(26, game.Player1.Hero.Health);
			Assert.Equal(5, game.Player1.UsedMana);
		}

		[Fact]
		public void AlteredChord_Overloaded_CostsThreeLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, LightningBolt, game.Player2.Hero);
			Assert.Equal(1, game.Player1.OverloadOwed);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(1, game.Player1.OverloadLocked);
			IPlayable chord = CardPlayTestHelper.Hand(game, "ETC_356");
			game.AuraUpdate();
			Assert.Equal(2, chord.Cost);
			Minion tank = Tank(game.Player2);
			int used = game.Player1.UsedMana;
			CardPlayTestHelper.Play(game, chord, tank);
			Assert.Equal(6, tank.Damage);
			Assert.Equal(used + 2, game.Player1.UsedMana);
		}

		[Fact]
		public void AlteredChord_OverloadGone_CostIsFullAgain()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, LightningBolt, game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(0, game.Player1.OverloadLocked);
			IPlayable chord = CardPlayTestHelper.Hand(game, "ETC_356");
			game.AuraUpdate();
			Assert.Equal(5, chord.Cost);
		}

		// ---------------- MAW_027 Call to the Stand ----------------

		[Fact]
		public void CallToTheStand_OpponentSummonsTheMinionFromHand_SpellStays()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt, game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "MAW_027");
			Assert.Same(yeti, Assert.Single(game.Player2.BoardZone));
			Assert.Same(bolt, Assert.Single(game.Player2.HandZone));
			Assert.Equal(0, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void CallToTheStand_EmptyOpponentHand_NobodyIsSummoned()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "MAW_027");
			Assert.Equal(0, game.Player2.BoardZone.Count);
			Assert.Equal(0, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void CallToTheStand_OnlySpellsInOpponentHand_NobodyIsSummoned()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt, game.Player2);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball, game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "MAW_027");
			Assert.Equal(0, game.Player2.BoardZone.Count);
			Assert.Equal(2, game.Player2.HandZone.Count);
		}

		// ---------------- ONY_035 Spawn of Deathwing ----------------

		[Fact]
		public void SpawnOfDeathwing_DestroysOneRandomEnemyMinion_AndDiscardsTheOnlyCardInHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion a = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			var spawn = (Minion)CardPlayTestHelper.PlayFromHand(game, "ONY_035");
			Assert.Equal(1, new[] { a, b }.Count(m => DrawAndTargetFixture.Dead(m)));
			Assert.Equal(1, game.Player2.BoardZone.Count);
			Assert.True(DrawAndTargetFixture.Dead(fireball));
			Assert.Equal(0, game.Player1.HandZone.Count);
			Assert.Equal(6, spawn.AttackDamage);
			Assert.Equal(6, spawn.Health);
		}

		[Fact]
		public void SpawnOfDeathwing_EmptyHand_StillDestroysAMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion only = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "ONY_035");
			Assert.True(DrawAndTargetFixture.Dead(only));
			Assert.Equal(0, game.Player1.HandZone.Count);
			Assert.Equal(0, game.Player1.GraveyardZone.Count(p => p.Card.Id != "ONY_035"));
		}

		[Fact]
		public void SpawnOfDeathwing_TwoCardsInHand_DiscardsExactlyOne_NoEnemyMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "ONY_035");
			Assert.Equal(1, game.Player1.HandZone.Count);
			Assert.False(DrawAndTargetFixture.Dead(mine));
			Assert.Equal(0, game.Player2.BoardZone.Count);
		}

		// ---------------- RLK_208 Fel'dorei Warband ----------------

		[Fact]
		public void FeldoreiWarband_DeckWithoutMinions_DealsFour_AndSummonsFourIllidariWithRush()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Frostbolt);
			Minion tank = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "RLK_208", tank);
			Assert.Equal(4, tank.Damage);
			Minion[] illidari = BoardAndWeaponFixture.BoardOf(game.Player1, Illidari);
			Assert.Equal(4, illidari.Length);
			Assert.All(illidari, m =>
			{
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
				Assert.True(m.IsRush);
			});
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player2, Illidari));
		}

		[Fact]
		public void FeldoreiWarband_EmptyDeck_CountsAsNoMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.PlayFromHand(game, "RLK_208", game.Player2.Hero);
			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.Equal(4, BoardAndWeaponFixture.BoardOf(game.Player1, Illidari).Length);
		}

		[Fact]
		public void FeldoreiWarband_MinionInDeck_OnlyDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Wisp);
			Minion tank = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "RLK_208", tank);
			Assert.Equal(4, tank.Damage);
			Assert.Equal(0, game.Player1.BoardZone.Count);
		}

		// ---------------- RLK_656 Chitinous Plating ----------------

		[Fact]
		public void ChitinousPlating_GainsFourNow_AndFourMoreAtTheStartOfTheNextTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "RLK_656");
			Assert.Equal(4, game.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, game.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(8, game.Player1.Hero.Armor);
		}

		[Fact]
		public void ChitinousPlating_SecondArmorComesOnlyOnce()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "RLK_656");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(8, game.Player1.Hero.Armor);
		}

		// ---------------- RLK_921 Sanguine Soldier ----------------

		[Fact]
		public void SanguineSoldier_DealsTwoToYourOwnHero_HasDivineShield()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion soldier = FixtureGameBuilder.PlayMinion(game, "RLK_921");
			Assert.Equal(28, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.True(soldier.HasDivineShield);
			Assert.Equal(2, soldier.AttackDamage);
			Assert.Equal(1, soldier.Health);
			Assert.Equal(0, soldier.Damage);
		}

		[Fact]
		public void SanguineSoldier_ArmorAbsorbsTheSelfDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			game.Player1.Hero.Armor = 3;
			FixtureGameBuilder.PlayMinion(game, "RLK_921");
			Assert.Equal(1, game.Player1.Hero.Armor);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		// ---------------- TLC_620 Fortify ----------------

		[Fact]
		public void Fortify_NoArmor_GainsThree_AndDealsThatMuchToAnEnemyMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion tank = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "TLC_620", tank);
			Assert.Equal(3, game.Player1.Hero.Armor);
			Assert.Equal(3, tank.Damage);
		}

		[Fact]
		public void Fortify_DamageEqualsArmorAfterTheGain()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			game.Player1.Hero.Armor = 5;
			Minion tank = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "TLC_620", tank);
			Assert.Equal(8, game.Player1.Hero.Armor);
			Assert.Equal(8, tank.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void Fortify_SpellDamage_AddsToTheArmorDamage()
		{
			// Assumption: AFFECTED_BY_SPELL_POWER means Spell Damage +1 adds to the base 3 damage, for 4 total; armor remains 3.
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Kobold);
			Minion tank = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "TLC_620", tank);
			Assert.Equal(3, game.Player1.Hero.Armor);
			Assert.Equal(4, tank.Damage);
		}

		[Fact]
		public void Fortify_TargetsOnlyEnemyMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable fortify = CardPlayTestHelper.Hand(game, "TLC_620");
			Assert.True(DrawAndTargetFixture.CanTarget(game, fortify, theirs));
			Assert.False(DrawAndTargetFixture.CanTarget(game, fortify, mine));
			Assert.False(DrawAndTargetFixture.CanTarget(game, fortify, game.Player2.Hero));
		}

		// ---------------- AV_116 Arcane Brilliance ----------------

		[Fact]
		public void ArcaneBrilliance_AddsACopyForEachExistingCostOnly()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Yeti, Flamestrike, TwistingNether, Pyroblast);
			CardPlayTestHelper.PlayFromHand(game, "AV_116");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, Flamestrike));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, TwistingNether));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, Pyroblast));
			Assert.Equal(5, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void ArcaneBrilliance_AllFourCosts_FourCopies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, Flamestrike, TwistingNether, TreeOfLife, Pyroblast);
			CardPlayTestHelper.PlayFromHand(game, "AV_116");
			Assert.Equal(4, game.Player1.HandZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, TreeOfLife));
			Assert.Equal(4, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void ArcaneBrilliance_TwoSpellsOfTheSameCost_OnlyOneCopyOfThatCost()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, Pyroblast, UltimateInfestation);
			CardPlayTestHelper.PlayFromHand(game, "AV_116");
			Assert.Equal(1, game.Player1.HandZone.Count);
			Assert.Contains(game.Player1.HandZone[0].Card.Id, new[] { Pyroblast, UltimateInfestation });
		}

		[Fact]
		public void ArcaneBrilliance_NoSpellOfTheRightCost_AddsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "AV_116");
			Assert.Equal(0, game.Player1.HandZone.Count);
		}

		// ---------------- BE_251 Cosmic Springs ----------------

		[Fact]
		public void CosmicSprings_DrawsASpell_RefreshesTwoCrystals()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Fireball);
			Location springs = LocationAndEnchantFixture.PlayLocation(game, "BE_251");
			Assert.Equal(3, game.Player1.UsedMana);
			LocationAndEnchantFixture.Activate(game, springs);
			Assert.Equal(BoardAndWeaponFixture.Fireball, Assert.Single(game.Player1.HandZone).Card.Id);
			Assert.Equal(1, game.Player1.UsedMana);
			Assert.Equal(1, springs.Durability);
		}

		[Fact]
		public void CosmicSprings_DrawsAMinion_CrystalsStayUsed()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Yeti);
			Location springs = LocationAndEnchantFixture.PlayLocation(game, "BE_251");
			LocationAndEnchantFixture.Activate(game, springs);
			Assert.Equal(BoardAndWeaponFixture.Yeti, Assert.Single(game.Player1.HandZone).Card.Id);
			Assert.Equal(3, game.Player1.UsedMana);
			Assert.Equal(1, springs.Durability);
		}

		// ---------------- AV_141t Lokholar the Ice Lord ----------------

		[Theory]
		[InlineData(0, 10)]
		[InlineData(14, 10)]  // 16 health
		[InlineData(15, 5)]   // 15 health
		[InlineData(25, 5)]
		public void Lokholar_CostsFiveLess_WhenHeroHasFifteenHealthOrLess(int heroDamage, int expectedCost)
		{
			Game game = BoardAndWeaponFixture.NewGame();
			IPlayable lokholar = CardPlayTestHelper.Hand(game, "AV_141t");
			game.Player1.Hero.Damage = heroDamage;
			game.AuraUpdate();
			Assert.Equal(expectedCost, lokholar.Cost);
		}

		[Fact]
		public void Lokholar_LowHealth_PlayedForFive_HasRushAndWindfury()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			game.Player1.Hero.Damage = 15;
			var lokholar = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_141t");
			Assert.Equal(5, game.Player1.UsedMana);
			Assert.Equal(8, lokholar.AttackDamage);
			Assert.Equal(8, lokholar.Health);
			Assert.True(lokholar.IsRush);
			Assert.True(lokholar.HasWindfury);
		}

		[Fact]
		public void Lokholar_CostFollowsTheHero_WhenHealed()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			game.Player1.Hero.Damage = 20;
			IPlayable lokholar = CardPlayTestHelper.Hand(game, "AV_141t");
			game.AuraUpdate();
			Assert.Equal(5, lokholar.Cost);
			game.Player1.Hero.Damage = 0;
			game.AuraUpdate();
			Assert.Equal(10, lokholar.Cost);
		}

		// ---------------- TID_080 Inkveil Ambusher ----------------

		[Fact]
		public void InkveilAmbusher_OutsideAnAttack_IsAOneTwoStealthMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion ambusher = FixtureGameBuilder.PlayMinion(game, "TID_080");
			Assert.Equal(1, ambusher.AttackDamage);
			Assert.Equal(2, ambusher.Health);
			Assert.True(ambusher.HasStealth);
			Assert.False(ambusher.IsImmune);
		}

		[Fact]
		public void InkveilAmbusher_Attacking_HasFourAttack_AndTakesNoDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion ambusher = CardPlayTestHelper.Board(game.Player1, "TID_080");
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, ambusher, yeti);
			Assert.Equal(4, yeti.Damage);
			Assert.Equal(0, ambusher.Damage);
			Assert.True(ambusher.Zone is BoardZone);
		}

		[Fact]
		public void InkveilAmbusher_AfterTheAttack_BackToOneAttackAndNotImmune()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion ambusher = CardPlayTestHelper.Board(game.Player1, "TID_080");
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, ambusher, yeti);
			Assert.Equal(1, ambusher.AttackDamage);
			Assert.False(ambusher.IsImmune);
		}

		[Fact]
		public void InkveilAmbusher_Defending_IsNotImmuneAndHasOneAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion ambusher = CardPlayTestHelper.Board(game.Player1, "TID_080");
			ambusher.HasStealth = false;
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, ambusher.AttackDamage);
			Assert.False(ambusher.IsImmune);
			CardPlayTestHelper.Attack(game, yeti, ambusher);
			Assert.True(DrawAndTargetFixture.Dead(ambusher));
			Assert.Equal(1, yeti.Damage);
		}

		// ---------------- TLC_605 Tar Tyrant ----------------

		[Fact]
		public void TarTyrant_HasSixMoreAttackOnlyDuringTheOpponentsTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion tyrant = FixtureGameBuilder.PlayMinion(game, "TLC_605");
			Assert.Equal(1, tyrant.AttackDamage);
			Assert.Equal(12, tyrant.Health);
			Assert.True(tyrant.HasTaunt);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(7, tyrant.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, tyrant.AttackDamage);
		}

		[Fact]
		public void TarTyrant_Defending_DealsSevenBack_AndLifestealHealsItsOwner()
		{
			// Assumption: Lifesteal heals the full 7 damage dealt on defense, even though Yeti has only 5 health.
			Game game = BoardAndWeaponFixture.NewGame();
			game.Player1.Hero.Damage = 10;
			Minion tyrant = CardPlayTestHelper.Board(game.Player1, "TLC_605");
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, yeti, tyrant);
			Assert.True(DrawAndTargetFixture.Dead(yeti));
			Assert.Equal(4, tyrant.Damage);
			Assert.Equal(27, game.Player1.Hero.Health);
		}

		// ---------------- TOY_000 Tar Slime ----------------

		[Fact]
		public void TarSlime_HasTwoMoreAttackOnlyDuringTheOpponentsTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion slime = FixtureGameBuilder.PlayMinion(game, "TOY_000");
			Assert.Equal(0, slime.AttackDamage);
			Assert.Equal(3, slime.Health);
			Assert.True(slime.HasTaunt);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, slime.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, slime.AttackDamage);
		}

		[Fact]
		public void TarSlime_Defending_DealsTwoBack()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion slime = CardPlayTestHelper.Board(game.Player1, "TOY_000");
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, yeti, slime);
			Assert.Equal(2, yeti.Damage);
			Assert.True(DrawAndTargetFixture.Dead(slime));
		}
	}
}
