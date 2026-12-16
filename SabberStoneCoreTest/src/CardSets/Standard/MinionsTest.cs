// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>battlecry, trigger and aura minions. Fixture: BoardAndWeaponFixture (Wild, explicit decks, 10 mana).</summary>
	public class MinionsTest
	{
		[Fact]
		public void TimeAdmralHooktail_SummonsAChestForTheOpponent_ThatFillsMyHandWithCoinsWhenItDies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion hooktail = FixtureGameBuilder.PlayMinion(game, "TIME_713");
			Assert.Equal(4, hooktail.AttackDamage);
			Minion chest = Assert.Single(game.Player2.BoardZone);
			Assert.Equal("TIME_713t", chest.Card.Id);
			Assert.Equal(8, chest.Health);
			chest.Destroy();
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.Equal(BoardAndWeaponFixture.Coin, p.Card.Id));
		}

		[Fact]
		public void TwilightTimehopper_ShufflesTwoShredsThatHurtMyHeroWhenDrawn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.ClearDeck(game.Player1);
			FixtureGameBuilder.PlayMinion(game, "TIME_025");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "TIME_025t"));
			// Put a normal draw below both Shreds so the chain ends before fatigue.
			game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId(BoardAndWeaponFixture.Yeti)), 0);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(BoardAndWeaponFixture.Yeti, Assert.Single(game.Player1.HandZone).Card.Id);
			Assert.Empty(game.Player1.DeckZone);
			Assert.Equal(6, game.Player1.Hero.Damage);
		}

		[Fact]
		public void ArchmageKalec_GivesSpellDamageToSpellsInHandAndDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			IPlayable inHand = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			IPlayable inDeck = CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti)[0];
			FixtureGameBuilder.PlayMinion(game, "CATA_458");
			Assert.Equal(1, inHand[(GameTag)90065]);
			Assert.Equal(1, inDeck[(GameTag)90065]);
		}

		[Fact]
		public void HardlightProtector_RestoresThreeToMyHeroAndGivesItDivineShield()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			game.Player1.Hero.Damage = 10;
			Minion m = FixtureGameBuilder.PlayMinion(game, "TIME_015");
			Assert.True(m.HasDivineShield);
			Assert.Equal(7, game.Player1.Hero.Damage);
			Assert.Equal(1, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
		}

		[Fact]
		public void Underking_GainsSixArmorFromBattlecryAndDeathrattle()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion m = FixtureGameBuilder.PlayMinion(game, "CORE_RLK_657");
			Assert.Equal(6, game.Player1.Hero.Armor);
			Assert.True(m[GameTag.RUSH] > 0);
			FixtureGameBuilder.Kill(game, m);
			Assert.Equal(12, game.Player1.Hero.Armor);
		}

		[Fact]
		public void EredarDeceptor_SummonsARushDemonWheneverIDraw()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player1, "CORE_TTN_843");
			CardPlayTestHelper.PassRound(game);
			Minion demon = game.Player1.BoardZone.Single(m => m.Card.Id != "CORE_TTN_843");
			Assert.Equal(1, demon.AttackDamage);
			Assert.Equal(1, demon.Health);
			Assert.True(demon.Card.IsRace(Race.DEMON));
			Assert.True(demon[GameTag.RUSH] > 0);
		}

		[Fact]
		public void EnduringRoach_RefreshesTwoManaCrystalsAfterMyHeroPower()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "END_008");
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Equal(10, game.Player1.RemainingMana);
		}

		[Fact]
		public void EarthenDrake_DealsFourToTheEnemyHeroAtTheEndOfMyTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "CATA_999");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, game.Player2.Hero.Damage);
		}

		[Fact]
		public void TranquilTreant_Deathrattle_BothPlayersGainAnEmptyManaCrystal()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			game.Player1.BaseMana = 5;
			game.Player2.BaseMana = 5;
			Minion treant = CardPlayTestHelper.Board(game.Player1, "EDR_861");
			int mana1 = game.Player1.RemainingMana;
			int mana2 = game.Player2.RemainingMana;
			treant.Destroy();   // FixtureGameBuilder.Kill pays 1 Mana for Naturalize and gives the opponent 2 cards
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(6, game.Player1.BaseMana);
			Assert.Equal(6, game.Player2.BaseMana);
			Assert.Equal(mana1, game.Player1.RemainingMana);
			Assert.Equal(mana2, game.Player2.RemainingMana);
		}

		[Fact]
		public void FyrakkTheBlazing_CastsFireSpellsAtEnemies()
		{
			// The roll depends on the whole Fire spell pool. With 251952 Volcanomancy (TSC_056) is cast on the enemy;
			// its delayed blast comes from the enchantment, not a Fire spell, and hits Fyrakk legally;
			// 251953 fits.
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 251953);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			Minion fyrakk = FixtureGameBuilder.PlayMinion(game, "FIR_959");
			Assert.True(enemy.Damage > 0 || game.Player2.Hero.Damage > 0);
			Assert.Equal(0, fyrakk.Damage);
		}

		[Fact]
		public void FyrakkTheBlazing_IsImmuneToFireSpells()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion fyrakk = FixtureGameBuilder.PlayMinion(game, "FIR_959");
			CardPlayTestHelper.EndTurn(game);
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball, game.Player2);
			CardPlayTestHelper.Play(game, fireball, fyrakk);
			Assert.Equal(0, fyrakk.Damage);
		}

		[Fact]
		public void NazmaniBloodweaver_ReducesARandomHandCardAfterISpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "DMF_120");
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(3, yeti.Cost);
		}

		[Fact]
		public void BarricadeBasher_WhenIGainArmorItGrowsAndAttacksARandomEnemyMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion basher = CardPlayTestHelper.Board(game.Player1, "DINO_400");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "EX1_606");   // Shield Block: 5 Armor
			Assert.Equal(6, basher.AttackDamage);
			Assert.Equal(5, basher.Health + basher.Damage);   // 3 + 2 max Health; Health shows what is left
			Assert.True(enemy.Zone is GraveyardZone);
			Assert.Equal(4, basher.Damage);
		}

		[Fact]
		public void GruesomeNightmare_GivesAMinionAttackEqualToItsOwn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "CATA_161", croc);
			Assert.Equal(5, croc.AttackDamage);
		}

		[Fact]
		public void OpuTheUnseen_CastsFanOfKnivesFromBattlecryAndDeathrattle()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			Minion opu = FixtureGameBuilder.PlayMinion(game, "TLC_522");
			Assert.True(opu.HasStealth);
			Assert.Equal(1, enemy.Damage);
			FixtureGameBuilder.Kill(game, opu);
			Assert.Equal(2, enemy.Damage);
		}

		[Fact]
		public void KeymasterAlabaster_CopiesTheCardMyOpponentDrawsForOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "SCH_717");
			CardPlayTestHelper.Deck(game.Player2, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.EndTurn(game);
			IPlayable copy = game.Player1.HandZone.Single(p => p.Card.Id == BoardAndWeaponFixture.Fireball);
			Assert.Equal(1, copy.Cost);
		}

		[Fact]
		public void KrogCraterKing_SetsEnemyMinionsToOneOneAtTheEndOfMyTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "TLC_480");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, enemy.AttackDamage);
			Assert.Equal(1, enemy.Health);
		}

		[Fact]
		public void Archaios_SetsTheHealthOfAnAttackingFriendlyMinionToItsOwn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "TLC_811");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Attack(game, yeti, game.Player2.Hero);
			Assert.Equal(6, yeti.Health);
		}

		[Fact]
		public void Gnomelia_DamagesTheMinionsNextToItsTarget()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion gnomelia = FixtureGameBuilder.PlayMinion(game, "TOY_100");
			Minion left = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			Minion middle = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			Minion right = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			Assert.True(gnomelia[GameTag.RUSH] > 0);
			CardPlayTestHelper.Attack(game, gnomelia, middle);
			// 4 from the attack, +2 from the Deathrattle: the 4/2 dies to the counterattack of the 9-Attack hound
			Assert.True(gnomelia.Zone is GraveyardZone);
			Assert.Equal(6, left.Damage);
			Assert.Equal(6, right.Damage);
		}

		[Fact]
		public void InjuredAttendant_HasLifestealAndDamagesItselfForFour()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion m = FixtureGameBuilder.PlayMinion(game, "CATA_304");
			Assert.Equal(4, m.Damage);
			Assert.True(m[GameTag.LIFESTEAL] > 0);
		}

		[Fact]
		public void CarnivorousCubicle_DestroysAFriendlyMinionAndSummonsItsCopyAtTheEndOfMyTurns()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion cubicle = FixtureGameBuilder.PlayMinion(game, "WORK_042");
			Assert.True(croc.Zone is GraveyardZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, BoardAndWeaponFixture.Croc));
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, BoardAndWeaponFixture.Croc));
		}

		[Fact]
		public void SentientHourglass_SwapsItsStatsAfterSurvivingDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion hourglass = CardPlayTestHelper.Board(game.Player1, "TIME_050");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, hourglass);
			Assert.Equal(6, hourglass.AttackDamage);
			Assert.Equal(4, hourglass.Health);
		}

		[Fact]
		public void Medivh_SilencesAndDestroysAllOtherMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion medivh = FixtureGameBuilder.PlayMinion(game, "TIME_890");
			Assert.True(mine.Zone is GraveyardZone);
			Assert.True(theirs.Zone is GraveyardZone);
			Assert.Contains(medivh, game.Player1.BoardZone);
		}

		[Fact]
		public void Calia_ResurrectsTheHighestCostMinionThatDiedThisGame()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.Kill(game, croc);
			FixtureGameBuilder.Kill(game, yeti);
			FixtureGameBuilder.PlayMinion(game, "CORE_CATA_002");
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, BoardAndWeaponFixture.Yeti));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, BoardAndWeaponFixture.Croc));
		}

		[Fact]
		public void Krona_SetsTheCostOfTheBottomFiveDeckCardsToOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			var deck = CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat(BoardAndWeaponFixture.Yeti, 8).ToArray());
			FixtureGameBuilder.PlayMinion(game, "TIME_705");
			Assert.Equal(5, game.Player1.DeckZone.Count(p => p.Cost == 1));
			Assert.Equal(1, game.Player1.DeckZone.First().Cost);          // bottom
			Assert.Equal(4, game.Player1.DeckZone.TopCard.Cost);
		}

		[Fact]
		public void Resuscitate_ResurrectsOneTwoAndThreeCostMinionsWithReborn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion[] dead = { CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raider), CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc),
				CardPlayTestHelper.Board(game.Player1, "CS2_122") };
			foreach (Minion m in dead) FixtureGameBuilder.Kill(game, m);
			CardPlayTestHelper.PlayFromHand(game, "TLC_818");
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.True(m[GameTag.REBORN] > 0));
			Assert.Equal(new[] { 1, 2, 3 }, game.Player1.BoardZone.Select(m => m.Card.Cost).OrderBy(c => c).ToArray());
		}

		[Fact]
		public void Hookfist3000_GainsFourArmorAndDrawsAfterMyHeroAttacks()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "CORE_NX2_028");
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.WarAxe);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(4, game.Player1.Hero.Armor);
			Assert.Equal(1, game.Player1.HandZone.Count);
		}

		[Fact]
		public void RuniTimeExplorer_DiscoversALocationFromTheFuture()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(game, "WON_053");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, c => Assert.True(c.Type == CardType.LOCATION && c.Id.StartsWith("WON_053t")));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Contains(picked, game.Player1.HandZone);
		}

		[Fact]
		public void ShadowHunterVoljin_SwapsAMinionWithARandomOneInItsOwnersHand()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc, game.Player2);
			FixtureGameBuilder.PlayMinion(game, "BAR_080");
			// the battlecry is targeted: the chosen minion goes to its owner's hand, the hand card takes its place
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.BoardZone, BoardAndWeaponFixture.Croc));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.HandZone, BoardAndWeaponFixture.Yeti));
		}

		[Fact]
		public void TheBlackBlood_AttacksARandomEnemyMinionAfterIRestoreHealth()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			game.Player1.Hero.Damage = 10;
			Minion blood = CardPlayTestHelper.Board(game.Player1, "CATA_300");
			CardPlayTestHelper.PlayFromHand(game, "CS2_007", game.Player1.Hero);   // Healing Touch
			Assert.Equal(blood.AttackDamage, enemy.Damage);
		}

		[Fact]
		public void AmberPriestess_RestoresHealthEqualToItsHealth()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "TIME_431", game.Player1.Hero);
			Assert.Equal(6, game.Player1.Hero.Damage);
		}

		[Fact]
		public void SkyMotherAviana_ShufflesTenLegendaryMinionsCostingOneIntoMyDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "TOY_806");
			Assert.Equal(11, game.Player1.DeckZone.Count);
			Assert.Equal(10, game.Player1.DeckZone.Count(p => p.Card.Rarity == Rarity.LEGENDARY && p.Cost == 1));
		}

		[Fact]
		public void Vulcanos_DealsThreeToAllOtherMinionsAtTheEndOfMyTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion vulcanos = FixtureGameBuilder.PlayMinion(game, "CATA_488");
			Assert.True(game.Player1.BoardZone.Count >= 2);   // Colossal +2: appendages
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(0, vulcanos.Damage);
		}
	}
}
