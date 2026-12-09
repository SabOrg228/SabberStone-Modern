// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Minions and a weapon with triggers and deathrattles.
	/// </summary>
	public class BrainMasseuseTriggerTest
	{
		// ---------------- VAC_512 Brain Masseuse ----------------

		[Fact]
		public void BrainMasseuse_TakesDamage_AlsoDealsItToYourHero()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion masseuse = CardPlayTestHelper.Board(game.Player1, "VAC_512");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, MinionPlayFixture.Moonfire), masseuse);
			Assert.Equal(1, masseuse.Damage);
			Assert.Equal(29, game.Player1.Hero.Health);
		}

		// ---------------- DEEP_008 Needlerock Totem ----------------

		[Fact]
		public void NeedlerockTotem_EndOfTurn_GainsTwoArmorAndDraws()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(game.Player1, "DEEP_008");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, game.Player1.Hero.Armor);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- NX2_006 Jolly Roger ----------------

		[Fact]
		public void JollyRoger_AfterYourHeroAttacks_SummonsAZombiePirate()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(game.Player1, "NX2_006");
			CardPlayTestHelper.PlayFromHand(game, "CS2_106"); // Fiery War Axe 3/2
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "NX2_006t"));
		}

		// ---------------- TOY_505 Toy Boat ----------------

		[Fact]
		public void ToyBoat_AfterYouSummonAPirate_Draws()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(game.Player1, "TOY_505");
			FixtureGameBuilder.PlayMinion(game, "CS2_146"); // Southsea Deckhand, Pirate
			Assert.Single(game.Player1.HandZone);
			FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Croc);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- REV_332 Anima Extractor ----------------

		[Fact]
		public void AnimaExtractor_FriendlyMinionTakesDamage_BuffsAMinionInHand()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "REV_332");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			var croc = (Minion)CardPlayTestHelper.Hand(game, MinionPlayFixture.Croc);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, MinionPlayFixture.Moonfire), yeti);
			Assert.Equal(3, croc.AttackDamage);
			Assert.Equal(4, croc.Health);
		}

		// ---------------- SW_319 Peasant ----------------

		[Fact]
		public void Peasant_StartOfYourTurn_DrawsACard()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "SW_319");
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		// ---------------- ETC_833 Arrow Smith ----------------

		[Fact]
		public void ArrowSmith_AfterYouCastASpell_HitsTheLowestHealthEnemy()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, "ETC_833");
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion raider = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Raider);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, MinionPlayFixture.Moonfire), game.Player2.Hero);
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.Equal(0, yeti.Damage);
			Assert.Equal(29, game.Player2.Hero.Health);
		}

		// ---------------- REV_839 Sinstone Totem ----------------

		[Fact]
		public void SinstoneTotem_EndOfTurn_GainsOneHealth()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion totem = CardPlayTestHelper.Board(game.Player1, "REV_839");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, totem.Health);
		}

		// ---------------- TTN_479 Flame Revenant ----------------

		[Fact]
		public void FlameRevenant_AfterYouSummonAnElemental_GivesItPlusOne()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "TTN_479");
			Minion elemental = FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Elemental);
			Minion croc = FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Croc);
			Assert.Equal(3, elemental.AttackDamage);
			Assert.Equal(4, elemental.Health);
			Assert.Equal(2, croc.AttackDamage);
		}

		// ---------------- CAP_000 SI:7 Slayer ----------------

		[Fact]
		public void Si7Slayer_StealthedFriendlyAttacks_GainsPlusTwo()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.ROGUE);
			Minion slayer = CardPlayTestHelper.Board(game.Player1, "CAP_000");
			Assert.True(slayer.HasStealth);
			CardPlayTestHelper.Attack(game, slayer, game.Player2.Hero);
			Assert.Equal(3, slayer.AttackDamage);
			Assert.Equal(4, slayer.Health);
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		[Fact]
		public void Si7Slayer_NonStealthedAttacker_NoBuff()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(game.Player1, "CAP_000");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Attack(game, yeti, game.Player2.Hero);
			Assert.Equal(4, yeti.AttackDamage);
		}

		// ---------------- FIR_929 Living Flame ----------------

		[Fact]
		public void LivingFlame_Deathrattle_DrawsAFireSpell()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", MinionPlayFixture.Yeti, MinionPlayFixture.Yeti); // Fireball at the bottom
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "FIR_929"));
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal("CS2_029", drawn.Card.Id);
		}

		// ---------------- WORK_010 Travel Security ----------------

		[Fact]
		public void TravelSecurity_Deathrattle_SummonsARandomEightCostMinion()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "WORK_010"));
            RandomCostSummonAssertions.AssertRandomCostMinions(
                game.Player1.BoardZone.ToArray(), expectedCount: 1, cost: 8, "Travel Security");
		}

		// ---------------- DEEP_005 Obsidian Revenant ----------------

		[Fact]
		public void ObsidianRevenant_Deathrattle_SummonsTwoCheapDeathrattleMinions()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "DEEP_005"));
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.True(m.Card.Cost <= 3);
				Assert.True(m.Card[GameTag.DEATHRATTLE] == 1);
			});
		}

		// ---------------- SW_012 Shadowcloth Needle ----------------

		[Fact]
		public void ShadowclothNeedle_AfterAShadowSpell_HitsAllEnemies_AndLosesDurability()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST, CardClass.MAGE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "SW_012");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "DS1_233")); // Mind Blast, Shadow: 5 to the enemy hero
			Assert.Equal(24, game.Player2.Hero.Health);
			Assert.Equal(1, enemy.Damage);
			Assert.Equal(2, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void ShadowclothNeedle_NonShadowSpell_NoEffect()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "SW_012");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, MinionPlayFixture.Moonfire), game.Player2.Hero);
			Assert.Equal(29, game.Player2.Hero.Health);
			Assert.Equal(3, game.Player1.Hero.Weapon.Durability);
		}
	}
}
