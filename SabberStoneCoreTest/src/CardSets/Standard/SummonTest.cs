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
	/// RED (group G2): summon / resurrect / deathrattle-summon / token cards.
	/// Everything goes through Options() -> Game.Process (CardPlayTestHelper helpers); deaths come from Naturalize played from hand
	/// (FixtureGameBuilder.Kill) or from an enemy attack / enemy Acidic Swamp Ooze. Random results are checked as invariants over the full
	/// native pool (cost, type, race, Deathrattle, count); the only narrowing is a single candidate for "random friendly/enemy" picks.
	/// </summary>
	public class SummonTest
	{
		private const string LootHoarder = "EX1_096";    // 2/1, 2 mana, Deathrattle: draw a card
		private const string Wrath = "EX1_154";          // Nature spell, 2 mana
		private const string Fireball = "CS2_029";       // Fire spell, 4 mana
		private const string Wolfrider = "CS2_124";      // 3/1 Charge, 3 mana
		private const string Flamestrike = "CS2_032";    // 4 damage to all enemy minions, 7 mana
		private const string Naturalize = "EX1_161";
		private const string BlessingOfKings = "CS2_092"; // +4/+4
		private const string JungleGiants = "UNG_116"; // Druid Quest, 1 mana (DRG_051 is a Sidequest and does not fill SecretZone.Quest)
		private const string SilverHandName = "Silver Hand Recruit";

		private static Minion[] Newcomers(Controller c, params Minion[] known) =>
			c.BoardZone.Where(m => !known.Contains(m)).ToArray();

		private static void AssertRandomMinions(Minion[] summoned, int count, int cost)
		{
            Assert.Equal(count, summoned.Length);
			Assert.All(summoned, m =>
			{
				Assert.Equal(CardType.MINION, m.Card.Type);
				Assert.Equal(cost, m.Card.Cost);
			});
		}

		private static void FillBoard(Controller c, int n)
		{
			for (int i = 0; i < n; i++)
				CardPlayTestHelper.Board(c, BoardAndWeaponFixture.Wisp);
		}

		// ---------------- BAR_330 Tuskpiercer ----------------

		[Fact]
		public void Tuskpiercer_WeaponDestroyed_DrawsTheDeathrattleMinionNotTheTopCard()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, LootHoarder, BoardAndWeaponFixture.Croc); // top = Croc
			CardPlayTestHelper.PlayFromHand(game, "BAR_330");
			Assert.NotNull(game.Player1.Hero.Weapon);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Ooze); // Battlecry: destroy the enemy weapon
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal(LootHoarder, Assert.Single(game.Player1.HandZone).Card.Id);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.DoesNotContain(game.Player1.DeckZone, p => p.Card.Id == LootHoarder);
		}

		[Fact]
		public void Tuskpiercer_NoDeathrattleMinionInDeck_DrawsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, Wrath, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "BAR_330");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Ooze);
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		/// <summary>The weapon has 2 durability: the deathrattle happens on the second hero attack, not the first.</summary>
		[Fact]
		public void Tuskpiercer_DiesFromItsOwnSecondAttack_DrawsThenAndOnlyThen()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, LootHoarder, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Wisp); // top = Wisp (turn draw)
			CardPlayTestHelper.PlayFromHand(game, "BAR_330");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.NotNull(game.Player1.Hero.Weapon);
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(BoardAndWeaponFixture.Wisp, Assert.Single(game.Player1.HandZone).Card.Id);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == LootHoarder);
		}

		// ---------------- CATA_471 Talanji's Last Stand ----------------

		[Fact]
		public void TalanjisLastStand_EveryFriendlyMinionLeavesARandomFourCostMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST, 251954);
			Minion a = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);
			Minion b = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);
			Minion c = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, "CATA_471");
			FixtureGameBuilder.Kill(game, a);
			AssertRandomMinions(Newcomers(game.Player1, b, c), 1, 4);
			FixtureGameBuilder.Kill(game, b);
			FixtureGameBuilder.Kill(game, c);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			AssertRandomMinions(game.Player1.BoardZone.ToArray(), 3, 4);
		}

		[Fact]
		public void TalanjisLastStand_MinionPlayedAfterwardsDoesNotGetTheDeathrattle()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion old = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, "CATA_471");
			var later = (Minion)CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.Kill(game, later);
			Assert.Equal(new[] { old }, game.Player1.BoardZone.ToArray());
			FixtureGameBuilder.Kill(game, old);
			AssertRandomMinions(game.Player1.BoardZone.ToArray(), 1, 4);
		}

		[Fact]
		public void TalanjisLastStand_EnemyMinionsAreNotAffected()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "CATA_471");
			FixtureGameBuilder.Kill(game, theirs);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Single(game.Player1.BoardZone);
		}

		// ---------------- CORE_TSC_650 Flipper Friends ----------------

		[Fact]
		public void FlipperFriends_ChooseOrca_SummonsASixSixTauntOrca()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "CORE_TSC_650", null, 1);
			Minion orca = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("TSC_650t", orca.Card.Id);
			Assert.Equal(6, orca.AttackDamage);
			Assert.Equal(6, orca.Health);
			Assert.True(orca.HasTaunt);
		}

		[Fact]
		public void FlipperFriends_ChooseOtters_SummonsSixOneOneRushOtters()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "CORE_TSC_650", null, 2);
			Assert.Equal(6, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal("TSC_650t4", m.Card.Id);
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
				Assert.True(m.IsRush);
			});
		}

		[Fact]
		public void FlipperFriends_Otters_StopAtTheBoardLimit()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			FillBoard(game.Player1, 3);
			CardPlayTestHelper.PlayFromHand(game, "CORE_TSC_650", null, 2);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(4, BoardAndWeaponFixture.BoardOf(game.Player1, "TSC_650t4").Length);
		}

		// ---------------- CORE_YOD_026 Fiendish Servant ----------------

		[Fact]
		public void FiendishServant_Deathrattle_GivesItsAttackToTheOtherFriendlyMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion servant = CardPlayTestHelper.Board(game.Player1, "CORE_YOD_026");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.Kill(game, servant);
			Assert.Equal(6, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
			Assert.Equal(4, theirs.AttackDamage);
		}

		/// <summary>Assumption: "this minion's Attack" is read at death time, so a buffed Servant passes the buffed value.</summary>
		[Fact]
		public void FiendishServant_BuffedBeforeDying_GivesTheCurrentAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion servant = CardPlayTestHelper.Board(game.Player1, "CORE_YOD_026");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, BlessingOfKings, servant);
			Assert.Equal(6, servant.AttackDamage);
			FixtureGameBuilder.Kill(game, servant);
			Assert.Equal(10, yeti.AttackDamage);
		}

		[Fact]
		public void FiendishServant_NoOtherFriendlyMinion_BuffsNobody()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion servant = CardPlayTestHelper.Board(game.Player1, "CORE_YOD_026");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.Kill(game, servant);
			Assert.Empty(game.Player1.BoardZone);
			Assert.Equal(4, theirs.AttackDamage);
		}

		// ---------------- DMF_100 Confection Cyclone ----------------

		[Fact]
		public void ConfectionCyclone_Battlecry_AddsTwoOneTwoSugarElementalsToHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "DMF_100");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal("DMF_100t", p.Card.Id);
				Assert.Equal(1, p.Cost);
				var sugar = Assert.IsType<Minion>(p);
				Assert.Equal(1, sugar.AttackDamage);
				Assert.Equal(2, sugar.Health);
			});
		}

		[Fact]
		public void ConfectionCyclone_HandNearlyFull_OnlyAsManySugarsAsFit()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Coin);
			CardPlayTestHelper.PlayFromHand(game, "DMF_100"); // 10 in hand while it is played, 9 after
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "DMF_100t");
		}

		// ---------------- EDR_263 Grace of the Greatwolf ----------------

		[Fact]
		public void GraceOfTheGreatwolf_ChooseDamage_FourToTheEnemyHeroAndNoWolves()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "EDR_263", null, 1);
			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Empty(game.Player1.BoardZone);
		}

		/// <summary>The Wolf's id is not in the facts: stats and Rush are checked. Its race is not established, so it is not asserted.</summary>
		[Fact]
		public void GraceOfTheGreatwolf_ChooseWolves_SummonsTwoThreeTwoRushWolvesAndNoDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "EDR_263", null, 2);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal(3, m.AttackDamage);
				Assert.Equal(2, m.Health);
				Assert.True(m.IsRush);
			});
		}

		// ---------------- EDR_463 Twilight Influence ----------------

		[Fact]
		public void TwilightInfluence_ChooseDestroy_KillsAMinionWithThreeOrLessAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion small = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion edge = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin); // 3 Attack, still legal
			CardPlayTestHelper.PlayFromHand(game, "EDR_463", small, 1);
			Assert.True(small.Zone is GraveyardZone);
			CardPlayTestHelper.PlayFromHand(game, "EDR_463", edge, 1);
			Assert.True(edge.Zone is GraveyardZone);
		}

		[Fact]
		public void TwilightInfluence_ChooseDestroy_FourAttackIsNotATargetAndNothingIsSummoned()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion big = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(game, "EDR_463");
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, big, 1));
			Assert.False(big.Zone is GraveyardZone);
			Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void TwilightInfluence_ChooseSummon_AddsARandomTwoCostMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "EDR_463", null, 2);
			AssertRandomMinions(game.Player1.BoardZone.ToArray(), 1, 2);
			Assert.False(theirs.Zone is GraveyardZone);
		}

		// ---------------- JAIL_876 Dig for Freedom ----------------

		[Fact]
		public void DigForFreedom_TargetedMinionLeavesTwoRandomFourCostMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_876", yeti);
			Assert.Equal(BoardAndWeaponFixture.Yeti, yeti.Card.Id);
			FixtureGameBuilder.Kill(game, yeti);
			AssertRandomMinions(game.Player1.BoardZone.ToArray(), 2, 4);
		}

		[Fact]
		public void DigForFreedom_OtherFriendlyMinionDies_SummonsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion chosen = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion other = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_876", chosen);
			FixtureGameBuilder.Kill(game, other);
			Assert.Equal(new[] { chosen }, game.Player1.BoardZone.ToArray());
		}

		[Fact]
		public void DigForFreedom_EnemyMinionIsNotATarget()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			IPlayable spell = CardPlayTestHelper.Hand(game, "JAIL_876");
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, theirs));
		}

		// ---------------- JAIL_878 Guard Dog ----------------

		[Fact]
		public void GuardDog_Deathrattle_SummonsARandomOneCostDeathrattleMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion dog = CardPlayTestHelper.Board(game.Player1, "JAIL_878");
			FixtureGameBuilder.Kill(game, dog);
			Minion[] summoned = game.Player1.BoardZone.ToArray();
			AssertRandomMinions(summoned, 1, 1);
			Assert.True(summoned[0].Card.Deathrattle);
			Assert.NotEqual("JAIL_878", summoned[0].Card.Id);
		}

		[Fact]
		public void GuardDog_KilledByAnEnemyAttack_StillSummonsForItsOwner()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion dog = CardPlayTestHelper.Board(game.Player1, "JAIL_878"); // 3/1
			Minion attacker = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, attacker, dog);
			Assert.True(dog.Zone is GraveyardZone);
			Minion[] summoned = game.Player1.BoardZone.ToArray();
			AssertRandomMinions(summoned, 1, 1);
			Assert.True(summoned[0].Card.Deathrattle);
			Assert.Empty(game.Player2.BoardZone);
		}

		// ---------------- MEND_042 Lifebloom ----------------

		[Fact]
		public void Lifebloom_RestoresEightToEveryFriendlyCharacterOnly()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			game.Player1.Hero.Damage = 12;
			mine.Damage = 3;
			game.Player2.Hero.Damage = 5;
			theirs.Damage = 3;
			CardPlayTestHelper.PlayFromHand(game, "MEND_042");
			Assert.Equal(26, game.Player1.Hero.Health);
			Assert.Equal(5, mine.Health);
			Assert.Equal(25, game.Player2.Hero.Health);
			Assert.Equal(2, theirs.Health);
		}

		[Fact]
		public void Lifebloom_SummonsTwoRandomEightCostMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "MEND_042");
            RandomCostSummonAssertions.AssertRandomCostMinions(
                Newcomers(game.Player1, mine), expectedCount: 2, cost: 8, "Lifebloom");
			Assert.Single(game.Player2.BoardZone);
			Assert.Same(theirs, game.Player2.BoardZone[0]);
		}

		// ---------------- MEND_802 Convalescence ----------------

		[Fact]
		public void Convalescence_SummonsTwoDivineShieldSilverHandRecruits()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "MEND_802");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal(SilverHandName, m.Card.Name);
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
				Assert.True(m.HasDivineShield);
			});
		}

		[Fact]
		public void Convalescence_OneFreeSlot_SummonsOnlyOneRecruit()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			FillBoard(game.Player1, 6);
			CardPlayTestHelper.PlayFromHand(game, "MEND_802");
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Single(game.Player1.BoardZone, m => m.Card.Name == SilverHandName);
		}

		// ---------------- ONY_004 Raid Boss Onyxia ----------------

		[Fact]
		public void RaidBossOnyxia_Battlecry_SummonsSixRushWhelpsAndOnyxiaIsImmune()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion onyxia = FixtureGameBuilder.PlayMinion(game, "ONY_004");
			Minion[] whelps = BoardAndWeaponFixture.BoardOf(game.Player1, "ONY_001t");
			Assert.Equal(6, whelps.Length);
			Assert.All(whelps, w =>
			{
				Assert.Equal(2, w.AttackDamage);
				Assert.Equal(1, w.Health);
				Assert.True(w.IsRush);
				Assert.True(w.Card.IsRace(Race.DRAGON));
			});
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(8, onyxia.AttackDamage);
			Assert.Equal(8, onyxia.Health);
			Assert.True(onyxia.IsRush);
			Assert.True(onyxia.IsImmune);
		}

		[Fact]
		public void RaidBossOnyxia_LosesImmunityWhenTheLastWhelpDies()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion onyxia = FixtureGameBuilder.PlayMinion(game, "ONY_004");
			Assert.True(onyxia.IsImmune);
			CardPlayTestHelper.EndTurn(game);
			IPlayable storm = CardPlayTestHelper.Hand(game, Flamestrike, game.Player2); // 4 damage to P1's minions: 2/1 whelps die, 8/8 survives
			CardPlayTestHelper.Play(game, storm);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, "ONY_001t"));
			Assert.False(onyxia.IsImmune);
		}

		[Fact]
		public void RaidBossOnyxia_OnlyAsManyWhelpsAsFit()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			FillBoard(game.Player1, 3);
			FixtureGameBuilder.PlayMinion(game, "ONY_004");
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(3, BoardAndWeaponFixture.BoardOf(game.Player1, "ONY_001t").Length);
		}

		// ---------------- REV_251 Sinrunner ----------------

		[Fact]
		public void Sinrunner_Deathrattle_DestroysTheEnemyMinionAndSparesFriends()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion sinrunner = CardPlayTestHelper.Board(game.Player1, "REV_251");
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.Kill(game, sinrunner);
			Assert.True(theirs.Zone is GraveyardZone);
			Assert.False(friend.Zone is GraveyardZone);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void Sinrunner_TwoEnemyMinions_ExactlyOneDies()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion sinrunner = CardPlayTestHelper.Board(game.Player1, "REV_251");
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.Kill(game, sinrunner);
			Assert.Single(game.Player2.BoardZone);
			Assert.Equal(1, game.Player2.GraveyardZone.Count(p => p is Minion));
		}

		[Fact]
		public void Sinrunner_NoEnemyMinions_DiesQuietly()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion sinrunner = CardPlayTestHelper.Board(game.Player1, "REV_251");
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.Kill(game, sinrunner);
			Assert.Equal(new[] { friend }, game.Player1.BoardZone.ToArray());
		}

		// ---------------- REV_318 Widowbloom Seedsman ----------------

		/// <summary>Assumption: literal reading of the card text; the REV_318e enchant is only the hidden marker of the same effect.</summary>
		[Fact]
		public void WidowbloomSeedsman_DrawsANatureSpell_AndGainsAnEmptyCrystal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, Wrath, Fireball, BoardAndWeaponFixture.Croc); // top = Croc
			game.Player1.BaseMana = 6;
			CardPlayTestHelper.PlayFromHand(game, "REV_318");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(Wrath, drawn.Card.Id);
			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.Equal(7, game.Player1.BaseMana);
			Assert.Equal(2, game.Player1.RemainingMana);
		}

		[Fact]
		public void WidowbloomSeedsman_NoNatureSpellInDeck_StillGainsTheCrystal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, Fireball, BoardAndWeaponFixture.Croc);
			game.Player1.BaseMana = 6;
			CardPlayTestHelper.PlayFromHand(game, "REV_318");
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.Equal(7, game.Player1.BaseMana);
			Assert.Equal(2, game.Player1.RemainingMana);
		}

		[Fact]
		public void WidowbloomSeedsman_AtTenCrystals_CannotGainMore()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, Wrath);
			CardPlayTestHelper.PlayFromHand(game, "REV_318");
			Assert.Equal(10, game.Player1.BaseMana);
			Assert.Equal(6, game.Player1.RemainingMana);
			Assert.Equal(Wrath, Assert.Single(game.Player1.HandZone).Card.Id);
		}

		// ---------------- RLK_211 Deal with a Devil ----------------

		[Fact]
		public void DealWithADevil_DeckHasAMinion_SummonsTwoLifestealFelfiends()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "RLK_211");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal("RLK_211t", m.Card.Id);
				Assert.Equal(3, m.AttackDamage);
				Assert.Equal(3, m.Health);
				Assert.True(m.HasLifeSteal);
			});
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void DealWithADevil_DeckHasOnlySpells_SummonsFourFelfiends()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, Fireball);
			CardPlayTestHelper.PlayFromHand(game, "RLK_211");
			Assert.Equal(4, BoardAndWeaponFixture.BoardOf(game.Player1, "RLK_211t").Length);
			Assert.Equal(4, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void DealWithADevil_EmptyDeck_SummonsFourFelfiends()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1);
			CardPlayTestHelper.PlayFromHand(game, "RLK_211");
			Assert.Equal(4, BoardAndWeaponFixture.BoardOf(game.Player1, "RLK_211t").Length);
		}

		// ---------------- RLK_531 Infantry Reanimator ----------------

		[Fact]
		public void InfantryReanimator_ResurrectsTheDeadUndeadWithReborn_NotTheNonUndead()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion wisp = CardPlayTestHelper.Board(game.Player1, "WW_367");   // Undead in the engine (CS2_231 Wisp is Undead only in the 255130 snapshot)
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);   // no race
			FixtureGameBuilder.Kill(game, wisp);
			FixtureGameBuilder.Kill(game, yeti);
			Assert.Empty(game.Player1.BoardZone);
			Minion reanimator = FixtureGameBuilder.PlayMinion(game, "RLK_531");
			Assert.Equal(4, reanimator.AttackDamage);
			Assert.Equal(4, reanimator.Health);
			Assert.Equal(0, reanimator[GameTag.REBORN]);   // Reborn is a referenced tag: only the resurrected minion gets it
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Minion back = Assert.Single(game.Player1.BoardZone, m => !ReferenceEquals(m, reanimator));
			Assert.Equal("WW_367", back.Card.Id);
			Assert.Equal(1, back[GameTag.REBORN]);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, BoardAndWeaponFixture.Yeti));
		}

		[Fact]
		public void InfantryReanimator_NoDeadUndead_ResurrectsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.Kill(game, yeti);
			Minion reanimator = FixtureGameBuilder.PlayMinion(game, "RLK_531");
			Assert.Equal(new[] { reanimator }, game.Player1.BoardZone.ToArray());
		}

		// ---------------- RLK_812 Animate Dead ----------------

		[Fact]
		public void AnimateDead_ResurrectsAFriendlyMinionCostingThreeOrLess_AtFullHealth()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion cheap = CardPlayTestHelper.Board(game.Player1, Wolfrider); // 3 mana, boundary
			Minion dear = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);   // 4 mana
			FixtureGameBuilder.Kill(game, cheap);
			FixtureGameBuilder.Kill(game, dear);
			CardPlayTestHelper.PlayFromHand(game, "RLK_812");
			Minion back = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(Wolfrider, back.Card.Id);
			Assert.Equal(1, back.Health);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, BoardAndWeaponFixture.Yeti));
		}

		[Fact]
		public void AnimateDead_OnlyExpensiveMinionsDead_ResurrectsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion dear = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Senjin); // 4 mana
			FixtureGameBuilder.Kill(game, dear);
			CardPlayTestHelper.PlayFromHand(game, "RLK_812");
			Assert.Empty(game.Player1.BoardZone);
		}

		// ---------------- SCH_600 Demon Companion ----------------

		[Fact]
		public void DemonCompanion_SummonsExactlyOneOfTheThreeCompanionsWithItsStats()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "SCH_600");
			Minion m = Assert.Single(game.Player1.BoardZone);
			switch (m.Card.Id)
			{
				case "SCH_600t1": // Reffuh
					Assert.Equal(2, m.AttackDamage);
					Assert.Equal(1, m.Health);
					Assert.True(m.HasCharge);
					break;
				case "SCH_600t2": // Shima
					Assert.Equal(2, m.AttackDamage);
					Assert.Equal(2, m.Health);
					Assert.True(m.HasTaunt);
					break;
				case "SCH_600t3": // Kolek (aura gives its owner no bonus)
					Assert.Equal(1, m.AttackDamage);
					Assert.Equal(2, m.Health);
					break;
				default:
					Assert.Fail($"unexpected companion {m.Card.Id}");
					break;
			}
		}

		[Fact]
		public void DemonCompanion_KolekGivesOtherFriendlyMinionsPlusOneAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion kolek = CardPlayTestHelper.Board(game.Player1, "SCH_600t3");
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			game.AuraUpdate();   // CardPlayTestHelper.Board puts minions down outside the public path
			Assert.Equal(5, mine.AttackDamage);
			Assert.Equal(1, kolek.AttackDamage);
			Assert.Equal(4, theirs.AttackDamage);
		}

		[Fact]
		public void DemonCompanion_FullBoard_SummonsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			FillBoard(game.Player1, 7);
			CardPlayTestHelper.PlayFromHand(game, "SCH_600");
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(BoardAndWeaponFixture.Wisp, m.Card.Id));
		}

		// ---------------- TLC_622 City Defenses ----------------

		[Fact]
		public void CityDefenses_SummonsTwoZeroSixTauntSecurity()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "TLC_622");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal("TLC_622t", m.Card.Id);
				Assert.Equal(0, m.AttackDamage);
				Assert.Equal(6, m.Health);
				Assert.True(m.HasTaunt);
			});
		}

		[Fact]
		public void CityDefenses_SecurityGainsAttackAfterTakingDamage_OnlyTheOneHit()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "TLC_622");
			Minion hit = game.Player1.BoardZone[0];
			Minion other = game.Player1.BoardZone[1];
			Minion attacker = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, attacker, hit);
			Assert.Equal(2, hit.Health);
			Assert.Equal(1, hit.AttackDamage);
			Assert.Equal(0, other.AttackDamage);
			Assert.Equal(6, other.Health);
		}

		[Fact]
		public void CityDefenses_DamageFromASpell_AlsoGivesPlusOneAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "TLC_622");
			Minion sec = game.Player1.BoardZone[0];
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, sec);
			Assert.Equal(3, sec.Health);
			Assert.Equal(1, sec.AttackDamage);
		}

		// ---------------- TLC_826 Story of Carnassa ----------------

		[Fact]
		public void StoryOfCarnassa_ShufflesTenOneCostThreeTwoRaptorsIntoTheDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			var original = CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "TLC_826");
			Assert.Equal(12, game.Player1.DeckZone.Count);
			IPlayable[] added = game.Player1.DeckZone.Where(p => !original.Contains(p)).ToArray();
			Assert.Equal(10, added.Length);
			Assert.Single(added.Select(p => p.Card.Id).Distinct());
			Assert.All(added, p =>
			{
				var raptor = Assert.IsType<Minion>(p);
				Assert.Equal(1, raptor.Cost);
				Assert.Equal(3, raptor.AttackDamage);
				Assert.Equal(2, raptor.Health);
			});
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void StoryOfCarnassa_PlayingAShuffledRaptor_DrawsACard()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1); // empty: only the ten raptors will be in the deck
			CardPlayTestHelper.PlayFromHand(game, "TLC_826");
			Assert.Equal(10, game.Player1.DeckZone.Count);
			CardPlayTestHelper.PassRound(game); // turn draw: a raptor
			IPlayable raptor = Assert.Single(game.Player1.HandZone);
			Assert.Equal(9, game.Player1.DeckZone.Count);
			CardPlayTestHelper.Play(game, raptor);
			Assert.True(raptor.Zone is BoardZone);
			Assert.Equal(8, game.Player1.DeckZone.Count);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- VAC_943 Sacrificial Imp ----------------

		[Fact]
		public void SacrificialImp_DiesOnYourTurn_SummonsAMonstrousTauntImp()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion imp = CardPlayTestHelper.Board(game.Player1, "VAC_943");
			Assert.Equal(1, imp.AttackDamage);
			Assert.Equal(6, imp.Health);
			FixtureGameBuilder.Kill(game, imp);
			Minion big = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("VAC_943t", big.Card.Id);
			Assert.Equal(6, big.AttackDamage);
			Assert.Equal(6, big.Health);
			Assert.True(big.HasTaunt);
		}

		[Fact]
		public void SacrificialImp_DiesOnTheOpponentsTurn_SummonsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion imp = CardPlayTestHelper.Board(game.Player1, "VAC_943");
			CardPlayTestHelper.EndTurn(game);
			IPlayable naturalize = CardPlayTestHelper.Hand(game, Naturalize, game.Player2);
			CardPlayTestHelper.Play(game, naturalize, imp);
			Assert.True(imp.Zone is GraveyardZone);
			Assert.Empty(game.Player1.BoardZone);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, "VAC_943t"));
		}

		// ---------------- WC_032 Seedcloud Buckler ----------------

		[Fact]
		public void SeedcloudBuckler_WeaponDestroyed_GivesYourMinionsDivineShield_NotTheirs()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "WC_032");
			Weapon buckler = game.Player1.Hero.Weapon;
			Assert.NotNull(buckler);
			Assert.False(yeti.HasDivineShield);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Ooze);
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.True(yeti.HasDivineShield);
			Assert.True(croc.HasDivineShield);
			Assert.False(theirs.HasDivineShield);
		}

		[Fact]
		public void SeedcloudBuckler_NoFriendlyMinions_DestroyedWithoutIncident()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "WC_032");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Ooze);
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Empty(game.Player1.BoardZone);
			Assert.False(theirs.HasDivineShield);
		}

		// ---------------- WON_138 Shark Puncher ----------------

		[Fact]
		public void SharkPuncher_Deathrattle_GivesTheOnlyOtherPirateTwoTwo_NotOtherMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion puncher = CardPlayTestHelper.Board(game.Player1, "WON_138");
			Minion pirate = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Deckhand);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.Kill(game, puncher);
			Assert.Equal(4, pirate.AttackDamage);
			Assert.Equal(3, pirate.Health);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
		}

		[Fact]
		public void SharkPuncher_TwoOtherPirates_ExactlyOneGetsTheBuff()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion puncher = CardPlayTestHelper.Board(game.Player1, "WON_138");
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Deckhand);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Deckhand);
			FixtureGameBuilder.Kill(game, puncher);
			Assert.Equal(new[] { 2, 4 }, game.Player1.BoardZone.Select(m => m.AttackDamage).OrderBy(a => a));
			Assert.Equal(new[] { 1, 3 }, game.Player1.BoardZone.Select(m => m.Health).OrderBy(h => h));
		}

		[Fact]
		public void SharkPuncher_NoOtherPirate_BuffsNobody()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion puncher = CardPlayTestHelper.Board(game.Player1, "WON_138");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirPirate = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Deckhand);
			FixtureGameBuilder.Kill(game, puncher);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(2, theirPirate.AttackDamage);
		}

		// ---------------- WW_822 Dragon Golem ----------------

		[Fact]
		public void DragonGolem_Battlecry_SummonsACopyPerDragonInHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Dragon);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.SmallDragon);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti); // not a Dragon
			CardPlayTestHelper.PlayFromHand(game, "WW_822");
			Minion[] golems = BoardAndWeaponFixture.BoardOf(game.Player1, "WW_822");
			Assert.Equal(3, golems.Length);
			Assert.All(golems, g =>
			{
				Assert.Equal(3, g.AttackDamage);
				Assert.Equal(4, g.Health);
				Assert.True(g.HasTaunt);
			});
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void DragonGolem_NoDragonInHand_SummonsNoCopy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "WW_822");
			Assert.Single(game.Player1.BoardZone);
		}

		[Fact]
		public void DragonGolem_CopiesStopAtTheBoardLimit()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			FillBoard(game.Player1, 5);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Dragon);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Dragon);
			CardPlayTestHelper.PlayFromHand(game, "WW_822");
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(2, BoardAndWeaponFixture.BoardOf(game.Player1, "WW_822").Length);
		}

		// ---------------- YOD_030 Licensed Adventurer ----------------

		[Fact]
		public void LicensedAdventurer_WithoutAQuest_AddsNoCoin()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion m = FixtureGameBuilder.PlayMinion(game, "YOD_030");
			Assert.Equal(3, m.AttackDamage);
			Assert.Equal(2, m.Health);
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void LicensedAdventurer_WithAQuestInPlay_AddsACoin()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, JungleGiants);
			Assert.NotNull(game.Player1.SecretZone.Quest);
			FixtureGameBuilder.PlayMinion(game, "YOD_030");
			Assert.Equal(BoardAndWeaponFixture.Coin, Assert.Single(game.Player1.HandZone).Card.Id);
		}

		/// <summary>The quest of the opponent does not count: "if you control a Quest".</summary>
		[Fact]
		public void LicensedAdventurer_OpponentsQuest_AddsNoCoin()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID, CardClass.DRUID);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, JungleGiants);
			Assert.NotNull(game.Player2.SecretZone.Quest);
			CardPlayTestHelper.EndTurn(game);
			FixtureGameBuilder.PlayMinion(game, "YOD_030");
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Coin));   // the turn draw stays in hand
		}
	}
}
