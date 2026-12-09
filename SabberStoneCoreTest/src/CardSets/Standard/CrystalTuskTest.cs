// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Every check goes through Options() -> Game.Process().</summary>
	public class CrystalTuskTest
	{
		private const string WarGolem = "CS2_186";   // 7/7, 7 mana

		[Fact]
		public void CrystalTusk_ShufflesLeftmostCardAndDrawsTwoOnDeath()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Croc);
			int deck = g.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(g, "DINO_408");
			Assert.Equal(deck + 1, g.Player1.DeckZone.Count);
			Assert.Equal(BoardAndWeaponFixture.Croc, Assert.Single(g.Player1.HandZone).Card.Id);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Ooze);   // destroys the enemy weapon
			Assert.Null(g.Player1.Hero.Weapon);
			Assert.Equal(3, g.Player1.HandZone.Count);
		}

		[Fact]
		public void Mimicry_OpponentDrawsTwoAndYouGetCopies()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			int before = g.Player2.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(g, "EDR_522");
			Assert.Equal(before + 2, g.Player2.HandZone.Count);
			string[] drawn = g.Player2.HandZone.Skip(before).Select(p => p.Card.Id).ToArray();
			Assert.Equal(drawn, g.Player1.HandZone.Select(p => p.Card.Id).ToArray());
		}

		[Fact]
		public void Tindral_DeathrattleDealsOneOnYourTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion tindral = CardPlayTestHelper.Board(g.Player1, "FIR_958");
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, tindral);
			Assert.Equal(1, enemy.Damage);
			Assert.Equal(1, g.Player2.Hero.Damage);
		}

		[Fact]
		public void Tindral_DeathrattleDealsFourOnOpponentsTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion tindral = CardPlayTestHelper.Board(g.Player1, "FIR_958");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, tindral);
			Assert.Equal(4, enemy.Damage);
			Assert.Equal(4, g.Player2.Hero.Damage);
		}

		[Fact]
		public void StarshipPieces_KeepTheirKeywords()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion turret = FixtureGameBuilder.PlayMinion(g, "GDB_105");
			Assert.Equal(1, turret[GameTag.RUSH]);
			Assert.True(turret.HasWindfury);
			Minion core = FixtureGameBuilder.PlayMinion(g, "GDB_101");
			Assert.True(core.HasDivineShield);
		}

		[Fact]
		public void StarshipPiece_DyingBeforeLaunchDoesNotCrash()
		{
			// Regression: OnPieceDied applies the piece enchantment, which must carry a Power.
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion turret = FixtureGameBuilder.PlayMinion(g, "GDB_105");
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, turret);
			Assert.DoesNotContain(turret, g.Player1.BoardZone);
		}

		[Theory]
		[InlineData(true, 3)]
		[InlineData(false, 6)]
		public void Malfunction_ExtraThreeWhenDeckHasNoMinions(bool minionInDeck, int damage)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, WarGolem);
			CardPlayTestHelper.ClearDeck(g.Player1);
			CardPlayTestHelper.Deck(g.Player1, minionInDeck ? BoardAndWeaponFixture.Yeti : BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(g, "MIS_107");
			Assert.Equal(damage, enemy.Damage);
		}

		[Fact]
		public void Malfunction_SplitsAcrossAllEnemyMinions()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion a = CardPlayTestHelper.Board(g.Player2, WarGolem);
			Minion b = CardPlayTestHelper.Board(g.Player2, WarGolem);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "MIS_107");
			Assert.Equal(3, a.Damage + b.Damage);
			Assert.Equal(0, g.Player2.Hero.Damage);
		}

		[Fact]
		public void BuildingBlockGolem_DeathrattleSummonsThreeOneCostMinions()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion golem = FixtureGameBuilder.PlayMinion(g, "MIS_314");
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, golem);
			Assert.Equal(3, g.Player1.BoardZone.Count);
			Assert.All(g.Player1.BoardZone, m => Assert.Equal(1, m.Card.Cost));
		}

		[Fact]
		public void PolymorphJellyfish_TransformsIntoFourOneWithSpellDamage()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TID_708", enemy);
			Minion jelly = Assert.Single(g.Player2.BoardZone);
			Assert.Equal("TID_708t", jelly.Card.Id);
			Assert.Equal(4, jelly.AttackDamage);
			Assert.Equal(1, jelly.Health);
			Assert.Equal(2, jelly[GameTag.SPELLPOWER]);
		}

		[Fact]
		public void TimeSkipper_GivesEachPlayerACoinAtTheirTurnEnd()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(g, "TIME_054");
			int mine = CardPlayTestHelper.Count(g.Player1.HandZone, BoardAndWeaponFixture.Coin);
			int theirs = CardPlayTestHelper.Count(g.Player2.HandZone, BoardAndWeaponFixture.Coin);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(mine + 1, CardPlayTestHelper.Count(g.Player1.HandZone, BoardAndWeaponFixture.Coin));
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(theirs + 1, CardPlayTestHelper.Count(g.Player2.HandZone, BoardAndWeaponFixture.Coin));
		}

		[Theory]
		[InlineData(BoardAndWeaponFixture.Yeti, 0)]   // dies: no draw
		[InlineData(WarGolem, 2)]   // survives: draws two
		public void NascentBolt_DrawsTwoOnlyIfTheMinionSurvives(string target, int drawn)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, target);
			CardPlayTestHelper.PlayFromHand(g, "TIME_216", enemy);
			Assert.Equal(drawn, g.Player1.HandZone.Count);
		}

		[Fact]
		public void CleansingLightspawn_DamagesEnemyMinionByItsHealthAndHeals()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, g.Player1.Hero);
			Assert.Equal(6, g.Player1.Hero.Damage);
			CardPlayTestHelper.PlayFromHand(g, "TIME_427", enemy);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(3, g.Player1.Hero.Damage);
		}

		[Theory]
		[InlineData(1, 3)]
		[InlineData(4, 4)]
		public void ArrowRetriever_DrawsUntilThreeCards(int held, int expected)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			for (int i = 0; i < held; i++) CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(g, "TIME_601");
			Assert.Equal(expected, g.Player1.HandZone.Count);
		}

		[Fact]
		public void AmbushPredators_KindredSummonsASecondSpitter()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g, "TLC_519");
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.BoardZone, "TLC_519t"));
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, "TLC_519");
			Assert.Equal(3, CardPlayTestHelper.Count(g.Player1.BoardZone, "TLC_519t"));
			Assert.All(g.Player1.BoardZone, m => { Assert.True(m.HasStealth); Assert.True(m.Poisonous); });
		}

		[Theory]
		[InlineData("TLC_434", 2, 3)]   // Shadow spell held
		[InlineData(BoardAndWeaponFixture.Fireball, 1, 2)]
		public void CrystalsmithCultist_NeedsAShadowSpellInHand(string held, int attack, int health)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Hand(g, held);
			Minion cultist = FixtureGameBuilder.PlayMinion(g, "CORE_RLK_814");
			Assert.Equal(attack, cultist.AttackDamage);
			Assert.Equal(health, cultist.Health);
		}

		[Theory]
		[InlineData(2, 3, 0)]
		[InlineData(1, 0, 1)]
		public void CorpseFlower_SpendsTwoCorpsesToHitAnEnemySummon(int corpses, int damage, int left)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			FixtureGameBuilder.PlayMinion(g, "EDR_815");
			g.Player1.GainCorpses(corpses);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Yeti);
			Minion summoned = Assert.Single(g.Player2.BoardZone);
			Assert.Equal(damage, summoned.Damage);
			Assert.Equal(left, g.Player1.Corpses);
		}
	}
}
