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
	/// fixture helpers on top of <see cref="FixtureGameBuilder"/> (explicit decks, empty hands, 10 mana, Wild).
	/// </summary>
	internal static class BoardAndWeaponFixture
	{
		internal static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST) =>
			FixtureGameBuilder.NewGame(p1, p2);

		internal const string Yeti = "CS2_182";        // 4/5, 4 mana, no type
		internal const string Croc = "CS2_120";        // 2/3, 2 mana, Beast
		internal const string Raptor = "CS2_172";      // 3/2, 2 mana, Beast
		internal const string Raider = "CS2_168";      // 2/1, 1 mana, Murloc
		internal const string Wisp = "CS2_231";        // 1/1, 0 mana, Undead
		internal const string CoreHound = "CS2_201";   // 9/5, 7 mana, Elemental + Beast
		internal const string Elemental = "DAL_092";   // Arcane Servant 2/3, 2 mana, Elemental
		internal const string Dragon = "EX1_284";      // Azure Drake 4/5, 5 mana, Dragon
		internal const string SmallDragon = "NEW1_023"; // Faerie Dragon 3/2, 2 mana, Dragon
		internal const string Deckhand = "CS2_146";    // Southsea Deckhand 2/1, 1 mana, Pirate
		internal const string Senjin = "CS2_179";      // 3/5 Taunt, 4 mana
		internal const string Kobold = "CS2_142";      // Spell Damage +1
		internal const string Ooze = "EX1_066";        // Battlecry: destroy the enemy weapon
		internal const string WarAxe = "CS2_106";      // 3/2 weapon, 2 mana
		internal const string IceBarrier = "EX1_289";  // Mage Secret, 3 mana
		internal const string Counterspell = "EX1_287"; // Mage Secret, 3 mana
		internal const string Frostbolt = "CS2_024";   // 3 damage, 2 mana
		internal const string Fireball = "CS2_029";    // 6 damage, 4 mana
		internal const string Moonfire = "CS2_008";    // 1 damage, 0 mana
		internal const string FelSpell = "BT_514";     // Immolation Aura, Fel spell, 2 mana
		internal const string Coin = "GAME_005";

		internal const int Fel = 7;  // SPELL_SCHOOL tag values (SpellSchoolMetadata)
		internal const int Fire = 2;

		internal static bool InHand(IPlayable p) => p.Zone is HandZone;

		internal static Minion[] BoardOf(Controller c, string id) =>
			c.BoardZone.Where(m => m.Card.Id == id).ToArray();

		internal static IPlayable PlayWeapon(Game game, string id) => CardPlayTestHelper.PlayFromHand(game, id);
	}

	/// <summary>
	/// Battlecry minions. Every effect goes through the public path:
	/// Options() -> PLAY_CARD -> Game.Process.
	/// </summary>
	public class SleetbreakerMinionTest
	{
		// ---------------- AV_260 Sleetbreaker ----------------

		[Fact]
		public void Sleetbreaker_AddsAWindchill()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(game, "AV_260");
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "AV_266"));
		}

		// ---------------- YOG_519 Tainted Remnant ----------------

		[Fact]
		public void TaintedRemnant_ElementalLastTurn_DealsSevenSplitAmongEnemies()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Elemental);
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, "YOG_519");
			Assert.Equal(23, game.Player2.Hero.Health);
		}

		[Fact]
		public void TaintedRemnant_NoElementalLastTurn_DealsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Elemental);
			FixtureGameBuilder.PlayMinion(game, "YOG_519");
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- SW_029 Harbor Scamp ----------------

		[Fact]
		public void HarborScamp_DrawsAPirate()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Deckhand, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "SW_029");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Deckhand, drawn.Card.Id);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- TLC_888 Cloud Serpent ----------------

		[Fact]
		public void CloudSerpent_CopiesADragonInHand()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Dragon);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "TLC_888");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Dragon));
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void CloudSerpent_NoElementalOrDragon_GetsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "TLC_888");
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- TOY_642 Ball Hog ----------------

		[Fact]
		public void BallHog_BattlecryHitsTheLowestHealthEnemy_WithLifesteal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			game.Player1.Hero.Damage = 6;
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "TOY_642");
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.Equal(0, yeti.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(27, game.Player1.Hero.Health);
		}

		[Fact]
		public void BallHog_DeathrattleHitsTheLowestHealthEnemy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion hog = CardPlayTestHelper.Board(game.Player1, "TOY_642");
			Minion croc = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.Kill(game, hog);
			Assert.True(DrawAndTargetFixture.Dead(croc));
			Assert.Equal(0, yeti.Damage);
		}

		// ---------------- VAC_937 Sailboat Captain ----------------

		[Fact]
		public void SailboatCaptain_GivesAFriendlyPirateWindfury()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion pirate = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Deckhand);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			IPlayable card = CardPlayTestHelper.Hand(game, "VAC_937");
			Assert.False(DrawAndTargetFixture.CanTarget(game, card, yeti));
			CardPlayTestHelper.Play(game, card, pirate);
			Assert.True(pirate.HasWindfury);
		}

		// ---------------- WORK_002 Busy-Bot ----------------

		[Fact]
		public void BusyBot_BuffsOnlyOneAttackMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion wisp = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion enemyWisp = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			Minion bot = FixtureGameBuilder.PlayMinion(game, "WORK_002");
			Assert.Equal(2, wisp.AttackDamage);
			Assert.Equal(2, wisp.Health);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(1, enemyWisp.AttackDamage);
			Assert.Equal(3, bot.AttackDamage);
		}

		// ---------------- WW_423 Saloon Brewmaster ----------------

		[Fact]
		public void SaloonBrewmaster_ReturnsAFriendlyMinion_WithPlusTwoPlusTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			yeti.Damage = 3;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "WW_423"), yeti);
			Assert.True(BoardAndWeaponFixture.InHand(yeti));
			Assert.Equal(6, yeti.AttackDamage);
			Assert.Equal(7, yeti.Health);
		}

		// ---------------- YOD_033 Boompistol Bully ----------------

		[Fact]
		public void BoompistolBully_EnemyBattlecryCardsCostFiveMoreNextTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			IPlayable ooze = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Ooze, game.Player2);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			int oozeCost = ooze.Cost;
			FixtureGameBuilder.PlayMinion(game, "YOD_033");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(oozeCost + 5, ooze.Cost);
			Assert.Equal(4, yeti.Cost);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(oozeCost, ooze.Cost);
		}

		// ---------------- YOP_032 Armor Vendor ----------------

		[Fact]
		public void ArmorVendor_GivesFourArmorToEachHero()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, "YOP_032");
			Assert.Equal(4, game.Player1.Hero.Armor);
			Assert.Equal(4, game.Player2.Hero.Armor);
		}

		// ---------------- AV_255 Snowfall Guardian ----------------

		[Fact]
		public void SnowfallGuardian_FreezesAllOtherMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion guardian = FixtureGameBuilder.PlayMinion(game, "AV_255");
			Assert.True(mine.IsFrozen);
			Assert.True(theirs.IsFrozen);
			Assert.False(guardian.IsFrozen);
		}

		// ---------------- AV_343 Stonehearth Vindicator ----------------

		[Fact]
		public void StonehearthVindicator_DrawsACheapSpell_ThatCostsZeroThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "AV_343");
			IPlayable bolt = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Frostbolt, bolt.Card.Id);
			Assert.Equal(0, bolt.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, bolt.Cost);
		}

		// ---------------- CATA_720 Warmaster Blackhorn ----------------

		[Fact]
		public void WarmasterBlackhorn_DestroysCheapCardsInBothDecks()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Deck(game.Player2, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "CATA_720");
			Assert.Equal(new[] { BoardAndWeaponFixture.Yeti }, game.Player1.DeckZone.Select(p => p.Card.Id).ToArray());
			Assert.Equal(new[] { BoardAndWeaponFixture.Yeti }, game.Player2.DeckZone.Select(p => p.Card.Id).ToArray());
		}

		// ---------------- DINO_434 Raptor-Nest Nurse ----------------

		[Fact]
		public void RaptorNestNurse_GetsOneCostMinion_ThenOneCostSpellOnDeath()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion nurse = FixtureGameBuilder.PlayMinion(game, "DINO_434");
			IPlayable minion = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, minion.Card.Type);
			Assert.Equal(1, minion.Card.Cost);
			FixtureGameBuilder.Kill(game, nurse);
			IPlayable spell = Assert.Single(game.Player1.HandZone, p => p != minion);
			Assert.Equal(CardType.SPELL, spell.Card.Type);
			Assert.Equal(1, spell.Card.Cost);
		}

		// ---------------- EDR_457 Brood Keeper ----------------

		[Fact]
		public void BroodKeeper_HoldingADragon_EquipsATwoTwoSword()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Dragon);
			FixtureGameBuilder.PlayMinion(game, "EDR_457");
			Weapon sword = game.Player1.Hero.Weapon;
			Assert.NotNull(sword);
			Assert.Equal("EDR_457t", sword.Card.Id);
			Assert.Equal(2, sword.AttackDamage);
			Assert.Equal(2, sword.Durability);
		}

		[Fact]
		public void BroodKeeper_NoDragon_NoSword()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "EDR_457");
			Assert.Null(game.Player1.Hero.Weapon);
		}

		// ---------------- END_034 Crumblecrusher ----------------

		[Fact]
		public void Crumblecrusher_DestroysAnEnemyMinionAndWeapon()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			var axe = (Weapon)Entity.FromCard(game.Player2, Cards.FromId(BoardAndWeaponFixture.WarAxe));
			game.Player2.Hero.AddWeapon(axe);
			FixtureGameBuilder.PlayMinion(game, "END_034");
			Assert.True(DrawAndTargetFixture.Dead(theirs));
			Assert.False(DrawAndTargetFixture.Dead(mine));
			Assert.Null(game.Player2.Hero.Weapon);
		}

		// ---------------- JAIL_513 Caged Cranium ----------------

		[Fact]
		public void CagedCranium_GainsHealthForEachCardInHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			Minion cranium = FixtureGameBuilder.PlayMinion(game, "JAIL_513");
			Assert.Equal(4, cranium.Health);
			Assert.True(cranium.HasTaunt);
		}

		// ---------------- JAM_032 Fiddlefire Imp ----------------

		[Fact]
		public void FiddlefireImp_AddsAFireMageAndAFireWarlockSpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.PlayMinion(game, "JAM_032");
			Card[] got = game.Player1.HandZone.Select(p => p.Card).ToArray();
			Assert.Equal(2, got.Length);
			Assert.All(got, c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.Equal(BoardAndWeaponFixture.Fire, c[GameTag.SPELL_SCHOOL]);
			});
			Assert.Contains(got, c => c.Class == CardClass.MAGE);
			Assert.Contains(got, c => c.Class == CardClass.WARLOCK);
		}

		// ---------------- TLC_427 Rockskipper ----------------

		[Fact]
		public void Rockskipper_GetsARockThatDealsThree()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, "TLC_427");
			IPlayable rock = Assert.Single(game.Player1.HandZone);
			Assert.Equal("WW_001t", rock.Card.Id);
			Assert.Equal(1, rock.Cost);
			CardPlayTestHelper.Play(game, rock, game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		// ---------------- TOY_386 Giftwrapped Whelp ----------------

		[Fact]
		public void GiftwrappedWhelp_HoldingADragon_BuffsItAndItself()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			var drake = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Dragon);
			Minion whelp = FixtureGameBuilder.PlayMinion(game, "TOY_386");
			Assert.Equal(3, whelp.AttackDamage);
			Assert.Equal(2, whelp.Health);
			Assert.Equal(5, drake.AttackDamage);
			Assert.Equal(6, drake.Health);
		}

		[Fact]
		public void GiftwrappedWhelp_NoDragon_NoBuff()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion whelp = FixtureGameBuilder.PlayMinion(game, "TOY_386");
			Assert.Equal(2, whelp.AttackDamage);
			Assert.Equal(1, whelp.Health);
		}

		// ---------------- FIR_952 Scorchreaver ----------------

		[Fact]
		public void Scorchreaver_DiscoversAFelSpell_ThenFelSpellsInHandCostOneLess()
		{
			// shifted the Fel pool: with seed 251952 the discovery offers Eye Beam (Outcast sets its cost to 1).
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST, 251953);
			IPlayable strike = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.FelSpell);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			FixtureGameBuilder.PlayMinion(game, "FIR_952");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.Equal(BoardAndWeaponFixture.Fel, c[GameTag.SPELL_SCHOOL]);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(1, strike.Cost);
			Assert.Equal(System.Math.Max(0, picked.Card.Cost - 1), picked.Cost);
			Assert.Equal(2, game.Player1.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.Frostbolt).Cost);
		}

		// ---------------- CORE_EDR_001 Babbling Bookcase ----------------

		[Fact]
		public void BabblingBookcase_AddsTwoMageSpells()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, "CORE_EDR_001");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.Equal(CardClass.MAGE, p.Card.Class);
			});
		}
			// ---------------- Finding: GIL_598 Tess Greymane replays a location ----------------

		[Fact]
		public void TessGreymane_ReplaysAnotherClassLocation()
		{
			// Tess threw NotImplementedException on a played Warrior location.
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			LocationAndEnchantFixture.PlayLocation(game, "REV_990");
			game.Player1.UsedMana = 0;
			FixtureGameBuilder.PlayMinion(game, "GIL_598");
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "REV_990" && m is Location));
		}
	}
}
