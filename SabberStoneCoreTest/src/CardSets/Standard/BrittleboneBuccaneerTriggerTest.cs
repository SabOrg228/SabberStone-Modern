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
	/// Triggers, end-of-turn effects, weapons and conditional stats.
	/// Attacks go through Options(), turns through EndTurn, deaths through Naturalize from hand.
	/// </summary>
	public class BrittleboneBuccaneerTriggerTest
	{
		private const int Holy = 5;     // SPELL_SCHOOL tag values (SpellSchoolMetadata)
		private const int Shadow = 6;
		private const string LootHoarder = "EX1_096";   // 2/1, Deathrattle: draw a card
		private const string Tidehunter = "EX1_506";    // 2/1, Battlecry: summon a 1/1 Murloc Scout
		private const string Worgen = "EX1_010";        // 1 mana 2/1 Stealth

		// ---------------- VAC_436 Brittlebone Buccaneer ----------------

		[Fact]
		public void BrittleboneBuccaneer_GivesRebornToADeathrattleMinionYouPlay()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Board(game.Player1, "VAC_436");
			Minion hoarder = FixtureGameBuilder.PlayMinion(game, LootHoarder);
			Assert.Equal(1, hoarder[GameTag.REBORN]);
		}

		[Fact]
		public void BrittleboneBuccaneer_IgnoresMinionsWithoutDeathrattle()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion buccaneer = CardPlayTestHelper.Board(game.Player1, "VAC_436");
			Minion yeti = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Yeti);
			Assert.Equal(0, yeti[GameTag.REBORN]);
			Assert.Equal(1, buccaneer.AttackDamage);
			Assert.Equal(4, buccaneer.Health);
		}

		// ---------------- VAC_927 Adrenaline Fiend ----------------

		[Fact]
		public void AdrenalineFiend_FriendlyPirateAttack_GivesHeroOneAttackThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player1, "VAC_927");
			Minion deckhand = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Deckhand);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.Attack(game, deckhand, game.Player2.Hero);
			Assert.Equal(1, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		/// <summary>
		/// Shared primitive AFTER_ATTACK with TriggerSource.FRIENDLY listens to the global
		/// after-attack event. Replays show the Fiend's trigger after the ATTACK block, so an attack cancelled
		/// by Freezing Trap never reaches it.
		/// </summary>
		[Fact]
		public void AdrenalineFiend_AttackCancelledByFreezingTrap_GivesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER, CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, "VAC_927");
			Minion deckhand = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Deckhand);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_611"); // Freezing Trap, cast by the opponent
			CardPlayTestHelper.EndTurn(game);
			// The cancelled attack makes Game.Process return false, so the option is processed without CardPlayTestHelper.Attack.
			game.Process(game.CurrentPlayer.Options().First(o =>
				o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, deckhand)));
			Assert.True(BoardAndWeaponFixture.InHand(deckhand));
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void AdrenalineFiend_ItsOwnAttackCounts_ButANonPirateDoesNot()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion fiend = CardPlayTestHelper.Board(game.Player1, "VAC_927");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, yeti, game.Player2.Hero);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.Attack(game, fiend, game.Player2.Hero);
			Assert.Equal(1, game.Player1.Hero.AttackDamage);
		}

		// ---------------- CAP_005 Mathias Shaw ----------------

		[Fact]
		public void MathiasShaw_StealthedMinionAttack_ReducesARandomCardInHandByThree()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion shaw = CardPlayTestHelper.Board(game.Player1, "CAP_005");
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			Assert.True(shaw.HasStealth);
			CardPlayTestHelper.Attack(game, shaw, game.Player2.Hero);
			Assert.Equal(1, yeti.Cost);
		}

		[Fact]
		public void MathiasShaw_AnotherStealthedMinionAttacks_Reduces_ButAVisibleOneDoesNot()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(game.Player1, "CAP_005");
			Minion raider = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raider);
			Minion worgen = CardPlayTestHelper.Board(game.Player1, Worgen);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, raider, game.Player2.Hero);
			Assert.Equal(4, yeti.Cost);
			CardPlayTestHelper.Attack(game, worgen, game.Player2.Hero);
			Assert.Equal(1, yeti.Cost);
		}

		// ---------------- CATA_469 Chromatic Broodmother ----------------

		[Fact]
		public void ChromaticBroodmother_AttackRefreshesManaEqualToItsAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion mother = FixtureGameBuilder.PlayMinion(game, "CATA_469");
			Assert.True(mother.IsRush);
			Assert.Equal(6, game.Player1.RemainingMana);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, mother, yeti);
			Assert.Equal(8, game.Player1.RemainingMana);
		}

		// ---------------- CATA_474 Spearheart Sentry ----------------

		[Fact]
		public void SpearheartSentry_EndOfTurn_GetsAHolySpellCostingThreeLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Board(game.Player1, "CATA_474");
			CardPlayTestHelper.EndTurn(game);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, got.Card.Type);
			Assert.Equal(Holy, got.Card[GameTag.SPELL_SCHOOL]);
			Assert.Equal(System.Math.Max(0, got.Card.Cost - 3), got.Cost);
		}

		// ---------------- DMF_053 Blood of G'huun ----------------

		[Fact]
		public void BloodOfGhuun_EndOfTurn_SummonsAFiveFiveCopyOfAMinionInDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(game.Player1, "DMF_053");
			CardPlayTestHelper.EndTurn(game);
			Minion copy = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == BoardAndWeaponFixture.Yeti);
			Assert.Equal(5, copy.AttackDamage);
			Assert.Equal(5, copy.Health);
			Assert.Equal(BoardAndWeaponFixture.Yeti, Assert.Single(game.Player1.DeckZone).Card.Id);
		}

		[Fact]
		public void BloodOfGhuun_NoMinionInDeck_SummonsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.Board(game.Player1, "DMF_053");
			CardPlayTestHelper.EndTurn(game);
			Assert.Single(game.Player1.BoardZone);
		}

		// ---------------- EDR_470 Barkshield Sentinel ----------------

		[Fact]
		public void BarkshieldSentinel_GainsTwoHealthAfterYouUseYourHeroPower()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion sentinel = CardPlayTestHelper.Board(game.Player1, "EDR_470");
			Assert.True(sentinel.HasTaunt);
			Assert.Equal(2, sentinel.Health);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(4, sentinel.Health);
			Assert.Equal(2, sentinel.AttackDamage);
		}

		// ---------------- EDR_816 Monstrous Mosquito ----------------

		[Fact]
		public void MonstrousMosquito_EndOfTurn_GivesYourOtherMinionsPlusOneAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion mosquito = CardPlayTestHelper.Board(game.Player1, "EDR_816");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(5, yeti.AttackDamage);
			Assert.Equal(1, mosquito.AttackDamage);
			Assert.Equal(4, theirs.AttackDamage);
		}

		// ---------------- EDR_971 Critter Caretaker ----------------

		[Fact]
		public void CritterCaretaker_EndOfTurn_RestoresThreeToBothHeroes()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "EDR_971");
			game.Player1.Hero.Damage = 5;
			game.Player2.Hero.Damage = 5;
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(28, game.Player1.Hero.Health);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		// ---------------- END_029 Voodoo Totem ----------------

		[Fact]
		public void VoodooTotem_EndOfTurn_GetsARandomShadowSpell()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "END_029");
			CardPlayTestHelper.EndTurn(game);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, got.Card.Type);
			Assert.Equal(Shadow, got.Card[GameTag.SPELL_SCHOOL]);
		}

		// ---------------- JAIL_802 Gallagio Goon ----------------

		[Fact]
		public void GallagioGoon_BuffsABattlecryMinionYouPlay_ButNotItsSummon()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(game.Player1, "JAIL_802");
			Minion tide = FixtureGameBuilder.PlayMinion(game, Tidehunter);
			Assert.Equal(3, tide.AttackDamage);
			Assert.Equal(2, tide.Health);
			Minion scout = game.Player1.BoardZone.Single(m => m.Card.Name == "Murloc Scout");
			Assert.Equal(1, scout.AttackDamage);
			Assert.Equal(1, scout.Health);
		}

		[Fact]
		public void GallagioGoon_IgnoresMinionsWithoutBattlecry()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(game.Player1, "JAIL_802");
			Minion yeti = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Yeti);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
		}

		// ---------------- JAM_010 Jukebox Totem ----------------

		[Fact]
		public void JukeboxTotem_EndOfTurn_SummonsASilverHandRecruit()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion totem = CardPlayTestHelper.Board(game.Player1, "JAM_010");
			CardPlayTestHelper.EndTurn(game);
			Minion recruit = Assert.Single(game.Player1.BoardZone, m => m != totem);
			Assert.Equal("Silver Hand Recruit", recruit.Card.Name);
			Assert.Equal(1, recruit.AttackDamage);
			Assert.Equal(1, recruit.Health);
		}

		// ---------------- TIME_428 Yesterloc ----------------

		[Fact]
		public void Yesterloc_EndOfTurn_GivesYourOtherMinionsPlusOneHealth()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion yesterloc = CardPlayTestHelper.Board(game.Player1, "TIME_428");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(6, yeti.Health);
			Assert.Equal(1, yesterloc.Health);
			Assert.Equal(5, theirs.Health);
		}

		// ---------------- MIS_308 Explodineer ----------------

		[Fact]
		public void Explodineer_EndOfTurn_ShufflesABombIntoTheOpponentsDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "MIS_308");
			int lastId = game.IdEntityDic.Values.Max(p => p.Id);
			int ownDeck = game.Player1.DeckZone.Count;
			CardPlayTestHelper.EndTurn(game);
			// The opponent draws at the start of its turn, so the Bomb may already be drawn (and exploded).
			Assert.Single(FixtureGameBuilder.CreatedAfter(game, lastId, game.Player2), p => p.Card.Id == "BOT_511t");
			Assert.DoesNotContain(FixtureGameBuilder.CreatedAfter(game, lastId, game.Player1), p => p.Card.Id == "BOT_511t");
			Assert.Equal(ownDeck, game.Player1.DeckZone.Count);
		}

		// ---------------- BE_349 Eyemaul ----------------

		[Fact]
		public void Eyemaul_AfterYourHeroAttacks_SummonsTwoRushElementals()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			BoardAndWeaponFixture.PlayWeapon(game, "BE_349");
			Assert.Empty(game.Player1.BoardZone);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Minion[] tokens = BoardAndWeaponFixture.BoardOf(game.Player1, "BE_349t");
			Assert.Equal(2, tokens.Length);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(tokens, m =>
			{
				Assert.Equal(2, m.AttackDamage);
				Assert.Equal(2, m.Health);
				Assert.True(m.IsRush);
				Assert.True(m.Card.IsRace(Race.ELEMENTAL));
			});
		}

		// ---------------- REV_509 Magnifying Glaive ----------------

		[Fact]
		public void MagnifyingGlaive_AfterYourHeroAttacks_DrawsUntilYouHaveThreeCards()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			BoardAndWeaponFixture.PlayWeapon(game, "REV_509");
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void MagnifyingGlaive_ThreeCardsAlreadyInHand_DrawsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			BoardAndWeaponFixture.PlayWeapon(game, "REV_509");
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		// ---------------- JAM_011 Horn of the Windlord ----------------

		[Fact]
		public void HornOfTheWindlord_HeroAttackingAMinion_SetsItsStatsToThreeThree()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			BoardAndWeaponFixture.PlayWeapon(game, "JAM_011");
			Assert.True(game.Player1.Hero.HasWindfury);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, yeti);
			Assert.True(DrawAndTargetFixture.Dead(yeti));
			Assert.Equal(27, game.Player1.Hero.Health);
		}

		[Fact]
		public void HornOfTheWindlord_HeroAttackingAHero_LeavesOtherMinionsAlone()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			BoardAndWeaponFixture.PlayWeapon(game, "JAM_011");
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
		}

		// ---------------- TTN_713 Angry Helhound ----------------

		[Fact]
		public void AngryHelhound_HasPlusFourAttackOnlyOnYourTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion hound = CardPlayTestHelper.Board(game.Player1, "TTN_713");
			game.AuraUpdate();
			Assert.True(hound.IsRush);
			Assert.Equal(6, hound.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, hound.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(6, hound.AttackDamage);
		}

		// ---------------- TTN_812 Victorious Vrykul ----------------

		[Fact]
		public void VictoriousVrykul_AfterItAttacks_GetsAOneCostValkyr()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion vrykul = CardPlayTestHelper.Board(game.Player1, "TTN_812");
			CardPlayTestHelper.Attack(game, vrykul, game.Player2.Hero);
			var valkyr = (Minion)Assert.Single(game.Player1.HandZone);
			Assert.Equal("TTN_812t", valkyr.Card.Id);
			Assert.Equal(1, valkyr.Cost);
			Assert.Equal(2, valkyr.AttackDamage);
			Assert.Equal(3, valkyr.Health);
		}

		// ---------------- END_022 Time-Twisted Seer ----------------

		[Fact]
		public void TimeTwistedSeer_Undamaged_HasNoSpellDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "END_022");
			game.AuraUpdate();
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(29, game.Player2.Hero.Health);
		}

		[Fact]
		public void TimeTwistedSeer_Damaged_HasSpellDamagePlusTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion seer = CardPlayTestHelper.Board(game.Player1, "END_022");
			game.AuraUpdate();
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, seer);
			Assert.Equal(1, seer.Damage);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		// ---------------- BAR_917 Barrens Scavenger ----------------

		[Fact]
		public void BarrensScavenger_CostsOneWhileYourDeckHasTenOrFewerCards()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			string[] deck = Enumerable.Repeat(BoardAndWeaponFixture.Yeti, 11).ToArray();
			CardPlayTestHelper.Deck(game.Player1, deck);
			IPlayable scavenger = CardPlayTestHelper.Hand(game, "BAR_917");
			game.AuraUpdate();
			Assert.Equal(6, scavenger.Cost);
			CardPlayTestHelper.Deck(game.Player1, deck.Skip(1).ToArray());
			game.AuraUpdate();
			Assert.Equal(1, scavenger.Cost);
			CardPlayTestHelper.Play(game, scavenger);
			Assert.Equal(9, game.Player1.RemainingMana);
			var minion = (Minion)scavenger;
			Assert.True(minion.HasTaunt);
			Assert.Equal(6, minion.AttackDamage);
			Assert.Equal(6, minion.Health);
		}

		// ---------------- RLK_970 Hawkstrider Rancher ----------------

		[Fact]
		public void HawkstriderRancher_BuffsAMinionYouPlay_AndItSummonsAHawkstriderWhenItDies()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion rancher = FixtureGameBuilder.PlayMinion(game, "RLK_970");
			Assert.Equal(2, rancher.AttackDamage);
			Assert.Equal(5, rancher.Health);
			Minion yeti = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Yeti);
			Assert.Equal(5, yeti.AttackDamage);
			Assert.Equal(6, yeti.Health);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, "RLK_970t"));
			FixtureGameBuilder.Kill(game, yeti);
			Minion hawkstrider = Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "RLK_970t"));
			Assert.Equal(1, hawkstrider.AttackDamage);
			Assert.Equal(1, hawkstrider.Health);
		}
	}
}
