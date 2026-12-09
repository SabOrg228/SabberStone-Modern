// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// fixture helpers on top of <see cref="FixtureGameBuilder"/> / <see cref="DrawAndTargetFixture"/> (explicit decks, empty hands,
	/// 10 mana, Wild).
	/// </summary>
	internal static class MinionPlayFixture
	{
		internal static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST) =>
			FixtureGameBuilder.NewGame(p1, p2);

		internal const string Yeti = "CS2_182";        // 4/5, 4 mana
		internal const string Croc = "CS2_120";        // 2/3, 2 mana, Beast
		internal const string CoreHound = "CS2_201";   // 9/5, 7 mana
		internal const string Raider = "CS2_168";      // 2/1, 1 mana
		internal const string Elemental = "DAL_092";   // Arcane Servant 2/3, 2 mana, Elemental
		internal const string Mech = "GVG_044";        // Spider Tank 3/4, 3 mana, Mech
		internal const string Dragon = "EX1_284";      // Azure Drake, 5 mana, Dragon
		internal const string Moonfire = "CS2_008";    // 1 damage
	}

	/// <summary>
	/// Battlecry minions. Every effect goes through the public path:
	/// Options() -> PLAY_CARD -> Game.Process.
	/// </summary>
	public class GoldwingMinionTest
	{
		// ---------------- NX2_022 Goldwing ----------------

		[Fact]
		public void Goldwing_HoldingAMech_GainsWindfury()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Mech);
			Minion goldwing = FixtureGameBuilder.PlayMinion(game, "NX2_022");
			Assert.True(goldwing.HasWindfury);
			Assert.True(goldwing.IsRush);
		}

		[Fact]
		public void Goldwing_NoMech_NoWindfury()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti);
			Minion goldwing = FixtureGameBuilder.PlayMinion(game, "NX2_022");
			Assert.False(goldwing.HasWindfury);
		}

		// ---------------- WW_901 Greedy Partner ----------------

		[Fact]
		public void GreedyPartner_HoldingAnotherTwoCost_GetsACoin()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Croc);
			FixtureGameBuilder.PlayMinion(game, "WW_901");
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "GAME_005"));
		}

		[Fact]
		public void GreedyPartner_NoOtherTwoCost_NoCoin()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "WW_901");
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "GAME_005"));
		}

		// ---------------- BT_724 Ethereal Augmerchant ----------------

		[Fact]
		public void EtherealAugmerchant_DamagesAMinion_AndGivesItSpellDamage()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_724"), yeti);
			Assert.Equal(1, yeti.Damage);
			Assert.Equal(1, yeti.SpellPower);
			Assert.Equal(1, game.Player1.CurrentSpellPower);
		}

		// ---------------- CATA_111 Darkscale Broodmother ----------------

		[Fact]
		public void DarkscaleBroodmother_HoldingADragon_RefreshesTwoMana()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Dragon);
			FixtureGameBuilder.PlayMinion(game, "CATA_111");
			Assert.Equal(9, game.Player1.RemainingMana);
		}

		[Fact]
		public void DarkscaleBroodmother_NoDragon_NoRefresh()
		{
			Game game = MinionPlayFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, "CATA_111");
			Assert.Equal(7, game.Player1.RemainingMana);
		}

		// ---------------- WORK_009 Imployee of the Month ----------------

		[Fact]
		public void ImployeeOfTheMonth_GivesAFriendlyMinionLifesteal()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARLOCK);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			IPlayable card = CardPlayTestHelper.Hand(game, "WORK_009");
			Assert.False(DrawAndTargetFixture.CanTarget(game, card, enemy));
			CardPlayTestHelper.Play(game, card, yeti);
			Assert.True(yeti.HasLifeSteal);
		}

		// ---------------- WW_398 Gaslight Gatekeeper ----------------

		[Fact]
		public void GaslightGatekeeper_ShufflesHandIntoDeck_ThenDrawsThatMany()
		{
			Game game = MinionPlayFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 2);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Croc);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Croc);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Croc);
			int drawnBefore = game.Player1.NumCardsDrawnThisTurn;
			FixtureGameBuilder.PlayMinion(game, "WW_398");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.Equal(drawnBefore + 3, game.Player1.NumCardsDrawnThisTurn);
		}

		// ---------------- BAR_748 Varden Dawngrasp ----------------

		[Fact]
		public void VardenDawngrasp_FreezesEnemies_AlreadyFrozenTakeFourInstead()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion frozen = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion other = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			frozen.IsFrozen = true;
			FixtureGameBuilder.PlayMinion(game, "BAR_748");
			Assert.Equal(4, frozen.Damage);
			Assert.Equal(0, other.Damage);
			Assert.True(other.IsFrozen);
		}

		// ---------------- CATA_556 Carrier Whelp ----------------

		[Fact]
		public void CarrierWhelp_GetsARandomDragonCostingThreeOrLess()
		{
			Game game = MinionPlayFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, "CATA_556");
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.True(got.Card.IsRace(Race.DRAGON));
			Assert.True(got.Card.Cost <= 3);
		}

		// ---------------- DED_507 Crow's Nest Lookout ----------------

		[Fact]
		public void CrowsNestLookout_DamagesTheLeftAndRightMostEnemyMinions()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARLOCK);
			Minion left = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion middle = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion right = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "DED_507");
			Assert.Equal(2, left.Damage);
			Assert.Equal(0, middle.Damage);
			Assert.Equal(2, right.Damage);
		}

		[Fact]
		public void CrowsNestLookout_SingleEnemyMinion_IsHitTwice()
		{
			// replay: a lone Night Elf Huntress took two 2-damage sub-spells (DAMAGE 2, then 4).
			Game game = MinionPlayFixture.NewGame(CardClass.WARLOCK);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "DED_507");
			Assert.Equal(4, yeti.Damage);
		}

		// ---------------- JAIL_456 P1CK-P0K3T ----------------

		[Fact]
		public void P1ckP0k3t_DeckOfTwentyFive_DrawsACard()
		{
			Game game = MinionPlayFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 25);
			FixtureGameBuilder.PlayMinion(game, "JAIL_456");
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void P1ckP0k3t_DeckOfTwentyFour_NoDraw()
		{
			Game game = MinionPlayFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 24);
			FixtureGameBuilder.PlayMinion(game, "JAIL_456");
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- SW_089 Entitled Customer ----------------

		[Fact]
		public void EntitledCustomer_DealsHandSizeToAllOtherMinions()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARLOCK);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Croc);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Croc);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Croc);
			Minion customer = FixtureGameBuilder.PlayMinion(game, "SW_089");
			Assert.Equal(3, friendly.Damage);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(0, customer.Damage);
		}

		// ---------------- WW_820 Spinetail Drake ----------------

		[Fact]
		public void SpinetailDrake_HoldingADragon_DealsFiveToAnEnemyMinion()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Dragon);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "WW_820"), enemy);
			Assert.True(DrawAndTargetFixture.Dead(enemy));
		}

		[Fact]
		public void SpinetailDrake_NoDragon_NoTarget()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			IPlayable drake = CardPlayTestHelper.Hand(game, "WW_820");
			Assert.False(DrawAndTargetFixture.CanTarget(game, drake, enemy));
			CardPlayTestHelper.Play(game, drake);
			Assert.Equal(0, enemy.Damage);
		}

		// ---------------- DEEP_034 Shale Spider ----------------

		[Fact]
		public void ShaleSpider_ElementalLastTurn_DrawsACard()
		{
			Game game = MinionPlayFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Elemental);
			CardPlayTestHelper.PassRound(game);
			int hand = game.Player1.HandZone.Count;
			FixtureGameBuilder.PlayMinion(game, "DEEP_034");
			Assert.Equal(hand + 1, game.Player1.HandZone.Count);
		}

		[Fact]
		public void ShaleSpider_NoElementalLastTurn_NoDraw()
		{
			Game game = MinionPlayFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Croc);
			CardPlayTestHelper.PassRound(game);
			int hand = game.Player1.HandZone.Count;
			FixtureGameBuilder.PlayMinion(game, "DEEP_034");
			Assert.Equal(hand, game.Player1.HandZone.Count);
		}

		// ---------------- VAC_701 Swarthy Swordshiner ----------------

		[Fact]
		public void SwarthySwordshiner_SetsWeaponToThreeThree()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CS2_112"); // Arcanite Reaper 5/2
			FixtureGameBuilder.PlayMinion(game, "VAC_701");
			Assert.Equal(3, game.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(3, game.Player1.Hero.Weapon.Durability);
		}

		// ---------------- RLK_915 Amber Whelp ----------------

		[Fact]
		public void AmberWhelp_HoldingADragon_DealsThree()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Dragon);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "RLK_915"), game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		[Fact]
		public void AmberWhelp_NoDragon_NoTarget()
		{
			Game game = MinionPlayFixture.NewGame();
			IPlayable whelp = CardPlayTestHelper.Hand(game, "RLK_915");
			Assert.False(DrawAndTargetFixture.CanTarget(game, whelp, game.Player2.Hero));
			CardPlayTestHelper.Play(game, whelp);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- WW_819 Splish-Splash Whelp ----------------

		[Fact]
		public void SplishSplashWhelp_HoldingADragon_GainsAnEmptyManaCrystal()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 5;
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Dragon);
			FixtureGameBuilder.PlayMinion(game, "WW_819");
			Assert.Equal(6, game.Player1.BaseMana);
			Assert.Equal(3, game.Player1.RemainingMana);
		}

		[Fact]
		public void SplishSplashWhelp_NoDragon_NoCrystal()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 5;
			FixtureGameBuilder.PlayMinion(game, "WW_819");
			Assert.Equal(5, game.Player1.BaseMana);
		}

		// ---------------- NX2_014 Trinket Tracker ----------------

		[Fact]
		public void TrinketTracker_DrawsAOneCostSpell()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "EX1_277", MinionPlayFixture.Yeti, MinionPlayFixture.Yeti); // Arcane Missiles (1) at the bottom
			FixtureGameBuilder.PlayMinion(game, "NX2_014");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal("EX1_277", drawn.Card.Id);
		}

		// ---------------- DINO_411 Holy Eggbearer ----------------

		[Fact]
		public void HolyEggbearer_DrawsAZeroAttackMinion()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CFM_300", MinionPlayFixture.Yeti, MinionPlayFixture.Yeti); // Public Defender 0/7
			FixtureGameBuilder.PlayMinion(game, "DINO_411");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal("CFM_300", drawn.Card.Id);
		}

		// ---------------- TOY_006 Scarab Keychain ----------------

		[Fact]
		public void ScarabKeychain_DiscoversATwoCostCard()
		{
			Game game = MinionPlayFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, "TOY_006");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.Equal(2, c.Cost));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Contains(picked, game.Player1.HandZone);
		}

		// ---------------- CATA_484 Winterspring Whelp ----------------

		[Fact]
		public void WinterspringWhelp_DiscoversAOneCostSpell()
		{
			Game game = MinionPlayFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, "CATA_484");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.Equal(1, c.Cost);
			});
		}
	}
}
