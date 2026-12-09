// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class OtherTest
	{
		[Fact]
		public void DynamicHandStatsAreLockedBeforeSummon()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 8;
			Card card = Cards.FromId("CS2_182").Clone();
			card.Power = new SabberStoneCore.Enchants.Power();
			typeof(SabberStoneCore.Enchants.Power).GetProperty("HandStatBase", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
				.SetValue(card.Power, new System.Func<IPlayable, int>(p => p.Controller.RemainingMana));
			Minion minion = (Minion)Entity.FromCard(game.Player1, card);
			game.Player1.HandZone.Add(minion);
			Assert.Equal(8, minion.AttackDamage);
			Assert.Equal(8, minion.Health);
			CardPlayTestHelper.Play(game, minion);
			Assert.Equal(4, minion.AttackDamage);
			Assert.Equal(4, minion.Health);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, minion.AttackDamage);
			Assert.Equal(4, minion.Health);
		}
		[Fact]
		public void ManaSpentTriggerObservesCardsAndHeroPower()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 3;
			new Trigger(TriggerType.MANA_SPENT)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				FastExecution = true,
				SingleTask = new CustomTask((g, c, s, t, st) => s[GameTag.TAG_SCRIPT_DATA_NUM_1]++)
			}.Activate(game.Player1.Hero);
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "EX1_277");
			Assert.Equal(2, game.Player1.Hero[GameTag.TAG_SCRIPT_DATA_NUM_1]);
		}

		[Fact]
		public void SpellCastResolvedTriggerObservesPlayedAndAutomaticallyCastSpells()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			new Trigger(TriggerType.SPELL_CAST_RESOLVED)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				FastExecution = true,
				SingleTask = new CustomTask((g, c, s, t, st) => s[GameTag.TAG_SCRIPT_DATA_NUM_1]++)
			}.Activate(game.Player1.Hero);
			CardPlayTestHelper.Board(game.Player1, "LOOT_414");
			CardPlayTestHelper.Deck(game.Player1, "CS2_008");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, game.Player1.Hero[GameTag.TAG_SCRIPT_DATA_NUM_1]);
		}

		[Fact]
		public void END_026_DrawsWhenArchivistCastsSpellOnMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion fragment = CardPlayTestHelper.Board(game.Player1, "END_026");
			Minion archivist = CardPlayTestHelper.Board(game.Player1, "LOOT_414");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.Deck(game.Player1, "EX1_302", "CS2_182");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, fragment.Damage + archivist.Damage + enemy.Damage);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
		}
		[Fact]
		public void SCH_350_CanDiscoverDualClassReverberations()
		{
			// New registrations shift the pool, so search seeds instead of pinning one.
			bool offered = false;
			for (int seed = 251952; seed < 252952 && !offered; seed++)
			{
				Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.PRIEST, seed);
				FixtureGameBuilder.PlayMinion(game, "CS2_231");
				FixtureGameBuilder.PlayMinion(game, "SCH_350");
				Card[] choices = CardPlayTestHelper.ChoiceCards(game);
				offered = choices.Any(card => card.Id == "JAM_031");
				Assert.All(choices, card => Assert.True(Cards.IsClassCard(card, CardClass.MAGE)));
			}
			Assert.True(offered);
		}

		[Fact]
		public void FIR_907_RandomRockstarIncreasesArmorFromTheSameActivation()
		{
			bool found = false;
			for (int seed = 251952; seed < 252952 && !found; seed++)
			{
				Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST, seed);
				CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182");
				Location tree = LocationAndEnchantFixture.PlayLocation(game, "FIR_907");
				game.Player1.UsedMana = 9;
				LocationAndEnchantFixture.Activate(game, tree);
				Minion[] summoned = game.Player1.BoardZone.GetAll().Where(m => !(m is Location)).ToArray();
				if (summoned.Length != 1 || summoned[0].Card.Id != "ETC_355") continue;
				found = true;
				Assert.Equal("ETC_355", Assert.Single(summoned).Card.Id);
				Assert.Equal(3, game.Player1.Hero.Armor);
			}
			Assert.True(found, "Razorfen Rockstar was not generated in the tested seeds");
		}
		[Fact]
		public void SelfDeathTriggerRunsBeforeMinionLeavesBoard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion minion = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			new Trigger(TriggerType.DEATH)
			{
				TriggerSource = TriggerSource.SELF,
				FastExecution = true,
				SingleTask = new CustomTask((g, c, s, t, st) => s[GameTag.TAG_SCRIPT_DATA_NUM_1] = s.Zone == c.BoardZone ? 1 : 2)
			}.Activate(minion);
			FixtureGameBuilder.Kill(game, minion);
			Assert.Equal(1, minion[GameTag.TAG_SCRIPT_DATA_NUM_1]);
		}
		[Fact]
		public void TLC_225_DeathrattleSummonsSizzlingCinder()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion cinderfin = FixtureGameBuilder.PlayMinion(game, "TLC_225");

			FixtureGameBuilder.Kill(game, cinderfin);

			Minion cinder = Assert.Single(game.Player1.BoardZone.GetAll());
			Assert.Equal("TLC_249", cinder.Card.Id);
			Assert.Equal(2, cinder.AttackDamage);
			Assert.Equal(1, cinder.Health);
		}

		[Fact]
		public void WW_044_DeathrattleAddsBarrelOfSludge()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion mechanic = FixtureGameBuilder.PlayMinion(game, "WW_044");

			FixtureGameBuilder.Kill(game, mechanic);

			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "WW_044t");
		}

		[Fact]
		public void SW_040_DamagesLowestHealthEnemyTwice()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_179");

			CardPlayTestHelper.PlayFromHand(game, "SW_040");

			Assert.Equal(4, target.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void SW_040_SecondHitMovesToNextEnemyAfterLethalDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion next = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "SW_040");
			Assert.Equal(2, next.Damage);
		}

		[Fact]
		public void BE_861_DeathrattleHealsItsHero()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			game.Player1.Hero.Damage = 10;
			Minion golem = FixtureGameBuilder.PlayMinion(game, "BE_861");
			FixtureGameBuilder.Kill(game, golem);
			Assert.Equal(7, game.Player1.Hero.Damage);
		}

		[Fact]
		public void CATA_586_SummonsAnotherBlazeAfterSurvivingDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion blaze = FixtureGameBuilder.PlayMinion(game, "CATA_586");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", blaze);
			Assert.Equal(1, blaze.Damage);
			Assert.Equal(2, game.Player1.BoardZone.GetAll().Count(m => m.Card.Id == "CATA_586"));
		}

		[Fact]
		public void LEG_CS3_031_HealsFriendlyHero()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "LEG_CS3_031", game.Player1.Hero);
			Assert.Equal(2, game.Player1.Hero.Damage);
		}

		[Fact]
		public void JAIL_891_KillAddsVoidSoul()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "JAIL_891", target);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "JAIL_732");
		}

		[Fact]
		public void TLC_606_KillGrantsArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "TLC_606", target);
			Assert.Equal(5, game.Player1.Hero.Armor);
		}

		[Fact]
		public void ETC_355_IncreasesArmorGainedFromHeroPower()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "ETC_355");
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(4, game.Player1.Hero.Armor);
		}

		[Fact]
		public void ETC_355_ReactsToDirectArmorGainAtEndOfTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "ETC_355");
			FixtureGameBuilder.PlayMinion(game, "EDR_940");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, game.Player1.Hero.Armor);
		}

		[Fact]
		public void ETC_355_TwoCopiesEachAddArmorWithoutRecursion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "ETC_355");
			FixtureGameBuilder.PlayMinion(game, "ETC_355");
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(6, game.Player1.Hero.Armor);
		}

		[Fact]
		public void TIME_600_CenterCardDealsFiveDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Hand(game, "CS2_231");
			IPlayable shot = CardPlayTestHelper.Hand(game, "TIME_600");
			CardPlayTestHelper.Hand(game, "CS2_231");
			CardPlayTestHelper.Play(game, shot, game.Player2.Hero);
			Assert.Equal(5, game.Player2.Hero.Damage);
		}

		[Fact]
		public void CORE_BT_351_GainsAttackWhenHeroAttacks()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion battlefiend = FixtureGameBuilder.PlayMinion(game, "CORE_BT_351");
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(2, battlefiend.AttackDamage);
		}

		[Fact]
		public void LEG_CS3_031_DamagesEnemyHero()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "LEG_CS3_031", game.Player2.Hero);
			Assert.Equal(8, game.Player2.Hero.Damage);
		}

		[Fact]
		public void JAIL_891_DoesNotAddVoidSoulWhenTargetSurvives()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "JAIL_891", target);
			Assert.Equal(3, target.Damage);
			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == "JAIL_732");
		}

		[Fact]
		public void TLC_606_DoesNotGrantArmorWhenTargetSurvives()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "TLC_606", target);
			Assert.Equal(2, target.Damage);
			Assert.Equal(0, game.Player1.Hero.Armor);
		}

		[Fact]
		public void TIME_600_EvenHandDoesNotHaveACenter()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			IPlayable shot = CardPlayTestHelper.Hand(game, "TIME_600");
			CardPlayTestHelper.Hand(game, "CS2_231");
			CardPlayTestHelper.Play(game, shot, game.Player2.Hero);
			Assert.Equal(3, game.Player2.Hero.Damage);
		}

		[Fact]
		public void TTN_811_TwoBattlecriesDoNotStackArmorAttackBonus()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "TTN_811");
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, "TTN_811");
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(2, game.Player1.Hero.Armor);
			Assert.Equal(2, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void VAC_328_RemainsFrozenAfterItsNextTurnStarts()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion elemental = FixtureGameBuilder.PlayMinion(game, "VAC_328");
			Assert.True(elemental.IsFrozen);
			Assert.True(elemental.HasTaunt);
			CardPlayTestHelper.PassRound(game);
			Assert.True(elemental.IsFrozen);
		}

		[Fact]
		public void VAC_328_SilenceRemovesPermanentFreeze()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion elemental = FixtureGameBuilder.PlayMinion(game, "VAC_328");
			CardPlayTestHelper.PlayFromHand(game, "EX1_245", elemental);
			Assert.False(elemental.IsFrozen);
			Assert.False(elemental.HasTaunt);
			CardPlayTestHelper.PassRound(game);
			Assert.False(elemental.IsFrozen);
		}

		[Fact]
		public void VAC_328_CloneKeepsFreezeAndSilenceIsIsolated()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion elemental = FixtureGameBuilder.PlayMinion(game, "VAC_328");
			Game clone = game.Clone(resetRandomSeed: false);
			Minion cloneElemental = (Minion)clone.IdEntityDic[elemental.Id];
			Assert.True(cloneElemental.IsFrozen);
			CardPlayTestHelper.PlayFromHand(clone, "EX1_245", cloneElemental);
			Assert.False(cloneElemental.IsFrozen);
			Assert.True(elemental.IsFrozen);
		}

		[Fact]
		public void TTN_841_GivesHeroAttackForThisTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "TTN_841");
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void VAC_402_FreezesEnemyHeroWhenItIsTheOnlyEnemy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion freebooter = FixtureGameBuilder.PlayMinion(game, "VAC_402");
			FixtureGameBuilder.Kill(game, freebooter);
			Assert.True(game.Player2.Hero.IsFrozen);
		}

		[Fact]
		public void VAC_402_HitsAlreadyFrozenEnemiesAndFreezesOthers()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion frozen = CardPlayTestHelper.Board(game.Player2, "EX1_586");
			Minion unfrozen = CardPlayTestHelper.Board(game.Player2, "EX1_586");
			frozen.IsFrozen = true;
			game.Player2.Hero.IsFrozen = true;
			Minion freebooter = FixtureGameBuilder.PlayMinion(game, "VAC_402");
			FixtureGameBuilder.Kill(game, freebooter);
			Assert.Equal(5, frozen.Damage);
			Assert.Equal(5, game.Player2.Hero.Damage);
			Assert.True(unfrozen.IsFrozen);
			Assert.Equal(0, unfrozen.Damage);
		}

		[Fact]
		public void CATA_130_GainsStatsWhenLastManaIsSpent()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 4;
			Minion cub = FixtureGameBuilder.PlayMinion(game, "CATA_130");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Equal(2, cub.AttackDamage);
			Assert.Equal(2, cub.Health);
		}

		[Fact]
		public void CATA_130_TriggersForHeroPowerAndAgainAfterManaRefill()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 3;
			Minion cub = FixtureGameBuilder.PlayMinion(game, "CATA_130");
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Equal(2, cub.AttackDamage);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.PlayFromHand(game, "EX1_277");
			Assert.Equal(3, cub.AttackDamage);
		}

		[Fact]
		public void CATA_130_FreeCardAtZeroManaDoesNotTrigger()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 1;
			Minion cub = FixtureGameBuilder.PlayMinion(game, "CATA_130");
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			Assert.Equal(1, cub.AttackDamage);
		}

		[Theory]
		[InlineData("EX1_002", PlayerTaskType.TRADE, 2)]
		[InlineData("TTN_430", PlayerTaskType.FORGE, 3)]
		[InlineData("JAIL_998", PlayerTaskType.PREPARE, 2)]
		public void CATA_130_TriggersOnOtherManaPayments(string id, PlayerTaskType action, int mana)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = mana;
			Minion cub = FixtureGameBuilder.PlayMinion(game, "CATA_130");
			IPlayable card = CardPlayTestHelper.Hand(game, id);
			PlayerTask task = game.Player1.Options().FirstOrDefault(o => o.PlayerTaskType == action && o.Source == card);
			Assert.NotNull(task);
			Assert.True(game.Process(task));
			Assert.Equal(0, game.Player1.RemainingMana);
			Assert.Equal(2, cub.AttackDamage);
			Assert.Equal(2, cub.Health);
		}

		[Fact]
		public void CATA_130_TriggersWhenSpellSpendsAllRemainingMana()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 4;
			Minion cub = FixtureGameBuilder.PlayMinion(game, "CATA_130");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "OG_086", enemy);
			Assert.Equal(0, game.Player1.RemainingMana);
			Assert.Equal(2, cub.AttackDamage);
		}

		[Fact]
		public void CATA_130_TriggersWhenLaunchingStarshipWithLastMana()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			C65Ship.Build(game, C65Ship.Capacitor);
			Minion cub = FixtureGameBuilder.PlayMinion(game, "CATA_130");
			C65Ship.Launch(game, usedMana: 5);
			Assert.Equal(2, cub.AttackDamage);
			Assert.Equal(0, game.Player1.RemainingMana);
		}

		[Fact]
		public void CATA_130_ManaTriggerSurvivesCloneWithoutMutatingOriginal()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 3;
			Minion cub = FixtureGameBuilder.PlayMinion(game, "CATA_130");
			Game clone = game.Clone(resetRandomSeed: false);
			Minion cloneCub = (Minion)clone.IdEntityDic[cub.Id];
			CardPlayTestHelper.UseHeroPower(clone, clone.Player2.Hero);
			Assert.Equal(2, cloneCub.AttackDamage);
			Assert.Equal(1, cub.AttackDamage);
		}

		[Fact]
		public void CATA_487_GainsAttackOnlyOnceForTwoDamageSpells()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion raincaller = FixtureGameBuilder.PlayMinion(game, "CATA_487");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(3, raincaller.AttackDamage);
		}

		[Fact]
		public void END_026_DrawsAfterSpellTargetsMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "END_026");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", target);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void END_026_DoesNotDrawForHeroButDrawsForFriendlyMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "END_026");
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", target);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void GDB_475_GivesTauntAndLifesteal()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "GDB_475", target);
			Assert.True(target.HasTaunt);
			Assert.True(target.HasLifeSteal);
			Assert.Equal(0, target[GameTag.REBORN]);
		}

		[Fact]
		public void GDB_439_NonAdjacentPlayDoesNotSetCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			IPlayable far = CardPlayTestHelper.Hand(game, "CS2_171");
			CardPlayTestHelper.Hand(game, "CS2_171");
			IPlayable halo = CardPlayTestHelper.Hand(game, "GDB_439");
			int baseCost = halo.Cost;
			CardPlayTestHelper.Play(game, far);
			Assert.Equal(baseCost, halo.Cost);
		}

		[Fact]
		public void GDB_439_AdjacentPlaySetsCostToZeroOnlyThisTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			IPlayable left = CardPlayTestHelper.Hand(game, "CS2_171");
			IPlayable halo = CardPlayTestHelper.Hand(game, "GDB_439");
			CardPlayTestHelper.Hand(game, "CS2_171");
			int baseCost = halo.Cost;
			CardPlayTestHelper.Play(game, left);
			Assert.Equal(0, halo.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(baseCost, halo.Cost);
		}

		[Fact]
		public void GDB_475_AdjacentPlayGrantsReborn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			IPlayable moon = CardPlayTestHelper.Hand(game, "GDB_475");
			IPlayable right = CardPlayTestHelper.Hand(game, "CS2_171");
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Play(game, right);
			CardPlayTestHelper.Play(game, moon, target);
			Assert.True(target.HasTaunt);
			Assert.True(target.HasLifeSteal);
			Assert.Equal(1, target[GameTag.REBORN]);
		}

		[Fact]
		public void TSC_922_BuffsAOneCostMinionSummonedAfterIt()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(game, "TSC_922");
			Minion boar = FixtureGameBuilder.PlayMinion(game, "CS2_171");
			Assert.Equal(3, boar.AttackDamage);
			Assert.Equal(2, boar.Health);
		}

		[Fact]
		public void TSC_922_UsesBaseCostWhenHandCostChanges()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(game, "TSC_922");
			IPlayable boar = CardPlayTestHelper.Hand(game, "CS2_171");
			boar.Cost = 0;
			CardPlayTestHelper.Play(game, boar);
			Assert.Equal(3, ((Minion)boar).AttackDamage);
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			yeti.Cost = 1;
			CardPlayTestHelper.Play(game, yeti);
			Assert.Equal(4, ((Minion)yeti).AttackDamage);
		}

		[Fact]
		public void MAW_013_RemovesMinionWithoutTriggeringItsDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "EX1_029");
			CardPlayTestHelper.PlayFromHand(game, "MAW_013", target);
			Assert.DoesNotContain(target, game.Player2.BoardZone.GetAll());
			Assert.DoesNotContain(target, game.Player2.GraveyardZone);
			Assert.Equal((int)Zone.REMOVEDFROMGAME, target[GameTag.ZONE]);
			Assert.Equal(0, game.Player1.Hero.Damage);
		}

		[Fact]
		public void VAC_949_IncreasesMaximumAndAddsEmptyCrystal()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "VAC_949");
			Assert.Equal(13, game.Player1[GameTag.MAXRESOURCES]);
			Assert.Equal(11, game.Player1.BaseMana);
			Assert.Equal(7, game.Player1.RemainingMana);
		}

		[Fact]
		public void VAC_949_RepeatedCastsRaiseCapAndNextTurnFillsCrystals()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			for (int i = 0; i < 3; i++)
			{
				CardPlayTestHelper.PlayFromHand(game, "VAC_949");
				Assert.Equal(13 + 3 * i, game.Player1[GameTag.MAXRESOURCES]);
				CardPlayTestHelper.PassRound(game);
				Assert.Equal(game.Player1.BaseMana, game.Player1.RemainingMana);
			}
		}

		[Fact]
		public void CATA_210_GrowsOnBoardAtStartOfOwnTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion egg = FixtureGameBuilder.PlayMinion(game, "CATA_210");
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.Kill(game, egg);
			Minion whelp = Assert.Single(game.Player1.BoardZone.GetAll());
			Assert.Equal("CATA_210t", whelp.Card.Id);
			Assert.Equal(3, whelp.AttackDamage);
			Assert.Equal(2, whelp.Health);
		}

		[Fact]
		public void CATA_210_GrowthStacksAndSilenceRemovesDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion egg = FixtureGameBuilder.PlayMinion(game, "CATA_210");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.Kill(game, egg);
			Minion whelp = Assert.Single(game.Player1.BoardZone.GetAll());
			Assert.Equal(4, whelp.AttackDamage);
			Assert.Equal(3, whelp.Health);
			Minion silenced = FixtureGameBuilder.PlayMinion(game, "CATA_210");
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", silenced);
			FixtureGameBuilder.Kill(game, silenced);
			Assert.Single(game.Player1.BoardZone.GetAll());
		}

		[Fact]
		public void MAW_020_CostFallsAfterPlayingACard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable stenographer = CardPlayTestHelper.Hand(game, "MAW_020");
			Assert.Equal(6, stenographer.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(5, stenographer.Cost);
		}

		[Fact]
		public void NX2_004_DealsFourAfterPlayingAnotherClassCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "NX2_004", target);
			Assert.Equal(4, target.Damage);
		}

		[Fact]
		public void NX2_004_NeutralCardDoesNotActivateBonus()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			FixtureGameBuilder.PlayMinion(game, "CS2_171");
			CardPlayTestHelper.PlayFromHand(game, "NX2_004", target);
			Assert.Equal(1, target.Damage);
		}

		[Fact]
		public void DEEP_025_CopiesTargetToBoardHandAndDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			int deckCount = game.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "DEEP_025", target);
			Assert.Equal(2, game.Player1.BoardZone.GetAll().Count(m => m.Card.Id == "CS2_182"));
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
			Assert.Equal(deckCount + 1, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void DEEP_025_FullBoardStillCopiesToDeckAndFreedHandSlot()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			for (int i = 0; i < 7; i++) CardPlayTestHelper.Board(game.Player1, "CS2_171");
			IPlayable spell = CardPlayTestHelper.Hand(game, "DEEP_025");
			for (int i = 0; i < 9; i++) CardPlayTestHelper.Hand(game, "CS2_171");
			int deckCount = game.Player1.DeckZone.Count;
			CardPlayTestHelper.Play(game, spell, target);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
			Assert.Equal(deckCount + 1, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void DEEP_025_CopiesEnemyMinionToOwnBoardWithDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player2, "EX1_029");
			CardPlayTestHelper.PlayFromHand(game, "DEEP_025", target);
			Minion copy = Assert.Single(game.Player1.BoardZone.GetAll());
			Assert.Equal(target.Card.Id, copy.Card.Id);
			FixtureGameBuilder.Kill(game, copy);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void ETC_076_ReturnsMinionAndSummonsDancerWithItsStats()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "ETC_076", target);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
			Minion dancer = Assert.Single(game.Player1.BoardZone.GetAll());
			Assert.Equal("ETC_076t", dancer.Card.Id);
			Assert.Equal(4, dancer.AttackDamage);
			Assert.Equal(5, dancer.Health);
			Assert.True(dancer.IsRush);
		}

		[Fact]
		public void ETC_076_DancerUsesRemainingHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", target);
			CardPlayTestHelper.PlayFromHand(game, "ETC_076", target);
			Minion dancer = Assert.Single(game.Player1.BoardZone.GetAll());
			Assert.Equal(4, dancer.AttackDamage);
			Assert.Equal(4, dancer.Health);
		}

		[Fact]
		public void SCH_352_AddsOneManaOneOneCopy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "SCH_352");
			Minion copy = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
			Assert.Equal("CS2_182", copy.Card.Id);
			Assert.Equal(1, copy.Cost);
			Assert.Equal(1, copy.AttackDamage);
			Assert.Equal(1, copy.Health);
			CardPlayTestHelper.Play(game, copy);
			Assert.Equal(1, copy.AttackDamage);
			Assert.Equal(1, copy.Health);
		}

		[Fact]
		public void SCH_352_CopiesOnlyUntilHandIsFull()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player1, "CS2_179");
			IPlayable potion = CardPlayTestHelper.Hand(game, "SCH_352");
			for (int i = 0; i < 9; i++) CardPlayTestHelper.Hand(game, "CS2_171");
			CardPlayTestHelper.Play(game, potion);
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == "CS2_179");
		}

		[Fact]
		public void SCH_352_CopiesMultipleMinionsAndKeepsDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "EX1_029");
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "SCH_352");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Minion copy = (Minion)Assert.Single(game.Player1.HandZone, p => p.Card.Id == "EX1_029");
			Assert.Equal(1, copy.Cost);
			Assert.Equal(1, copy.AttackDamage);
			Assert.Equal(1, copy.Health);
			CardPlayTestHelper.Play(game, copy);
			FixtureGameBuilder.Kill(game, copy);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void TSC_023_CanChooseSameEnemyAgainAfterFirstDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			IPlayable nets = CardPlayTestHelper.Hand(game, "TSC_023");
			FixtureGameBuilder.PlayMinion(game, "TSC_827");
			CardPlayTestHelper.Play(game, nets, enemy);
			Assert.Equal(2, enemy.Damage);
			Assert.NotNull(game.Player1.Choice);
			int choice = game.Player1.Choice.Choices.FindIndex(id => id == enemy.Id);
			Assert.True(choice >= 0);
			CardPlayTestHelper.Pick(game, choice);
			Assert.Equal(4, enemy.Damage);
		}

		[Fact]
		public void TSC_023_DeathrattleResolvesBeforeSecondChoiceAndHeroIsOffered()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "EX1_029");
			IPlayable nets = CardPlayTestHelper.Hand(game, "TSC_023");
			FixtureGameBuilder.PlayMinion(game, "TSC_827");
			CardPlayTestHelper.Play(game, nets, enemy);
			Assert.Equal(2, game.Player1.Hero.Damage);
			Assert.DoesNotContain(enemy.Id, game.Player1.Choice.Choices);
			int heroChoice = game.Player1.Choice.Choices.FindIndex(id => id == game.Player2.Hero.Id);
			Assert.True(heroChoice >= 0);
			CardPlayTestHelper.Pick(game, heroChoice);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void TSC_023_NoSecondChoiceWithoutNagaPlayedWhileHeld()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			FixtureGameBuilder.PlayMinion(game, "TSC_827");
			CardPlayTestHelper.PlayFromHand(game, "TSC_023", game.Player2.Hero);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void TSC_023_SpellDamageAppliesToBothHits()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, "CS2_142");
			IPlayable nets = CardPlayTestHelper.Hand(game, "TSC_023");
			FixtureGameBuilder.PlayMinion(game, "TSC_827");
			CardPlayTestHelper.Play(game, nets, game.Player2.Hero);
			int heroChoice = game.Player1.Choice.Choices.FindIndex(id => id == game.Player2.Hero.Id);
			Assert.True(heroChoice >= 0);
			CardPlayTestHelper.Pick(game, heroChoice);
			Assert.Equal(6, game.Player2.Hero.Damage);
		}

		[Fact]
		public void TTN_811_GainsAttackFromAdditionalRockstarArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "ETC_355");
			FixtureGameBuilder.PlayMinion(game, "TTN_811");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(4, game.Player1.Hero.Armor);
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void TTN_811_GainsAttackWhenHeroCardGrantsArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "TTN_811");
			CardPlayTestHelper.PassRound(game);
			int armor = Cards.FromId("BOT_238")[GameTag.ARMOR];
			Assert.True(armor > 0);
			CardPlayTestHelper.PlayFromHand(game, "BOT_238");
			Assert.Equal(armor, game.Player1.Hero.Armor);
			Assert.Equal(armor, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void CATA_210_DoesNotGrowWhileHeldInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable eggCard = CardPlayTestHelper.Hand(game, "CATA_210");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, eggCard);
			FixtureGameBuilder.Kill(game, (Minion)eggCard);
			Minion whelp = Assert.Single(game.Player1.BoardZone.GetAll());
			Assert.Equal("CATA_210t", whelp.Card.Id);
			Assert.Equal(2, whelp.AttackDamage);
			Assert.Equal(1, whelp.Health);
		}

		[Fact]
		public void VAC_958_ShufflesItsEnchantmentsIntoDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion amalgam = FixtureGameBuilder.PlayMinion(game, "VAC_958");
			CardPlayTestHelper.PlayFromHand(game, "CS2_009", amalgam);
			FixtureGameBuilder.Kill(game, amalgam);
			Minion shuffled = Assert.IsType<Minion>(Assert.Single(game.Player1.DeckZone, card => card.Card.Id == "VAC_958"));
			Assert.Equal(3, shuffled.AttackDamage);
			Assert.Equal(5, shuffled.Health);
		}

		[Fact]
		public void VAC_958_DrawsBuffedCopyFromDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion amalgam = FixtureGameBuilder.PlayMinion(game, "VAC_958");
			CardPlayTestHelper.PlayFromHand(game, "CS2_009", amalgam);
			FixtureGameBuilder.Kill(game, amalgam);
			IPlayable shuffled = Assert.Single(game.Player1.DeckZone, card => card.Card.Id == "VAC_958");
			foreach (IPlayable other in game.Player1.DeckZone.Where(card => card != shuffled).ToArray())
				game.Player1.DeckZone.Remove(other);
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Minion drawn = (Minion)Assert.Single(game.Player1.HandZone, card => card.Card.Id == "VAC_958");
			Assert.Equal(3, drawn.AttackDamage);
			Assert.Equal(5, drawn.Health);
			Assert.True(drawn.HasTaunt);
			CardPlayTestHelper.Play(game, drawn);
			FixtureGameBuilder.Kill(game, drawn);
			Minion shuffledAgain = (Minion)Assert.Single(game.Player1.DeckZone, card => card.Card.Id == "VAC_958");
			Assert.Equal(3, shuffledAgain.AttackDamage);
			Assert.Equal(5, shuffledAgain.Health);
			Assert.True(shuffledAgain.HasTaunt);
		}

		[Fact]
		public void BAR_916_DamagesMinionAndHealsWhenDeckHasTenCards()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat("CS2_231", 10).ToArray());
			game.Player1.Hero.Damage = 10;
			Minion target = CardPlayTestHelper.Board(game.Player2, "EX1_586");
			CardPlayTestHelper.PlayFromHand(game, "BAR_916", target);
			Assert.Equal(6, target.Damage);
			Assert.Equal(4, game.Player1.Hero.Damage);
		}

		[Fact]
		public void BAR_916_HasNoBattlecryTargetWhenDeckHasElevenCards()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat("CS2_231", 11).ToArray());
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "EX1_586");
			IPlayable bristleback = CardPlayTestHelper.Hand(game, "BAR_916");
			Assert.Null(CardPlayTestHelper.PlayOption(game, bristleback, enemy));
			CardPlayTestHelper.Play(game, bristleback);
			Assert.Equal(0, enemy.Damage);
		}

		[Fact]
		public void AV_324_StealsHealthFromOtherMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "AV_324", target);
			Assert.Equal(6, target.Health);
			Assert.Equal(4, enemy.Health);
		}

		[Fact]
		public void AV_324_StealsFromBothSidesAndKillsOneHealthMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_179");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_171");
			CardPlayTestHelper.PlayFromHand(game, "AV_324", target);
			Assert.Equal(7, target.Health);
			Assert.Equal(4, friendly.Health);
			Assert.DoesNotContain(enemy, game.Player2.BoardZone.GetAll());
		}

		[Fact]
		public void GDB_439_GivesStatsAndDivineShield()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "GDB_439", target);
			Assert.Equal(5, target.AttackDamage);
			Assert.Equal(6, target.Health);
			Assert.True(target.HasDivineShield);
		}

		[Fact]
		public void AV_285_DamagesEnemyMinionAndReturnsRepeatableCopy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion target = CardPlayTestHelper.Board(game.Player2, "EX1_586");
			CardPlayTestHelper.PlayFromHand(game, "AV_285");
			Assert.Equal(5, target.Damage);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "AV_285");
		}

		[Fact]
		public void AV_285_RepeatableCopyExpiresAfterTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion target = CardPlayTestHelper.Board(game.Player2, "EX1_586");
			CardPlayTestHelper.PlayFromHand(game, "CS2_092", target);
			CardPlayTestHelper.PlayFromHand(game, "AV_285");
			IPlayable copy = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "AV_285");
			CardPlayTestHelper.Play(game, copy);
			Assert.Equal(10, target.Damage);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "AV_285");
			CardPlayTestHelper.EndTurn(game);
			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == "AV_285");
		}

		[Fact]
		public void MAW_024_MakesOpponentDrawExtraAtStartOfTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			int handCount = game.Player2.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "MAW_024");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(handCount + 2, game.Player2.HandZone.Count);
		}

		[Fact]
		public void MAW_024_TwoCopiesStackForBothPlayers()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "MAW_024");
			CardPlayTestHelper.PlayFromHand(game, "MAW_024");
			int opponentBefore = game.Player2.HandZone.Count;
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(opponentBefore + 3, game.Player2.HandZone.Count);
			int ownBefore = game.Player1.HandZone.Count;
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(ownBefore + 3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void MAW_001_DestroysMarkedMinionAfterHeroTakesDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "MAW_001", target);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player1.Hero);
			Assert.DoesNotContain(target, game.Player2.BoardZone.GetAll());
		}

		[Fact]
		public void MAW_001_IgnoresDamageToOpposingHero()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "MAW_001", target);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Contains(target, game.Player2.BoardZone.GetAll());
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player1.Hero);
			Assert.DoesNotContain(target, game.Player2.BoardZone.GetAll());
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void MAW_001_CrossControllerTriggerSurvivesClone(bool secondPlayer)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			if (secondPlayer) CardPlayTestHelper.EndTurn(game);
			Controller caster = game.CurrentPlayer;
			Controller opponent = caster.Opponent;
			Minion target = CardPlayTestHelper.Board(opponent, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "MAW_001", target);
			Game clone = game.Clone(resetRandomSeed: false);
			Controller clonedCaster = clone.CurrentPlayer;
			CardPlayTestHelper.PlayFromHand(clone, "CS2_008", clonedCaster.Hero);
			Assert.DoesNotContain(clonedCaster.Opponent.BoardZone.GetAll(), p => p.Id == target.Id);
			Assert.Contains(target, opponent.BoardZone.GetAll());
		}

		[Fact]
		public void END_025_ReturnsAtEndOfTurnAfterKillingMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "END_025", target);
			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == "END_025");
			CardPlayTestHelper.EndTurn(game);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "END_025");
		}

		[Fact]
		public void END_025_DoesNotReturnIfTargetSurvives()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "EX1_586");
			CardPlayTestHelper.PlayFromHand(game, "END_025", target);
			Assert.Contains(target, game.Player2.BoardZone.GetAll());
			CardPlayTestHelper.EndTurn(game);
			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == "END_025");
		}

		[Fact]
		public void DEEP_010_DiscountsAfterSpellOnPreviousOwnTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable aftershocks = CardPlayTestHelper.Hand(game, "DEEP_010");
			Assert.Equal(4, aftershocks.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, aftershocks.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, aftershocks.Cost);
		}

		[Fact]
		public void DEEP_010_ProcessesDeathsBetweenWaves()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(game.Player1, "CATA_210");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "DEEP_010");
			Assert.Equal(3, enemy.Damage);
			Assert.Empty(game.Player1.BoardZone.GetAll());
			Assert.Contains(game.Player1.GraveyardZone, p => p.Card.Id == "CATA_210t");
		}

		[Fact]
		public void EDR_804_DestroysFriendlyWispAndDrawsThree()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion wisp = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "EDR_804", wisp);
			Assert.DoesNotContain(wisp, game.Player1.BoardZone.GetAll());
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void EDR_804_OnlyOffersFriendlyWispsAsTargets()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			Minion other = CardPlayTestHelper.Board(game.Player1, "CS2_171");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			IPlayable spell = CardPlayTestHelper.Hand(game, "EDR_804");
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, spell, friendly));
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, other));
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, enemy));
			CardPlayTestHelper.Play(game, spell, friendly);
		}

		[Fact]
		public void WC_030_ConsumesEnemyHandMinionAndGainsItsStats()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			IPlayable target = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			Minion mutanus = FixtureGameBuilder.PlayMinion(game, "WC_030");
			Assert.DoesNotContain(target, game.Player2.HandZone);
			Assert.Equal(8, mutanus.AttackDamage);
			Assert.Equal(9, mutanus.Health);
		}

		[Fact]
		public void DEEP_017_RecruitsSummonFrailGhoulOnDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "DEEP_017");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Minion recruit = game.Player1.BoardZone[0];
			FixtureGameBuilder.Kill(game, recruit);
			Minion ghoul = Assert.Single(game.Player1.BoardZone.GetAll(), m => m.Card.Id == "HERO_11bpt");
			Assert.True(ghoul.HasCharge);
		}

		[Fact]
		public void DEEP_017_GhoulDiesAtEndOfOpponentsTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(game, "DEEP_017");
			Minion recruit = game.Player1.BoardZone[0];
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", recruit);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "HERO_11bpt");
			CardPlayTestHelper.EndTurn(game);
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "HERO_11bpt");
		}

		[Fact]
		public void CAP_805_GivesEachPlayerSpellAfterDestroyingBothBoards()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "CAP_805");
			Assert.Empty(game.Player1.BoardZone.GetAll());
			Assert.Empty(game.Player2.BoardZone.GetAll());
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CAP_805t");
			Assert.Single(game.Player2.HandZone, card => card.Card.Id == "CAP_805t");
		}

		[Fact]
		public void CAP_805_EctoplasmResummonsEachPlayersOwnMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "EX1_029");
			CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "CAP_805");
			Assert.Equal(2, game.Player2.Hero.Damage);
			IPlayable first = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CAP_805t");
			CardPlayTestHelper.Play(game, first);
			Assert.Equal("EX1_029", Assert.Single(game.Player1.BoardZone.GetAll()).Card.Id);
			CardPlayTestHelper.EndTurn(game);
			IPlayable second = Assert.Single(game.Player2.HandZone, card => card.Card.Id == "CAP_805t");
			CardPlayTestHelper.Play(game, second);
			Assert.Equal("CS2_179", Assert.Single(game.Player2.BoardZone.GetAll()).Card.Id);
		}

		[Fact]
		public void CAP_805_EctoplasmSurvivesClone()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CAP_805");
			IPlayable token = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CAP_805t");
			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.Play(clone, clone.IdEntityDic[token.Id]);
			Assert.Equal("CS2_182", Assert.Single(clone.Player1.BoardZone.GetAll()).Card.Id);
			Assert.Empty(game.Player1.BoardZone.GetAll());
		}

		[Fact]
		public void JAM_005_TriggersFriendlyDeathrattleTwice()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion hoarder = CardPlayTestHelper.Board(game.Player1, "EX1_096");
			int deckCount = game.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "JAM_005", hoarder);
			Assert.Contains(hoarder, game.Player1.BoardZone.GetAll());
			Assert.Equal(deckCount - 2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void CATA_464_CreatesSpellWithItsAttackAsDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion experiment = FixtureGameBuilder.PlayMinion(game, "CATA_464");
			FixtureGameBuilder.Kill(game, experiment);
			IPlayable breath = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CATA_464t");
			CardPlayTestHelper.Play(game, breath, game.Player2.Hero);
			Assert.Equal(3, game.Player2.Hero.Damage);
		}

		[Fact]
		public void CATA_464_CapturesBuffedAttackBeforeDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion experiment = FixtureGameBuilder.PlayMinion(game, "CATA_464");
			CardPlayTestHelper.PlayFromHand(game, "CS2_087", experiment);
			FixtureGameBuilder.Kill(game, experiment);
			IPlayable breath = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CATA_464t");
			CardPlayTestHelper.Play(game, breath, game.Player2.Hero);
			Assert.Equal(6, game.Player2.Hero.Damage);
		}

		[Fact]
		public void JAM_031_BothOriginalAndCopyDieAfterDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion original = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "JAM_031", original);
			Minion copy = Assert.Single(game.Player1.BoardZone.GetAll());
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", original);
			Assert.DoesNotContain(original, game.Player2.BoardZone.GetAll());
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", copy);
			Assert.DoesNotContain(copy, game.Player1.BoardZone.GetAll());
		}

		[Fact]
		public void LEG_RLK_071_DestroysMinionInEachEnemyZone()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			IPlayable hand = CardPlayTestHelper.Hand(game, "CS2_171", game.Player2);
			CardPlayTestHelper.Deck(game.Player2, "CS2_182");
			Minion board = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			FixtureGameBuilder.PlayMinion(game, "LEG_RLK_071");
			Assert.DoesNotContain(hand, game.Player2.HandZone);
			Assert.Empty(game.Player2.DeckZone);
			Assert.DoesNotContain(board, game.Player2.BoardZone.GetAll());
		}

		[Fact]
		public void TSC_002_DamagesAllEnemiesAfterHeroAttacks()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "TSC_002");
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(4, game.Player2.Hero.Damage);
			Assert.Equal(1, enemy.Damage);
		}

		[Fact]
		public void ETC_068_TakesFatigueAndGainsThoseStats()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion imp = FixtureGameBuilder.PlayMinion(game, "ETC_068");
			Assert.Equal(1, game.Player1.Hero.Damage);
			Assert.Equal(3, imp.AttackDamage);
			Assert.Equal(3, imp.Health);
		}

		[Fact]
		public void ETC_424_SpreadsDeathrattleToAdjacentMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion wisp = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			Minion hoarder = CardPlayTestHelper.Board(game.Player1, "EX1_096");
			CardPlayTestHelper.PlayFromHand(game, "ETC_424", hoarder);
			FixtureGameBuilder.Kill(game, wisp);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void ETC_424_SpreadsToBothNeighborsAndSilenceRemovesIt()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion left = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			Minion center = CardPlayTestHelper.Board(game.Player1, "EX1_029");
			Minion right = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "ETC_424", center);
			CardPlayTestHelper.PlayFromHand(game, "EX1_245", right);
			FixtureGameBuilder.Kill(game, left);
			FixtureGameBuilder.Kill(game, right);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void ETC_424_SpreadsCopiedDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion original = CardPlayTestHelper.Board(game.Player1, "EX1_029");
			Minion raptor = (Minion)CardPlayTestHelper.Hand(game, "LOE_019");
			var play = game.Player1.Options().OfType<PlayCardTask>().First(o => o.Source == raptor && o.Target == original && o.ZonePosition == 1);
			Assert.True(game.Process(play));
			Minion neighbor = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "ETC_424", raptor);
			FixtureGameBuilder.Kill(game, neighbor);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void GDB_851_FirstChoiceDamagesTwoEnemyMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "GDB_851", chooseOne: 1);
			Assert.Equal(2, first.Damage);
			Assert.Equal(2, second.Damage);
		}

		[Fact]
		public void JAIL_733_DeathrattleAddsVoidSoul()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion voidscale = FixtureGameBuilder.PlayMinion(game, "JAIL_733");
			FixtureGameBuilder.Kill(game, voidscale);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "JAIL_732");
		}

		[Fact]
		public void TOY_526_AttacksItsOwnHero()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.PlayMinion(game, "TOY_526");
			Assert.Equal(5, game.Player1.Hero.Damage);
		}

		[Fact]
		public void VAC_406_PreventsAttacksUntilNextTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion resident = FixtureGameBuilder.PlayMinion(game, "VAC_406");
			Assert.Contains(game.Player1.Options(), o => o.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.MINION_ATTACK && o.Source == friendly);
			FixtureGameBuilder.Kill(game, resident);
			Assert.Contains(friendly, game.Player1.BoardZone.GetAll());
			Assert.DoesNotContain(game.Player1.Options(), o => o.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.MINION_ATTACK && o.Source == friendly);
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(game.Player2.Options(), o => o.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.MINION_ATTACK && o.Source == enemy);
		}

		[Fact]
		public void VAC_406_SilenceRemovesSleepBeforeNextTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion resident = FixtureGameBuilder.PlayMinion(game, "VAC_406");
			FixtureGameBuilder.Kill(game, resident);
			Assert.True(ally.CantAttack);
			CardPlayTestHelper.PlayFromHand(game, "EX1_245", ally);
			Assert.False(ally.CantAttack);
		}

		[Fact]
		public void SilenceRemovesInherentCantAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion watcher = CardPlayTestHelper.Board(game.Player1, "EX1_045");
			Assert.True(watcher.CantAttack);
			CardPlayTestHelper.PlayFromHand(game, "EX1_245", watcher);
			Assert.False(watcher.CantAttack);
			Assert.Contains(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == watcher);
		}

		[Fact]
		public void VAC_406_ExpirationPreservesInherentCantAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion watcher = CardPlayTestHelper.Board(game.Player1, "EX1_045");
			Minion resident = FixtureGameBuilder.PlayMinion(game, "VAC_406");
			FixtureGameBuilder.Kill(game, resident);
			CardPlayTestHelper.EndTurn(game);
			Assert.True(watcher.CantAttack);
		}

		[Fact]
		public void CORE_RLK_567_TransformsIntoCastSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Hand(game, "CORE_RLK_567");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_008");
		}

		[Fact]
		public void CORE_RLK_567_ChangesAgainAndCanBePlayed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			IPlayable shadow = CardPlayTestHelper.Hand(game, "CORE_RLK_567");
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			Assert.Equal("CORE_RLK_567", shadow.Card.Id);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal("CS2_008", shadow.Card.Id);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Assert.Equal("CS2_029", shadow.Card.Id);
			CardPlayTestHelper.Play(game, shadow, game.Player2.Hero);
			Assert.Equal(13, game.Player2.Hero.Damage);
			Assert.DoesNotContain(shadow, game.Player1.HandZone);
		}

		[Fact]
		public void CORE_RLK_567_ChangesWhenMinionCastsSpells()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable shadow = CardPlayTestHelper.Hand(game, "CORE_RLK_567");
			FixtureGameBuilder.PlayMinion(game, "TIME_033");
			Assert.NotEqual("CORE_RLK_567", shadow.Card.Id);
			Assert.Equal(CardType.SPELL, shadow.Card.Type);
		}

		[Fact]
		public void CORE_RLK_567_CloneKeepsTransformationTriggerIsolated()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			IPlayable shadow = CardPlayTestHelper.Hand(game, "CORE_RLK_567");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Game clone = game.Clone(resetRandomSeed: false);
			IPlayable copy = clone.IdEntityDic[shadow.Id];
			CardPlayTestHelper.PlayFromHand(clone, "CS2_029", clone.Player2.Hero);
			Assert.Equal("CS2_029", copy.Card.Id);
			Assert.Equal("CS2_008", shadow.Card.Id);
		}

		[Fact]
		public void JAIL_205_StealsCardsOpponentDrewDuringYourTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			CardPlayTestHelper.Deck(game.Player2, "CS2_171", "CS2_182", "CS2_179");
			FixtureGameBuilder.PlayMinion(game, "JAIL_205");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "EX1_161", target);
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_179");
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
		}

		[Fact]
		public void JAIL_205_LeavesCardsThatEnteredBeforeCurrentTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			CardPlayTestHelper.EndTurn(game);
			IPlayable oldCard = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Deck(game.Player2, "CS2_171", "CS2_179");
			FixtureGameBuilder.PlayMinion(game, "JAIL_205");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "EX1_161", target);
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(oldCard, game.Player2.HandZone);
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_179");
		}

		[Fact]
		public void CAP_101_TransfersDamageEffectToPlayablePirate()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable pirate = CardPlayTestHelper.Hand(game, "CS2_146");
			CardPlayTestHelper.PlayFromHand(game, "CAP_101");
			Assert.Equal(2, game.Player2.Hero.Damage);
			CardPlayTestHelper.Play(game, pirate);
			Assert.Equal(4, game.Player2.Hero.Damage);
		}

		[Fact]
		public void CAP_101_ChainsToSecondPirate()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable first = CardPlayTestHelper.Hand(game, "CS2_146");
			CardPlayTestHelper.PlayFromHand(game, "CAP_101");
			IPlayable second = CardPlayTestHelper.Hand(game, "CS2_146");
			CardPlayTestHelper.Play(game, first);
			CardPlayTestHelper.Play(game, second);
			Assert.Equal(6, game.Player2.Hero.Damage);
		}

		[Fact]
		public void CAP_101_MarkExpiresAtEndOfTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable pirate = CardPlayTestHelper.Hand(game, "CS2_146");
			CardPlayTestHelper.PlayFromHand(game, "CAP_101");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, pirate);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void CAP_101_DoesNotMarkPirateThatCannotBePlayed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			game.Player1.BaseMana = 1;
			IPlayable pirate = CardPlayTestHelper.Hand(game, "CS2_146");
			CardPlayTestHelper.PlayFromHand(game, "CAP_101");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.Play(game, pirate);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void CAP_101_CloneKeepsMarkedPirateAndIsolatesDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable pirate = CardPlayTestHelper.Hand(game, "CS2_146");
			CardPlayTestHelper.PlayFromHand(game, "CAP_101");
			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.Play(clone, clone.IdEntityDic[pirate.Id]);
			Assert.Equal(4, clone.Player2.Hero.Damage);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void CATA_585_ReturnsExcessDamageInTheNextSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			first.Damage = 1;
			Minion second = CardPlayTestHelper.Board(game.Player2, "EX1_586");
			second.Damage = 1;
			CardPlayTestHelper.PlayFromHand(game, "CATA_585", first);
			IPlayable torch = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CATA_585");
			CardPlayTestHelper.Play(game, torch, second);
			Assert.Equal(5, second.Damage);
		}

		[Fact]
		public void CATA_585_OnlyTargetsDamagedMinionsAndShieldPreventsExcess()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion untouched = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion shielded = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			shielded.Damage = 1;
			shielded.HasDivineShield = true;
			IPlayable torch = CardPlayTestHelper.Hand(game, "CATA_585");
			Assert.Null(CardPlayTestHelper.PlayOption(game, torch, untouched));
			CardPlayTestHelper.Play(game, torch, shielded);
			Assert.False(shielded.HasDivineShield);
			Assert.Equal(1, shielded.Damage);
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CATA_585");
		}

		[Fact]
		public void VAC_532_DamagesEnemyAfterAdjacentMinionAttacks()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "VAC_532");
			CardPlayTestHelper.Attack(game, attacker, game.Player2.Hero);
			Assert.Equal(5, game.Player2.Hero.Damage);
		}

		[Fact]
		public void VAC_532_TriggersWhenAdjacentAttackerDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_171");
			FixtureGameBuilder.PlayMinion(game, "VAC_532");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Attack(game, attacker, enemy);
			Assert.DoesNotContain(attacker, game.Player1.BoardZone.GetAll());
			Assert.Equal(2, enemy.Damage + game.Player2.Hero.Damage);
		}

		[Fact]
		public void MIS_709_HolySpellDiscountsAndLifestealHeals()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 10;
			Minion target = CardPlayTestHelper.Board(game.Player2, "EX1_586");
			IPlayable glowsticks = CardPlayTestHelper.Hand(game, "MIS_709");
			CardPlayTestHelper.PlayFromHand(game, "CS1_130", target);
			Assert.Equal(1, glowsticks.Cost);
			CardPlayTestHelper.Play(game, glowsticks, target);
			Assert.Equal(7, target.Damage);
			Assert.Equal(6, game.Player1.Hero.Damage);
		}

		[Fact]
		public void MIS_709_DiscountExpiresAndSurvivesCloning()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			IPlayable glowsticks = CardPlayTestHelper.Hand(game, "MIS_709");
			int baseCost = glowsticks.Cost;
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(baseCost, glowsticks.Cost);
			Minion target = CardPlayTestHelper.Board(game.Player2, "EX1_586");
			CardPlayTestHelper.PlayFromHand(game, "CS1_130", target);
			Assert.Equal(1, glowsticks.Cost);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(1, Assert.Single(clone.Player1.HandZone, p => p.Card.Id == "MIS_709").Cost);
			CardPlayTestHelper.PassRound(clone);
			Assert.Equal(baseCost, Assert.Single(clone.Player1.HandZone, p => p.Card.Id == "MIS_709").Cost);
		}

		[Fact]
		public void EDR_001_AddsADreamCard()
		{
			Game game = FixtureGameBuilder.NewGame();
			FixtureGameBuilder.PlayMinion(game, "EDR_001");
			IPlayable dream = Assert.Single(game.Player1.HandZone);
			Assert.StartsWith("DREAM_", dream.Card.Id);
		}

		[Fact]
		public void AV_601_BecomesTwoTwoCopyWithRush()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			FixtureGameBuilder.PlayMinion(game, "AV_601");
			FixtureGameBuilder.PlayMinion(game, "EX1_096");
			Minion copy = Assert.Single(game.Player1.BoardZone.GetAll(), m => m.Card.Id == "EX1_096" && m.IsRush);
			Assert.Equal(2, copy.AttackDamage);
			Assert.Equal(2, copy.Health);
			FixtureGameBuilder.Kill(game, copy);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void AV_601_IgnoresMinionsWithoutDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion lieutenant = FixtureGameBuilder.PlayMinion(game, "AV_601");
			FixtureGameBuilder.PlayMinion(game, "CS2_171");
			Assert.Equal("AV_601", lieutenant.Card.Id);
			Assert.Contains(lieutenant, game.Player1.BoardZone.GetAll());
		}

		[Fact]
		public void JAIL_501_UsesRemainingManaForStatsAndDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			game.Player1.BaseMana = 8;
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			Minion picklock = (Minion)CardPlayTestHelper.PlayFromHand(game, "JAIL_501", target);
			Assert.Equal(4, picklock.AttackDamage);
			Assert.Equal(4, picklock.Health);
			Assert.Equal(4, target.Damage);
		}

		[Fact]
		public void JAIL_501_CostRoundsHalfManaUpAndStatsUseManaAfterPayment()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			game.Player1.BaseMana = 5;
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			Minion picklock = (Minion)CardPlayTestHelper.Hand(game, "JAIL_501");
			Assert.Equal(3, picklock.Cost);
			CardPlayTestHelper.Play(game, picklock, target);
			Assert.Equal(2, game.Player1.RemainingMana);
			Assert.Equal(2, picklock.AttackDamage);
			Assert.Equal(2, picklock.Health);
			Assert.Equal(2, target.Damage);
		}

		[Fact]
		public void JAIL_501_CostTracksManaWhileInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			game.Player1.BaseMana = 8;
			IPlayable picklock = CardPlayTestHelper.Hand(game, "JAIL_501");
			Assert.Equal(4, picklock.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(3, picklock.Cost);
		}

		[Fact]
		public void JAIL_501_StatsTrackAvailableManaWhileInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			game.Player1.BaseMana = 5;
			Minion picklock = (Minion)CardPlayTestHelper.Hand(game, "JAIL_501");
			Assert.Equal(5, picklock.AttackDamage);
			Assert.Equal(5, picklock.Health);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(3, picklock.AttackDamage);
			Assert.Equal(3, picklock.Health);
		}

		[Fact]
		public void JAIL_501_HandBuffRemainsWhenDynamicStatsAreLocked()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			game.Player1.BaseMana = 8;
			Minion picklock = (Minion)CardPlayTestHelper.Hand(game, "JAIL_501");
			FixtureGameBuilder.PlayMinion(game, "CFM_753");
			Assert.Equal(7, picklock.AttackDamage);
			Assert.Equal(7, picklock.Health);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.Play(game, picklock, enemy);
			Assert.Equal(4, picklock.AttackDamage);
			Assert.Equal(4, picklock.Health);
			Assert.Equal(3, enemy.Damage);
		}

		[Fact]
		public void JAIL_501_CloneRecalculatesHandStatsIndependently()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			game.Player1.BaseMana = 8;
			Minion picklock = (Minion)CardPlayTestHelper.Hand(game, "JAIL_501");
			Game clone = game.Clone(resetRandomSeed: false);
			Minion copy = (Minion)clone.IdEntityDic[picklock.Id];
			CardPlayTestHelper.PlayFromHand(clone, "CS2_024", clone.Player2.Hero);
			Assert.Equal(6, copy.AttackDamage);
			Assert.Equal(8, picklock.AttackDamage);
			Assert.Equal(3, copy.Cost);
			Assert.Equal(4, picklock.Cost);
		}

		[Fact]
		public void TOY_823_GainsLifestealWhenStartingDeckContainsBloodRune()
		{
			var deck = TestUtils.VanillaDeck();
			deck[0] = Cards.FromId("CORE_CATA_007");
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952, StartPlayer = 1, FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.DEATHKNIGHT, Player2HeroClass = CardClass.PRIEST,
				Player1Deck = deck, Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false, Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			Minion seamstress = FixtureGameBuilder.PlayMinion(game, "TOY_823");
			Assert.True(seamstress.HasLifeSteal);
		}

		[Fact]
		public void TOY_823_StartingRunesSurviveDeckChangesAndCloning()
		{
			var deck = TestUtils.VanillaDeck();
			deck[0] = Cards.FromId("RLK_024");
			deck[1] = Cards.FromId("NX2_035");
			deck[2] = Cards.FromId("RLK_018");
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952, StartPlayer = 1, FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.DEATHKNIGHT, Player2HeroClass = CardClass.PRIEST,
				Player1Deck = deck, Player2Deck = TestUtils.VanillaDeck(), FillDecks = false, Shuffle = false
			});
			game.StartGame();
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.ClearDeck(game.Player1);
			game.Player1.BaseMana = 10;
			Game clone = game.Clone(resetRandomSeed: false);
			Minion seamstress = FixtureGameBuilder.PlayMinion(clone, "TOY_823");
			Assert.True(seamstress.HasLifeSteal);
			Assert.Equal(1, seamstress[GameTag.REBORN]);
			Assert.Equal(1, seamstress[GameTag.RUSH]);
			Assert.Empty(game.Player1.BoardZone.GetAll());
		}

		[Fact]
		public void TTN_718_GetsCardFromHandAfterMulligan()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952, StartPlayer = 1, FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.PRIEST,
				Player1Deck = TestUtils.VanillaDeck(), Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false, Shuffle = false, SkipMulligan = false
			});
			game.StartGame();
			var keep = game.Player1.Choice.Choices.Skip(1).ToList();
			Assert.True(game.Process(ChooseTask.Mulligan(game.Player1, keep)));
			string[] startingHand = game.Player1.HandZone.Select(card => card.Card.Id).ToArray();
			Assert.True(game.Process(ChooseTask.Mulligan(game.Player2, game.Player2.Choice.Choices.ToList())));
			game.NextStep = Step.MAIN_BEGIN;
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			FixtureGameBuilder.PlayMinion(game, "TTN_718");
			IPlayable created = Assert.Single(game.Player1.HandZone);
			Assert.Contains(created.Card.Id, startingHand);
		}

		[Fact]
		public void TTN_718_SecondPlayersCoinIsInStartingHandPool()
		{
			bool foundCoin = false;
			for (int seed = 1; seed <= 40; seed++)
			{
				var game = new Game(new GameConfig
				{
					RandomSeed = seed, StartPlayer = 2, FormatType = FormatType.FT_WILD,
					Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.PRIEST,
					Player1Deck = TestUtils.VanillaDeck(), Player2Deck = TestUtils.VanillaDeck(),
					FillDecks = false, Shuffle = false
				});
				game.StartGame();
				CardPlayTestHelper.EndTurn(game);
				CardPlayTestHelper.Clear(game.Player1.HandZone);
				game.Player1.BaseMana = 10;
				FixtureGameBuilder.PlayMinion(game, "TTN_718");
				if (game.Player1.HandZone.Any(p => p.Card.Id == "GAME_005")) foundCoin = true;
			}
			Assert.True(foundCoin);
		}

		[Fact]
		public void BE_204_ChoosesAndTriggersCthunWrath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			FixtureGameBuilder.PlayMinion(game, "BE_204");
			Assert.NotNull(game.Player1.Choice);
			int choice = game.Player1.Choice.Choices.FindIndex(id => game.IdEntityDic[id].Card.Id == "BE_013t1");
			Assert.True(choice >= 0);
			CardPlayTestHelper.Pick(game, choice);
			Assert.Equal(7, game.Player2.Hero.Damage);
		}

		[Fact]
		public void BE_204_GlareChoosesEnemyMinionAndHeals()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			game.Player1.Hero.Damage = 10;
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			FixtureGameBuilder.PlayMinion(game, "BE_204");
			int ability = game.Player1.Choice.Choices.FindIndex(id => game.IdEntityDic[id].Card.Id == "BE_013t3");
			Assert.True(ability >= 0);
			CardPlayTestHelper.Pick(game, ability);
			int target = game.Player1.Choice.Choices.FindIndex(id => id == enemy.Id);
			Assert.True(target >= 0);
			CardPlayTestHelper.Pick(game, target);
			Assert.Equal(5, enemy.Damage);
			Assert.Equal(5, game.Player1.Hero.Damage);
		}

		[Fact]
		public void BE_204_ServantsSummonsTwoTaunts()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			FixtureGameBuilder.PlayMinion(game, "BE_204");
			int ability = game.Player1.Choice.Choices.FindIndex(id => game.IdEntityDic[id].Card.Id == "BE_013t4");
			Assert.True(ability >= 0);
			CardPlayTestHelper.Pick(game, ability);
			Assert.Equal(2, game.Player1.BoardZone.GetAll().Count(m => m.Card.Id == "BE_013t5" && m.HasTaunt));
		}

		[Fact]
		public void BE_204_DomainBuffsFriendlyMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion slitherer = FixtureGameBuilder.PlayMinion(game, "BE_204");
			int attack = slitherer.AttackDamage, health = slitherer.Health;
			int ability = game.Player1.Choice.Choices.FindIndex(id => game.IdEntityDic[id].Card.Id == "BE_013t2");
			Assert.True(ability >= 0);
			CardPlayTestHelper.Pick(game, ability);
			Assert.Equal(6, ally.AttackDamage);
			Assert.Equal(8, ally.Health);
			Assert.Equal(attack + 2, slitherer.AttackDamage);
			Assert.Equal(health + 3, slitherer.Health);
		}

		[Fact]
		public void BE_204_GlareWithoutEnemyMinionEndsChoice()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			FixtureGameBuilder.PlayMinion(game, "BE_204");
			int ability = game.Player1.Choice.Choices.FindIndex(id => game.IdEntityDic[id].Card.Id == "BE_013t3");
			Assert.True(ability >= 0);
			CardPlayTestHelper.Pick(game, ability);
			Assert.Null(game.Player1.Choice);
		}
	}
}
