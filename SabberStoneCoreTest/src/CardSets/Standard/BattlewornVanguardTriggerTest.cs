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
	/// Triggers (after attack / after spell / after play / end of turn / on damage).
	/// Everything goes through Options() -> Game.Process (CardPlayTestHelper helpers); random cards are checked by invariants over the full pool.
	/// </summary>
	public class BattlewornVanguardTriggerTest
	{
		private const string ShadowBolt = "CS2_057";      // Shadow spell, 3 mana, 4 damage to a minion
		private const string BlessingOfKings = "CS2_092"; // Holy spell, 4 mana, +4/+4
		private const string WarGolem = "CS2_186";        // 7/7, 7 mana
		private const string ArgentSquire = "EX1_008";    // 1/1 Divine Shield, Neutral
		private const string SilverHandRecruit = "CS2_101t"; // 1/1 Paladin token

		private static Minion PlayMinion(Game game, string id) => (Minion)CardPlayTestHelper.PlayFromHand(game, id);

		private static Minion HandMinion(Game game, string id, Controller c = null) => (Minion)CardPlayTestHelper.Hand(game, id, c);

		private static void HeroAttack(Game game, ICharacter target) =>
			CardPlayTestHelper.Attack(game, game.CurrentPlayer.Hero, target);

		private static bool CanAttack(Game game, Minion minion) =>
			game.CurrentPlayer.Options().Any(o =>
				o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, minion));

		// ---------------- AV_118 Battleworn Vanguard ----------------

		[Fact]
		public void BattlewornVanguard_AfterYourHeroAttacks_SummonsTwoFelwings()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player1, "AV_118");
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, "BT_922t"));
			HeroAttack(game, game.Player2.Hero);
			Minion[] wings = BoardAndWeaponFixture.BoardOf(game.Player1, "BT_922t");
			Assert.Equal(2, wings.Length);
			Assert.All(wings, m =>
			{
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
			});
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		[Fact]
		public void BattlewornVanguard_MinionAttack_AndEnemyHeroAttack_SummonNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player1, "AV_118");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, yeti, game.Player2.Hero);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, "BT_922t"));
			CardPlayTestHelper.EndTurn(game);
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);
			HeroAttack(game, game.Player1.Hero);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, "BT_922t"));
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player2, "BT_922t"));
		}

		// ---------------- BAR_063 Lushwater Scout ----------------

		[Fact]
		public void LushwaterScout_AfterYouSummonAMurloc_GivesItPlusOneAttackAndRush()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "BAR_063");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion raider = PlayMinion(game, BoardAndWeaponFixture.Raider);
			Assert.Equal(3, raider.AttackDamage);
			Assert.Equal(1, raider.Health);
			Assert.True(raider.IsRush);
			CardPlayTestHelper.Attack(game, raider, theirs);
			Assert.Equal(2, theirs.Health);
		}

		[Fact]
		public void LushwaterScout_NonMurlocAndEnemyMurloc_AreNotBuffed()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "BAR_063");
			Minion croc = PlayMinion(game, BoardAndWeaponFixture.Croc);
			Assert.Equal(2, croc.AttackDamage);
			Assert.False(croc.IsRush);
			CardPlayTestHelper.EndTurn(game);
			Minion theirs = PlayMinion(game, BoardAndWeaponFixture.Raider);
			Assert.Equal(2, theirs.AttackDamage);
			Assert.False(theirs.IsRush);
		}

		// ---------------- BAR_075 Crossroads Watch Post ----------------

		[Fact]
		public void CrossroadsWatchPost_WhenOpponentCastsASpell_GivesYourMinionsPlusOnePlusOne()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion post = CardPlayTestHelper.Board(game.Player1, "BAR_075");
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(5, post.AttackDamage);
			Assert.Equal(7, post.Health);
			Assert.Equal(3, croc.AttackDamage);
			Assert.Equal(4, croc.Health);
			Assert.Equal(4, theirs.AttackDamage);
			Assert.Equal(5, theirs.Health);
		}

		[Fact]
		public void CrossroadsWatchPost_YourOwnSpell_DoesNotBuff_AndItCannotAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion post = CardPlayTestHelper.Board(game.Player1, "BAR_075");
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(4, post.AttackDamage);
			Assert.Equal(2, croc.AttackDamage);
			Assert.True(CanAttack(game, croc));
			Assert.False(CanAttack(game, post));
		}

		// ---------------- BAR_847 Rokara ----------------

		[Fact]
		public void Rokara_FriendlyMinionAttacksAndSurvives_GetsPlusOnePlusOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion rokara = CardPlayTestHelper.Board(game.Player1, "BAR_847");
			rokara.AttackableByRush = false;   // on the board since the last turn: may attack the hero
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Attack(game, croc, game.Player2.Hero);
			Assert.Equal(3, croc.AttackDamage);
			Assert.Equal(4, croc.Health);
			Assert.Equal(2, rokara.AttackDamage);
			Assert.Equal(3, rokara.Health);
		}

		[Fact]
		public void Rokara_AttackerDiesInCombat_NobodyGetsTheBuff()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion rokara = CardPlayTestHelper.Board(game.Player1, "BAR_847");
			rokara.AttackableByRush = false;   // on the board since the last turn: may attack the hero
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion raptor = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, croc, theirs);
			Assert.True(croc.Zone is GraveyardZone);
			Assert.Equal(2, rokara.AttackDamage);
			Assert.Equal(3, rokara.Health);
			Assert.Equal(3, raptor.AttackDamage);
			Assert.Equal(2, raptor.Health);
		}

		// Assumption: "a friendly minion" includes Rokara himself.
		[Fact]
		public void Rokara_AttacksAndSurvives_GivesItselfPlusOnePlusOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion rokara = CardPlayTestHelper.Board(game.Player1, "BAR_847");
			rokara.AttackableByRush = false;   // on the board since the last turn: may attack the hero
			Assert.True(rokara.IsRush);
			CardPlayTestHelper.Attack(game, rokara, game.Player2.Hero);
			Assert.Equal(3, rokara.AttackDamage);
			Assert.Equal(4, rokara.Health);
		}

		// ---------------- BAR_890 Crossroads Gossiper ----------------

		[Fact]
		public void CrossroadsGossiper_FriendlySecretRevealed_GainsPlusTwoPlusTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion gossiper = CardPlayTestHelper.Board(game.Player1, "BAR_890");
			Minion attacker = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.IceBarrier);
			Assert.Equal(1, game.Player1.SecretZone.Count);
			Assert.Equal(4, gossiper.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, attacker, game.Player1.Hero);
			Assert.Equal(0, game.Player1.SecretZone.Count);
			Assert.Equal(6, gossiper.AttackDamage);
			Assert.Equal(5, gossiper.Health);
		}

		[Fact]
		public void CrossroadsGossiper_EnemySecretRevealed_DoesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE, CardClass.MAGE);
			Minion gossiper = CardPlayTestHelper.Board(game.Player1, "BAR_890");
			Minion attacker = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.IceBarrier);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, attacker, game.Player2.Hero);
			Assert.Equal(0, game.Player2.SecretZone.Count);
			Assert.Equal(4, gossiper.AttackDamage);
			Assert.Equal(3, gossiper.Health);
		}

		// ---------------- BAR_918 Tamsin Roame ----------------

		[Fact]
		public void TamsinRoame_ShadowSpell_AddsACopyThatCostsZero_OnlyOnce()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "BAR_918");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, ShadowBolt, theirs);
			Assert.Equal(1, theirs.Health);
			IPlayable copy = Assert.Single(game.Player1.HandZone);
			Assert.Equal(ShadowBolt, copy.Card.Id);
			Assert.Equal(0, copy.Cost);
			CardPlayTestHelper.Play(game, copy, theirs);
			Assert.True(theirs.Zone is GraveyardZone);
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void TamsinRoame_NonShadowSpell_AndOpponentsShadowSpell_AddNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion mine = CardPlayTestHelper.Board(game.Player1, "BAR_918");
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, ShadowBolt, mine);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(0, game.Player2.HandZone.Count(p => p.Card.Id == ShadowBolt));
		}

		// ---------------- BE_152 Sundancer ----------------

		[Fact]
		public void Sundancer_EndOfYourTurn_GivesATwoCostBlessing_NotAtTheEndOfTheOpponentsTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Board(game.Player1, "BE_152");
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);
			IPlayable blessing = Assert.Single(game.Player1.HandZone);
			Assert.Equal("BE_152t", blessing.Card.Id);
			Assert.Equal(2, blessing.Cost);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "BE_152t"));
			CardPlayTestHelper.Play(game, blessing, croc);
			Assert.Equal(4, croc.AttackDamage);
			Assert.Equal(6, croc.Health);
		}

		// ---------------- BE_255 Primordial Wyrm ----------------

		[Fact]
		public void PrimordialWyrm_AfterYouPlayAMinion_GainsPlusOneHealthEachTime()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion wyrm = CardPlayTestHelper.Board(game.Player1, "BE_255");
			Assert.Equal(1, wyrm.Health);
			PlayMinion(game, BoardAndWeaponFixture.Croc);
			Assert.Equal(2, wyrm.Health);
			PlayMinion(game, BoardAndWeaponFixture.Raptor);
			Assert.Equal(3, wyrm.Health);
			Assert.Equal(2, wyrm.AttackDamage);
		}

		[Fact]
		public void PrimordialWyrm_SpellsAndEnemyMinions_DoNotCount()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion wyrm = CardPlayTestHelper.Board(game.Player1, "BE_255");
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(1, wyrm.Health);
			CardPlayTestHelper.EndTurn(game);
			PlayMinion(game, BoardAndWeaponFixture.Croc);
			Assert.Equal(1, wyrm.Health);
		}

		// ---------------- BT_727 Soulbound Ashtongue ----------------

		[Fact]
		public void SoulboundAshtongue_DamageToIt_IsAlsoDealtToYourHero()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion ashtongue = CardPlayTestHelper.Board(game.Player1, "BT_727");
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, ashtongue);
			Assert.Equal(1, ashtongue.Health);
			Assert.Equal(27, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void SoulboundAshtongue_EnemyDamageOnTheEnemyTurn_HurtsTheOwnersHero()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion ashtongue = CardPlayTestHelper.Board(game.Player1, "BT_727");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, ashtongue);
			Assert.Equal(27, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void SoulboundAshtongue_DamageToAnotherMinion_DoesNotHurtTheHero()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "BT_727");
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, croc);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		// ---------------- CORE_SW_047 Highlord Fordragon ----------------

		[Fact]
		public void HighlordFordragon_FriendlyMinionLosesDivineShield_GivesAMinionInHandPlusFivePlusFive()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Board(game.Player1, "CORE_SW_047");
			Minion squire = CardPlayTestHelper.Board(game.Player1, ArgentSquire);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion inHand = HandMinion(game, BoardAndWeaponFixture.Yeti);
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.Attack(game, squire, theirs);
			Assert.False(squire.HasDivineShield);
			Assert.Equal(9, inHand.AttackDamage);
			Assert.Equal(10, inHand.Health);
			Assert.Equal(2, bolt.Cost);
		}

		[Fact]
		public void HighlordFordragon_TwoMinionsInHand_ExactlyOneIsBuffed()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Board(game.Player1, "CORE_SW_047");
			Minion squire = CardPlayTestHelper.Board(game.Player1, ArgentSquire);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, squire, theirs);
			Assert.Equal(new[] { 4, 9 }, game.Player1.HandZone.OfType<Minion>().Select(m => m.AttackDamage).OrderBy(a => a));
		}

		// Assumption: "a friendly minion" includes Fordragon himself.
		[Fact]
		public void HighlordFordragon_OwnShieldPopped_AlsoTriggers()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion fordragon = CardPlayTestHelper.Board(game.Player1, "CORE_SW_047");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion inHand = HandMinion(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, fordragon, theirs);
			Assert.False(fordragon.HasDivineShield);
			Assert.Equal(9, inHand.AttackDamage);
		}

		[Fact]
		public void HighlordFordragon_EnemyMinionLosesDivineShield_DoesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Board(game.Player1, "CORE_SW_047");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, ArgentSquire);
			Minion inHand = HandMinion(game, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.Attack(game, yeti, theirs);
			Assert.False(theirs.HasDivineShield);
			Assert.Equal(3, inHand.AttackDamage);
			Assert.Equal(2, inHand.Health);
		}

		// ---------------- CS3_025 Overlord Runthak ----------------

		[Fact]
		public void OverlordRunthak_WhenItAttacks_GivesAllMinionsInHandPlusOnePlusOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion runthak = CardPlayTestHelper.Board(game.Player1, "CS3_025");
			runthak.AttackableByRush = false;   // on the board since the last turn: may attack the hero
			Minion board = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion a = HandMinion(game, BoardAndWeaponFixture.Yeti);
			Minion b = HandMinion(game, BoardAndWeaponFixture.Raptor);
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			Assert.True(runthak.IsRush);
			CardPlayTestHelper.Attack(game, runthak, game.Player2.Hero);
			Assert.Equal(5, a.AttackDamage);
			Assert.Equal(6, a.Health);
			Assert.Equal(4, b.AttackDamage);
			Assert.Equal(3, b.Health);
			Assert.Equal(2, bolt.Cost);
			Assert.Equal(2, board.AttackDamage);
			Assert.Equal(3, board.Health);
		}

		[Fact]
		public void OverlordRunthak_AnotherMinionAttacking_GivesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "CS3_025");
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion inHand = HandMinion(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, croc, game.Player2.Hero);
			Assert.Equal(4, inHand.AttackDamage);
			Assert.Equal(5, inHand.Health);
		}

		// ---------------- DINO_401 The Great Dracorex ----------------

		[Fact]
		public void TheGreatDracorex_AfterAttackingAnEnemyMinion_DamagesAllOtherEnemyMinionsByItsAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion dracorex = CardPlayTestHelper.Board(game.Player1, "DINO_401");
			dracorex.AttackableByRush = false;   // on the board since the last turn: may attack the hero
			Minion friendlyGolem = CardPlayTestHelper.Board(game.Player1, WarGolem);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			Minion golem = CardPlayTestHelper.Board(game.Player2, WarGolem);
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			Assert.True(dracorex.IsRush);
			CardPlayTestHelper.Attack(game, dracorex, target);
			Assert.True(target.Zone is GraveyardZone);
			Assert.Equal(5, golem.Damage);
			Assert.True(raider.Zone is GraveyardZone);
			Assert.Equal(0, game.Player2.Hero.Damage);
			Assert.Equal(0, friendlyGolem.Damage);
		}

		[Fact]
		public void TheGreatDracorex_AttackingTheEnemyHero_DamagesNoMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion dracorex = CardPlayTestHelper.Board(game.Player1, "DINO_401");
			dracorex.AttackableByRush = false;   // on the board since the last turn: may attack the hero
			Minion golem = CardPlayTestHelper.Board(game.Player2, WarGolem);
			CardPlayTestHelper.Attack(game, dracorex, game.Player2.Hero);
			Assert.Equal(25, game.Player2.Hero.Health);
			Assert.Equal(0, golem.Damage);
		}

		// ---------------- ETC_324 Jitterbug ----------------

		[Fact]
		public void Jitterbug_FriendlyMinionLosesDivineShield_DrawsACard()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Board(game.Player1, "ETC_324");
			Minion squire = CardPlayTestHelper.Board(game.Player1, ArgentSquire);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.Attack(game, squire, theirs);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Raptor, drawn.Card.Id);
			Assert.Single(game.Player1.DeckZone);
		}

		// Assumption: "a friendly character" includes Jitterbug himself.
		[Fact]
		public void Jitterbug_OwnShieldPopped_AlsoDraws()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion bug = CardPlayTestHelper.Board(game.Player1, "ETC_324");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.Attack(game, bug, theirs);
			Assert.False(bug.HasDivineShield);
			Assert.Equal(1, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Jitterbug_EnemyMinionLosesDivineShield_DrawsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Board(game.Player1, "ETC_324");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, ArgentSquire);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.Attack(game, yeti, theirs);
			Assert.False(theirs.HasDivineShield);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- FIR_904 Felfire Blaze ----------------

		[Fact]
		public void FelfireBlaze_AfterYouCastAFelSpell_DestroysItselfAndDealsTwoToAllEnemies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion blaze = CardPlayTestHelper.Board(game.Player1, "FIR_904");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.FelSpell);
			Assert.True(blaze.Zone is GraveyardZone);
			Assert.Equal(4, theirs.Damage);   // 2 from Immolation Aura + 2 from the Blaze
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void FelfireBlaze_NonFelSpellOrEnemyFelSpell_DoesNotTrigger()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion blaze = CardPlayTestHelper.Board(game.Player1, "FIR_904");
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			Assert.Equal(24, game.Player2.Hero.Health);
			Assert.True(blaze.Zone is BoardZone);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.FelSpell);
			Assert.True(blaze.Zone is BoardZone);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		// ---------------- FIR_913 Inferno Herald ----------------

		[Fact]
		public void InfernoHerald_AfterAFireSpell_GivesAnElementalThatCostsThreeLess()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "FIR_913");
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, got.Card.Type);
			Assert.True(got.Card.IsRace(Race.ELEMENTAL));
			Assert.Equal(Math.Max(0, got.Card.Cost - 3), got.Cost);
		}

		[Fact]
		public void InfernoHerald_TwoFireSpells_GiveTwoElementals_OtherSchoolsAndEnemySpellsGiveNone()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "FIR_913");
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.True(p.Card.IsRace(Race.ELEMENTAL)));
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		// ---------------- JAIL_329 Truth Seeker ----------------

		[Fact]
		public void TruthSeeker_AfterYourHeroAttacks_GivesYourPaladinMinionsPlusTwoPlusTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion recruit = CardPlayTestHelper.Board(game.Player1, SilverHandRecruit);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, SilverHandRecruit);
			BoardAndWeaponFixture.PlayWeapon(game, "JAIL_329");
			HeroAttack(game, game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(3, recruit.AttackDamage);
			Assert.Equal(3, recruit.Health);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
			Assert.Equal(1, theirs.AttackDamage);
			Assert.Equal(1, theirs.Health);
		}

		[Fact]
		public void TruthSeeker_MinionAttack_DoesNotTrigger()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion recruit = CardPlayTestHelper.Board(game.Player1, SilverHandRecruit);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			BoardAndWeaponFixture.PlayWeapon(game, "JAIL_329");
			CardPlayTestHelper.Attack(game, yeti, game.Player2.Hero);
			Assert.Equal(1, recruit.AttackDamage);
			Assert.Equal(1, recruit.Health);
		}

		// ---------------- NX2_002 Spectral Trainee ----------------

		[Fact]
		public void SpectralTrainee_AfterYouCastASpell_DealsOneToAllEnemyMinionsOnly()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion trainee = CardPlayTestHelper.Board(game.Player1, "NX2_002");
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion a = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, BlessingOfKings, mine);
			Assert.Equal(1, a.Damage);
			Assert.Equal(1, b.Damage);
			Assert.Equal(0, mine.Damage);
			Assert.Equal(0, trainee.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
			CardPlayTestHelper.PlayFromHand(game, BlessingOfKings, mine);
			Assert.Equal(2, a.Damage);
		}

		[Fact]
		public void SpectralTrainee_PlayingAMinionOrEnemySpell_DealsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "NX2_002");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			PlayMinion(game, BoardAndWeaponFixture.Croc);
			Assert.Equal(0, theirs.Damage);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BlessingOfKings, theirs);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(0, m.Damage));
			Assert.Equal(0, theirs.Damage);
		}

		// ---------------- ONY_007 Haleh, Matron Protectorate ----------------

		[Fact]
		public void Haleh_AfterASpell_DealsFourDamageSplitAmongAllEnemies_NothingOnMySide()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion haleh = CardPlayTestHelper.Board(game.Player1, "ONY_007");
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion golemA = CardPlayTestHelper.Board(game.Player2, WarGolem);
			Minion golemB = CardPlayTestHelper.Board(game.Player2, WarGolem);
			CardPlayTestHelper.PlayFromHand(game, BlessingOfKings, mine);
			Assert.Equal(4, game.Player2.Hero.Damage + golemA.Damage + golemB.Damage);
			Assert.Equal(0, haleh.Damage);
			Assert.Equal(0, mine.Damage);
			Assert.Equal(0, game.Player1.Hero.Damage);
		}

		[Fact]
		public void Haleh_NoEnemyMinions_AllFourGoToTheEnemyHero()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion haleh = CardPlayTestHelper.Board(game.Player1, "ONY_007");
			CardPlayTestHelper.PlayFromHand(game, BlessingOfKings, haleh);
			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void Haleh_EnemySpell_DoesNotTrigger()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion haleh = CardPlayTestHelper.Board(game.Player1, "ONY_007");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, WarGolem);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BlessingOfKings, theirs);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Equal(0, haleh.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		// ---------------- RLK_212 Brutal Annihilan ----------------

		[Fact]
		public void BrutalAnnihilan_SurvivesAnAttack_DealsThatDamageToTheEnemyHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion annihilan = CardPlayTestHelper.Board(game.Player1, "RLK_212");
			Minion attacker = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, attacker, annihilan);
			Assert.Equal(4, annihilan.Damage);
			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void BrutalAnnihilan_SurvivesCounterattackWhileAttacking_DealsThatDamageToTheEnemyHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion annihilan = CardPlayTestHelper.Board(game.Player1, "RLK_212");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Assert.True(annihilan.IsRush);
			Assert.True(annihilan.HasTaunt);
			CardPlayTestHelper.Attack(game, annihilan, theirs);
			Assert.True(theirs.Zone is GraveyardZone);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		[Fact]
		public void BrutalAnnihilan_SurvivingASpell_Triggers_ButTheKillingBlowDoesNot()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion annihilan = CardPlayTestHelper.Board(game.Player1, "RLK_212");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, annihilan);
			Assert.Equal(24, game.Player2.Hero.Health);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, annihilan);
			Assert.True(annihilan.Zone is GraveyardZone);
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		// ---------------- RLK_607 Disruptive Spellbreaker ----------------

		[Fact]
		public void DisruptiveSpellbreaker_EndOfYourTurn_OpponentDiscardsASpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "RLK_607");
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt, game.Player2);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			CardPlayTestHelper.EndTurn(game);
			Assert.False(BoardAndWeaponFixture.InHand(bolt));
			Assert.True(BoardAndWeaponFixture.InHand(yeti));
		}

		[Fact]
		public void DisruptiveSpellbreaker_TwoSpellsInHand_ExactlyOneIsDiscarded()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "RLK_607");
			IPlayable a = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt, game.Player2);
			IPlayable b = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball, game.Player2);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, new[] { a, b }.Count(BoardAndWeaponFixture.InHand));
		}

		[Fact]
		public void DisruptiveSpellbreaker_NoSpellInHand_DiscardsNothing_AndMyHandIsSafe()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "RLK_607");
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			IPlayable mine = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.EndTurn(game);
			Assert.True(BoardAndWeaponFixture.InHand(yeti));
			CardPlayTestHelper.EndTurn(game);
			Assert.True(BoardAndWeaponFixture.InHand(mine));
		}

		// ---------------- RLK_609 Sunfury Champion ----------------

		[Fact]
		public void SunfuryChampion_AfterAFireSpell_DealsOneToAllMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion champion = CardPlayTestHelper.Board(game.Player1, "RLK_609");
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			Assert.Equal(1, champion.Damage);
			Assert.Equal(1, mine.Damage);
			Assert.Equal(1, theirs.Damage);
			Assert.Equal(24, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void SunfuryChampion_OtherSchoolOrEnemyFireSpell_DoesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion champion = CardPlayTestHelper.Board(game.Player1, "RLK_609");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
			Assert.Equal(0, champion.Damage);
			Assert.Equal(0, theirs.Damage);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			Assert.Equal(0, champion.Damage);
			Assert.Equal(0, theirs.Damage);
		}

		// ---------------- SCH_126 Disciplinarian Gandling ----------------

		[Fact]
		public void DisciplinarianGandling_AfterYouPlayAMinion_DestroysItAndSummonsAFailedStudent()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion gandling = CardPlayTestHelper.Board(game.Player1, "SCH_126");
			Minion yeti = PlayMinion(game, BoardAndWeaponFixture.Yeti);
			Assert.True(yeti.Zone is GraveyardZone);
			Minion student = Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "SCH_126t"));
			Assert.Equal(4, student.AttackDamage);
			Assert.Equal(4, student.Health);
			Assert.True(gandling.Zone is BoardZone);
			Assert.Equal(2, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void DisciplinarianGandling_SpellsAndEnemyMinions_AreLeftAlone()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "SCH_126");
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
			Assert.Single(game.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(game);
			Minion theirs = PlayMinion(game, BoardAndWeaponFixture.Yeti);
			Assert.True(theirs.Zone is BoardZone);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player2, "SCH_126t"));
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, "SCH_126t"));
		}

		// ---------------- SW_030 Cargo Guard ----------------

		[Fact]
		public void CargoGuard_EndOfYourTurn_GainsThreeArmor_OnlyOnYourTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "SW_030");
			Assert.Equal(0, game.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, game.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, game.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(6, game.Player1.Hero.Armor);
			Assert.Equal(0, game.Player2.Hero.Armor);
		}

		// ---------------- SW_431 Park Panther ----------------

		[Fact]
		public void ParkPanther_WhenItAttacks_GivesYourHeroPlusThreeAttackThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion panther = CardPlayTestHelper.Board(game.Player1, "SW_431");
			panther.AttackableByRush = false;   // on the board since the last turn: may attack the hero
			Assert.True(panther.IsRush);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.Attack(game, panther, game.Player2.Hero);
			Assert.Equal(3, game.Player1.Hero.AttackDamage);
			HeroAttack(game, game.Player2.Hero);
			Assert.Equal(23, game.Player2.Hero.Health);
		}

		[Fact]
		public void ParkPanther_TheHeroAttackBonusEndsWithTheTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion panther = CardPlayTestHelper.Board(game.Player1, "SW_431");
			panther.AttackableByRush = false;   // on the board since the last turn: may attack the hero
			CardPlayTestHelper.Attack(game, panther, game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void ParkPanther_AnotherMinionAttacking_GivesTheHeroNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Board(game.Player1, "SW_431");
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Attack(game, croc, game.Player2.Hero);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		// ---------------- SW_459 Stormwind Piper ----------------

		[Fact]
		public void StormwindPiper_AfterItAttacks_GivesYourBeastsPlusOnePlusOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion piper = CardPlayTestHelper.Board(game.Player1, "SW_459");
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirsBeast = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.Attack(game, piper, game.Player2.Hero);
			Assert.Equal(3, croc.AttackDamage);
			Assert.Equal(4, croc.Health);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
			Assert.Equal(1, piper.AttackDamage);
			Assert.Equal(6, piper.Health);
			Assert.Equal(3, theirsBeast.AttackDamage);
			Assert.Equal(2, theirsBeast.Health);
		}

		[Fact]
		public void StormwindPiper_AnotherMinionAttacking_GivesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, "SW_459");
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion raptor = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.Attack(game, raptor, game.Player2.Hero);
			Assert.Equal(2, croc.AttackDamage);
			Assert.Equal(3, croc.Health);
		}

		// ---------------- TSC_827 Vicious Slitherspear ----------------

		[Fact]
		public void ViciousSlitherspear_AfterEachSpell_GainsPlusOneAttackUntilYourNextTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion naga = CardPlayTestHelper.Board(game.Player1, "TSC_827");
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(2, naga.AttackDamage);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(3, naga.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, naga.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, naga.AttackDamage);
			Assert.Equal(3, naga.Health);
		}

		[Fact]
		public void ViciousSlitherspear_EnemySpell_DoesNotBuff()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion naga = CardPlayTestHelper.Board(game.Player1, "TSC_827");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(1, naga.AttackDamage);
		}

		// ---------------- TTN_711 Saronite Tol'vir ----------------

		[Fact]
		public void SaroniteTolvir_WhenAttacked_DrawsACard()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion tolvir = CardPlayTestHelper.Board(game.Player1, "TTN_711");
			Minion attacker = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.Attack(game, attacker, tolvir);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Raptor, drawn.Card.Id);
			Assert.Single(game.Player1.DeckZone);
			Assert.True(tolvir.HasTaunt);
		}

		[Fact]
		public void SaroniteTolvir_WhenItAttacksItself_DrawsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion tolvir = CardPlayTestHelper.Board(game.Player1, "TTN_711");
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.Attack(game, tolvir, game.Player2.Hero);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- TTN_725 Tempest Hammer ----------------

		[Fact]
		public void TempestHammer_AfterYourHeroAttacks_DealsThreeToTheLowestHealthEnemy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion croc = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion friendlyWisp = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);
			BoardAndWeaponFixture.PlayWeapon(game, "TTN_725");
			HeroAttack(game, game.Player2.Hero);
			Assert.True(croc.Zone is GraveyardZone);
			Assert.Equal(0, yeti.Damage);
			Assert.True(friendlyWisp.Zone is BoardZone);
			Assert.Equal(29, game.Player2.Hero.Health);
		}

		[Fact]
		public void TempestHammer_LowestHealthMovesWithTheBoard()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion croc = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion wisp = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			BoardAndWeaponFixture.PlayWeapon(game, "TTN_725");
			HeroAttack(game, game.Player2.Hero);
			Assert.True(wisp.Zone is GraveyardZone);
			Assert.Equal(0, croc.Damage);
		}

		// Assumption: the enemy hero counts as an enemy, so with no enemy minions it takes 1 (attack) + 3.
		[Fact]
		public void TempestHammer_NoEnemyMinions_HitsTheEnemyHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			BoardAndWeaponFixture.PlayWeapon(game, "TTN_725");
			HeroAttack(game, game.Player2.Hero);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		// ---------------- VAC_930 All Terrain Voidhound ----------------

		[Fact]
		public void AllTerrainVoidhound_WhenItAttacks_GivesYourHeroPlusFiveAttackThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion hound = CardPlayTestHelper.Board(game.Player1, "VAC_930");
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.Attack(game, hound, game.Player2.Hero);
			Assert.Equal(5, game.Player1.Hero.AttackDamage);
			HeroAttack(game, game.Player2.Hero);
			Assert.Equal(20, game.Player2.Hero.Health);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void AllTerrainVoidhound_AnotherMinionAttacking_GivesTheHeroNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player1, "VAC_930");
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Attack(game, croc, game.Player2.Hero);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		// ---------------- WC_025 Whetstone Hatchet ----------------

		[Fact]
		public void WhetstoneHatchet_AfterYourHeroAttacks_GivesAMinionInHandPlusOneAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion inHand = HandMinion(game, BoardAndWeaponFixture.Yeti);
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			BoardAndWeaponFixture.PlayWeapon(game, "WC_025");
			HeroAttack(game, game.Player2.Hero);
			Assert.Equal(5, inHand.AttackDamage);
			Assert.Equal(5, inHand.Health);
			Assert.Equal(2, bolt.Cost);
			Assert.Equal(29, game.Player2.Hero.Health);
		}

		[Fact]
		public void WhetstoneHatchet_TwoMinionsInHand_ExactlyOneIsBuffed_AndMinionAttacksDoNotTrigger()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			BoardAndWeaponFixture.PlayWeapon(game, "WC_025");
			CardPlayTestHelper.Attack(game, croc, game.Player2.Hero);
			Assert.Equal(new[] { 4, 4 }, game.Player1.HandZone.OfType<Minion>().Select(m => m.AttackDamage));
			HeroAttack(game, game.Player2.Hero);
			Assert.Equal(new[] { 4, 5 }, game.Player1.HandZone.OfType<Minion>().Select(m => m.AttackDamage).OrderBy(a => a));
		}

		// ---------------- WW_042 Waste Remover ----------------

		[Fact]
		public void WasteRemover_EndOfYourTurn_DestroysTheBottomThreeCardsOfYourDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "WW_042");
			var deck = CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.All(deck.Take(3), p => Assert.False(p.Zone is DeckZone));
			Assert.All(deck.Skip(3), p => Assert.True(p.Zone is DeckZone));
		}

		[Fact]
		public void WasteRemover_FewerThanThreeCards_DestroysThemAll()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "WW_042");
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void WasteRemover_OpponentsEndOfTurn_DoesNotTriggerAndTheOpponentsDeckIsSafe()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "WW_042");
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Senjin);
			var theirs = CardPlayTestHelper.Deck(game.Player2, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.EndTurn(game);
			Assert.True(theirs[0].Zone is DeckZone);
			Assert.Equal(3, theirs.Count(p => p.Zone is DeckZone));
			CardPlayTestHelper.EndTurn(game);
			// 6 cards - 3 destroyed at my end of turn - 1 drawn at the start of my next turn
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}
	}
}
