// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Every check goes through Options() -> Game.Process().</summary>
	public class SummoningWardTest
	{
		[Fact]
		public void SummoningWard_CopiesTheHighestCostMinionAtTurnStart()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "DEEP_000");
			Assert.Equal(2, g.Player1.BoardZone.Count);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(3, g.Player1.BoardZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.BoardZone, BoardAndWeaponFixture.Yeti));
			Assert.Empty(g.Player1.SecretZone);
		}

		[Fact]
		public void VengefulVisage_SummonsACopyThatAttacksTheEnemyHero()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "REV_516");
			CardPlayTestHelper.EndTurn(g);
			Minion attacker = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);   // 4/5
			CardPlayTestHelper.Attack(g, attacker, g.Player1.Hero);
			Assert.Equal(4, g.Player1.Hero.Damage);
			Assert.Equal(4, g.Player2.Hero.Damage);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.BoardZone, BoardAndWeaponFixture.Yeti));
			Assert.Empty(g.Player1.SecretZone);
		}

		[Fact]
		public void GorishiWasp_EachDamageGivesAStinger()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion wasp = FixtureGameBuilder.PlayMinion(g, "TLC_630");
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, wasp);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, wasp);
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.HandZone, "TLC_630t"));
		}

		[Fact]
		public void UltravioletBreaker_DamagesAnEnemyMinionAndShufflesThreeAsteroids()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.ClearDeck(g.Player1);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "GDB_901", enemy);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(3, CardPlayTestHelper.Count(g.Player1.DeckZone, "GDB_430"));
			Assert.Equal(3, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void MemoriamManifest_SummonsTheHighestCostUndeadThatDied()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion wisp = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Wisp);            // 0
			Minion ghoul = CardPlayTestHelper.Board(g.Player1, "CORE_OG_149");      // 3
			Minion alchemist = CardPlayTestHelper.Board(g.Player1, "CORE_EX1_059"); // 2
			Minion enemyDead = CardPlayTestHelper.Board(g.Player2, "CORE_EX1_002"); // 4, not friendly
			FixtureGameBuilder.Kill(g, wisp);
			FixtureGameBuilder.Kill(g, ghoul);
			FixtureGameBuilder.Kill(g, alchemist);
			FixtureGameBuilder.Kill(g, enemyDead);
			CardPlayTestHelper.PlayFromHand(g, "TIME_616");
			Minion summoned = Assert.Single(g.Player1.BoardZone);
			Assert.Equal("CORE_OG_149", summoned.Card.Id);
		}

		[Fact]
		public void ArchwitchWillow_SummonsADemonFromHandAndFromDeck()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			const string Voidwalker = "CS2_065";
			CardPlayTestHelper.ClearDeck(g.Player1);
			CardPlayTestHelper.Deck(g.Player1, Voidwalker, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(g, Voidwalker);
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.PlayMinion(g, "CORE_SCH_181");
			Assert.Equal(3, g.Player1.BoardZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.BoardZone, Voidwalker));
			Assert.Single(g.Player1.HandZone);
			Assert.Single(g.Player1.DeckZone);
		}

		[Fact]
		public void DemolitionRenovator_DestroysAnEnemyLocation()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.EndTurn(g);
			Location location = LocationAndEnchantFixture.PlayLocation(g, "WON_103");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, "CORE_REV_023", location);
			Assert.DoesNotContain(location, g.Player2.BoardZone);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.BoardZone, "CORE_REV_023"));
		}
	}
}
