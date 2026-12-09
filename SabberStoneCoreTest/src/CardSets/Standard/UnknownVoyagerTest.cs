// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Tests each card through CardPlayTestHelper.</summary>
	public class UnknownVoyagerTest
	{
		[Fact]
		public void UnknownVoyager_TransformsAfterSurvivingDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion voyager = FixtureGameBuilder.PlayMinion(game, "TIME_055");
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, voyager);
			Assert.NotEqual("TIME_055", voyager.Card.Id);
			Assert.Equal(7, voyager.Card.Cost);
		}

		[Fact]
		public void WelcomeHome_ReopensAnExistingLocation()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Location location = LocationAndEnchantFixture.PlayLocation(game, "VAC_334");
			LocationAndEnchantFixture.Activate(game, location);
			Assert.Equal(1, location[GameTag.EXHAUSTED]);
			CardPlayTestHelper.PlayFromHand(game, "TIME_EVENT_997", location);
			Assert.Equal(0, location[GameTag.EXHAUSTED]);
			CardPlayTestHelper.PassRound(game);
			LocationAndEnchantFixture.Activate(game, location);
			CardPlayTestHelper.PassRound(game);
			LocationAndEnchantFixture.Activate(game, location);
			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(3, summoned.Card.Cost);
		}

		[Fact]
		public void MarshlandThresher_GainsDivineShieldAfterCastingASpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion thresher = FixtureGameBuilder.PlayMinion(game, "TLC_256");
			Assert.False(thresher.HasDivineShield);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
			Assert.True(thresher.HasDivineShield);
		}

		[Fact]
		public void GrazingStegodon_GainsAttackAtEndOfTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion stegodon = FixtureGameBuilder.PlayMinion(game, "TLC_827");
			Assert.Equal(0, stegodon.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, stegodon.AttackDamage);
		}

		[Fact]
		public void GrazingStegodon_BuffsCopiesInHandAndDeckAtEndOfTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			IPlayable inHand = CardPlayTestHelper.Hand(game, "TLC_827");
			IPlayable inDeck = CardPlayTestHelper.Deck(game.Player1, "TLC_827")[0];
			Assert.Equal(0, inHand[GameTag.ATK]);
			Assert.Equal(0, inDeck[GameTag.ATK]);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, inHand[GameTag.ATK]);
			Assert.Equal(1, inDeck[GameTag.ATK]);
		}

		[Fact]
		public void GorishiTunneler_DealsTwoToEnemyHeroAfterAttacking()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion tunneler = FixtureGameBuilder.PlayMinion(game, "TLC_840");
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, tunneler, target);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void ObserverOfMyths_BuffsFriendlyMinionsAfterSummoningAHigherAttackMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion observer = FixtureGameBuilder.PlayMinion(game, "TTN_078");
			Minion yeti = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Yeti);
			Assert.Equal(2, observer.AttackDamage);
			Assert.Equal(5, yeti.AttackDamage);
		}

		[Fact]
		public void SunsetVolley_DealsTenDamageAndSummonsATenCostMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "WW_427");
			Assert.Equal(10, game.Player2.Hero.Damage);
			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(10, summoned.Card.Cost);
		}

		[Fact]
		public void SunsetVolley_IgnoresSpellDamageBecauseTheCardIsImmuneToIt()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "CS2_142"); // Spell Damage +1
			CardPlayTestHelper.PlayFromHand(game, "WW_427");
			Assert.Equal(10, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Magmaw_HasColossalStatsAndMechanicalRace()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion magmaw = FixtureGameBuilder.PlayMinion(game, "CATA_550");
			Assert.Equal(2, magmaw.AttackDamage);
			Assert.Equal(12, magmaw.Health);
			Assert.True(magmaw.Card.IsRace(Race.MECHANICAL));
		}

		[Fact]
		public void WarmaulChallenger_BattlesTheChosenEnemyMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion challenger = (Minion)CardPlayTestHelper.PlayFromHand(game, "CORE_BT_120", target);
			Assert.True(challenger.Zone is GraveyardZone);
			Assert.Equal(2, target.Health);
			Assert.Equal(12, challenger.Damage);
		}

		[Fact]
		public void VoidShard_DealsFourWithLifesteal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "CORE_SW_442", game.Player2.Hero);
			Assert.Equal(4, game.Player2.Hero.Damage);
			Assert.Equal(6, game.Player1.Hero.Damage);
		}

		[Fact]
		public void MythicalTerror_ForcesEnemyMinionsToAttackItAtEndOfTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion terror = FixtureGameBuilder.PlayMinion(game, "CORE_TTN_866");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, terror.Damage);
			Assert.Equal(4, enemy.Damage);
		}

		[Fact]
		public void GuardDuty_SummonsSixFourAndTwoCostTauntMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "DINO_433");
			Minion[] summons = game.Player1.BoardZone.ToArray();
			Assert.Equal(3, summons.Length);
			Assert.All(summons, m => Assert.True(m.HasTaunt));
			Assert.Equal(new[] { 2, 4, 6 }, summons.Select(m => m.Card.Cost).OrderBy(x => x).ToArray());
		}

		[Fact]
		public void CircusAmalgam_HasAllMinionTypes()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion amalgam = FixtureGameBuilder.PlayMinion(game, "DMF_532");
			Assert.True(amalgam.HasTaunt);
			Assert.All(new[] { Race.MURLOC, Race.DEMON, Race.MECHANICAL, Race.BEAST, Race.DRAGON, Race.ELEMENTAL,
				Race.PIRATE, Race.TOTEM, Race.UNDEAD, Race.NAGA, Race.QUILBOAR },
				race => Assert.True(amalgam.IsRace(race), $"missing race {race}"));
		}

		[Fact]
		public void SpiritBond_DamagesAMinionAndSummonsARushWolfWhenItDies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, "EDR_262", target);
			Minion wolf = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("EDR_850pe", wolf.Card.Id);
			Assert.Equal(3, wolf.AttackDamage);
			Assert.Equal(2, wolf.Health);
			Assert.True(wolf.IsRush);
		}

		[Fact]
		public void Symbiosis_OffersOnlyChooseOneCardsFromAnotherClass()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "EDR_273");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, card => Assert.True(card.ChooseOne));
			Assert.DoesNotContain(choices, card => Cards.IsClassCard(card, CardClass.MAGE));
		}

		[Fact]
		public void Agamaggan_HasThePrintedStatsAndBattlecryCostRule()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			Minion agamaggan = FixtureGameBuilder.PlayMinion(game, "EDR_489");
			Assert.Equal(9, agamaggan.AttackDamage);
			Assert.Equal(9, agamaggan.Health);
			Assert.Equal(10, agamaggan.Card.Cost);
			CardPlayTestHelper.Play(game, fireball, game.Player2.Hero);
			Assert.Equal(10, game.Player2.Hero.Damage);
			Assert.Equal(0, game.Player1.RemainingMana);
		}

		[Fact]
		public void ArchdruidOfThorns_GainsDeathrattleOfAMinionThatDiedThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Frostbolt);
			Minion loot = CardPlayTestHelper.Board(game.Player1, "EX1_096");
			FixtureGameBuilder.Kill(game, loot);
			Assert.Single(game.Player1.HandZone);
			Minion druid = FixtureGameBuilder.PlayMinion(game, "EDR_491");
			FixtureGameBuilder.Kill(game, druid);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void TwistedTreant_ReducesOneMinionInEachHandOnDeath()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player2, BoardAndWeaponFixture.Coin, BoardAndWeaponFixture.Coin);
			IPlayable mine = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			IPlayable theirs = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			Minion treant = CardPlayTestHelper.Board(game.Player1, "EDR_495");
			FixtureGameBuilder.Kill(game, treant);
			Assert.Equal(2, mine[GameTag.ATK]);
			Assert.Equal(2, theirs[GameTag.ATK]);
		}

		[Fact]
		public void NightmareDragonkin_ReducesRightmostHandCardCostByTwoOnDeath()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			IPlayable rightmost = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			Minion dragonkin = CardPlayTestHelper.Board(game.Player1, "EDR_890");
			Assert.Equal(4, rightmost.Cost);
			FixtureGameBuilder.Kill(game, dragonkin);
			Assert.Equal(2, rightmost.Cost);
		}

		[Fact]
		public void Volcoross_IsRushTauntAndUsesCorpsesForStats()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			game.Player1.GainCorpses(10);
			Minion volcoross = FixtureGameBuilder.PlayMinion(game, "FIR_951");
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			CardPlayTestHelper.Pick(game, 0); // 10 Corpses
			Assert.True(volcoross.IsRush);
			Assert.True(volcoross.HasTaunt);
			Assert.Equal(15, volcoross.AttackDamage);
			Assert.Equal(15, volcoross.Health);
			Assert.Equal(0, game.Player1.Corpses);
		}
	}
}
