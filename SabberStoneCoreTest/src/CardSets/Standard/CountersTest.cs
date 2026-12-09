// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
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
	/// family A: counters, history and cost (Heartroot Stones, Prize Plunderer, Endbringer Umbra,
	/// Manifested Timeways, Shadow of Demise, Fetid Devourer, Amulet of Undying, Devious Coyote, Hot Coals,
	/// Prescient Slitherdrake, Flash of Lightning, Cult Neophyte, Storage Scuffle).
	/// Public path: Options() -> Game.Process(); explicit decks, empty hands, 10 mana (FixtureGameBuilder fixture).
	/// </summary>
	public class CountersTest
	{
		private const string Yeti = "CS2_182";            // Chillwind Yeti 4/5
		private const string LeperGnome = "EX1_029";      // Deathrattle: 2 damage to the enemy hero
		private const string Coin = "GAME_005";
		private const string Fireball = "CS2_029";        // 4 mana, 6 damage
		private const string Frostbolt = "CS2_024";        // 2 mana, 3 damage to a character

		private static int Cost(Game g, IPlayable p)
		{
			g.AuraUpdate();
			return p.Cost;
		}

		private static void Refill(Game g) => g.CurrentPlayer.UsedMana = 0;

		private static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST)
		{
			Game g = FixtureGameBuilder.NewGame(p1, p2);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 20).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 20).ToArray());
			return g;
		}

		/// <summary>Plays a minion and removes it through Naturalize: the minion ends in the graveyard.</summary>
		private static void Bury(Game g, string id)
		{
			Minion m = CardPlayTestHelper.Board(g.CurrentPlayer, id);
			FixtureGameBuilder.Kill(g, m);
		}

		private static Minion Board(Game g, string id, Controller c = null) => CardPlayTestHelper.Board(c ?? g.CurrentPlayer, id);

		// ---------------- MEND_043 Heartroot Stones ----------------

		[Fact]
		public void HeartrootStones_NoMinionLastTurn_DrawsAndGainsArmorTwice()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, "MEND_043");
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.Equal(18, g.Player1.DeckZone.Count);
			Assert.Equal(6, g.Player1.Hero.Armor);
		}

		[Fact]
		public void HeartrootStones_MinionPlayedLastTurn_OnlyOnce()
		{
			Game g = NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(g, Yeti);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(3, g.Turn);
			int hand = g.Player1.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(g, "MEND_043");
			Assert.Equal(hand + 1, g.Player1.HandZone.Count);
			Assert.Equal(3, g.Player1.Hero.Armor);
		}

		[Fact]
		public void HeartrootStones_OnlyTheOpponentPlayedAMinion_StillTwice()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.EndTurn(g);
			FixtureGameBuilder.PlayMinion(g, Yeti);
			CardPlayTestHelper.EndTurn(g);
			int hand = g.Player1.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(g, "MEND_043");
			Assert.Equal(hand + 2, g.Player1.HandZone.Count);
			Assert.Equal(6, g.Player1.Hero.Armor);
		}

		// ---------------- DMF_519 Prize Plunderer ----------------

		[Fact]
		public void PrizePlunderer_ComboAfterTwoOtherCards_DealsTwoDamageToTheChosenMinion()
		{
			Game g = NewGame(CardClass.ROGUE);
			Minion enemy = Board(g, Yeti, g.Player2);
			Minion other = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, Coin);
			FixtureGameBuilder.PlayMinion(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "DMF_519", enemy);
			Assert.Equal(2, enemy.Damage);
			Assert.Equal(0, other.Damage);
		}

		[Fact]
		public void PrizePlunderer_FirstCardOfTheTurn_HasNoComboTarget()
		{
			Game g = NewGame(CardClass.ROGUE);
			Minion enemy = Board(g, Yeti, g.Player2);
			IPlayable plunderer = CardPlayTestHelper.Hand(g, "DMF_519");
			Assert.Null(CardPlayTestHelper.PlayOption(g, plunderer, enemy));
			CardPlayTestHelper.Play(g, plunderer);
			Assert.Equal(0, enemy.Damage);
		}

		// ---------------- TLC_106 Endbringer Umbra ----------------

		private static void BuryGnomes(Game g, int count)
		{
			for (int i = 0; i < count; i++)
			{
				Refill(g);
				Bury(g, LeperGnome);
			}
			Refill(g);
		}

		[Fact]
		public void EndbringerUmbra_SixDeadDeathrattleMinions_TriggersExactlyFive()
		{
			Game g = NewGame();
			BuryGnomes(g, 6);
			Assert.Equal(12, g.Player2.Hero.Damage); // the six Deathrattles of the burial itself
			g.Player2.Hero.Damage = 0;
			FixtureGameBuilder.PlayMinion(g, "TLC_106");
			Assert.Equal(10, g.Player2.Hero.Damage);
		}

		[Fact]
		public void EndbringerUmbra_ThreeDeadDeathrattleMinionsAndAVanillaOne_TriggersOnlyTheDeathrattles()
		{
			Game g = NewGame();
			BuryGnomes(g, 3);
			Bury(g, Yeti);
			Refill(g);
			g.Player2.Hero.Damage = 0;
			FixtureGameBuilder.PlayMinion(g, "TLC_106");
			Assert.Equal(6, g.Player2.Hero.Damage);
		}

		[Fact]
		public void EndbringerUmbra_EnemyMinionsThatDied_DoNotCount()
		{
			Game g = NewGame();
			Minion foe = Board(g, LeperGnome, g.Player2);
			FixtureGameBuilder.Kill(g, foe);
			Assert.Equal(2, g.Player1.Hero.Damage); // the enemy Deathrattle itself
			g.Player1.Hero.Damage = 0;
			Refill(g);
			FixtureGameBuilder.PlayMinion(g, "TLC_106");
			Assert.Equal(0, g.Player2.Hero.Damage);
			Assert.Equal(0, g.Player1.Hero.Damage);
		}

		// ---------------- TIME_019 Manifested Timeways ----------------

		private const string AccelerationAura = "END_011"; // Paladin Aura spell, Lasts 3 turns

		[Fact]
		public void ManifestedTimeways_WithAnActiveAuraSpell_DealsThreeToAllEnemies()
		{
			Game g = NewGame(CardClass.PALADIN);
			Minion enemy = Board(g, Yeti, g.Player2);
			Minion own = Board(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, AccelerationAura);
			FixtureGameBuilder.PlayMinion(g, "TIME_019");
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(3, g.Player2.Hero.Damage);
			Assert.Equal(0, own.Damage);
			Assert.Equal(0, g.Player1.Hero.Damage);
		}

		[Fact]
		public void ManifestedTimeways_AuraStillActiveOnItsThirdTurn_ButNotAfterItExpired()
		{
			Game g = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(g, AccelerationAura);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PassRound(g);
			Minion first = Board(g, Yeti, g.Player2);
			Refill(g);
			FixtureGameBuilder.PlayMinion(g, "TIME_019");
			Assert.Equal(3, first.Damage);

			CardPlayTestHelper.PassRound(g);
			Minion second = Board(g, Yeti, g.Player2);
			Refill(g);
			FixtureGameBuilder.PlayMinion(g, "TIME_019");
			Assert.Equal(0, second.Damage);
		}

		[Fact]
		public void ManifestedTimeways_OpponentsAura_DoesNotCount()
		{
			Game g = NewGame(CardClass.PALADIN, CardClass.PALADIN);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, AccelerationAura);
			CardPlayTestHelper.EndTurn(g);
			Minion enemy = Board(g, Yeti, g.Player2);
			FixtureGameBuilder.PlayMinion(g, "TIME_019");
			Assert.Equal(0, enemy.Damage);
		}

		// Replays (40 blocks) never show a board minion with the Aura mechanic without an Aura spell, so they do not
		// decide this case; the card text says "Aura", which is the spell, hence nothing happens.
		[Fact]
		public void ManifestedTimeways_AuraMinionButNoAuraSpell_DealsNothing()
		{
			Game g = NewGame(CardClass.PALADIN);
			Board(g, "CS2_222"); // Stormwind Champion
			Minion enemy = Board(g, Yeti, g.Player2);
			FixtureGameBuilder.PlayMinion(g, "TIME_019");
			Assert.Equal(0, enemy.Damage);
			Assert.Equal(0, g.Player2.Hero.Damage);
		}

		// ---------------- RLK_567 Shadow of Demise ----------------

		[Fact]
		public void ShadowOfDemise_EachSpellCast_TransformsItIntoACopyOfThatSpell()
		{
			Game g = NewGame(CardClass.ROGUE);
			IPlayable shadow = CardPlayTestHelper.Hand(g, "RLK_567");
			Minion enemy = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, Fireball, enemy);
			Assert.Equal(Fireball, shadow.Card.Id);
			Assert.Contains(shadow, g.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(g, Coin);
			Assert.Equal(Coin, shadow.Card.Id);
			Assert.Contains(shadow, g.Player1.HandZone);
		}

		[Fact]
		public void ShadowOfDemise_OpponentsSpell_DoesNotTransformIt()
		{
			Game g = NewGame(CardClass.ROGUE);
			IPlayable shadow = CardPlayTestHelper.Hand(g, "RLK_567");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, Coin);
			Assert.Equal("RLK_567", shadow.Card.Id);
		}

		// ---------------- BE_781 Fetid Devourer ----------------

		private const string DeathMetalKnight = "CORE_ETC_523"; // Blood 2 minion
		private const string Deathwhisper = "RLK_713";          // Frost 3 minion
		private const string Necromancer = "RLK_061";           // Unholy 2 minion
		private const string Harbinger = "RLK_511";             // Frost 1 minion

		[Fact]
		public void FetidDevourer_BloodRuneCard_BecomesTheDestroyTwoForm_AndDestroysTheTargetAndOneMore()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			IPlayable devourer = CardPlayTestHelper.Hand(g, "BE_781");
			CardPlayTestHelper.PlayFromHand(g, DeathMetalKnight);
			Assert.Equal("BE_781t3", devourer.Card.Id);
			Refill(g);
			var foes = new[] { Board(g, Yeti, g.Player2), Board(g, Yeti, g.Player2), Board(g, Yeti, g.Player2), Board(g, Yeti, g.Player2) };
			CardPlayTestHelper.Play(g, devourer, foes[1]);
			Assert.Equal(2, g.Player2.BoardZone.Count);
			Assert.DoesNotContain(foes[1], g.Player2.BoardZone);
		}

		[Fact]
		public void FetidDevourer_FrostRuneCard_DrawsThreeCardsThatCostThreeLess()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			IPlayable devourer = CardPlayTestHelper.Hand(g, "BE_781");
			CardPlayTestHelper.PlayFromHand(g, Deathwhisper);
			Assert.Equal("BE_781t7", devourer.Card.Id);
			Refill(g);
			CardPlayTestHelper.Play(g, devourer);
			Assert.Equal(3, g.Player1.HandZone.Count);
			g.AuraUpdate();
			Assert.All(g.Player1.HandZone, p => Assert.Equal(1, p.Cost));
		}

		[Fact]
		public void FetidDevourer_UnholyRuneCard_SummonsTwoSixCostMinions()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			IPlayable devourer = CardPlayTestHelper.Hand(g, "BE_781");
			CardPlayTestHelper.PlayFromHand(g, Necromancer);
			Assert.Equal("BE_781t9", devourer.Card.Id);
			Refill(g);
			var summoned = g.Player1.BoardZone.ToList();
			CardPlayTestHelper.Play(g, devourer);
			List<Minion> fresh = g.Player1.BoardZone.Where(m => !summoned.Contains(m) && m.Card.Id != "BE_781t9").ToList();
			Assert.Equal(2, fresh.Count);
			Assert.All(fresh, m => Assert.Equal(6, m.Card.Cost));
		}

		[Fact]
		public void FetidDevourer_EveryRuneCardChangesTheFormAgain_NotCumulatively()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			IPlayable devourer = CardPlayTestHelper.Hand(g, "BE_781");
			CardPlayTestHelper.PlayFromHand(g, DeathMetalKnight);
			Assert.Equal("BE_781t3", devourer.Card.Id);
			CardPlayTestHelper.PlayFromHand(g, Harbinger);
			Assert.Equal("BE_781t5", devourer.Card.Id);
		}

		[Fact]
		public void FetidDevourer_CardWithoutRunes_LeavesItAlone()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			IPlayable devourer = CardPlayTestHelper.Hand(g, "BE_781");
			CardPlayTestHelper.PlayFromHand(g, Yeti);
			Assert.Equal("BE_781", devourer.Card.Id);
		}

		[Fact]
		public void FetidDevourer_OpponentsRuneCard_LeavesItAlone()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT, CardClass.DEATHKNIGHT);
			IPlayable devourer = CardPlayTestHelper.Hand(g, "BE_781");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, DeathMetalKnight);
			Assert.Equal("BE_781", devourer.Card.Id);
		}

		// ---------------- DED_512 Amulet of Undying ----------------

		[Fact]
		public void AmuletOfUndying_Untraded_ResurrectsOneDeathrattleMinion()
		{
			Game g = NewGame(CardClass.PRIEST);
			BuryGnomes(g, 3);
			Bury(g, Yeti);
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, "DED_512");
			Assert.Equal(LeperGnome, Assert.Single(g.Player1.BoardZone).Card.Id);
		}

		[Fact]
		public void AmuletOfUndying_AfterATrade_ResurrectsTwo()
		{
			Game g = NewGame(CardClass.PRIEST);
			BuryGnomes(g, 3);
			CardPlayTestHelper.Deck(g.Player1, Yeti);
			IPlayable amulet = CardPlayTestHelper.Hand(g, "DED_512");
			PlayerTask trade = g.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(o.Source, amulet));
			Assert.NotNull(trade);
			Assert.True(g.Process(trade));
			Assert.Contains(amulet, g.Player1.DeckZone);
			CardPlayTestHelper.PassRound(g);
			Assert.Contains(amulet, g.Player1.HandZone);
			CardPlayTestHelper.Play(g, amulet);
			Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id == LeperGnome));
		}

		[Fact]
		public void AmuletOfUndying_NoDeathrattleMinionDied_DoesNothing()
		{
			Game g = NewGame(CardClass.PRIEST);
			Bury(g, Yeti);
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, "DED_512");
			Assert.Empty(g.Player1.BoardZone);
		}

		// ---------------- TIME_047 Devious Coyote ----------------

		[Fact]
		public void DiviousCoyote_CostsOneLessForEachTimeTheEnemyHeroTookDamageThisTurn()
		{
			Game g = NewGame();
			IPlayable coyote = CardPlayTestHelper.Hand(g, "TIME_047");
			Assert.Equal(5, Cost(g, coyote));
			CardPlayTestHelper.PlayFromHand(g, Frostbolt, g.Player2.Hero);
			Assert.Equal(4, Cost(g, coyote));
			CardPlayTestHelper.PlayFromHand(g, Frostbolt, g.Player2.Hero);
			Assert.Equal(3, Cost(g, coyote));
			Assert.Equal(4, g.Player1.UsedMana);
			CardPlayTestHelper.Play(g, coyote);
			Assert.Equal(7, g.Player1.UsedMana);
		}

		[Fact]
		public void DiviousCoyote_CountsHitsNotDamage()
		{
			Game g = NewGame();
			IPlayable coyote = CardPlayTestHelper.Hand(g, "TIME_047");
			CardPlayTestHelper.PlayFromHand(g, Fireball, g.Player2.Hero);
			Assert.Equal(6, g.Player2.Hero.Damage);
			Assert.Equal(4, Cost(g, coyote));
		}

		[Fact]
		public void DiviousCoyote_DamageSoakedUpByArmorDoesNotCount_ButDamageThroughItDoes()
		{
			Game g = NewGame();
			g.Player2.Hero.Armor = 3;
			IPlayable coyote = CardPlayTestHelper.Hand(g, "TIME_047");
			CardPlayTestHelper.UseHeroPower(g, g.Player2.Hero);
			Assert.Equal(0, g.Player2.Hero.Damage);
			Assert.Equal(5, Cost(g, coyote));
			CardPlayTestHelper.PlayFromHand(g, Fireball, g.Player2.Hero);
			Assert.Equal(4, Cost(g, coyote));
		}

		[Fact]
		public void DiviousCoyote_OnlyThisTurnAndOnlyTheEnemyHero()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, Fireball, g.Player1.Hero);
			IPlayable coyote = CardPlayTestHelper.Hand(g, "TIME_047");
			Assert.Equal(5, Cost(g, coyote));
			CardPlayTestHelper.PlayFromHand(g, Frostbolt, g.Player2.Hero);
			Assert.Equal(4, Cost(g, coyote));
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(5, Cost(g, coyote));
		}

		[Fact]
		public void DiviousCoyote_CounterIsIsolatedBetweenAGameAndItsClone()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, Frostbolt, g.Player2.Hero);
			Game clone = g.Clone();
			IPlayable coyote = CardPlayTestHelper.Hand(clone, "TIME_047");
			Assert.Equal(4, Cost(clone, coyote));
			CardPlayTestHelper.PlayFromHand(clone, Frostbolt, clone.Player2.Hero);
			Assert.Equal(3, Cost(clone, coyote));

			IPlayable original = CardPlayTestHelper.Hand(g, "TIME_047");
			Assert.Equal(4, Cost(g, original));
			CardPlayTestHelper.PlayFromHand(g, Frostbolt, g.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(g, Frostbolt, g.Player2.Hero);
			Assert.Equal(2, Cost(g, original));
			Assert.Equal(3, Cost(clone, coyote));
		}

		// ---------------- VAC_414 Hot Coals ----------------

		[Fact]
		public void HotCoals_HeroUndamaged_DealsTwoToAllEnemies()
		{
			Game g = NewGame(CardClass.PRIEST);
			Minion enemy = Board(g, Yeti, g.Player2);
			Minion own = Board(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "VAC_414");
			Assert.Equal(2, enemy.Damage);
			Assert.Equal(2, g.Player2.Hero.Damage);
			Assert.Equal(0, own.Damage);
			Assert.Equal(0, g.Player1.Hero.Damage);
		}

		[Fact]
		public void HotCoals_HeroDamagedThisTurn_DealsOneMoreInASecondPass()
		{
			Game g = NewGame(CardClass.PRIEST);
			Minion enemy = Board(g, Yeti, g.Player2);
			Minion squire = Board(g, "EX1_008", g.Player2); // Argent Squire 1/1 Divine Shield
			CardPlayTestHelper.PlayFromHand(g, Fireball, g.Player1.Hero);
			CardPlayTestHelper.PlayFromHand(g, "VAC_414");
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(3, g.Player2.Hero.Damage);
			Assert.True(squire.Zone is GraveyardZone, "the first pass pops the shield, the second one kills");
		}

		[Fact]
		public void HotCoals_HeroDamagedOnlyOnTheOpponentsTurn_DealsTwo()
		{
			Game g = NewGame(CardClass.PRIEST);
			CardPlayTestHelper.EndTurn(g);
			Minion attacker = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.Attack(g, attacker, g.Player1.Hero);
			Assert.Equal(4, g.Player1.Hero.Damage);
			CardPlayTestHelper.EndTurn(g);
			Minion enemy = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "VAC_414");
			Assert.Equal(2, enemy.Damage);
			Assert.Equal(2, g.Player2.Hero.Damage);
		}

		// ---------------- END_033 Prescient Slitherdrake ----------------

		[Fact]
		public void PrescientSlitherdrake_HoldingAnotherDragon_CostsThreeLess()
		{
			Game g = NewGame();
			IPlayable drake = CardPlayTestHelper.Hand(g, "END_033");
			Assert.Equal(7, Cost(g, drake));
			CardPlayTestHelper.Hand(g, "NEW1_023"); // Faerie Dragon
			Assert.Equal(4, Cost(g, drake));
			CardPlayTestHelper.Play(g, drake);
			Assert.Equal(4, g.Player1.UsedMana);
		}

		[Fact]
		public void PrescientSlitherdrake_DragonOnlyInTheDeckOrNoDragon_CostsFull()
		{
			Game g = NewGame();
			CardPlayTestHelper.Deck(g.Player1, "NEW1_023", Yeti);
			IPlayable drake = CardPlayTestHelper.Hand(g, "END_033");
			CardPlayTestHelper.Hand(g, Yeti);
			Assert.Equal(7, Cost(g, drake));
		}

		[Fact]
		public void PrescientSlitherdrake_IsElusive()
		{
			Game g = NewGame();
			Minion drake = (Minion)CardPlayTestHelper.PlayFromHand(g, "END_033");
			CardPlayTestHelper.EndTurn(g);
			IPlayable fire = CardPlayTestHelper.Hand(g, Fireball, g.Player2);
			Assert.Null(CardPlayTestHelper.PlayOption(g, fire, drake));
		}

		// ---------------- TTN_830 Flash of Lightning ----------------

		private const string Devolve = "CFM_696"; // Nature spell, 2 mana

		[Fact]
		public void FlashOfLightning_DrawsAndDiscountsNatureSpellsOnlyOnTheNextTurn()
		{
			Game g = NewGame(CardClass.SHAMAN);
			IPlayable nature = CardPlayTestHelper.Hand(g, Devolve);
			IPlayable fire = CardPlayTestHelper.Hand(g, Fireball);
			CardPlayTestHelper.PlayFromHand(g, "TTN_830");
			Assert.Equal(1, g.Player1.HandZone.Count(p => p != nature && p != fire));
			Assert.Equal(2, Cost(g, nature));
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(1, Cost(g, nature));
			Assert.Equal(4, Cost(g, fire));
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(2, Cost(g, nature));
		}

		[Fact]
		public void FlashOfLightning_TwoCasts_StackTheDiscount()
		{
			Game g = NewGame(CardClass.SHAMAN);
			IPlayable nature = CardPlayTestHelper.Hand(g, Devolve);
			CardPlayTestHelper.PlayFromHand(g, "TTN_830");
			CardPlayTestHelper.PlayFromHand(g, "TTN_830");
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(0, Cost(g, nature));
		}

		// ---------------- SCH_713 Cult Neophyte ----------------

		[Fact]
		public void CultNeophyte_OpponentsSpellsCostOneMoreOnlyOnTheirNextTurn()
		{
			Game g = NewGame();
			FixtureGameBuilder.PlayMinion(g, "SCH_713");
			CardPlayTestHelper.EndTurn(g);
			IPlayable spell = CardPlayTestHelper.Hand(g, Fireball, g.Player2);
			IPlayable minion = CardPlayTestHelper.Hand(g, Yeti, g.Player2);
			Assert.Equal(5, Cost(g, spell));
			Assert.Equal(4, Cost(g, minion));
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(4, Cost(g, spell));
		}

		[Fact]
		public void CultNeophyte_DoesNotTaxItsOwnersSpells()
		{
			Game g = NewGame();
			IPlayable own = CardPlayTestHelper.Hand(g, Fireball);
			FixtureGameBuilder.PlayMinion(g, "SCH_713");
			Assert.Equal(4, Cost(g, own));
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(4, Cost(g, own));
		}

		// ---------------- TLC_365 Storage Scuffle ----------------

		private static void Discover(Game g)
		{
			FixtureGameBuilder.PlayMinion(g, "LOE_029"); // Jeweled Scarab: Discover a 3-Cost card
			CardPlayTestHelper.Pick(g, 0);
		}

		[Fact]
		public void StorageScuffle_NoDiscoverThisTurn_CostsThree()
		{
			Game g = NewGame();
			Minion enemy = Board(g, Yeti, g.Player2);
			IPlayable scuffle = CardPlayTestHelper.Hand(g, "TLC_365");
			Assert.Equal(3, Cost(g, scuffle));
			CardPlayTestHelper.Play(g, scuffle, enemy);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(3, g.Player1.UsedMana);
		}

		[Fact]
		public void StorageScuffle_AfterADiscoverThisTurn_CostsNothing_AndThreeAgainOnTheNextTurn()
		{
			Game g = NewGame();
			Minion enemy = Board(g, Yeti, g.Player2);
			IPlayable scuffle = CardPlayTestHelper.Hand(g, "TLC_365");
			Discover(g);
			Assert.Equal(0, Cost(g, scuffle));
			int used = g.Player1.UsedMana;
			CardPlayTestHelper.Play(g, scuffle, enemy);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(used, g.Player1.UsedMana);

			IPlayable second = CardPlayTestHelper.Hand(g, "TLC_365");
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(3, Cost(g, second));
		}
	}
}
