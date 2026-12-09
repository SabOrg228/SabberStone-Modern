// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Checks cards with newly implemented effects through Options() and Game.Process.
	/// (CardPlayTestHelper/FixtureGameBuilder helpers); explicit decks and empty hands, 10 mana, Wild.
	/// </summary>
	public class QuarantinesTest
	{
		private static int Damage(ICharacter c) => c[GameTag.DAMAGE];

		private static void Fireball(Game g, ICharacter target) => CardPlayTestHelper.PlayFromHand(g, "CS2_029", target);

		private static void Moonfire(Game g, ICharacter target) => CardPlayTestHelper.PlayFromHand(g, "CS2_008", target);

		// ------------------------------------------------------------------
		// Battlecries, Deathrattles, simple spells
		// ------------------------------------------------------------------

		[Fact]
		public void ShadowhoofSlayer_GivesHeroOneAttackThisTurn()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			FixtureGameBuilder.PlayMinion(g, "BT_142");
			Assert.Equal(1, g.Player1.Hero.AttackDamage);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(0, g.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void StormwindFreebooter_GivesHeroTwoAttackThisTurn()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(g, "SW_093");
			Assert.Equal(2, g.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void HumongousOwl_DeathrattleDealsEightToARandomEnemy()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion owl = FixtureGameBuilder.PlayMinion(g, "AV_704");
			FixtureGameBuilder.Kill(g, owl);
			Assert.Equal(8, Damage(g.Player2.Hero));
		}

		[Fact]
		public void MaskOfCThun_DealsTenSplitAmongEnemies()
		{
			Game g = FixtureGameBuilder.NewGame();
			IPlayable mask = CardPlayTestHelper.Hand(g, "DMF_103");
			Assert.Equal(7, mask.Cost);
			CardPlayTestHelper.Play(g, mask);
			Assert.Equal(10, Damage(g.Player2.Hero));
		}

		[Fact]
		public void PartnerAssignment_AddsTwoAndThreeCostBeasts()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, "SCH_606");
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.Equal(new[] { 2, 3 }, g.Player1.HandZone.Select(p => p.Card.Cost).ToArray());
			Assert.All(g.Player1.HandZone, p => Assert.True(p.Card.IsRace(Race.BEAST) && p.Card.Type == CardType.MINION));
		}

		[Fact]
		public void ContainmentUnit_DeathrattleSummonsAnEightCostMinion()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion unit = FixtureGameBuilder.PlayMinion(g, "TTN_700");
			FixtureGameBuilder.Kill(g, unit);
            RandomCostSummonAssertions.AssertRandomCostMinions(
                g.Player1.BoardZone.ToArray(), expectedCount: 1, cost: 8, "Containment Unit");
		}

		// Regression: (gates): Magnetic looked for TTN_700e, the enchantment is TTN_700e1.
		[Fact]
		public void ContainmentUnit_MagnetizesOntoAMech()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion mech = CardPlayTestHelper.Board(g.Player1, "BOT_445"); // Mecharoo 1/1 Mech
			IPlayable unit = CardPlayTestHelper.Hand(g, "TTN_700");
			var option = (SabberStoneCore.Tasks.PlayerTasks.PlayCardTask)g.CurrentPlayer.Options()
				.First(o => o is SabberStoneCore.Tasks.PlayerTasks.PlayCardTask p && p.Source == unit && p.ZonePosition == 0);
			g.Process(option);

			Assert.Equal(mech, Assert.Single(g.Player1.BoardZone));
			Assert.Equal(1 + 6, mech.AttackDamage);
			Assert.Equal(1 + 6, mech.Health);
			FixtureGameBuilder.Kill(g, mech);
			Assert.Contains(g.Player1.BoardZone, m => m.Card.Cost == 8);
		}

		// a recast spell that needs a target and has none fizzles instead of throwing.
		[Fact]
		public void GalacticProjectionOrb_RecastWithoutTarget_Fizzles()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion ogre = CardPlayTestHelper.Board(g.Player2, "CS2_200");
			CardPlayTestHelper.PlayFromHand(g, "UNG_955", ogre); // Meteor: 15 damage and 4 to adjacent
			Assert.Empty(g.Player2.BoardZone);
			int graveyard = g.Player1.GraveyardZone.Count;
			g.Player1.UsedMana = 0; // Meteor (6) + Orb (7) exceed one turn of 10 mana

			CardPlayTestHelper.PlayFromHand(g, "TOY_378");

			Assert.Equal(graveyard + 2, g.Player1.GraveyardZone.Count); // the Orb and the fizzled Meteor
			Assert.Equal(2, g.Player1.GraveyardZone.Count(p => p.Card.Id == "UNG_955"));
		}

		[Fact]
		public void CoverArtist_TransformsIntoAThreeThreeCopy()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion ogre = CardPlayTestHelper.Board(g.Player2, "CS2_200");
			IPlayable artist = CardPlayTestHelper.Hand(g, "ETC_110");
			CardPlayTestHelper.Play(g, artist, ogre);

			Minion copy = Assert.Single(g.Player1.BoardZone);
			Assert.Equal("CS2_200", copy.Card.Id);
			Assert.Equal(3, copy.AttackDamage);
			Assert.Equal(3, copy.Health);
			Assert.Equal(6, ogre.AttackDamage);
		}

		[Fact]
		public void ImpOster_TransformsIntoACopyOfAFriendlyImp()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion imp = CardPlayTestHelper.Board(g.Player1, "EX1_598");
			IPlayable oster = CardPlayTestHelper.Hand(g, "MAW_000");
			CardPlayTestHelper.Play(g, oster, imp);
			Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id == "EX1_598"));
		}

		[Fact]
		public void CaptainCrowley_SummonsTwoCannoneers_EachFiresTwice()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(g, "CAP_106");
			Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id == "CAP_107t"));
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(4, Damage(g.Player2.Hero));
		}

		[Fact]
		public void Cannoneer_WithoutCrowley_FiresOnce()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(g.Player1, "CAP_107t");
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(1, Damage(g.Player2.Hero));
		}

		// ------------------------------------------------------------------
		// Board-wide engine effects
		// ------------------------------------------------------------------

		[Fact]
		public void ChronoLordDeios_DoublesBattlecryDeathrattleAndHeroPower()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(g.Player1, "TIME_064");
			FixtureGameBuilder.PlayMinion(g, "BT_142");
			Assert.Equal(2, g.Player1.Hero.AttackDamage);

			CardPlayTestHelper.UseHeroPower(g, g.Player2.Hero);
			Assert.Equal(2, Damage(g.Player2.Hero));

			Minion owl = CardPlayTestHelper.Board(g.Player1, "AV_704");
			FixtureGameBuilder.Kill(g, owl);
			Assert.Equal(18, Damage(g.Player2.Hero));
		}

		[Fact]
		public void ChronoLordDeios_DoublesEndOfTurnEffects()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(g.Player1, "TIME_064");
			CardPlayTestHelper.Board(g.Player1, "CAP_107t");
			g.DeathProcessingAndAuraUpdate();
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(2, Damage(g.Player2.Hero));
		}

		[Fact]
		public void Deathwarden_StopsDeathrattlesOnBothSides()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(g.Player2, "YOP_012");
			Minion owl = CardPlayTestHelper.Board(g.Player1, "AV_704");
			FixtureGameBuilder.Kill(g, owl);
			Assert.Equal(0, Damage(g.Player2.Hero));
			Assert.Equal(0, Damage(g.Player1.Hero));
		}

		[Fact]
		public void Deathwarden_DyingTogether_StillStopsThePhasesDeathrattles()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(g.Player1, "YOP_012");
			CardPlayTestHelper.Board(g.Player1, "AV_704");
			CardPlayTestHelper.PlayFromHand(g, "CS2_062"); // Hellfire: 3 to all characters
			CardPlayTestHelper.PlayFromHand(g, "CS2_062");
			CardPlayTestHelper.PlayFromHand(g, "CS2_062");
			Assert.Empty(g.Player1.BoardZone);
			Assert.Equal(9, Damage(g.Player2.Hero));
		}

		[Fact]
		public void Deathwarden_Silenced_DeathrattlesTriggerAgain()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion warden = CardPlayTestHelper.Board(g.Player2, "YOP_012");
			CardPlayTestHelper.PlayFromHand(g, "EX1_332", warden); // Silence
			Minion owl = CardPlayTestHelper.Board(g.Player1, "AV_704");
			FixtureGameBuilder.Kill(g, owl);
			Assert.Equal(8, Damage(g.Player2.Hero) + Damage(warden));
		}

		[Fact]
		public void TorethTheUnbreaking_ShieldTakesThreeHits()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Board(g.Player1, "EDR_258");
			Minion squire = CardPlayTestHelper.Board(g.Player1, "EX1_008");
			Moonfire(g, squire);
			Assert.True(squire.HasDivineShield);
			Moonfire(g, squire);
			Assert.True(squire.HasDivineShield);
			Moonfire(g, squire);
			Assert.False(squire.HasDivineShield);
			Assert.Equal(0, Damage(squire));
			Moonfire(g, squire);
			Assert.True(squire.IsDead || squire.Zone is GraveyardZone);
		}

		[Fact]
		public void TorethTheUnbreaking_DoesNotHelpEnemyShields()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Board(g.Player2, "EDR_258");
			Minion squire = CardPlayTestHelper.Board(g.Player1, "EX1_008");
			Moonfire(g, squire);
			Assert.False(squire.HasDivineShield);
		}

		[Fact]
		public void Naralex_FirstDragonEachTurnCostsOne()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(g.Player1, "EDR_844");
			IPlayable first = CardPlayTestHelper.Hand(g, "EX1_563");
			IPlayable second = CardPlayTestHelper.Hand(g, "EX1_563");
			Assert.Equal(1, first.Cost);
			CardPlayTestHelper.Play(g, first);
			Assert.Equal(1, g.Player1.UsedMana);
			Assert.Equal(9, second.Cost);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(1, second.Cost);
		}

		[Fact]
		public void KaynSunfury_FriendlyAttacksIgnoreTaunt()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(g.Player2, "CS2_179"); // Sen'jin Shieldmasta, Taunt
			Minion kayn = FixtureGameBuilder.PlayMinion(g, "BT_187");
			CardPlayTestHelper.Attack(g, kayn, g.Player2.Hero);
			Assert.Equal(3, Damage(g.Player2.Hero));
		}

		[Fact]
		public void KaynSunfury_Core_SameRules()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(g.Player2, "CS2_179");
			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			CardPlayTestHelper.Board(g.Player1, "CORE_BT_187");
			CardPlayTestHelper.Attack(g, yeti, g.Player2.Hero);
			Assert.Equal(4, Damage(g.Player2.Hero));
		}

		[Fact]
		public void Taunt_StillBlocksWithoutKayn()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(g.Player2, "CS2_179");
			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			Assert.DoesNotContain(g.Player1.Options(), o => o.Source == yeti && o.Target == g.Player2.Hero);
		}

		[Fact]
		public void IdoOfTheThreshfleet_GivesAStayingSpell_WhichLeavesWithIdo()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion ido = FixtureGameBuilder.PlayMinion(g, "TLC_241");
			IPlayable spell = Assert.Single(g.Player1.HandZone);
			Assert.Equal("TLC_241t", spell.Card.Id);
			Assert.Equal(2, spell.Cost);

			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			CardPlayTestHelper.Play(g, spell, yeti);
			Assert.Equal(6, yeti.AttackDamage);
			Assert.Equal(7, yeti.Health);
			Assert.True(yeti.HasDivineShield);
			Assert.Equal("TLC_241t", Assert.Single(g.Player1.HandZone).Card.Id);

			FixtureGameBuilder.Kill(g, ido);
			Assert.True(ido.Zone is GraveyardZone);
			Assert.Empty(g.Player1.HandZone);
		}

		[Fact]
		public void Arachnathid_FriendlyMinionsArePoisonous()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(g.Player1, "JAIL_459");
			Minion wisp = CardPlayTestHelper.Board(g.Player1, "CS2_231");
			Minion ogre = CardPlayTestHelper.Board(g.Player2, "CS2_200");
			Assert.True(wisp.Poisonous);
			CardPlayTestHelper.Attack(g, wisp, ogre);
			Assert.True(ogre.Zone is GraveyardZone);
		}

		[Fact]
		public void ScaledLancer_AllEnemyMinionsHaveTaunt()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			Minion own = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			Minion lancer = FixtureGameBuilder.PlayMinion(g, "CATA_898");
			Assert.True(enemy.HasTaunt);
			Assert.False(own.HasTaunt);
			Minion later = CardPlayTestHelper.Board(g.Player2, "CS2_200");
			g.DeathProcessingAndAuraUpdate();
			Assert.True(later.HasTaunt);
			FixtureGameBuilder.Kill(g, lancer);
			Assert.False(enemy.HasTaunt);
		}

		[Fact]
		public void Murmur_BattlecryMinionsCostOneAndDieAfterPlay()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(g.Player1, "GDB_448");
			IPlayable freebooter = CardPlayTestHelper.Hand(g, "SW_093");
			IPlayable yeti = CardPlayTestHelper.Hand(g, "CS2_182");
			Assert.Equal(1, freebooter.Cost);
			Assert.Equal(4, yeti.Cost);
			CardPlayTestHelper.Play(g, freebooter);
			Assert.Equal(2, g.Player1.Hero.AttackDamage);
			Assert.True(freebooter.Zone is GraveyardZone);
			Assert.Single(g.Player1.BoardZone);
		}

		[Fact]
		public void BralmaSearstone_ElementalsDealOneExtra()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(g.Player1, "TLC_228");
			CardPlayTestHelper.PlayFromHand(g, "CS2_042", g.Player2.Hero); // Fire Elemental: Battlecry 4 damage (snapshot 255130)
			Assert.Equal(4 + 1, Damage(g.Player2.Hero));
		}

		[Theory]
		[InlineData("REV_837")]
		[InlineData("JAIL_890")]
		public void MinionTax_AllMinionsCostTwoMore(string id)
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(g.Player2, id);
			IPlayable yeti = CardPlayTestHelper.Hand(g, "CS2_182");
			IPlayable bolt = CardPlayTestHelper.Hand(g, "CS2_024");
			IPlayable enemyYeti = CardPlayTestHelper.Hand(g, "CS2_182", g.Player2);
			g.DeathProcessingAndAuraUpdate();
			Assert.Equal(6, yeti.Cost);
			Assert.Equal(2, bolt.Cost);
			Assert.Equal(6, enemyYeti.Cost);
		}

		[Fact]
		public void CustomsEnforcer_EnemyCreatedCardsCostTwoMore()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(g.Player2, "VAC_440");
			IPlayable created = CardPlayTestHelper.Hand(g, "CS2_182");
			Assert.Equal(6, created.Cost);
			CardPlayTestHelper.Deck(g.Player1);
			IPlayable own = CardPlayTestHelper.Hand(g, "CS2_182", g.Player2);
			Assert.Equal(4, own.Cost);
		}

		[Fact]
		public void Concierge_OtherClassCardsCostOneLess()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(g.Player1, "VAC_463");
			Assert.Equal(1, CardPlayTestHelper.Hand(g, "CS2_106").Cost); // Fiery War Axe, Warrior
			Assert.Equal(4, CardPlayTestHelper.Hand(g, "CS2_182").Cost);
			Assert.Equal(2, CardPlayTestHelper.Hand(g, "CS2_024").Cost);
		}

		[Fact]
		public void TaethelanBloodwatcher_CreatedCardsCostFourLess_NotBelowOne()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(g.Player1, "WW_430");
			Assert.Equal(1, CardPlayTestHelper.Hand(g, "CS2_182").Cost);
			Assert.Equal(2, CardPlayTestHelper.Hand(g, "CS2_200").Cost);
			Assert.Equal(3, CardPlayTestHelper.Hand(g, "CS2_032").Cost); // Flamestrike 7
		}

		// ------------------------------------------------------------------
		// Weapons
		// ------------------------------------------------------------------

		[Fact]
		public void RuneDagger_AfterHeroAttack_SpellDamagePlusOneThisTurn()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, "SCH_301");
			CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(g, "CS2_024", g.Player2.Hero);
			Assert.Equal(1 + 4, Damage(g.Player2.Hero));
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, "CS2_024", g.Player2.Hero);
			Assert.Equal(5 + 3, Damage(g.Player2.Hero));
		}

		[Fact]
		public void VolleyMaul_AfterHeroAttack_GetsSunscreen()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(g, "VAC_921");
			CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
			IPlayable sunscreen = Assert.Single(g.Player1.HandZone);
			Assert.Equal("VAC_917t", sunscreen.Card.Id);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			CardPlayTestHelper.Play(g, sunscreen, yeti);
			Assert.Equal(5, yeti.AttackDamage);
			Assert.Equal(7, yeti.Health);
		}

		[Fact]
		public void WarglaivesOfAzzinoth_AfterAttackingAMinion_HeroAttacksAgain()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(g, "BT_430");
			Minion ogre = CardPlayTestHelper.Board(g.Player2, "CS2_200");
			CardPlayTestHelper.Attack(g, g.Player1.Hero, ogre);
			CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
			Assert.Equal(3, Damage(g.Player2.Hero));
			Assert.DoesNotContain(g.Player1.Options(), o => o.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.HERO_ATTACK);
		}

		[Fact]
		public void TimberTambourine_FiveCostCardsAddAncients()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, "ETC_388");
			CardPlayTestHelper.PlayFromHand(g, "CS2_200");
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, "CS2_106"); // replacing the weapon destroys it
			Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id == "ETC_387bt"));
		}

		// ------------------------------------------------------------------
		// Secrets
		// ------------------------------------------------------------------

		private static Game SecretGame(string secret, CardClass cls, int seed = 251952)
		{
			Game g = FixtureGameBuilder.NewGame(cls, seed: seed);
			CardPlayTestHelper.PlayFromHand(g, secret);
			Assert.Single(g.Player1.SecretZone);
			return g;
		}

		[Fact]
		public void PackTactics_FriendlyMinionAttacked_SummonsThreeThreeCopy()
		{
			Game g = SecretGame("BT_203", CardClass.HUNTER);
			Minion ogre = CardPlayTestHelper.Board(g.Player1, "CS2_200");
			CardPlayTestHelper.EndTurn(g);
			Minion attacker = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.Attack(g, attacker, ogre);
			Minion copy = g.Player1.BoardZone.Single(m => m != ogre);
			Assert.Equal("CS2_200", copy.Card.Id);
			Assert.Equal(3, copy.AttackDamage);
			Assert.Equal(3, copy.Health);
			Assert.Empty(g.Player1.SecretZone);
		}

		[Fact]
		public void Reckoning_DestroysEnemyMinionAfterThreeOrMoreDamage()
		{
			Game g = SecretGame("CS3_016", CardClass.PALADIN);
			CardPlayTestHelper.EndTurn(g);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.Attack(g, yeti, g.Player1.Hero);
			Assert.True(yeti.Zone is GraveyardZone);
			Assert.Equal(4, Damage(g.Player1.Hero));
		}

		[Fact]
		public void Reckoning_IgnoresSmallHits()
		{
			Game g = SecretGame("CS3_016", CardClass.PALADIN);
			CardPlayTestHelper.EndTurn(g);
			Minion wisp = CardPlayTestHelper.Board(g.Player2, "CS2_231");
			CardPlayTestHelper.Attack(g, wisp, g.Player1.Hero);
			Assert.Equal(Zone.PLAY, wisp.Zone.Type);
			Assert.Single(g.Player1.SecretZone);
		}

		[Fact]
		public void HiddenMeaning_OpponentEndsWithNoMana_SummonsThreeCost()
		{
			Game g = SecretGame("JAM_003", CardClass.HUNTER);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, "CS2_200");
			CardPlayTestHelper.PlayFromHand(g, "CS2_182");
			Assert.Equal(0, g.Player2.RemainingMana);
			CardPlayTestHelper.EndTurn(g);
			Minion summoned = Assert.Single(g.Player1.BoardZone);
			Assert.Equal(3, summoned.Card.Cost);
		}

		[Fact]
		public void HiddenMeaning_ManaLeft_StaysHidden()
		{
			Game g = SecretGame("JAM_003", CardClass.HUNTER);
			CardPlayTestHelper.PassRound(g);
			Assert.Empty(g.Player1.BoardZone);
			Assert.Single(g.Player1.SecretZone);
		}

		[Fact]
		public void BargainBin_DrawsTheOtherTwoTypes()
		{
			Game g = SecretGame("MIS_105", CardClass.HUNTER);
			CardPlayTestHelper.Deck(g.Player1, "CS2_106", "CS2_024", "CS2_182");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.Clear(g.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(g, "CS2_231");
			Assert.Equal(new[] { CardType.SPELL, CardType.WEAPON },
				g.Player1.HandZone.Select(p => p.Card.Type).OrderBy(t => t).ToArray());
		}

		[Fact]
		public void Zombeees_FourZombeesAttackThePlayedMinion()
		{
			Game g = SecretGame("NX2_013", CardClass.HUNTER);
			CardPlayTestHelper.EndTurn(g);
			Minion yeti = (Minion)CardPlayTestHelper.PlayFromHand(g, "CS2_182");
			Assert.Equal(4, Damage(yeti));
			Assert.Empty(g.Player1.BoardZone);
			Assert.Empty(g.Player1.SecretZone);
		}

		[Fact]
		public void UntimelyDeath_MinionDiesTheTurnAfterPlay_IsResummoned()
		{
			Game g = SecretGame("TIME_620", CardClass.HUNTER);
			Minion yeti = FixtureGameBuilder.PlayMinion(g, "CS2_182");
			CardPlayTestHelper.EndTurn(g);
			Fireball(g, yeti);
			Minion back = Assert.Single(g.Player1.BoardZone);
			Assert.Equal("CS2_182", back.Card.Id);
			Assert.Equal(0, Damage(back));
		}

		[Fact]
		public void UntimelyDeath_SameTurnDeath_StaysHidden()
		{
			Game g = SecretGame("TIME_620", CardClass.HUNTER);
			Minion wisp = FixtureGameBuilder.PlayMinion(g, "CS2_231");
			Fireball(g, wisp);
			Assert.Empty(g.Player1.BoardZone);
			Assert.Single(g.Player1.SecretZone);
		}

		[Fact]
		public void AzeriteVein_CardPlayedTheTurnItEnteredHand_GivesZeroCostCopy()
		{
			Game g = SecretGame("WW_422", CardClass.MAGE);
			CardPlayTestHelper.Deck(g.Player2, "CS2_182");
			CardPlayTestHelper.EndTurn(g);
			IPlayable drawn = Assert.Single(g.Player2.HandZone);
			CardPlayTestHelper.Play(g, drawn);
			IPlayable copy = Assert.Single(g.Player1.HandZone);
			Assert.Equal("CS2_182", copy.Card.Id);
			Assert.Equal(0, copy.Cost);
		}

		[Fact]
		public void Shenanigans_SecondDrawOfTheTurnBecomesBanana()
		{
			Game g = SecretGame("YOP_017", CardClass.ROGUE);
			CardPlayTestHelper.Deck(g.Player2, "CS2_200", "CS2_200", "CS2_182");
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal("CS2_182", Assert.Single(g.Player2.HandZone).Card.Id);
			CardPlayTestHelper.PlayFromHand(g, "CS2_023"); // Arcane Intellect
			string[] hand = g.Player2.HandZone.Select(p => p.Card.Id).ToArray();
			Assert.Equal(new[] { "CS2_182", "EX1_014t", "CS2_200" }, hand);
			Assert.Empty(g.Player1.SecretZone);
		}

		[Fact]
		public void OhMyYogg_ReplacesTheSpellWithARandomOneOfTheSameCost()
		{
			// The replacement is a random spell of cost 2 from the full pool; the seed picks a roll that does not
			// spend Mana (adds Mossbinding, which spends all Mana by its own text).
			Game g = SecretGame("DMF_236", CardClass.PALADIN, 251953);
			CardPlayTestHelper.EndTurn(g);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			IPlayable bolt = CardPlayTestHelper.Hand(g, "CS2_024", g.Player2);
			CardPlayTestHelper.Play(g, bolt, yeti);
			Assert.Empty(g.Player1.SecretZone);
			Assert.False(yeti.IsFrozen && Damage(yeti) == 3);
			Assert.Equal(2, g.Player2.UsedMana);
		}

		// ------------------------------------------------------------------
		// Discover
		// ------------------------------------------------------------------

		[Fact]
		public void DeathsAdvance_FreezesAndDiscoversASpell()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(g, "CORE_CATA_009", yeti);
			Assert.True(yeti.IsFrozen);
			Card[] choices = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.Equal(CardType.SPELL, c.Type));
		}

		[Theory]
		[InlineData("RLK_066")]
		[InlineData("CORE_RLK_066")]
		public void Hematurge_SpendsCorpse_DiscoversBloodRuneCard(string id)
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			g.Player1.GainCorpses(1);
			FixtureGameBuilder.PlayMinion(g, id);
			Assert.Equal(0, g.Player1.Corpses);
			Card[] choices = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.True(c[GameTag.COST_BLOOD] > 0 && c.Class == CardClass.DEATHKNIGHT));
		}

		[Fact]
		public void Hematurge_NoCorpse_NoDiscover()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			FixtureGameBuilder.PlayMinion(g, "RLK_066");
			Assert.Null(g.Player1.Choice);
		}

		[Fact]
		public void SkeletonKey_OffersThreeSpellsAndARefresh()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "JAIL_319");
			Card[] first = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(4, first.Length);
			Assert.Equal("JAIL_319t", first[3].Id);
			Assert.All(first.Take(3), c => Assert.Equal(CardType.SPELL, c.Type));
			CardPlayTestHelper.Pick(g, 3);
			Card[] second = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(4, second.Length);
			Assert.Empty(g.Player1.HandZone);
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(second[0].Id, Assert.Single(g.Player1.HandZone).Card.Id);
			Assert.Null(g.Player1.Choice);
		}

		[Fact]
		public void PocketDimension_RepeatsUntilASpellIsSeenTwice()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "GDB_133");
			var seen = new HashSet<string>();
			bool repeated = false;
			int picks = 0;
			while (g.Player1.Choice != null && picks < 9)
			{
				Card[] choices = CardPlayTestHelper.ChoiceCards(g);
				Assert.All(choices, c => Assert.Equal(CardType.SPELL, c.Type));
				repeated = choices.Any(c => seen.Contains(c.Id));
				foreach (Card c in choices)
					seen.Add(c.Id);
				CardPlayTestHelper.Pick(g, 0);
				picks++;
			}
			Assert.Equal(picks, g.Player1.HandZone.Count);
			Assert.True(repeated || g.Player1.HandZone.IsFull);
		}
	}
}
