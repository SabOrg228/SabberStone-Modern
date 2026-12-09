// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// RED: end-of-turn / start-of-turn triggers, cost reductions and the other small effects of the batch.
	/// Everything goes through Options() -> Game.Process (CardPlayTestHelper helpers); deaths come from Naturalize played from hand.
	/// </summary>
	public class SigilOfFlameTriggerTest
	{
		private const int Nature = 4;   // SPELL_SCHOOL tag values (SpellSchoolMetadata)
		private const string LootHoarder = "EX1_096";   // 2/1, 2 mana, Deathrattle: draw a card
		private const string CoreHound = "CS2_201";     // 9/5, 7 mana
		private const string Voidwalker = "CS2_065";    // 1/3 Taunt, 1 mana, Demon
		private const string ArgentSquire = "EX1_008";  // 1/1 Divine Shield
		private const string BlessingOfKings = "CS2_092"; // Paladin, +4/+4
		private const string SilverHandRecruit = "CS2_101t";

		private static PlayerTask AnyPlayOption(Game game, IPlayable source) =>
			game.CurrentPlayer.Options().First(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, source));

		// ---------------- BAR_306 Sigil of Flame ----------------

		[Fact]
		public void SigilOfFlame_StartOfYourNextTurn_DealsThreeToAllMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BAR_306");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(5, mine.Health);
			Assert.Equal(5, theirs.Health);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, mine.Health);
			Assert.Equal(2, theirs.Health);
		}

		[Fact]
		public void SigilOfFlame_FiresOnlyOnce_AndLeavesHeroesAlone()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BAR_306");
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, theirs.Health);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, theirs.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- BAR_705 Sigil of Silence ----------------

		[Fact]
		public void SigilOfSilence_StartOfYourNextTurn_SilencesEnemyMinionsOnly()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Senjin);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);
			CardPlayTestHelper.PlayFromHand(game, "BAR_705");
			CardPlayTestHelper.EndTurn(game);
			Assert.True(theirs.HasTaunt);
			CardPlayTestHelper.EndTurn(game);
			Assert.False(theirs.HasTaunt);
			Assert.True(mine.HasTaunt);
		}

		// ---------------- BE_734 Assimilating Ooze ----------------

		[Fact]
		public void AssimilatingOoze_BattlecrySummonsACopyAtTheEndOfTheTurn_Once()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion ooze = FixtureGameBuilder.PlayMinion(game, "BE_734");
			Assert.Single(game.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(game);
			Minion copy = Assert.Single(game.Player1.BoardZone, m => !ReferenceEquals(m, ooze));
			Assert.Equal("BE_734", copy.Card.Id);
			Assert.Equal(3, copy.AttackDamage);
			Assert.Equal(2, copy.Health);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, game.Player1.BoardZone.Count);
		}

		/// <summary>Replay (BE_734, turn 15): the end-of-turn copy keeps the original's enchantments (10/9 copy of a buffed Ooze).</summary>
		[Fact]
		public void AssimilatingOoze_CopyKeepsTheBuffsOfTheOriginal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion ooze = FixtureGameBuilder.PlayMinion(game, "BE_734");
			CardPlayTestHelper.PlayFromHand(game, BlessingOfKings, ooze);
			Assert.Equal(7, ooze.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Minion copy = Assert.Single(game.Player1.BoardZone, m => !ReferenceEquals(m, ooze));
			Assert.Equal(7, copy.AttackDamage);
			Assert.Equal(6, copy.Health);
		}

		// ---------------- BT_486 Pit Commander ----------------

		[Fact]
		public void PitCommander_EndOfTurn_SummonsADemonFromYourDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, Voidwalker);
			CardPlayTestHelper.Board(game.Player1, "BT_486");
			CardPlayTestHelper.EndTurn(game);
			Minion demon = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == Voidwalker);
			Assert.True(demon.Card.IsRace(Race.DEMON));
			Assert.Equal(BoardAndWeaponFixture.Yeti, Assert.Single(game.Player1.DeckZone).Card.Id);
		}

		[Fact]
		public void PitCommander_NoDemonInDeck_SummonsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Board(game.Player1, "BT_486");
			CardPlayTestHelper.EndTurn(game);
			Assert.Single(game.Player1.BoardZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- CATA_473 Nozdormu, Bronze Aspect ----------------

		[Fact]
		public void Nozdormu_EndOfTurn_GivesDivineShield_AndPlusThreeToThoseThatHadOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion nozdormu = CardPlayTestHelper.Board(game.Player1, "CATA_473");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion squire = CardPlayTestHelper.Board(game.Player1, ArgentSquire);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Assert.False(yeti.HasDivineShield);
			Assert.True(squire.HasDivineShield);
			CardPlayTestHelper.EndTurn(game);
			Assert.True(yeti.HasDivineShield);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
			Assert.True(squire.HasDivineShield);
			Assert.Equal(4, squire.AttackDamage);
			Assert.Equal(4, squire.Health);
			Assert.True(nozdormu.HasDivineShield);
			Assert.False(theirs.HasDivineShield);
		}

		[Fact]
		public void Nozdormu_SecondEndOfTurn_BuffsTheMinionsThatNowHaveDivineShield()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Board(game.Player1, "CATA_473");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, yeti.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.True(yeti.HasDivineShield);
			Assert.Equal(7, yeti.AttackDamage);
			Assert.Equal(8, yeti.Health);
		}

		// ---------------- CATA_475 Scalebreaker Bulwark ----------------

		[Fact]
		public void ScalebreakerBulwark_EndOfTurn_DealsTwoToAllEnemies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Board(game.Player1, "CATA_475");
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, theirs.Health);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(5, mine.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		// ---------------- CATA_476 Bronze Keeper ----------------

		[Fact]
		public void BronzeKeeper_EndOfTurn_SummonsASixSixElementalDragonWithDivineShield()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion keeper = CardPlayTestHelper.Board(game.Player1, "CATA_476");
			CardPlayTestHelper.EndTurn(game);
			Minion token = Assert.Single(game.Player1.BoardZone, m => !ReferenceEquals(m, keeper));
			Assert.Equal("CATA_476t", token.Card.Id);
			Assert.Equal(6, token.AttackDamage);
			Assert.Equal(6, token.Health);
			Assert.True(token.HasDivineShield);
			Assert.True(token.Card.IsRace(Race.ELEMENTAL));
			Assert.True(token.Card.IsRace(Race.DRAGON));
		}

		[Fact]
		public void BronzeKeeper_FullBoard_SummonsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "CATA_476");
			for (int i = 0; i < 6; i++)
				CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, "CATA_476t"));
		}

		// ---------------- EDR_530 Daydreaming Pixie ----------------

		[Fact]
		public void DaydreamingPixie_EndOfTurn_GetsARandomNatureSpell()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "EDR_530");
			CardPlayTestHelper.EndTurn(game);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, got.Card.Type);
			Assert.Equal(Nature, got.Card[GameTag.SPELL_SCHOOL]);
		}

		// ---------------- EDR_462 Selenic Drake ----------------

		[Fact]
		public void SelenicDrake_EndOfTurn_GetsARandomDragon_AndIsElusive()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion drake = CardPlayTestHelper.Board(game.Player1, "EDR_462");
			Assert.True(drake[GameTag.ELUSIVE] == 1 || drake[GameTag.CANT_BE_TARGETED_BY_SPELLS] == 1);
			CardPlayTestHelper.EndTurn(game);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, got.Card.Type);
			Assert.True(got.Card.IsRace(Race.DRAGON));
		}

		// ---------------- EDR_942 Curious Cumulus ----------------

		[Fact]
		public void CuriousCumulus_EndOfTurn_GivesYourHeroDivineShield()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "EDR_942");
			Assert.Equal(0, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
			Assert.Equal(0, game.Player2.Hero[GameTag.DIVINE_SHIELD]);
		}

		[Fact]
		public void CuriousCumulus_HeroDivineShield_AbsorbsTheNextHit()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "EDR_942");
			Minion attacker = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, attacker, game.Player1.Hero);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(0, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
		}

		// ---------------- ETC_105 Stereo Totem ----------------

		[Fact]
		public void StereoTotem_EndOfTurn_GivesAMinionInHandPlusTwoPlusTwo_NotSpells()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "ETC_105");
			var yeti = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(6, yeti.AttackDamage);
			Assert.Equal(7, yeti.Health);
			Assert.Equal(2, bolt.Cost);
		}

		[Fact]
		public void StereoTotem_TwoMinionsInHand_ExactlyOneGetsTheBuff()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "ETC_105");
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(new[] { 4, 6 }, game.Player1.HandZone.OfType<Minion>().Select(m => m.AttackDamage).OrderBy(a => a));
			Assert.Equal(new[] { 5, 7 }, game.Player1.HandZone.OfType<Minion>().Select(m => m.Health).OrderBy(h => h));
		}

		// ---------------- JAIL_883 Activated Golem ----------------

		[Fact]
		public void ActivatedGolem_EndOfYourTurn_GainsReborn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion golem = CardPlayTestHelper.Board(game.Player1, "JAIL_883");
			Assert.Equal(0, golem[GameTag.REBORN]);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, golem[GameTag.REBORN]);
		}

		/// <summary>"End of each turn": the Reborn copy (no Reborn after returning) regains it at the end of the opponent's turn.</summary>
		[Fact]
		public void ActivatedGolem_RebornCopy_GainsRebornAgainAtTheEndOfTheOpponentsTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion golem = CardPlayTestHelper.Board(game.Player1, "JAIL_883");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, golem[GameTag.REBORN]);
			Minion first = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion second = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, first, golem);
			CardPlayTestHelper.Attack(game, second, golem);
			Assert.True(golem.Zone is GraveyardZone);
			Minion reborn = Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "JAIL_883"));
			Assert.Equal(1, reborn.Health);
			Assert.Equal(0, reborn[GameTag.REBORN]);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, reborn[GameTag.REBORN]);
		}

		// ---------------- REV_247 Partner in Crime ----------------

		[Fact]
		public void PartnerInCrime_BattlecrySummonsACopyAtTheEndOfYourTurn_Once()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion partner = FixtureGameBuilder.PlayMinion(game, "REV_247");
			Assert.Single(game.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(game);
			Minion copy = Assert.Single(game.Player1.BoardZone, m => !ReferenceEquals(m, partner));
			Assert.Equal("REV_247", copy.Card.Id);
			Assert.Equal(2, copy.AttackDamage);
			Assert.Equal(5, copy.Health);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, game.Player1.BoardZone.Count);
		}

		// ---------------- RLK_926 Bloodied Knight ----------------

		[Fact]
		public void BloodiedKnight_EndOfYourTurn_DealsTwoToYourHeroOnly()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "RLK_926");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(28, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(28, game.Player1.Hero.Health);
		}

		// ---------------- SCH_337 Troublemaker ----------------

		[Fact]
		public void Troublemaker_EndOfTurn_SummonsTwoRuffiansThatAttackTheEnemyHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "SCH_337");
			CardPlayTestHelper.EndTurn(game);
			Minion[] ruffians = BoardAndWeaponFixture.BoardOf(game.Player1, "SCH_337t");
			Assert.Equal(2, ruffians.Length);
			Assert.All(ruffians, m =>
			{
				Assert.Equal(3, m.AttackDamage);
				Assert.Equal(3, m.Health);
			});
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		/// <summary>Each Ruffian attacks once: two hits in total, the second one goes elsewhere if the first killed the minion.</summary>
		[Fact]
		public void Troublemaker_EnemyMinionAndHero_TwoAttacksInTotalAtRandomEnemies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "SCH_337");
			Minion wisp = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, BoardAndWeaponFixture.BoardOf(game.Player1, "SCH_337t").Length);
			bool wispDead = wisp.Zone is GraveyardZone;
			Assert.Equal(wispDead ? 3 : 6, game.Player2.Hero.Damage);
		}

		// ---------------- TLC_254 Tortollan Storyteller ----------------

		/// <summary>
		/// Replay (TLC_254, turns 5 and 7): one trigger buffs every other typed friendly minion, two Pirates included;
		/// it is not "one per type". Whether untyped minions count is not established, so none is on the board.
		/// </summary>
		[Fact]
		public void TortollanStoryteller_EndOfTurn_GivesPlusOnePlusOneToFriendlyMinionsOfAType()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion storyteller = CardPlayTestHelper.Board(game.Player1, "TLC_254");
			Minion murlocA = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raider);
			Minion murlocB = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raider);
			Minion beast = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, murlocA.AttackDamage);
			Assert.Equal(2, murlocA.Health);
			Assert.Equal(3, murlocB.AttackDamage);
			Assert.Equal(2, murlocB.Health);
			Assert.Equal(3, beast.AttackDamage);
			Assert.Equal(4, beast.Health);
			Assert.Equal(1, storyteller.AttackDamage);
			Assert.Equal(2, storyteller.Health);
			Assert.Equal(2, theirs.AttackDamage);
		}

		// ---------------- TLC_623 Stonecarver ----------------

		[Fact]
		public void Stonecarver_EndOfTurn_GivesAnotherDamagedFriendlyMinionPlusTwoPlusTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "TLC_623");
			Minion hurt = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion healthy = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion enemyHurt = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			hurt.Damage = 2;
			enemyHurt.Damage = 2;
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(6, hurt.AttackDamage);
			Assert.Equal(5, hurt.Health);
			Assert.Equal(2, healthy.AttackDamage);
			Assert.Equal(3, healthy.Health);
			Assert.Equal(4, enemyHurt.AttackDamage);
		}

		[Fact]
		public void Stonecarver_OnlyItselfIsDamaged_BuffsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion carver = CardPlayTestHelper.Board(game.Player1, "TLC_623");
			carver.Damage = 1;
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, carver.AttackDamage);
			Assert.Equal(3, carver.Health);
		}

		// ---------------- TOY_824 Darkthorn Quilter ----------------

		[Fact]
		public void DarkthornQuilter_EndOfTurn_DealsItsAttackToTheEnemyHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Board(game.Player1, "TOY_824");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void DarkthornQuilter_EnemyMinionAndHero_SplitsTwoDamageAmongThem()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Board(game.Player1, "TOY_824");
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, game.Player2.Hero.Damage + theirs.Damage);
			Assert.Equal(0, mine.Damage);
			Assert.Equal(0, game.Player1.Hero.Damage);
		}

		// ---------------- WORK_011 Hydration Totem ----------------

		[Fact]
		public void HydrationTotem_EndOfTurn_GivesAdjacentMinionsPlusOnePlusOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion left = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion totem = CardPlayTestHelper.Board(game.Player1, "WORK_011");
			Minion right = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion far = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(5, left.AttackDamage);
			Assert.Equal(6, left.Health);
			Assert.Equal(3, right.AttackDamage);
			Assert.Equal(4, right.Health);
			Assert.Equal(3, far.AttackDamage);
			Assert.Equal(2, far.Health);
			Assert.Equal(0, totem.AttackDamage);
			Assert.Equal(3, totem.Health);
		}

		[Fact]
		public void HydrationTotem_AtTheEdgeOfTheBoard_BuffsItsOnlyNeighbour()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(game.Player1, "WORK_011");
			Minion neighbour = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion far = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(5, neighbour.AttackDamage);
			Assert.Equal(2, far.AttackDamage);
		}

		// ---------------- AV_119 To the Front! ----------------

		[Fact]
		public void ToTheFront_MinionsInHandCostTwoLess_ButNotBelowOne_AndSpellsDoNot()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			IPlayable raider = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Raider);
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.PlayFromHand(game, "AV_119");
			Assert.Equal(2, yeti.Cost);
			Assert.Equal(1, raider.Cost);
			Assert.Equal(2, bolt.Cost);
			Assert.Equal(8, game.Player1.RemainingMana);
			CardPlayTestHelper.Play(game, yeti);
			Assert.Equal(6, game.Player1.RemainingMana);
		}

		[Fact]
		public void ToTheFront_DiscountEndsWithTheTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "AV_119");
			Assert.Equal(2, yeti.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, yeti.Cost);
		}

		// ---------------- BT_002 Incanter's Flow ----------------

		[Fact]
		public void IncantersFlow_ReducesTheCostOfSpellsInYourDeckByOne()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			var deck = CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(game, "BT_002");
			Assert.Equal(4, deck[0].Cost);
			Assert.Equal(1, deck[1].Cost);
			Assert.Equal(3, deck[2].Cost);
		}

		[Fact]
		public void IncantersFlow_TheReducedSpellKeepsItsCostWhenDrawn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(game, "BT_002");
			CardPlayTestHelper.PassRound(game);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Fireball, drawn.Card.Id);
			Assert.Equal(3, drawn.Cost);
		}

		// ---------------- CATA_566 Tol'vir Carver ----------------

		/// <summary>
		/// Replay (CATA_566): the hand card is picked at play time (the PLAY block carries it as Target).
		/// The helper takes a target option when Options() offers one and a Choice otherwise.
		/// </summary>
		private static void PlayCarver(Game game, IPlayable carver, IPlayable chosen)
		{
			var options = game.CurrentPlayer.Options().Where(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, carver)).ToList();
			PlayerTask targeted = options.FirstOrDefault(o => ReferenceEquals(o.Target, chosen));
			if (targeted != null)
			{
				Assert.True(game.Process(targeted));
				return;
			}
			Assert.True(options.Count > 0, "no PLAY_CARD option for Tol'vir Carver");
			Assert.True(game.Process(options[0]));
			Assert.NotNull(game.CurrentPlayer.Choice);
			int at = Array.FindIndex(game.CurrentPlayer.Choice.Choices.ToArray(), id => id == chosen.Id);
			Assert.True(at >= 0, "the chosen hand card is not offered");
			CardPlayTestHelper.Pick(game, at);
		}

		[Fact]
		public void TolvirCarver_ChosenCardCostsOneLessAtTheStartOfEachOfYourTurns()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			IPlayable carver = CardPlayTestHelper.Hand(game, "CATA_566");
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			IPlayable other = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Senjin);
			PlayCarver(game, carver, yeti);
			Assert.Equal(4, yeti.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, yeti.Cost);
			Assert.Equal(4, other.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, yeti.Cost);
			Assert.Equal(4, other.Cost);
		}

		[Fact]
		public void TolvirCarver_NoReductionAtTheStartOfTheOpponentsTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			IPlayable carver = CardPlayTestHelper.Hand(game, "CATA_566");
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			PlayCarver(game, carver, yeti);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, yeti.Cost);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, yeti.Cost);
		}

		// ---------------- RLK_216 Rotten Rodent ----------------

		[Fact]
		public void RottenRodent_ReducesTheCostOfDeathrattleCardsInYourDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			var deck = CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, LootHoarder, LootHoarder, BoardAndWeaponFixture.Frostbolt);
			FixtureGameBuilder.PlayMinion(game, "RLK_216");
			Assert.Equal(4, deck[0].Cost);
			Assert.Equal(1, deck[1].Cost);
			Assert.Equal(1, deck[2].Cost);
			Assert.Equal(2, deck[3].Cost);
		}

		// ---------------- WORK_015 Spirit Peddler ----------------

		[Fact]
		public void SpiritPeddler_Deathrattle_ReducesAMinionInHandBySix_NotSpells()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion peddler = CardPlayTestHelper.Board(game.Player1, "WORK_015");
			Assert.True(peddler.IsRush);
			IPlayable hound = CardPlayTestHelper.Hand(game, CoreHound);
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			FixtureGameBuilder.Kill(game, peddler);
			Assert.Equal(1, hound.Cost);
			Assert.Equal(2, bolt.Cost);
		}

		[Fact]
		public void SpiritPeddler_TwoMinionsInHand_ExactlyOneIsReduced()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion peddler = CardPlayTestHelper.Board(game.Player1, "WORK_015");
			IPlayable a = CardPlayTestHelper.Hand(game, CoreHound);
			IPlayable b = CardPlayTestHelper.Hand(game, CoreHound);
			FixtureGameBuilder.Kill(game, peddler);
			Assert.Equal(new[] { 1, 7 }, new[] { a.Cost, b.Cost }.OrderBy(c => c));
		}

		// ---------------- VAC_412 Catch of the Day ----------------

		[Fact]
		public void CatchOfTheDay_SummonsATwoOneWormOnTheOpponentsBoard()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion catchOfTheDay = FixtureGameBuilder.PlayMinion(game, "VAC_412");
			Assert.True(catchOfTheDay.IsRush);
			Assert.Equal(3, catchOfTheDay.AttackDamage);
			Assert.Equal(3, catchOfTheDay.Health);
			Minion worm = Assert.Single(game.Player2.BoardZone);
			Assert.Equal("VAC_412t", worm.Card.Id);
			Assert.Equal(2, worm.AttackDamage);
			Assert.Equal(1, worm.Health);
			Assert.True(worm.Card.IsRace(Race.BEAST));
			Assert.Single(game.Player1.BoardZone);
		}

		[Fact]
		public void CatchOfTheDay_OpponentBoardFull_SummonsNoWorm()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			for (int i = 0; i < 7; i++)
				CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			FixtureGameBuilder.PlayMinion(game, "VAC_412");
			Assert.Equal(7, game.Player2.BoardZone.Count);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player2, "VAC_412t"));
		}

		// ---------------- VAC_445 Ghouls' Night ----------------

		[Fact]
		public void GhoulsNight_SummonsFiveGhoulsThatEachAttackTheEnemyHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(game, "VAC_445");
			Minion[] ghouls = BoardAndWeaponFixture.BoardOf(game.Player1, "VAC_445t");
			Assert.Equal(5, ghouls.Length);
			Assert.All(ghouls, m =>
			{
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
			});
			Assert.Equal(25, game.Player2.Hero.Health);
		}

		/// <summary>One attack per Ghoul: five hits split over hero and minion, every Ghoul that hit the Yeti died to its counterattack.</summary>
		[Fact]
		public void GhoulsNight_EnemyMinionAndHero_EachGhoulAttacksExactlyOnce()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "VAC_445");
			int survivors = BoardAndWeaponFixture.BoardOf(game.Player1, "VAC_445t").Length;
			Assert.Equal(survivors, game.Player2.Hero.Damage);
			Assert.Equal(5, game.Player2.Hero.Damage + yeti.Damage);
		}

		// ---------------- VAC_509 Tsunami ----------------

		[Fact]
		public void Tsunami_SummonsThreeWaterElementalsThatAttackAndFreezeTheEnemyHero()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "VAC_509");
			Minion[] elementals = BoardAndWeaponFixture.BoardOf(game.Player1, "VAC_509t");
			Assert.Equal(3, elementals.Length);
			Assert.All(elementals, m =>
			{
				Assert.Equal(3, m.AttackDamage);
				Assert.Equal(6, m.Health);
				Assert.True(m.Card.IsRace(Race.ELEMENTAL));
			});
			Assert.Equal(21, game.Player2.Hero.Health);
			Assert.True(game.Player2.Hero.IsFrozen);
		}

		[Fact]
		public void Tsunami_DamagedEnemyMinionIsFrozen_AndNothingOnMyOwnSideIsHit()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "VAC_509");
			Assert.Equal(3, BoardAndWeaponFixture.BoardOf(game.Player1, "VAC_509t").Length);
			Assert.True(yeti.Zone is GraveyardZone || yeti.Damage == 0 || yeti.IsFrozen);
			Assert.Equal(0, game.Player1.Hero.Damage);
		}

		// ---------------- WW_906 Rowdy Partner ----------------

		[Fact]
		public void RowdyPartner_HoldingAnotherFourCostMinion_DealsFourDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "WW_906", theirs);
			Assert.Equal(1, theirs.Health);
		}

		[Fact]
		public void RowdyPartner_AFourCostSpellInHandCounts()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(game, "WW_906", game.Player2.Hero);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		[Fact]
		public void RowdyPartner_NoOtherFourCostCardInHand_DealsNoDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			IPlayable partner = CardPlayTestHelper.Hand(game, "WW_906");
			Assert.True(game.Process(AnyPlayOption(game, partner)));
			Assert.Equal(5, theirs.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		// ---------------- EDR_261 Amphibian's Spirit ----------------

		[Fact]
		public void AmphibiansSpirit_GivesPlusTwoPlusTwo_AndTheDeathrattleKeepsPassingToAFriendlyMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion a = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "EDR_261", a);
			Assert.Equal(6, a.AttackDamage);
			Assert.Equal(7, a.Health);
			FixtureGameBuilder.Kill(game, a);
			Assert.Equal(4, b.AttackDamage);
			Assert.Equal(5, b.Health);
			Minion c = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raider);
			FixtureGameBuilder.Kill(game, b);
			Assert.Equal(4, c.AttackDamage);
			Assert.Equal(3, c.Health);
			Minion d = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);
			FixtureGameBuilder.Kill(game, c);
			Assert.Equal(3, d.AttackDamage);
			Assert.Equal(3, d.Health);
			Assert.Equal(4, theirs.AttackDamage);
			Assert.Equal(5, theirs.Health);
		}

		[Fact]
		public void AmphibiansSpirit_OnAnEnemyMinion_ItsDeathrattleBuffsTheEnemysMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raider);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion other = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "EDR_261", target);
			Assert.Equal(6, target.AttackDamage);
			FixtureGameBuilder.Kill(game, target);
			Assert.Equal(4, other.AttackDamage);
			Assert.Equal(5, other.Health);
			Assert.Equal(2, mine.AttackDamage);
			Assert.Equal(1, mine.Health);
		}

		// ---------------- REV_842 Promotion ----------------

		[Fact]
		public void Promotion_GivesASilverHandRecruitPlusThreePlusThreeAndTaunt()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion recruit = CardPlayTestHelper.Board(game.Player1, SilverHandRecruit);
			Assert.False(recruit.HasTaunt);
			CardPlayTestHelper.PlayFromHand(game, "REV_842", recruit);
			Assert.Equal(4, recruit.AttackDamage);
			Assert.Equal(4, recruit.Health);
			Assert.True(recruit.HasTaunt);
		}

		[Fact]
		public void Promotion_OnlyASilverHandRecruitIsATarget()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			IPlayable promotion = CardPlayTestHelper.Hand(game, "REV_842");
			Assert.Null(CardPlayTestHelper.PlayOption(game, promotion, yeti));
			Minion recruit = CardPlayTestHelper.Board(game.Player1, SilverHandRecruit);
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, promotion, recruit));
			Assert.Null(CardPlayTestHelper.PlayOption(game, promotion, yeti));
		}
	}
}
