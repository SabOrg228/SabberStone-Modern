// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// effects group.  These tests intentionally drive the public
	/// Controller.Options() -> Game.Process() path; setup may place known cards in
	/// hand/deck/board, but the action under test is always a legal player option.
	/// </summary>
	public class EffectsTest
	{
        [Fact]
        public void CorpsesAreTheOnlyPrice_InsufficientCorpsesFailClosed_ClonePaymentIsIndependent()
        {
            Game g=NewGame(CardClass.DEATHKNIGHT);
            g.Player1.UsedMana=10;g.Player1[GameTag.CORPSES]=4;
            IPlayable p=CardPlayTestHelper.Hand(g,"TLC_436");
            Assert.Null(CardPlayTestHelper.PlayOption(g,p));
            Assert.False(g.Process(SabberStoneCore.Tasks.PlayerTasks.PlayCardTask.Any(g.Player1,p)));
            g.Player1[GameTag.CORPSES]=5;
            Game clone=g.Clone(resetRandomSeed:false);
            CardPlayTestHelper.Play(clone,clone.Player1.HandZone.Single(x=>x.Id==p.Id));
            Assert.Equal(0,clone.Player1.Corpses);Assert.Equal(10,clone.Player1.UsedMana);
            Assert.Equal(5,g.Player1.Corpses);Assert.Contains(g.Player1.HandZone,x=>x.Id==p.Id);
        }

        [Fact]
        public void Arrival_RejectsHeldSpellsThroughOptionsAndProcess_ExpiresAfterTurn()
        {
            Game g=NewGame();
            IPlayable spell=CardPlayTestHelper.Hand(g,"CS2_029");
            CardPlayTestHelper.PlayFromHand(g,"BE_EVENT_100");
            Assert.Null(CardPlayTestHelper.PlayOption(g,spell,g.Player2.Hero));
            Assert.False(g.Process(SabberStoneCore.Tasks.PlayerTasks.PlayCardTask.Any(g.Player1,spell,g.Player2.Hero)));
            CardPlayTestHelper.PassRound(g);
            Assert.NotNull(CardPlayTestHelper.PlayOption(g,spell,g.Player2.Hero));
        }

        [Fact]
        public void ChaosGazer_DiscardsUnplayedCardAfterOpponentTurn_CloneOnly()
        {
            Game g=NewGame();
            IPlayable cursed=CardPlayTestHelper.Hand(g,"CS2_120",g.Player2);
            CardPlayTestHelper.PlayFromHand(g,"YOD_027");
            Game clone=g.Clone(resetRandomSeed:false);
            CardPlayTestHelper.PassRound(clone);
            Assert.Contains(clone.Player2.GraveyardZone,p=>p.Id==cursed.Id);
            Assert.Contains(g.Player2.HandZone,p=>p.Id==cursed.Id);
        }

        [Fact]
        public void DivineShieldDrink_ProtectsHeroAgainstOneHit()
        {
            Game g=NewGame();
            CardPlayTestHelper.PlayFromHand(g,"VAC_916",g.Player1.Hero);
            g.Player1.UsedMana=0;
            CardPlayTestHelper.PlayFromHand(g,"CS2_029",g.Player1.Hero);
            Assert.Equal(30,g.Player1.Hero.Health);
            g.Player1.UsedMana=0;
            CardPlayTestHelper.PlayFromHand(g,"CS2_029",g.Player1.Hero);
            Assert.Equal(24,g.Player1.Hero.Health);
        }

        [Fact]
        public void RockDuel_PassesToOpponentWhenManaSpent_IncreasesDamageByTwo()
        {
            Game g=NewGame();g.Player1.UsedMana=5;
            CardPlayTestHelper.PlayFromHand(g,"JAM_037");
            CardPlayTestHelper.EndTurn(g);
            IPlayable duel=Assert.Single(g.Player2.HandZone,p=>p.Card.Id=="JAM_037t");
            Assert.Equal(10,duel[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            int health=g.Player2.Hero.Health;
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(health-10,g.Player2.Hero.Health);
            Assert.DoesNotContain(g.Player2.HandZone,p=>p.Card.Id=="JAM_037t");
        }

		private static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST) => FixtureGameBuilder.NewGame(p1, p2);

		private static Game Started(params string[] ids)
        {
            var g=new Game(new SabberStoneCore.Config.GameConfig {StartPlayer=1,RandomSeed=251952,Logging=false,Shuffle=false,
                FormatType=FormatType.FT_WILD,FillDecks=false,Player1Deck=ids.Select(Cards.FromId).ToList(),Player2Deck=TestUtils.VanillaDeck()});
            g.StartGame(); g.Player1.BaseMana=10;g.Player2.BaseMana=10;CardPlayTestHelper.Clear(g.Player1.HandZone);CardPlayTestHelper.Clear(g.Player2.HandZone);return g;
        }
        private static void Refill(Game game) => game.CurrentPlayer.UsedMana = 0;

		[Fact]
		public void FunnelCake_HealsTheTargetAndNeighbors_RefreshesForOverheal()
		{
			Game game = NewGame(CardClass.PRIEST);
			Minion left = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion right = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			left.Damage = 2;
			target.Damage = 1;
			right.Damage = 2;
			int manaBefore = game.Player1.RemainingMana;

			CardPlayTestHelper.PlayFromHand(game, "JAM_025", target);

			Assert.Equal(0, left.Damage);
			Assert.Equal(0, target.Damage);
			Assert.Equal(0, right.Damage);
			// Overheal is counted once per healed character, not by the number of
			// excess points (three targets here), and refresh cannot exceed the
			// ten-crystal maximum.
			Assert.Equal(Math.Min(game.Player1.BaseMana, manaBefore - 2 + 3), game.Player1.RemainingMana);
		}

		[Fact]
		public void MaltedMagma_DamagesEveryEnemy_AndAdvancesItsDrinkChain()
		{
			Game game = NewGame(CardClass.SHAMAN);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			int enemyHealth = enemy.Health;
			int heroHealth = game.Player2.Hero.Health;

			CardPlayTestHelper.PlayFromHand(game, "VAC_323");

			Assert.Equal(enemyHealth - 1, enemy.Health);
			Assert.Equal(heroHealth - 1, game.Player2.Hero.Health);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "VAC_323t");
		}

		[Fact]
		public void DrinkServer_Deathrattle_AddsOneDrinkFromTheFullDrinkPool()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion server = FixtureGameBuilder.PlayMinion(game, "VAC_461");

			FixtureGameBuilder.Kill(game, server);

			string[] drinks = { "VAC_323", "VAC_338", "VAC_404", "VAC_520", "VAC_916", "VAC_951" };
			Assert.Contains(game.Player1.HandZone, p => drinks.Contains(p.Card.Id));
		}

		[Fact]
		public void HolySpringwater_RestoresEight_AndBottlesOnlyTheExcess()
		{
			Game game = NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			target.Damage = 2;

			CardPlayTestHelper.PlayFromHand(game, "WW_395", target);

			Assert.Equal(0, target.Damage);
			IPlayable bottle = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "WW_395t");
			Assert.Equal(6, bottle[GameTag.TAG_SCRIPT_DATA_NUM_1]);
		}

		[Fact]
		public void SwarmOfLightbugs_SummonsToBoard_AndBottlesTheBoardExcess()
		{
			Game game = NewGame(CardClass.PRIEST);
			for (int i = 0; i < 6; i++) CardPlayTestHelper.Board(game.Player1, "CS2_120");

			CardPlayTestHelper.PlayFromHand(game, "WW_052");

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "WW_052t"));
			IPlayable bottle = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "WW_052t2");
			Assert.Equal(9, bottle[GameTag.TAG_SCRIPT_DATA_NUM_1]);
		}

		[Fact]
		public void InvasiveShadeleaf_DealsTen_AndBottlesDamageThatDidNotFit()
		{
			Game game = NewGame(CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_120");

			CardPlayTestHelper.PlayFromHand(game, "WW_393", enemy);

			Assert.True(enemy.ToBeDestroyed || enemy.Zone != game.Player2.BoardZone);
			IPlayable bottle = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "WW_393t");
			Assert.Equal(7, bottle[GameTag.TAG_SCRIPT_DATA_NUM_1]);
		}

		[Fact]
		public void FracturedPower_DestroysOneCrystal_ThenRestoresTwoAfterTwoTurns()
		{
			Game game = NewGame(CardClass.WARLOCK);
			// Keep the check below the ten-crystal cap so restoring two crystals is observable.
			game.Player1.BaseMana = 8;
			game.Player1.UsedMana = 0;
			int initial = game.Player1.BaseMana;

			CardPlayTestHelper.PlayFromHand(game, "EDR_483");
			Assert.Equal(initial - 1, game.Player1.BaseMana);

			CardPlayTestHelper.PassRound(game);
			Assert.Equal(initial, game.Player1.BaseMana);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(10, game.Player1.BaseMana);
		}

		[Fact]
		public void DesertNestmatron_RefreshesManaOnlyWhileHoldingADragon()
		{
			Game game = NewGame(CardClass.DRUID);
			IPlayable dragon = CardPlayTestHelper.Hand(game, "TTN_924");
			int before = game.Player1.RemainingMana;

			CardPlayTestHelper.PlayFromHand(game, "WW_826");

			Assert.Same(game.Player1.HandZone, dragon.Zone);
			Assert.Equal(before - 4 + 4, game.Player1.RemainingMana);
		}

		[Fact]
		public void DistressSignal_SummonsTwoRandomTwoCostMinions_AndRefreshesTwo()
		{
			Game game = NewGame(CardClass.DRUID);
			int before = game.Player1.RemainingMana;

			CardPlayTestHelper.PlayFromHand(game, "GDB_883");

			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, minion => Assert.Equal(2, minion.Card.Cost));
			Assert.Equal(before - 4 + 2, game.Player1.RemainingMana);
		}

		[Fact]
		public void DeepminerBrann_EnablesDoubleBattlecriesOnlyForSingletonDecks()
		{
			Game singleton = Started("CS2_182","CS2_120","CS2_172");
			CardPlayTestHelper.ClearDeck(singleton.Player1);
			CardPlayTestHelper.Deck(singleton.Player1, "CS2_182", "CS2_120", "CS2_172");
			CardPlayTestHelper.PlayFromHand(singleton, "DEEP_020");
			CardPlayTestHelper.Deck(singleton.Player1, "CS2_182", "CS2_120", "CS2_172");
			int handBefore = singleton.Player1.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(singleton, "EX1_015");
			Assert.Equal(handBefore + 2, singleton.Player1.HandZone.Count);

			Game duplicate = Started("CS2_182","CS2_182");
			CardPlayTestHelper.ClearDeck(duplicate.Player1);
			CardPlayTestHelper.Deck(duplicate.Player1, "CS2_182", "CS2_182");
			CardPlayTestHelper.PlayFromHand(duplicate, "DEEP_020");
			CardPlayTestHelper.Deck(duplicate.Player1, "CS2_182", "CS2_182");
			int duplicateHand = duplicate.Player1.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(duplicate, "EX1_015");
			Assert.Equal(duplicateHand + 1, duplicate.Player1.HandZone.Count);
		}

		[Fact]
		public void DoctorHollidae_EquipsTheFrogStaffOnlyForSingletonDecks()
		{
			Game game = Started("CS2_182","CS2_120","CS2_172");
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_172");
			CardPlayTestHelper.PlayFromHand(game, "WW_010");
			Assert.Equal("WW_010t", game.Player1.Hero.Weapon.Card.Id);

			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_201");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, enemy);

			Minion frog = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "WW_010hexfrog");
			Assert.Equal(1, frog.AttackDamage);
			Assert.Equal(1, frog.BaseHealth);
			Assert.True(frog.HasTaunt);
		}

		[Fact]
		public void Omen_DeathrattleUsesTheNumberOfItsAttacks()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion omen = FixtureGameBuilder.PlayMinion(game, "EDR_421");
			Refill(game);
			CardPlayTestHelper.Attack(game, omen, enemy);
			Assert.Equal(2, omen[GameTag.TAG_SCRIPT_DATA_NUM_1]);

			FixtureGameBuilder.Kill(game, omen);
			Assert.True(enemy.ToBeDestroyed || enemy.Health <= 0);
		}

		[Fact]
		public void MerryMoonkin_GainsOneArmorPlusOnePerFriendlyWisp()
		{
			Game game = NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.Board(game.Player1, "CS2_231");
			FixtureGameBuilder.PlayMinion(game, "EDR_940");
			int armor = game.Player1.Hero.Armor;

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(armor + 3, game.Player1.Hero.Armor);
		}

		[Fact]
		public void DiscoMaul_DeathrattleKeepsItsBaseBonusAndAddsPlayedMinions()
		{
			Game game = NewGame(CardClass.PALADIN);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_201");
			CardPlayTestHelper.PlayFromHand(game, "ETC_317");
			Minion ally = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			int attack = ally.AttackDamage;
			int maxHealth = ally.BaseHealth;
			Assert.Equal("ETC_317", game.Player1.Hero.Weapon.Card.Id);

			game.Player1.Hero.Weapon.Durability = 1;
			CardPlayTestHelper.Attack(game, game.Player1.Hero, enemy);

			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal(attack + 2, ally.AttackDamage);
			Assert.Equal(maxHealth + 2, ally.BaseHealth);
		}

		[Fact]
		public void ChaoticTendril_ImprovesFutureTendrilsSequentially()
		{
			Game game = NewGame(CardClass.MAGE);

			FixtureGameBuilder.PlayMinion(game, "YOG_514");
			Assert.Equal(1, game.Player1[(GameTag)90220]);
			FixtureGameBuilder.PlayMinion(game, "YOG_514");
			Assert.Equal(2, game.Player1[(GameTag)90220]);
		}

		[Fact]
		public void Skarr_UsesTheNumberOfPreviousConsecutiveElementalTurns()
		{
			Game game = NewGame(CardClass.SHAMAN);
			int enemyHealth = game.Player2.Hero.Health;
			CardPlayTestHelper.PlayFromHand(game, "AT_092");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "AT_092");
			CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.PlayFromHand(game, "WW_026");

			Assert.Equal(enemyHealth - 3, game.Player2.Hero.Health);
		}

		[Fact]
		public void ArrivalOfTheOldGods_DrawsMinionsAndRestrictsTheTurnToMinions()
		{
			Game game = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_029", "CS2_120");

			CardPlayTestHelper.PlayFromHand(game, "BE_EVENT_100");

			Assert.Equal(2, game.Player1.HandZone.Count(p => p.Card.Type == CardType.MINION));
			Assert.DoesNotContain(game.CurrentPlayer.Options(), option =>
				option.Source?.Card.Type == CardType.SPELL && option.Source.Card.Id != "BE_EVENT_100");
		}

		[Fact]
		public void EscapeArtist_DrawsThenEscapesAfterASurvivingAttack()
		{
			Game game = NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120");
			Minion escapeArtist = FixtureGameBuilder.PlayMinion(game, "JAIL_030");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_120");
            CardPlayTestHelper.PassRound(game);
			int handBefore = game.Player1.HandZone.Count;
			Refill(game);

			CardPlayTestHelper.Attack(game, escapeArtist, enemy);

			Assert.Same(game.Player1.SetasideZone, escapeArtist.Zone);
			Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
		}

		[Fact]
		public void HungeringAncient_EatsADeckMinionAndReturnsItFromDeathrattle()
		{
			Game game = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120");
			Minion ancient = FixtureGameBuilder.PlayMinion(game, "EDR_494");
			CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);

			Assert.True(ancient.AttackDamage > ancient.Card[GameTag.ATK] || ancient.Health > ancient.Card[GameTag.HEALTH]);
			FixtureGameBuilder.Kill(game, ancient);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_182");
		}

		[Fact]
		public void HungeringAncient_ReturnsEveryMinionItAte()
		{
			Game game = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_172");
			Minion ancient = FixtureGameBuilder.PlayMinion(game, "EDR_494");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			string[] captured = ancient.AppliedEnchantments
				.Where(e => e.Card.Id == "EDR_494e" && e.CapturedCard != null)
				.Select(e => e.CapturedCard.Id)
				.ToArray();
			Assert.Equal(2, captured.Length);
            CardPlayTestHelper.EndTurn(game);
            Refill(game);
            FixtureGameBuilder.Kill(game, ancient);
            foreach(string id in captured) Assert.Contains(game.Player1.HandZone,p=>p.Card.Id==id);
		}

		[Fact]
		public void LifesavingAura_AddsASunscreenAtEndOfTurn()
		{
			Game game = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "VAC_922");

			CardPlayTestHelper.EndTurn(game);

			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "VAC_917t");
		}

		[Fact]
		public void LifesavingAura_ExpiresAfterThreeOwnTurns_AndSunscreenBuffPersists()
		{
			Game game = NewGame(CardClass.PALADIN);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "VAC_922");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			int baseAttack = target.AttackDamage;
			IPlayable sunscreen = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "VAC_917t");

			CardPlayTestHelper.Play(game, sunscreen, target);
			Assert.Equal(baseAttack + 1, target.AttackDamage);

			CardPlayTestHelper.PassRound(game);
			Assert.Equal(baseAttack + 1, target.AttackDamage);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(baseAttack + 1, target.AttackDamage);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(baseAttack + 1, target.AttackDamage);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "VAC_917t"));
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "VAC_917t"));
		}

		[Fact]
		public void LotusTroublemaker_ShootsOncePlusEachTwoManaCardPlayedWhileHeld()
		{
			Game game = NewGame(CardClass.ROGUE);
			IPlayable troublemaker = CardPlayTestHelper.Hand(game, "JAIL_470");
			CardPlayTestHelper.Hand(game, "CS2_120");
			CardPlayTestHelper.Hand(game, "CS2_172");

			CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "CS2_172");
			Assert.Equal(2, troublemaker[(GameTag)90221]);

			int health = game.Player2.Hero.Health;
			CardPlayTestHelper.Play(game, troublemaker);

			Assert.Equal(health - 3, game.Player2.Hero.Health);
		}

		[Fact]
		public void ReanimatedPterrordax_PaysFiveCorpsesInsteadOfMana()
		{
			Game game = NewGame(CardClass.DEATHKNIGHT);
			game.Player1[GameTag.CORPSES] = 5;
			int mana = game.Player1.RemainingMana;

			IPlayable pterrordax = CardPlayTestHelper.Hand(game, "TLC_436");
			CardPlayTestHelper.Play(game, pterrordax);

			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "TLC_436");
			Assert.Equal(0, game.Player1.Corpses);
			Assert.Equal(mana, game.Player1.RemainingMana);
		}

		[Fact]
		public void EliteTaurenChampion_FinaleStartsRockDuelAndExplodesIfManaRemains()
		{
			Game game = NewGame(CardClass.MAGE);
			game.Player1.UsedMana = 5;

			CardPlayTestHelper.PlayFromHand(game, "JAM_037");
			Assert.Contains(game.Player1.HandZone,p=>p.Card.Id=="JAM_037t");

			game.Player1.UsedMana = 0;
			int health = game.Player1.Hero.Health;
			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(health - 8, game.Player1.Hero.Health);
			Assert.Null(game.Player1.Hero.Weapon);
		}

		[Fact]
		public void FightOverMe_OffersTwoEnemyChoices_AndAddsCopiesOfDeadMinions()
		{
			Game game = NewGame(CardClass.PRIEST);
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_172");
			first.Damage = 2;

			CardPlayTestHelper.PlayFromHand(game, "ETC_316");
			Assert.NotNull(game.Player1.Choice);
			CardPlayTestHelper.Pick(game, 0);
			Assert.NotNull(game.Player1.Choice);
			CardPlayTestHelper.Pick(game, 0);

			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == first.Card.Id);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == second.Card.Id);
		}

		[Fact]
		public void ChaosGazer_CursesAPlayableOpponentHandCard()
		{
			Game game = NewGame(CardClass.WARLOCK);
			IPlayable opponentCard = CardPlayTestHelper.Hand(game, "CS2_120", game.Player2);

			CardPlayTestHelper.PlayFromHand(game, "YOD_027");

			Assert.NotEqual(0, opponentCard[(GameTag)90217]);
		}

		[Fact]
		public void ContrabandStash_ReplaysAnOtherClassSpellFromPlayHistory()
		{
			Game game = NewGame(CardClass.ROGUE);
			int enemyHealth = game.Player2.Hero.Health;
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero); // Mage Fireball, other class.
			Refill(game);

			CardPlayTestHelper.PlayFromHand(game, "AV_405");

			Assert.Equal(48,game.Player1.Hero.Health+game.Player2.Hero.Health);
		}

		[Fact]
		public void ContrabandStash_ReplaysAnOtherClassMinionFromPlayHistory()
		{
			Game game = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CS2_033"); // Mage Water Elemental.
			Refill(game);

			CardPlayTestHelper.PlayFromHand(game, "AV_405");

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_033"));
		}
	}
}
