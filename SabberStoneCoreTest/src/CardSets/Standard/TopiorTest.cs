// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Straightforward effects from the second half of the simple replay queue.
	/// Every test drives Options() -> Game.Process() through CardPlayTestHelper.
	/// </summary>
	public class TopiorTest
	{
		private const string Yeti = "CS2_182";

		private static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST)
		{
			return FixtureGameBuilder.NewGame(p1, p2);
		}

		[Fact]
		public void Topior_AfterNatureSpellSummonsRushWhelp()
		{
			Game game = NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 20;
			Minion topior = (Minion)CardPlayTestHelper.PlayFromHand(game, "REV_314");
			FixtureGameBuilder.Kill(game, topior);
			CardPlayTestHelper.PlayFromHand(game, "SCH_514");
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "REV_314"));
			CardPlayTestHelper.PlayFromHand(game, "CS2_005");

			Minion whelp = game.Player1.BoardZone.Single(m => m.Card.Id == "REV_314t");
			Assert.Equal(3, whelp.AttackDamage);
			Assert.Equal(3, whelp.Health);
			Assert.True(whelp.IsRush);
		}

		[Fact]
		public void SplittingSpacerock_DeathrattleSummonsTwoFourFourBoulders()
		{
			Game game = NewGame();
			Minion source = CardPlayTestHelper.Board(game.Player1, "GDB_331");
			FixtureGameBuilder.Kill(game, source);

			Minion[] boulders = game.Player1.BoardZone.Where(m => m.Card.Id == "GDB_331t1").ToArray();
			Assert.Equal(2, boulders.Length);
			Assert.All(boulders, boulder =>
			{
				Assert.Equal(4, boulder.AttackDamage);
				Assert.Equal(4, boulder.Health);
			});
		}

		[Fact]
		public void SpacerockCollector_DiscountsTheNextComboCard()
		{
			Game game = NewGame(CardClass.ROGUE);
			IPlayable combo = CardPlayTestHelper.Hand(game, "EX1_134");
			int originalCost = combo.Cost;
			CardPlayTestHelper.PlayFromHand(game, "GDB_875");

			Assert.Equal(originalCost - 1, combo.Cost);
		}

		[Fact]
		public void GibberingReject_AfterHeroAttackSummonsAnotherReject()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player1, "MIS_911");
			CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "MIS_911"));
		}

		[Fact]
		public void NorthshireFarmer_ShufflesThreeThreeThreeCopiesOfTheChosenBeast()
		{
			Game game = NewGame();
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion beast = CardPlayTestHelper.Board(game.Player1, "CS2_172");
			CardPlayTestHelper.PlayFromHand(game, "SW_064", beast);

			IPlayable[] copies = game.Player1.DeckZone.Where(p => p.Card.Id == "CS2_172").ToArray();
			Assert.Equal(3, copies.Length);
			Assert.All(copies, copy =>
			{
				Assert.Equal(3, ((Minion)copy).AttackDamage);
				Assert.Equal(3, ((Minion)copy).Health);
			});
		}

		[Fact]
		public void OrbitalSatellite_DiscoversDraeneiMinions()
		{
			Game game = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "GDB_462");

			Assert.NotNull(game.Player1.Choice);
			Assert.NotEmpty(CardPlayTestHelper.ChoiceCards(game));
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.True(card.IsRace(Race.DRAENEI));
			});
		}

		[Fact]
		public void TheEightHandsFromBeyond_LeavesEightHighestCostCardsInEachDeck()
		{
			Game game = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.ClearDeck(game.Player2);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182",
				"CS2_182", "CS2_182", "CS2_182", "EX1_279", "EX1_279");
			CardPlayTestHelper.Deck(game.Player2, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182",
				"CS2_182", "CS2_182", "CS2_182", "EX1_279", "EX1_279");
			CardPlayTestHelper.PlayFromHand(game, "GDB_477");

			Assert.Equal(8, game.Player1.DeckZone.Count);
			Assert.Equal(8, game.Player2.DeckZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "EX1_279"));
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player2.DeckZone, "EX1_279"));
			Assert.Equal(6, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_182"));
			Assert.Equal(6, CardPlayTestHelper.Count(game.Player2.DeckZone, "CS2_182"));
		}

		[Fact]
		public void RavenousFlock_SummonsThreeHatchlingsAtTheStartOfTheNextTurn()
		{
			Game game = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "TLC_232");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			Minion[] hatchlings = game.Player1.BoardZone.Where(m => m.Card.Id == "TLC_237t").ToArray();
			Assert.Equal(3, hatchlings.Length);
			Assert.All(hatchlings, hatchling =>
			{
				Assert.Equal(2, hatchling.AttackDamage);
				Assert.Equal(1, hatchling.Health);
			});
		}

		[Fact]
		public void PunchCard_GivesHeroThreeAttackAndDamagesAdjacentMinionsThisTurn()
		{
			Game game = NewGame(CardClass.WARRIOR);
			Minion left = CardPlayTestHelper.Board(game.Player2, Yeti);
			Minion centre = CardPlayTestHelper.Board(game.Player2, Yeti);
			Minion right = CardPlayTestHelper.Board(game.Player2, Yeti);
			left.BaseHealth = 30;
			centre.BaseHealth = 30;
			right.BaseHealth = 30;
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			int weaponAttack = game.Player1.Hero.AttackDamage;

			CardPlayTestHelper.PlayFromHand(game, "WORK_022");
			Assert.Equal(weaponAttack + 3, game.Player1.Hero.AttackDamage);
			int attack = game.Player1.Hero.AttackDamage;
			CardPlayTestHelper.Attack(game, game.Player1.Hero, centre);

			Assert.Equal(attack, left.Damage);
			Assert.Equal(attack, centre.Damage);
			Assert.Equal(attack, right.Damage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
			Assert.DoesNotContain(game.Player1.AppliedEnchantments ?? new List<Enchantment>(),
				enchantment => enchantment.Card.Id == "WORK_022e");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(weaponAttack, game.Player1.Hero.AttackDamage);

			Game lethalGame = NewGame(CardClass.WARRIOR);
			Minion lethalLeft = CardPlayTestHelper.Board(lethalGame.Player2, Yeti);
			Minion lethalCentre = CardPlayTestHelper.Board(lethalGame.Player2, Yeti);
			Minion lethalRight = CardPlayTestHelper.Board(lethalGame.Player2, Yeti);
			lethalLeft.BaseHealth = 30;
			lethalCentre.BaseHealth = 6;
			lethalRight.BaseHealth = 30;
			CardPlayTestHelper.PlayFromHand(lethalGame, "CS2_106");
			CardPlayTestHelper.PlayFromHand(lethalGame, "WORK_022");
			int lethalAttack = lethalGame.Player1.Hero.AttackDamage;
			CardPlayTestHelper.Attack(lethalGame, lethalGame.Player1.Hero, lethalCentre);

			Assert.Equal(Zone.GRAVEYARD, lethalCentre.Zone.Type);
			Assert.Equal(lethalAttack, lethalLeft.Damage);
			Assert.Equal(lethalAttack, lethalRight.Damage);
		}

		[Fact]
		public void StoryOfLakkari_DiscardsAndFillsBoardForThreeTurnsThenReleasesObjective()
		{
			Game game = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Hand(game, Yeti);
			CardPlayTestHelper.Hand(game, Yeti);
			CardPlayTestHelper.Hand(game, Yeti);
			Spell story = (Spell)CardPlayTestHelper.PlayFromHand(game, "TLC_466");
			Enchantment counter = Assert.Single(game.Player1.AppliedEnchantments,
				enchantment => enchantment.Card.Id == "TLC_466");

			Assert.Equal(Zone.SECRET, story.Zone.Type);
			Assert.Equal((0, 3), (story[GameTag.QUEST_PROGRESS], story[GameTag.QUEST_PROGRESS_TOTAL]));
			Assert.Equal(3, counter[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			CardPlayTestHelper.ClearDeck(game.Player1);

			CardPlayTestHelper.PassRound(game);
			Assert.Equal((1, 3), (story[GameTag.QUEST_PROGRESS], story[GameTag.QUEST_PROGRESS_TOTAL]));
			Assert.Equal(2, counter[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			Assert.Equal(7, CardPlayTestHelper.Count(game.Player1.BoardZone, "UNG_829t3"));
			Assert.Equal(2, game.Player1.HandZone.Count);

			CardPlayTestHelper.PassRound(game);
			Assert.Equal((2, 3), (story[GameTag.QUEST_PROGRESS], story[GameTag.QUEST_PROGRESS_TOTAL]));
			Assert.Equal(1, counter[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			Assert.Equal(1, game.Player1.HandZone.Count);

			CardPlayTestHelper.PassRound(game);
			Assert.Equal(Zone.GRAVEYARD, story.Zone.Type);
			Assert.Equal(3, story[GameTag.QUEST_PROGRESS]);
			Assert.Empty(game.Player1.SecretZone);
			Assert.DoesNotContain(game.Player1.AppliedEnchantments ?? new List<Enchantment>(),
				enchantment => ReferenceEquals(enchantment, counter));
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void UnderbrushTrackerScope_RequiresShuffleBatchHistory()
		{
			new ShuffleTest().GangUp_ThreeCopiesCountAsOneActionAndPayDiscountedCost();
		}

		[Fact]
		public void WiltedShadow_AttacksAnEnemyWhenItIsHealed()
		{
			Game game = NewGame(CardClass.PRIEST);
			Minion shadow = CardPlayTestHelper.Board(game.Player1, "TLC_821");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Yeti);
			enemy.BaseHealth = 20;
			enemy.Damage = 2;
			CardPlayTestHelper.PlayFromHand(game, "VAN_CS2_089", enemy);

			Assert.Equal(1, shadow.NumAttacksThisTurn);
			Assert.Equal(6, enemy.Damage);
		}

		[Fact]
		public void WiltedShadow_DoesNotAttackWhenTheEnemyHealsItsOwnMinion()
		{
			Game game = NewGame(CardClass.PRIEST, CardClass.PALADIN);
			Minion shadow = CardPlayTestHelper.Board(game.Player1, "TLC_821");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Yeti);
			enemy.Damage = 2;
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "VAN_CS2_089", enemy);

			Assert.Equal(0, shadow.NumAttacksThisTurn);
			Assert.Equal(0, enemy.Damage);
		}

		[Fact]
		public void Kologarn_PutsAttackedMinionInHandAndReturnsItOnDeath()
		{
			Game game = NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Yeti);
			Minion kologarn = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_330");
			CardPlayTestHelper.Attack(game, kologarn, enemy);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, Yeti));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player2.BoardZone, Yeti));
			FixtureGameBuilder.Kill(game, kologarn);

			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, Yeti));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.HandZone, Yeti));
		}

		[Fact]
		public void NiriOfTheCrater_DoublesStatsOfAOneCostMinion()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, "TLC_836");
			IPlayable oneCost = CardPlayTestHelper.Hand(game, "CS1_042");
			int originalAttack = ((Minion)oneCost).AttackDamage;
			int originalHealth = ((Minion)oneCost).Health;
			CardPlayTestHelper.Play(game, oneCost);

			Minion played = game.Player1.BoardZone.Single(m => m.Id == oneCost.Id);
			Assert.Equal(originalAttack * 2, played.AttackDamage);
			Assert.Equal(originalHealth * 2, played.Health);
		}

		[Fact]
		public void CraftersAura_AtEndOfTurnSummonsASixCostMinion()
		{
			Game game = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "TOY_808");
			CardPlayTestHelper.EndTurn(game);

			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(6, summoned.Card.Cost);
		}

		[Fact]
		public void Sif_GainsSpellDamageForEachDistinctSpellSchool()
		{
			Game game = NewGame(CardClass.MAGE);
			Minion sif = CardPlayTestHelper.Board(game.Player1, "TTN_071");
			int originalSpellDamage = sif.SpellPower;
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);

			Assert.Equal(originalSpellDamage + 2, sif.SpellPower);
		}

		[Fact]
		public void InventOMatic_GivesAMagnetizedMinionAnAdditionalOneOne()
		{
			Game game = NewGame();
			Minion host = CardPlayTestHelper.Board(game.Player1, "EX1_556");
			int hostAttack = host.AttackDamage;
			int hostHealth = host.Health;
			CardPlayTestHelper.Board(game.Player1, "TTN_732");
			IPlayable magnetic = CardPlayTestHelper.Hand(game, "TTN_077");
			PlayerTask playMagnetic = game.CurrentPlayer.Options().FirstOrDefault(option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				ReferenceEquals(option.Source, magnetic) && option is PlayCardTask play && play.ZonePosition == host.ZonePosition);
			Assert.NotNull(playMagnetic);
			Assert.True(game.Process(playMagnetic));

			Assert.Equal(hostAttack + magnetic.Card.ATK + 1, host.AttackDamage);
			Assert.Equal(hostHealth + magnetic.Card.Health + 1, host.Health);
		}

		[Fact]
		public void GraceOfTheHighfather_DiscoversTheOverhealCost()
		{
			Game game = NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 2;
			CardPlayTestHelper.PlayFromHand(game, "TTN_745");

			Assert.Equal(game.Player1.Hero.BaseHealth, game.Player1.Hero.Health);
			Assert.NotNull(game.Player1.Choice);
			Assert.NotEmpty(CardPlayTestHelper.ChoiceCards(game));
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.Equal(6, card.Cost));
		}

		[Fact]
		public void ResortValet_DiscoversOnlyCardsFromTheNewestExpansion()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "VAC_432");

			Assert.NotNull(game.Player1.Choice);
			Assert.NotEmpty(CardPlayTestHelper.ChoiceCards(game));
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.Equal(CardSet.BE, card.Set));
		}

		[Fact]
		public void RestInPeace_SummonsEachPlayersHighestCostDeadMinion()
		{
			Game game = NewGame(CardClass.PRIEST);
			Minion p1Highest = CardPlayTestHelper.Board(game.Player1, Yeti);
			Minion p2Highest = CardPlayTestHelper.Board(game.Player2, "RLK_830");
			FixtureGameBuilder.Kill(game, p1Highest);
			FixtureGameBuilder.Kill(game, p2Highest);
			CardPlayTestHelper.PlayFromHand(game, "VAC_457");

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, Yeti));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.BoardZone, "RLK_830"));
		}

		[Fact]
		public void FleshBehemoth_DeathrattleDrawsAndSummonsUndead()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, Yeti, "RLK_029");
			Minion source = CardPlayTestHelper.Board(game.Player1, "RLK_830");
			FixtureGameBuilder.Kill(game, source);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "RLK_029"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "RLK_029"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, Yeti));
		}

		[Fact]
		public void OrigamiDragon_BattlecrySwapsStats()
		{
			Game game = NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player1, Yeti);
			target.AttackDamage = 7;
			target.BaseHealth = 8;
			target.Damage = 2;
			int targetAttack = target.AttackDamage;
			int targetHealth = target.Health;
			Minion dragon = (Minion)CardPlayTestHelper.PlayFromHand(game, "TOY_896", target);

			Assert.Equal(targetAttack, dragon.AttackDamage);
			Assert.Equal(targetHealth, dragon.Health);
			Assert.Equal(1, target.AttackDamage);
			Assert.Equal(1, target.Health);
			Assert.True(dragon.HasDivineShield);
			Assert.True(dragon.HasLifeSteal);
		}

		[Fact]
		public void CutlassCourier_AfterHeroAttackDrawsPirate()
		{
			Game game = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, Yeti, "CS2_146");
			CardPlayTestHelper.Board(game.Player1, "TSC_085");
			CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_146"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, Yeti));
		}

		[Fact]
		public void DreadDeserter_GainsChargeWhenCreatedOutsideStartingDeck()
		{
			Game game = NewGame();
			Minion deserter = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_447");

			Assert.True(deserter.HasCharge);
		}

		[Fact]
		public void DreadDeserter_DoesNotGainChargeWhenItStartedInDeck()
		{
			Game game = NewGame();
			Minion deserter = (Minion)CardPlayTestHelper.Hand(game, "VAC_447");
			game.Player1.StartingDeckIds.Clear();
			game.Player1.StartingDeckIds.Add(deserter.Id);
			CardPlayTestHelper.Play(game, deserter);

			Assert.False(deserter.HasCharge);
		}

		[Fact]
		public void FutureEmissary_BuffsDragonsInHand()
		{
			Game game = NewGame();
			IPlayable dragon = CardPlayTestHelper.Hand(game, "NEW1_030");
			IPlayable nonDragon = CardPlayTestHelper.Hand(game, Yeti);
			int dragonCost = dragon.Cost;
			int dragonAttack = ((Minion)dragon).AttackDamage;
			int dragonHealth = ((Minion)dragon).Health;
			int nonDragonCost = nonDragon.Cost;
			int nonDragonAttack = ((Minion)nonDragon).AttackDamage;
			int nonDragonHealth = ((Minion)nonDragon).Health;
			CardPlayTestHelper.PlayFromHand(game, "WON_140");

			Assert.Equal(dragonCost - 1, dragon.Cost);
			Assert.Equal(dragonAttack + 1, ((Minion)dragon).AttackDamage);
			Assert.Equal(dragonHealth + 1, ((Minion)dragon).Health);
			Assert.Equal(nonDragonCost, nonDragon.Cost);
			Assert.Equal(nonDragonAttack, ((Minion)nonDragon).AttackDamage);
			Assert.Equal(nonDragonHealth, ((Minion)nonDragon).Health);
		}

		[Fact]
		public void CattleRustler_DrawsBeastAtThreeLessCost()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_172");
			CardPlayTestHelper.PlayFromHand(game, "WW_351");

			IPlayable beast = game.Player1.HandZone.Single(p => p.Card.Id == "CS2_172");
			Assert.Equal(0, beast.Cost);
		}

		[Fact]
		public void TwilightTorrent_HealsFriendlyOrDamagesEnemy()
		{
			Game game = NewGame();
			Minion friendly = CardPlayTestHelper.Board(game.Player1, Yeti);
			friendly.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "YOG_508", friendly);
			Assert.Equal(4, friendly.Damage);

			Minion enemy = CardPlayTestHelper.Board(game.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(game, "YOG_508", enemy);
			Assert.Equal(3, enemy.Damage);
		}

		[Fact]
		public void SatyrOverseer_AfterHeroAttackSummonsSatyr()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player1, "BT_352");
			CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Minion satyr = game.Player1.BoardZone.Single(m => m.Card.Id == "BT_352t");
			Assert.Equal(2, satyr.AttackDamage);
			Assert.Equal(2, satyr.Health);
		}

		[Fact]
		public void FuriousFelfin_GainsAttackAndRushAfterHeroAttacked()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Minion felfin = (Minion)CardPlayTestHelper.PlayFromHand(game, "BT_496");

			Assert.Equal(4, felfin.AttackDamage);
			Assert.True(felfin.IsRush);
		}

		[Fact]
		public void FuriousFelfin_DoesNotGainBonusBeforeHeroAttacks()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			Minion felfin = (Minion)CardPlayTestHelper.PlayFromHand(game, "BT_496");

			Assert.Equal(3, felfin.AttackDamage);
			Assert.False(felfin.IsRush);
		}

		[Fact]
		public void WrathspikeBrute_AfterBeingAttackedDamagesAllEnemies()
		{
			Game game = NewGame();
			Minion brute = CardPlayTestHelper.Board(game.Player1, "BT_510");
			Minion attacker = CardPlayTestHelper.Board(game.Player2, Yeti);
			Minion otherEnemy = CardPlayTestHelper.Board(game.Player2, Yeti);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, attacker, brute);

			Assert.Equal(1, game.Player2.Hero.Damage);
			Assert.Equal(1, otherEnemy.Damage);
		}

		[Fact]
		public void EbonscaleScout_BattlecryDealsItsAttack()
		{
			Game game = NewGame(CardClass.HUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_552", enemy);

			Assert.Equal(4, enemy.Damage);
		}

		[Fact]
		public void EbonscaleScout_TransformsInHandAfterDragonIsPlayed()
		{
			Game game = NewGame(CardClass.HUNTER);
			IPlayable scout = CardPlayTestHelper.Hand(game, "CATA_552");
			CardPlayTestHelper.PlayFromHand(game, "EX1_284");

			Assert.Equal("CATA_552t", scout.Card.Id);
			Assert.Equal(8, ((Minion)scout).AttackDamage);
			Assert.Equal(8, ((Minion)scout).Health);
		}
	}
}


