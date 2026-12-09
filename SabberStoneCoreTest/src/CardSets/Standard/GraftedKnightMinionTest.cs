// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// fixture constants and helpers on top of <see cref="BoardAndWeaponFixture"/> (explicit decks, empty hands,
	/// 10 mana, Wild).
	/// </summary>
	internal static class DiscountFixture
	{
		internal const int Holy = 5;                    // SPELL_SCHOOL tag values (SpellSchoolMetadata)
		internal const int Shadow = 6;

		internal const string ShadowSpell = "CS2_234";  // Shadow Word: Pain, Shadow school
		internal const string Mech = "GVG_044";         // Spider Tank 3/4, 3 mana, Mech
		internal const string Cairne = "EX1_110";       // Cairne Bloodhoof, 6 mana, Deathrattle
		internal const string LightningBolt = "EX1_238"; // Nature, 1 mana, Overload (1)
		internal const string Agent = "EX1_134";        // SI:7 Agent, Combo
		internal const string Huffer = "NEW1_034";      // Animal Companions
		internal const string Leokk = "NEW1_033";
		internal const string Misha = "NEW1_032";
		// BoardAndWeaponFixture.Wisp and BoardAndWeaponFixture.CoreHound carry no 255130 races in the engine (Wisp is not Undead, Core Hound not Elemental).
		internal const string Undead = "RLK_503";       // 1/3 Undead, Battlecry only (placed directly)
		internal const string ElementalBeast = "UNG_084"; // Fire Plume Phoenix, 4 mana, Elemental + Beast

		/// <summary>The cost a card shows after being reduced by <paramref name="by"/>.</summary>
		internal static int Discounted(IPlayable p, int by) => System.Math.Max(0, p.Card.Cost - by);
	}

	/// <summary>
	/// Battlecry and deathrattle minions (and one weapon).
	/// Every effect goes through the public path: Options() -> PLAY_CARD -> Game.Process.
	/// </summary>
	public class GraftedKnightMinionTest
	{
		// ---------------- BE_285 Grafted Knight ----------------

		[Fact]
		public void GraftedKnight_IsAThreeThreeLifesteal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion knight = FixtureGameBuilder.PlayMinion(game, "BE_285");
			Assert.Equal(3, knight.AttackDamage);
			Assert.Equal(3, knight.Health);
			Assert.True(knight.HasLifeSteal);
		}

		[Fact]
		public void GraftedKnight_AttackingTheHero_HealsYourHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			game.Player1.Hero.Damage = 10;
			Minion knight = CardPlayTestHelper.Board(game.Player1, "BE_285");
			CardPlayTestHelper.Attack(game, knight, game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(23, game.Player1.Hero.Health);
		}

		// ---------------- BT_722 Guardian Augmerchant ----------------

		[Fact]
		public void GuardianAugmerchant_DamagesAnEnemyMinionByOne_AndGivesItDivineShield()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion croc = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			var merchant = (Minion)CardPlayTestHelper.PlayFromHand(game, "BT_722", croc);
			Assert.Equal(2, merchant.AttackDamage);
			Assert.Equal(1, merchant.Health);
			Assert.Equal(1, croc.Damage);
			Assert.True(croc.HasDivineShield);
		}

		[Fact]
		public void GuardianAugmerchant_CanTargetAFriendlyMinionToo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BT_722", yeti);
			Assert.Equal(1, yeti.Damage);
			Assert.True(yeti.HasDivineShield);
		}

		// ---------------- GDB_132 Relentless Wrathguard ----------------

		[Fact]
		public void RelentlessWrathguard_KillingTheTarget_DiscoversADemon()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			var guard = (Minion)CardPlayTestHelper.PlayFromHand(game, "GDB_132", raider);
			Assert.Equal(4, guard.AttackDamage);
			Assert.Equal(2, guard.Health);
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.True(c.IsRace(Race.DEMON));
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(picked.Card.Id, got.Card.Id);
		}

		[Fact]
		public void RelentlessWrathguard_TargetSurvives_NoDiscover_AndOnlyEnemiesAreTargets()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			IPlayable guard = CardPlayTestHelper.Hand(game, "GDB_132");
			Assert.False(DrawAndTargetFixture.CanTarget(game, guard, mine));
			CardPlayTestHelper.Play(game, guard, yeti);
			Assert.Equal(2, yeti.Damage);
			Assert.Null(game.Player1.Choice);
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- GDB_862 Galactic Crusader ----------------

		[Fact]
		public void GalacticCrusader_IsAThreeNineTauntDraenei()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion crusader = FixtureGameBuilder.PlayMinion(game, "GDB_862");
			Assert.Equal(3, crusader.AttackDamage);
			Assert.Equal(9, crusader.Health);
			Assert.True(crusader.HasTaunt);
			Assert.True(crusader.Card.IsRace(Race.DRAENEI));
		}

		[Fact]
		public void GalacticCrusader_Deathrattle_GetsTwoHolySpellsCostingThreeLess()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.PRIEST, 251953);
			Minion crusader = CardPlayTestHelper.Board(game.Player1, "GDB_862");
			FixtureGameBuilder.Kill(game, crusader);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.Equal(DiscountFixture.Holy, p.Card[GameTag.SPELL_SCHOOL]);
				Assert.Equal(DiscountFixture.Discounted(p, 3), p.Cost);
			});
		}

		// ---------------- JAIL_399 Imp Gang Stooge ----------------

		[Fact]
		public void ImpGangStooge_IsATwoFiveTauntDemon()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion stooge = FixtureGameBuilder.PlayMinion(game, "JAIL_399");
			Assert.Equal(2, stooge.AttackDamage);
			Assert.Equal(5, stooge.Health);
			Assert.True(stooge.HasTaunt);
			Assert.True(stooge.Card.IsRace(Race.DEMON));
		}

		[Fact]
		public void ImpGangStooge_Deathrattle_PutsTwoEightEightsOnTheBottomOfTheDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			Minion stooge = CardPlayTestHelper.Board(game.Player1, "JAIL_399");
			FixtureGameBuilder.Kill(game, stooge);
			Assert.Equal(5, game.Player1.DeckZone.Count);
			for (int i = 0; i < 2; i++)
			{
				var token = (Minion)game.Player1.DeckZone[i];
				Assert.Equal("JAIL_399t1", token.Card.Id);
				Assert.Equal(8, token.AttackDamage);
				Assert.Equal(8, token.Health);
				Assert.True(token.HasTaunt);
				Assert.True(token.HasLifeSteal);
			}
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.DeckZone.Skip(2), BoardAndWeaponFixture.Yeti));
		}

		// ---------------- RLK_957 Wailing Banshee ----------------

		[Fact]
		public void WailingBanshee_IsATwoOneUndead()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion banshee = FixtureGameBuilder.PlayMinion(game, "RLK_957");
			Assert.Equal(2, banshee.AttackDamage);
			Assert.Equal(1, banshee.Health);
			Assert.True(banshee.Card.IsRace(Race.UNDEAD));
		}

		[Fact]
		public void WailingBanshee_Deathrattle_BuffsTheOtherFriendlyUndead()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion banshee = CardPlayTestHelper.Board(game.Player1, "RLK_957");
			Minion undead = CardPlayTestHelper.Board(game.Player1, DiscountFixture.Undead);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion enemyUndead = CardPlayTestHelper.Board(game.Player2, DiscountFixture.Undead);
			FixtureGameBuilder.Kill(game, banshee);
			Assert.Equal(3, undead.AttackDamage);
			Assert.Equal(4, undead.Health);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
			Assert.Equal(1, enemyUndead.AttackDamage);
			Assert.Equal(3, enemyUndead.Health);
		}

		// ---------------- SCH_160 Wandmaker ----------------

		[Fact]
		public void Wandmaker_AddsAOneCostSpellOfYourClass()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			var wandmaker = FixtureGameBuilder.PlayMinion(game, "SCH_160");
			Assert.Equal(2, wandmaker.AttackDamage);
			Assert.Equal(2, wandmaker.Health);
			IPlayable spell = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, spell.Card.Type);
			Assert.Equal(1, spell.Card.Cost);
			Assert.Equal(CardClass.MAGE, spell.Card.Class);
		}

		// ---------------- SW_434 Loan Shark ----------------

		[Fact]
		public void LoanShark_Battlecry_GivesYourOpponentACoin()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion shark = FixtureGameBuilder.PlayMinion(game, "SW_434");
			Assert.Equal(3, shark.AttackDamage);
			Assert.Equal(4, shark.Health);
			Assert.True(shark.Card.IsRace(Race.BEAST));
			IPlayable coin = Assert.Single(game.Player2.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Coin, coin.Card.Id);
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void LoanShark_Deathrattle_GetsTwoCoins()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion shark = CardPlayTestHelper.Board(game.Player1, "SW_434");
			FixtureGameBuilder.Kill(game, shark);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Coin));
		}

		// ---------------- TSC_632 Click-Clocker ----------------

		[Fact]
		public void ClickClocker_IsAOneOneMechBeastWithDivineShield()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion clocker = FixtureGameBuilder.PlayMinion(game, "TSC_632");
			Assert.Equal(1, clocker.AttackDamage);
			Assert.Equal(1, clocker.Health);
			Assert.True(clocker.HasDivineShield);
			Assert.True(clocker.Card.IsRace(Race.MECHANICAL));
			Assert.True(clocker.Card.IsRace(Race.BEAST));
		}

		[Fact]
		public void ClickClocker_Battlecry_BuffsAMechInHand_AndNothingElse()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			var tank = (Minion)CardPlayTestHelper.Hand(game, DiscountFixture.Mech);
			var yeti = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "TSC_632");
			Assert.Equal(tank.Card.ATK + 1, tank.AttackDamage);
			Assert.Equal(tank.Card.Health + 1, tank.Health);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
		}

		// ---------------- TTN_468 Steam Guardian ----------------

		[Fact]
		public void SteamGuardian_DrawsASpell_AndTheDrawnFireSpellCostsOneLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Yeti);
			Minion guardian = FixtureGameBuilder.PlayMinion(game, "TTN_468");
			Assert.Equal(3, guardian.AttackDamage);
			Assert.Equal(3, guardian.Health);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Fireball, drawn.Card.Id);
			Assert.Equal(3, drawn.Cost);
			IPlayable left = Assert.Single(game.Player1.DeckZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, left.Card.Id);
		}

		[Fact]
		public void SteamGuardian_ReducesAFireSpellAlreadyInHand_ButNotOtherSchools()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt);
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			FixtureGameBuilder.PlayMinion(game, "TTN_468");
			Assert.Equal(3, fireball.Cost);
			IPlayable frostbolt = game.Player1.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.Frostbolt);
			Assert.Equal(2, frostbolt.Cost);
		}

		// ---------------- TLC_461 Scrappy Scavenger ----------------

		[Fact]
		public void ScrappyScavenger_DiscoversACardCostingYourRemainingMana()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "TLC_461");
			Assert.Equal(9, game.Player1.RemainingMana);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.Equal(9, c.Cost));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(picked.Card.Id, got.Card.Id);
		}

		[Fact]
		public void ScrappyScavenger_FollowsTheRemainingMana()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 6;
			FixtureGameBuilder.PlayMinion(game, "TLC_461");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.Equal(5, c.Cost));
		}

		// ---------------- TOY_391 Caricature Artist ----------------

		[Fact]
		public void CaricatureArtist_DrawsAFivePlusMinion_WithAMustache()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.CoreHound, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "TOY_391");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.CoreHound, drawn.Card.Id);
			Assert.True(LocationAndEnchantFixture.HasEnchantment(drawn, "TOY_391e"));
			IPlayable left = Assert.Single(game.Player1.DeckZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, left.Card.Id);
		}

		[Fact]
		public void CaricatureArtist_NoFivePlusMinionInDeck_DrawsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "TOY_391");
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- ETC_536 Audio Splitter ----------------

		[Fact]
		public void AudioSplitter_Deathrattle_CopiesTheHighestCostSpellInHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion splitter = CardPlayTestHelper.Board(game.Player1, "ETC_536");
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Moonfire);
			FixtureGameBuilder.Kill(game, splitter);
			Assert.Equal(4, game.Player1.HandZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Fireball));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Frostbolt));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Moonfire));
		}

		[Fact]
		public void AudioSplitter_Deathrattle_NoSpellInHand_CopiesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion splitter = CardPlayTestHelper.Board(game.Player1, "ETC_536");
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.Kill(game, splitter);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- BT_131 Ysiel Windsinger ----------------

		[Fact]
		public void YsielWindsinger_SpellsCostOneThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			Minion ysiel = FixtureGameBuilder.PlayMinion(game, "BT_131");
			Assert.Equal(5, ysiel.AttackDamage);
			Assert.Equal(5, ysiel.Health);
			Assert.Equal(1, fireball.Cost);
			Assert.Equal(4, yeti.Cost);
			CardPlayTestHelper.Play(game, fireball, game.Player2.Hero);
			Assert.Equal(24, game.Player2.Hero.Health);
			Assert.Equal(0, game.Player1.RemainingMana);
		}

		[Fact]
		public void YsielWindsinger_CostsReturnNextTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			FixtureGameBuilder.PlayMinion(game, "BT_131");
			Assert.Equal(1, fireball.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, fireball.Cost);
		}

		// ---------------- BT_307 Darkglare ----------------

		[Fact]
		public void Darkglare_HeroTookDamageThisTurn_RefreshesThreeManaCrystals()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			LocationAndEnchantFixture.DealToOwnHero(game, 1);
			Assert.Equal(29, game.Player1.Hero.Health);
			Minion darkglare = FixtureGameBuilder.PlayMinion(game, "BT_307");
			Assert.Equal(3, darkglare.AttackDamage);
			Assert.Equal(4, darkglare.Health);
			Assert.True(darkglare.Card.IsRace(Race.DEMON));
			Assert.Equal(10, game.Player1.RemainingMana);
		}

		[Fact]
		public void Darkglare_HeroUndamaged_RefreshesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.PlayMinion(game, "BT_307");
			Assert.Equal(7, game.Player1.RemainingMana);
		}

		// ---------------- CORE_DMF_511 Foxy Fraud ----------------

		[Fact]
		public void FoxyFraud_NextComboCardCostsTwoLess_ThisTurnOnly()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			IPlayable agent = CardPlayTestHelper.Hand(game, DiscountFixture.Agent);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			int cost = agent.Cost;
			Minion fraud = FixtureGameBuilder.PlayMinion(game, "CORE_DMF_511");
			Assert.Equal(3, fraud.AttackDamage);
			Assert.Equal(2, fraud.Health);
			Assert.Equal(cost - 2, agent.Cost);
			Assert.Equal(4, yeti.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(cost, agent.Cost);
		}

		[Fact]
		public void FoxyFraud_DiscountEndsAfterTheFirstComboCard()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			IPlayable first = CardPlayTestHelper.Hand(game, DiscountFixture.Agent);
			IPlayable second = CardPlayTestHelper.Hand(game, DiscountFixture.Agent);
			int cost = first.Cost;
			FixtureGameBuilder.PlayMinion(game, "CORE_DMF_511");
			Assert.Equal(cost - 2, first.Cost);
			Assert.Equal(cost - 2, second.Cost);
			CardPlayTestHelper.Play(game, first, game.Player2.Hero);
			Assert.Equal(cost, second.Cost);
		}

		// ---------------- ETC_359 Flowrider ----------------

		[Fact]
		public void Flowrider_Overloaded_DiscoversASpellFromYourDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, DiscountFixture.LightningBolt, game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(1, game.Player1.OverloadLocked);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Yeti);
			var flowrider = (Minion)CardPlayTestHelper.PlayFromHand(game, "ETC_359");
			Assert.Equal(2, flowrider.AttackDamage);
			Assert.Equal(1, flowrider.Health);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			string[] spells = { BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Fireball };
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.Contains(c.Id, spells);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, picked.Card.Id));
		}

		[Fact]
		public void Flowrider_NotOverloaded_NoDiscover()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "ETC_359");
			Assert.Null(game.Player1.Choice);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(4, game.Player1.DeckZone.Count);
		}

		// ---------------- ETC_375 Peaceful Piper ----------------

		[Fact]
		public void PeacefulPiper_ChoiceOne_DrawsABeastFromTheDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "ETC_375", 1);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Croc, drawn.Card.Id);
			IPlayable left = Assert.Single(game.Player1.DeckZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, left.Card.Id);
		}

		[Fact]
		public void PeacefulPiper_ChoiceTwo_DiscoversABeast()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "ETC_375", 2);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.True(c.IsRace(Race.BEAST)));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(picked.Card.Id, got.Card.Id);
		}

		// ---------------- RLK_217 Scourge Illusionist ----------------

		[Fact]
		public void ScourgeIllusionist_Deathrattle_AddsAFourFourCopyOfADeathrattleMinionFromTheDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, DiscountFixture.Cairne, BoardAndWeaponFixture.Yeti);
			Minion illusionist = CardPlayTestHelper.Board(game.Player1, "RLK_217");
			FixtureGameBuilder.Kill(game, illusionist);
			var copy = (Minion)Assert.Single(game.Player1.HandZone);
			Assert.Equal(DiscountFixture.Cairne, copy.Card.Id);
			Assert.Equal(4, copy.AttackDamage);
			Assert.Equal(4, copy.Health);
			Assert.Equal(DiscountFixture.Discounted(copy, 4), copy.Cost);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, DiscountFixture.Cairne));
		}

		[Fact]
		public void ScourgeIllusionist_Deathrattle_NoDeathrattleMinionInDeck_AddsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			Minion illusionist = CardPlayTestHelper.Board(game.Player1, "RLK_217");
			FixtureGameBuilder.Kill(game, illusionist);
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- SW_032 Granite Forgeborn ----------------

		[Fact]
		public void GraniteForgeborn_ReducesElementalsInHandAndDeckByOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			var deck = CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Elemental);
			IPlayable handElemental = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Elemental);
			IPlayable phoenix = CardPlayTestHelper.Hand(game, DiscountFixture.ElementalBeast);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			Minion forgeborn = FixtureGameBuilder.PlayMinion(game, "SW_032");
			Assert.Equal(4, forgeborn.AttackDamage);
			Assert.Equal(5, forgeborn.Health);
			Assert.Equal(DiscountFixture.Discounted(handElemental, 1), handElemental.Cost);
			Assert.Equal(3, phoenix.Cost);
			Assert.Equal(4, yeti.Cost);
			Assert.Equal(DiscountFixture.Discounted(deck[1], 1), deck[1].Cost);
			Assert.Equal(4, deck[0].Cost);
		}

		// ---------------- TIME_730 Kaldorei Cultivator ----------------

		[Fact]
		public void KaldoreiCultivator_DiscoversTwoBeasts_AndPutsThemOnTheBottomWithPlusFivePlusFive()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "TIME_730");
			Card[] first = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, first.Length);
			Assert.All(first, c => Assert.True(c.IsRace(Race.BEAST)));
			IPlayable one = CardPlayTestHelper.Pick(game);
			Card[] second = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, second.Length);
			Assert.All(second, c => Assert.True(c.IsRace(Race.BEAST)));
			IPlayable two = CardPlayTestHelper.Pick(game);
			Assert.Null(game.Player1.Choice);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(4, game.Player1.DeckZone.Count);
			Minion[] bottom = { (Minion)game.Player1.DeckZone[0], (Minion)game.Player1.DeckZone[1] };
			Assert.Equal(new[] { one.Card.Id, two.Card.Id }.OrderBy(i => i).ToArray(),
				bottom.Select(m => m.Card.Id).OrderBy(i => i).ToArray());
			Assert.All(bottom, m =>
			{
				Assert.Equal(m.Card.ATK + 5, m.AttackDamage);
				Assert.Equal(m.Card.Health + 5, m.Health);
			});
			Assert.Equal(BoardAndWeaponFixture.Yeti, game.Player1.DeckZone[2].Card.Id);
			Assert.Equal(BoardAndWeaponFixture.Yeti, game.Player1.DeckZone[3].Card.Id);
		}

		// ---------------- GDB_461 Astral Vigilant ----------------

		[Fact]
		public void AstralVigilant_GetsACopyOfTheLastDraeneiYouPlayed()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(game, "GDB_862");
			Minion vigilant = FixtureGameBuilder.PlayMinion(game, "GDB_461");
			Assert.Equal(1, vigilant.AttackDamage);
			Assert.Equal(2, vigilant.Health);
			IPlayable copy = Assert.Single(game.Player1.HandZone);
			Assert.Equal("GDB_862", copy.Card.Id);
		}

		[Fact]
		public void AstralVigilant_OtherMinionsPlayedInBetween_StillCopiesTheDraenei()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(game, "GDB_862");
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Raider);
			FixtureGameBuilder.PlayMinion(game, "GDB_461");
			IPlayable copy = Assert.Single(game.Player1.HandZone);
			Assert.Equal("GDB_862", copy.Card.Id);
		}

		[Fact]
		public void AstralVigilant_NoDraeneiPlayed_GetsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Raider);
			FixtureGameBuilder.PlayMinion(game, "GDB_461");
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- TLC_EVENT_402 Staff of the Endbringer ----------------

		[Fact]
		public void StaffOfTheEndbringer_IsAOneSixWeapon()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			BoardAndWeaponFixture.PlayWeapon(game, "TLC_EVENT_402");
			Weapon staff = game.Player1.Hero.Weapon;
			Assert.NotNull(staff);
			Assert.Equal("TLC_EVENT_402", staff.Card.Id);
			Assert.Equal(1, staff.AttackDamage);
			Assert.Equal(6, staff.Durability);
		}

		[Fact]
		public void StaffOfTheEndbringer_Deathrattle_WhenReplaced_DestroysAllMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			BoardAndWeaponFixture.PlayWeapon(game, "TLC_EVENT_402");
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);
			Assert.Equal(BoardAndWeaponFixture.WarAxe, game.Player1.Hero.Weapon.Card.Id);
			Assert.True(DrawAndTargetFixture.Dead(mine));
			Assert.True(DrawAndTargetFixture.Dead(theirs));
			Assert.Empty(game.Player1.BoardZone);
			Assert.Empty(game.Player2.BoardZone);
		}

		// ---------------- MEND_301 Spiritspeaker ----------------

		[Fact]
		public void Spiritspeaker_OffersTheThreeAnimalCompanions_AndSummonsTheChosenOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion speaker = FixtureGameBuilder.PlayMinion(game, "MEND_301");
			Assert.Equal(2, speaker.AttackDamage);
			Assert.Equal(2, speaker.Health);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(new[] { DiscountFixture.Misha, DiscountFixture.Leokk, DiscountFixture.Huffer },
				choices.Select(c => c.Id).OrderBy(i => i).ToArray());
			CardPlayTestHelper.Pick(game, System.Array.FindIndex(choices, c => c.Id == DiscountFixture.Leokk));
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, DiscountFixture.Leokk));
		}

		[Fact]
		public void Spiritspeaker_SummonsMishaWhenChosen()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			FixtureGameBuilder.PlayMinion(game, "MEND_301");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			CardPlayTestHelper.Pick(game, System.Array.FindIndex(choices, c => c.Id == DiscountFixture.Misha));
			Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, DiscountFixture.Misha));
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, DiscountFixture.Leokk));
		}

		// ---------------- AV_222 Spammy Arcanist ----------------

		[Fact]
		public void SpammyArcanist_RepeatsWhileAnythingDies()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion wisp = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			Minion croc = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion arcanist = FixtureGameBuilder.PlayMinion(game, "AV_222");
			Assert.Equal(3, arcanist.AttackDamage);
			Assert.Equal(4, arcanist.Health);
			Assert.True(DrawAndTargetFixture.Dead(wisp));
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.False(DrawAndTargetFixture.Dead(croc));
			Assert.Equal(2, croc.Damage);
			Assert.Equal(0, arcanist.Damage);
		}

		[Fact]
		public void SpammyArcanist_NothingDies_HitsOnce()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion arcanist = FixtureGameBuilder.PlayMinion(game, "AV_222");
			Assert.Equal(1, mine.Damage);
			Assert.Equal(1, theirs.Damage);
			Assert.Equal(0, arcanist.Damage);
		}
	}
}
