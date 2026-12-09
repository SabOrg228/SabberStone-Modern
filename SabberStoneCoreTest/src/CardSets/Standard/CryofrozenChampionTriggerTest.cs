// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Triggers, Deathrattles, weapons and cost.
	/// Deaths go through Naturalize from hand (<see cref="FixtureGameBuilder.Kill"/>), attacks through Options().
	/// </summary>
	public class CryofrozenChampionTriggerTest
	{
		// ---------------- TIME_613 Cryofrozen Champion ----------------

		[Fact]
		public void CryofrozenChampion_Deathrattle_GetsALegendaryMinionCostingOneLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion champion = CardPlayTestHelper.Board(game.Player1, "TIME_613");
			FixtureGameBuilder.Kill(game, champion);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, got.Card.Type);
			Assert.Equal(Rarity.LEGENDARY, got.Card.Rarity);
			Assert.Equal(System.Math.Max(0, got.Card.Cost - 1), got.Cost);
		}

		// ---------------- EDR_485 Rotheart Dryad ----------------

		[Fact]
		public void RotheartDryad_Deathrattle_DrawsASevenPlusCostMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.CoreHound, BoardAndWeaponFixture.Yeti);
			Minion dryad = CardPlayTestHelper.Board(game.Player1, "EDR_485");
			FixtureGameBuilder.Kill(game, dryad);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.CoreHound, drawn.Card.Id);
		}

		// ---------------- CORE_WC_042 Wailing Vapor ----------------

		[Fact]
		public void WailingVapor_GainsAttackAfterYouPlayAnElemental()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion vapor = CardPlayTestHelper.Board(game.Player1, "CORE_WC_042");
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Elemental);
			Assert.Equal(2, vapor.AttackDamage);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Yeti);
			Assert.Equal(2, vapor.AttackDamage);
		}

		// ---------------- ETC_534 Holotechnician ----------------

		[Fact]
		public void Holotechnician_DestroysAnyMinionThatTakesExactlyOneDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "ETC_534");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion other = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, theirs);
			Assert.True(DrawAndTargetFixture.Dead(theirs));
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, mine);
			Assert.True(DrawAndTargetFixture.Dead(mine));
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, other);
			Assert.False(DrawAndTargetFixture.Dead(other));
			Assert.Equal(3, other.Damage);
		}

		// ---------------- JAIL_460 Concealing Confection ----------------

		[Fact]
		public void ConcealingConfection_Deathrattle_GetsARandomWeapon()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion confection = CardPlayTestHelper.Board(game.Player1, "JAIL_460");
			FixtureGameBuilder.Kill(game, confection);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.WEAPON, got.Card.Type);
		}

		// ---------------- JAIL_872 Spider Rider ----------------

		[Fact]
		public void SpiderRider_DrawsAfterYourHeroAttacks()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(game.Player1, "JAIL_872");
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Single(game.Player1.HandZone);
			Assert.Single(game.Player1.DeckZone);
		}

		// ---------------- REV_513 Chatty Bartender ----------------

		[Fact]
		public void ChattyBartender_WithASecret_DealsTwoToAllEnemiesAtEndOfTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "REV_513");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.IceBarrier);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(2, theirs.Damage);
		}

		[Fact]
		public void ChattyBartender_NoSecret_DoesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "REV_513");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- SC_023 Spine Crawler ----------------

		[Fact]
		public void SpineCrawler_CantAttack_AndHasPlusThreeAttackWithALocation()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion crawler = CardPlayTestHelper.Board(game.Player1, "SC_023");
			Assert.Equal(1, crawler.AttackDamage);
			Assert.True(crawler.HasTaunt);
			Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
				o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, crawler));
			LocationAndEnchantFixture.PlayLocation(game, "REV_290");
			game.AuraUpdate();
			Assert.Equal(4, crawler.AttackDamage);
		}

		// ---------------- TOY_382 Careless Crafter ----------------

		[Fact]
		public void CarelessCrafter_Deathrattle_GetsTwoZeroCostBandages()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion crafter = CardPlayTestHelper.Board(game.Player1, "TOY_382");
			FixtureGameBuilder.Kill(game, crafter);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "TOY_382t"));
			IPlayable bandage = game.Player1.HandZone.First();
			Assert.Equal(0, bandage.Cost);
			game.Player1.Hero.Damage = 5;
			CardPlayTestHelper.Play(game, bandage, game.Player1.Hero);
			Assert.Equal(28, game.Player1.Hero.Health);
		}

		// ---------------- TTN_861 Disciple of Argus ----------------

		[Fact]
		public void DiscipleOfArgus_Deathrattle_SummonsTwoTauntElementals()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion disciple = CardPlayTestHelper.Board(game.Player1, "TTN_861");
			FixtureGameBuilder.Kill(game, disciple);
			Minion[] elementals = BoardAndWeaponFixture.BoardOf(game.Player1, "TTN_862t4");
			Assert.Equal(2, elementals.Length);
			Assert.All(elementals, m =>
			{
				Assert.True(m.HasTaunt);
				Assert.Equal(2, m.AttackDamage);
				Assert.Equal(2, m.Health);
			});
		}

		// ---------------- EDR_572 Tormented Dreadwing ----------------

		[Fact]
		public void TormentedDreadwing_Deathrattle_DrawsTwoDragonsCostingOneLess()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Dragon, BoardAndWeaponFixture.SmallDragon, BoardAndWeaponFixture.Yeti);
			Minion dreadwing = CardPlayTestHelper.Board(game.Player1, "EDR_572");
			FixtureGameBuilder.Kill(game, dreadwing);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(4, game.Player1.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.Dragon).Cost);
			Assert.Equal(1, game.Player1.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.SmallDragon).Cost);
			Assert.Equal(BoardAndWeaponFixture.Yeti, Assert.Single(game.Player1.DeckZone).Card.Id);
		}

		// ---------------- EDR_889 Petal Peddler ----------------

		[Fact]
		public void PetalPeddler_BuffsAnotherFriendlyDragonAtEndOfTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion peddler = CardPlayTestHelper.Board(game.Player1, "EDR_889");
			Minion drake = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Dragon);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(5, drake.AttackDamage);
			Assert.Equal(6, drake.Health);
			Assert.Equal(1, peddler.AttackDamage);
			Assert.Equal(4, yeti.AttackDamage);
		}

		// ---------------- TIME_100 Hourglass Attendant ----------------

		[Fact]
		public void HourglassAttendant_BuffsMinionsInHandAtEndOfTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			var yeti = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			Minion attendant = CardPlayTestHelper.Board(game.Player1, "TIME_100");
			Assert.True(attendant.HasDivineShield);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(5, yeti.AttackDamage);
			Assert.Equal(6, yeti.Health);
			Assert.True(BoardAndWeaponFixture.InHand(bolt));
		}

		// ---------------- VAC_330 Metal Detector ----------------

		[Fact]
		public void MetalDetector_Deathrattle_GetsACoin()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			BoardAndWeaponFixture.PlayWeapon(game, "VAC_330");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Ooze);
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Coin));
		}

		// ---------------- REV_917 Carving Chisel ----------------

		[Fact]
		public void CarvingChisel_SummonsABasicTotemAfterYourHeroAttacks()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			BoardAndWeaponFixture.PlayWeapon(game, "REV_917");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Minion totem = Assert.Single(game.Player1.BoardZone);
			Assert.Contains(totem.Card.Id, new[] { "CS2_050", "CS2_051", "CS2_052", "NEW1_009" });
		}

		// ---------------- TLC_833 Insect Claw ----------------

		[Fact]
		public void InsectClaw_SummonsARushGrubAfterYourHeroAttacks()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			BoardAndWeaponFixture.PlayWeapon(game, "TLC_833");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Minion grub = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("TLC_903t", grub.Card.Id);
			Assert.True(grub.IsRush);
		}

		// ---------------- VAC_518 Tortollan Traveler ----------------

		[Fact]
		public void TortollanTraveler_Deathrattle_DrawsATauntMinionCostingTwoLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Senjin, BoardAndWeaponFixture.Yeti);
			Minion traveler = CardPlayTestHelper.Board(game.Player1, "VAC_518");
			Assert.True(traveler.HasTaunt);
			FixtureGameBuilder.Kill(game, traveler);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Senjin, drawn.Card.Id);
			Assert.Equal(2, drawn.Cost);
		}

		// ---------------- WW_807 Messenger Buzzard ----------------

		[Fact]
		public void MessengerBuzzard_Deathrattle_DrawsABeast_ThenBuffsHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			var held = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			Minion buzzard = CardPlayTestHelper.Board(game.Player1, "WW_807");
			FixtureGameBuilder.Kill(game, buzzard);
			var croc = (Minion)game.Player1.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.Croc);
			Assert.Equal(3, croc.AttackDamage);
			Assert.Equal(4, croc.Health);
			Assert.Equal(5, held.AttackDamage);
			Assert.Equal(6, held.Health);
		}

		// ---------------- WW_827 Whelp Wrangler ----------------

		[Fact]
		public void WhelpWrangler_GetsATauntWhelpAtEndOfTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "WW_827");
			CardPlayTestHelper.EndTurn(game);
			var whelp = (Minion)Assert.Single(game.Player1.HandZone);
			Assert.True(whelp.Card.IsRace(Race.DRAGON));
			Assert.Equal(1, whelp.AttackDamage);
			Assert.Equal(2, whelp.Health);
			Assert.True(whelp.HasTaunt);
		}

		// ---------------- DMF_194 Redscale Dragontamer ----------------

		[Fact]
		public void RedscaleDragontamer_Deathrattle_DrawsADragon()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Dragon, BoardAndWeaponFixture.Yeti);
			Minion tamer = CardPlayTestHelper.Board(game.Player1, "DMF_194");
			FixtureGameBuilder.Kill(game, tamer);
			Assert.Equal(BoardAndWeaponFixture.Dragon, Assert.Single(game.Player1.HandZone).Card.Id);
		}

		// ---------------- CS3_024 Taelan Fordring ----------------

		[Fact]
		public void TaelanFordring_Deathrattle_DrawsYourHighestCostMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.CoreHound, BoardAndWeaponFixture.Yeti);
			Minion taelan = CardPlayTestHelper.Board(game.Player1, "CS3_024");
			Assert.True(taelan.HasTaunt);
			Assert.True(taelan.HasDivineShield);
			FixtureGameBuilder.Kill(game, taelan);
			Assert.Equal(BoardAndWeaponFixture.CoreHound, Assert.Single(game.Player1.HandZone).Card.Id);
		}

		// ---------------- CORE_BT_493 Priestess of Fury ----------------

		[Fact]
		public void PriestessOfFury_DealsSixSplitAmongEnemiesAtEndOfTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player1, "CORE_BT_493");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(24, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		// ---------------- CORE_SW_439 Vibrant Squirrel ----------------

		[Fact]
		public void VibrantSquirrel_Deathrattle_ShufflesFourAcorns_ThatSummonASquirrelWhenDrawn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1);
			Minion squirrel = CardPlayTestHelper.Board(game.Player1, "CORE_SW_439");
			FixtureGameBuilder.Kill(game, squirrel);
			Assert.Equal(4, CardPlayTestHelper.Count(game.Player1.DeckZone, "SW_439t"));
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.DeckZone, "SW_439t"));
			Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "SW_439t2"));
		}

		// ---------------- MAW_101 Contract Conjurer ----------------

		[Fact]
		public void ContractConjurer_CostsThreeLessForEachSecret()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			IPlayable conjurer = CardPlayTestHelper.Hand(game, "MAW_101");
			Assert.Equal(6, conjurer.Cost);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.IceBarrier);
			game.AuraUpdate();
			Assert.Equal(3, conjurer.Cost);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Counterspell);
			game.AuraUpdate();
			Assert.Equal(0, conjurer.Cost);
		}
	}
}
