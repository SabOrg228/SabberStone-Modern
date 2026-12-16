// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Damage, buff, freeze, discover and generate spells.
	/// Every effect goes through the public path: Options() -> PLAY_CARD -> Game.Process.
	/// </summary>
	public class SilentStrikeSpellTest
	{
		private const int Nature = 4;   // SPELL_SCHOOL tag values (SpellSchoolMetadata)
		private const string Ogre = "CS2_200";          // Boulderfist Ogre 6/7
		private const string Worgen = "EX1_010";        // 1 mana 2/1 Stealth
		private const string LootHoarder = "EX1_096";   // 2/1, Deathrattle: draw a card
		private const string Creeper = "FP1_002";       // 1/2, Deathrattle: summon two 1/1 Spectral Spiders
		private const string Belcher = "FP1_012";       // 5 mana, Deathrattle

		private static string[] Yetis(int n) => Enumerable.Repeat(BoardAndWeaponFixture.Yeti, n).ToArray();

		// ---------------- CAP_001 Silent Strike ----------------

		[Fact]
		public void SilentStrike_StealthedMinion_GainsThreeAttack_AndHitsARandomEnemyMinionForIt()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion worgen = CardPlayTestHelper.Board(game.Player1, Worgen);
			Minion ogre = CardPlayTestHelper.Board(game.Player2, Ogre);
			Assert.True(worgen.HasStealth);
			CardPlayTestHelper.PlayFromHand(game, "CAP_001", worgen);
			Assert.Equal(5, worgen.AttackDamage);
			Assert.Equal(5, ogre.Damage);
		}

		[Fact]
		public void SilentStrike_VisibleMinion_OnlyGainsThreeAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion ogre = CardPlayTestHelper.Board(game.Player2, Ogre);
			CardPlayTestHelper.PlayFromHand(game, "CAP_001", yeti);
			Assert.Equal(7, yeti.AttackDamage);
			Assert.Equal(0, ogre.Damage);
		}

		// ---------------- END_023 Bitter End ----------------

		[Fact]
		public void BitterEnd_FreezesTheTargetAndItsNeighbors_DestroyingTheDamagedOnes()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion m0 = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion m1 = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion m2 = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion m3 = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			m2.Damage = 1;
			m3.Damage = 1;
			CardPlayTestHelper.PlayFromHand(game, "END_023", m1);
			Assert.True(m0.IsFrozen);
			Assert.False(DrawAndTargetFixture.Dead(m0));
			Assert.True(m1.IsFrozen);
			Assert.False(DrawAndTargetFixture.Dead(m1));
			Assert.True(DrawAndTargetFixture.Dead(m2));
			Assert.False(DrawAndTargetFixture.Dead(m3));
			Assert.False(m3.IsFrozen);
		}

		[Fact]
		public void BitterEnd_DamagedTarget_IsDestroyed()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion left = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			target.Damage = 2;
			CardPlayTestHelper.PlayFromHand(game, "END_023", target);
			Assert.True(DrawAndTargetFixture.Dead(target));
			Assert.True(left.IsFrozen);
			Assert.False(DrawAndTargetFixture.Dead(left));
		}

		// ---------------- JAIL_515 Shadow Rounds ----------------

		[Fact]
		public void ShadowRounds_TargetSurvives_NothingElseIsHit()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion croc = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			IPlayable card = CardPlayTestHelper.Hand(game, "JAIL_515");
			Assert.False(DrawAndTargetFixture.CanTarget(game, card, mine));
			CardPlayTestHelper.Play(game, card, yeti);
			Assert.Equal(2, yeti.Damage);
			Assert.Equal(0, croc.Damage);
			Assert.Equal(0, mine.Damage);
		}

		[Fact]
		public void ShadowRounds_KillRecastsOnAnotherRandomEnemyMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_515", raider);
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.Equal(2, yeti.Damage);
		}

		[Fact]
		public void ShadowRounds_EveryKillRecasts_UntilNoEnemyMinionIsLeft()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion[] raiders = Enumerable.Range(0, 3).Select(_ => CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider)).ToArray();
			CardPlayTestHelper.PlayFromHand(game, "JAIL_515", raiders[0]);
			Assert.All(raiders, r => Assert.True(DrawAndTargetFixture.Dead(r)));
			Assert.Empty(game.Player2.BoardZone);
		}

		// ---------------- JAM_002 Star Power ----------------

		[Fact]
		public void StarPower_OneEnemyMinion_TakesFiveFourThreeTwoOne()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion ogre = CardPlayTestHelper.Board(game.Player2, Ogre);
			ogre.BaseHealth = 20;
			CardPlayTestHelper.PlayFromHand(game, "JAM_002");
			Assert.Equal(15, ogre.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void StarPower_SpellDamageDoesNotChangeIt()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Kobold);
			Minion ogre = CardPlayTestHelper.Board(game.Player2, Ogre);
			ogre.BaseHealth = 20;
			CardPlayTestHelper.PlayFromHand(game, "JAM_002");
			Assert.Equal(15, ogre.Damage);
		}

		[Fact]
		public void StarPower_SeveralEnemyMinions_SplitTheSameFifteen()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion a = CardPlayTestHelper.Board(game.Player2, Ogre);
			Minion b = CardPlayTestHelper.Board(game.Player2, Ogre);
			a.BaseHealth = 20;
			b.BaseHealth = 20;
			CardPlayTestHelper.PlayFromHand(game, "JAM_002");
			Assert.Equal(15, a.Damage + b.Damage);
		}

		// ---------------- RLK_922 Seal of Blood ----------------

		[Fact]
		public void SealOfBlood_GivesPlusThreePlusThreeAndDivineShield_AndHurtsYourHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "RLK_922", yeti);
			Assert.Equal(7, yeti.AttackDamage);
			Assert.Equal(8, yeti.Health);
			Assert.True(yeti.HasDivineShield);
			Assert.Equal(27, game.Player1.Hero.Health);
		}

		// ---------------- TIME_215 Thunderquake ----------------

		[Fact]
		public void Thunderquake_OneDamageToAllMinions_AndGetsAStaticShock()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TIME_215");
			Assert.Equal(1, mine.Damage);
			Assert.Equal(1, theirs.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			IPlayable shock = Assert.Single(game.Player1.HandZone);
			Assert.Equal("TIME_218", shock.Card.Id);
		}

		// ---------------- TTN_483 Serenity ----------------

		[Fact]
		public void Serenity_EnemyMinionsLoseTwoAttack_AndThoseAtZeroAreDestroyed()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			Minion wisp = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TTN_483");
			Assert.False(DrawAndTargetFixture.Dead(yeti));
			Assert.Equal(2, yeti.AttackDamage);
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.True(DrawAndTargetFixture.Dead(wisp));
			Assert.Equal(4, mine.AttackDamage);
		}

		// ---------------- GDB_445 Meteor Storm ----------------

		[Fact]
		public void MeteorStorm_FiveDamageToAllMinions_AndShufflesFiveAsteroids()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion ogre = CardPlayTestHelper.Board(game.Player2, Ogre);
			CardPlayTestHelper.PlayFromHand(game, "GDB_445");
			Assert.True(DrawAndTargetFixture.Dead(mine));
			Assert.Equal(5, ogre.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(5, CardPlayTestHelper.Count(game.Player1.DeckZone, "GDB_430"));
			Assert.Equal(6, game.Player1.DeckZone.Count);
		}

		// ---------------- ONY_013 Bracing Cold ----------------

		[Fact]
		public void BracingCold_RestoresFiveToYourHero_AndDiscountsOneRandomSpellInHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			game.Player1.Hero.Damage = 10;
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			IPlayable frostbolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "ONY_013");
			Assert.Equal(25, game.Player1.Hero.Health);
			// Fireball costs 4 and Frostbolt 2: whichever is picked, the pair loses exactly two.
			Assert.Equal(4, fireball.Cost + frostbolt.Cost);
			Assert.Equal(4, yeti.Cost);
		}

		[Fact]
		public void BracingCold_SingleSpellInHand_CostsTwoLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(game, "ONY_013");
			Assert.Equal(2, fireball.Cost);
		}

		// ---------------- EDR_523 Web of Deception ----------------

		[Fact]
		public void WebOfDeception_ReturnsAFriendlyMinionToHand_AndSummonsAStealthSpider()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable web = CardPlayTestHelper.Hand(game, "EDR_523");
			Assert.False(DrawAndTargetFixture.CanTarget(game, web, theirs));
			CardPlayTestHelper.Play(game, web, yeti);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Yeti));
			Minion spider = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("EDR_523t", spider.Card.Id);
			Assert.Equal(4, spider.AttackDamage);
			Assert.Equal(4, spider.Health);
			Assert.True(spider.HasStealth);
		}

		// ---------------- MIS_100 Helm of Humiliation ----------------

		[Fact]
		public void HelmOfHumiliation_MinusFiveMinusFiveToAMinion_PlusFivePlusFiveToOneInHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion ogre = CardPlayTestHelper.Board(game.Player2, Ogre);
			var held = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "MIS_100", ogre);
			Assert.Equal(1, ogre.AttackDamage);
			Assert.Equal(2, ogre.Health);
			Assert.Equal(9, held.AttackDamage);
			Assert.Equal(10, held.Health);
		}

		// ---------------- MIS_302 Buy One, Get One Freeze ----------------

		[Fact]
		public void BuyOneGetOneFreeze_FreezesTheMinion_AndSummonsAFrozenCopyOnYourSide()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "MIS_302", theirs);
			Assert.True(theirs.IsFrozen);
			Assert.Equal(game.Player2, theirs.Controller);
			Minion copy = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, copy.Card.Id);
			Assert.Equal(game.Player1, copy.Controller);
			Assert.True(copy.IsFrozen);
			Assert.Equal(4, copy.AttackDamage);
			Assert.Equal(5, copy.Health);
		}

		// ---------------- BE_094 Floating Lessons ----------------

		[Fact]
		public void FloatingLessons_GivesPlusTwoPlusTwoToAMinionAndAMinionInHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			var held = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "BE_094", yeti);
			Assert.Equal(6, yeti.AttackDamage);
			Assert.Equal(7, yeti.Health);
			Assert.Equal(4, held.AttackDamage);
			Assert.Equal(5, held.Health);
		}

		// ---------------- BAR_318 Silverleaf Poison ----------------

		[Fact]
		public void SilverleafPoison_WeaponDrawsACardAfterYourHeroAttacks()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);
			CardPlayTestHelper.PlayFromHand(game, "BAR_318");
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Single(game.Player1.HandZone);
			Assert.Single(game.Player1.DeckZone);
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		// Regression: cloning the weapon re-activated BAR_318e's HERO trigger while
		// the copied controller was not yet in Game, so the enchantment's Controller resolved to null.
		[Fact]
		public void SilverleafPoison_ClonedGame_KeepsTheTriggerOnTheCopy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);
			CardPlayTestHelper.PlayFromHand(game, "BAR_318");

			Game copy = game.Clone();
			CardPlayTestHelper.Attack(copy, copy.Player1.Hero, copy.Player2.Hero);

			Assert.Single(copy.Player1.HandZone);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- RLK_536 Shallow Grave ----------------

		[Fact]
		public void ShallowGrave_TriggersTheDeathrattle_ThenDestroysTheMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion hoarder = CardPlayTestHelper.Board(game.Player1, LootHoarder);
			CardPlayTestHelper.PlayFromHand(game, "RLK_536", hoarder);
			Assert.True(DrawAndTargetFixture.Dead(hoarder));
			Assert.Equal(BoardAndWeaponFixture.Yeti, Assert.Single(game.Player1.HandZone).Card.Id);
		}

		[Fact]
		public void ShallowGrave_SummoningDeathrattle_LeavesTheSummonedMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion creeper = CardPlayTestHelper.Board(game.Player1, Creeper);
			CardPlayTestHelper.PlayFromHand(game, "RLK_536", creeper);
			Assert.True(DrawAndTargetFixture.Dead(creeper));
			// Replays (Egg of Khelos): the Deathrattle fires from the spell and again when the minion dies.
			Assert.Equal(4, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
			});
		}

		// ---------------- TID_920 Drown ----------------

		[Fact]
		public void Drown_PutsAnEnemyMinionOnTheBottomOfYourDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable drown = CardPlayTestHelper.Hand(game, "TID_920");
			Assert.False(DrawAndTargetFixture.CanTarget(game, drown, mine));
			CardPlayTestHelper.Play(game, drown, theirs);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Equal(3, game.Player1.DeckZone.Count);
			IPlayable bottom = game.Player1.DeckZone[0];
			Assert.Equal(BoardAndWeaponFixture.Yeti, bottom.Card.Id);
			Assert.Equal(game.Player1, bottom.Controller);
			Assert.Equal(BoardAndWeaponFixture.Raptor, game.Player1.DeckZone.TopCard.Card.Id);
		}

		// ---------------- TIME_447 Power Word: Barrier ----------------

		[Fact]
		public void PowerWordBarrier_GivesDivineShield_AndPlusTwoHealthToMinionsInHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			var held = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.PlayFromHand(game, "TIME_447", yeti);
			Assert.True(yeti.HasDivineShield);
			Assert.Equal(5, yeti.Health);
			Assert.Equal(5, held.Health);
			Assert.Equal(2, held.AttackDamage);
			Assert.True(BoardAndWeaponFixture.InHand(bolt));
		}

		// ---------------- JAIL_436 Widow's Bite ----------------

		[Fact]
		public void WidowsBite_GivesHeroAttackAndArmor_AndAddsWidowsFeast()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_436");
			Assert.Equal(1, game.Player1.Hero.AttackDamage);
			Assert.Equal(1, game.Player1.Hero.Armor);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "JAIL_436t"));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		// ---------------- JAIL_454 Emergency Surgery ----------------

		[Fact]
		public void EmergencySurgery_FourNecronursesAttackTheMinionOneByOne_WithLifesteal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			game.Player1.Hero.Damage = 10;
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable surgery = CardPlayTestHelper.Hand(game, "JAIL_454");
			Assert.False(DrawAndTargetFixture.CanTarget(game, surgery, mine));
			CardPlayTestHelper.Play(game, surgery, yeti);
			Assert.True(DrawAndTargetFixture.Dead(yeti));
			// Two attacks (3 + 3) kill the 4/5 Yeti; the first two Necronurses die to its retaliation.
			Minion[] survivors = BoardAndWeaponFixture.BoardOf(game.Player1, "JAIL_454t");
			Assert.Equal(2, survivors.Length);
			Assert.All(survivors, m =>
			{
				Assert.Equal(3, m.AttackDamage);
				Assert.Equal(1, m.Health);
				Assert.True(m.HasLifeSteal);
				Assert.True(m.Card.IsRace(Race.UNDEAD));
			});
			Assert.Equal(26, game.Player1.Hero.Health);
		}

		// ---------------- JAIL_940 Undeath Sentence ----------------

		[Fact]
		public void UndeathSentence_TriggersTheDeathrattleOfAFriendlyMinionThatDied()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, Yetis(3));
			Minion hoarder = CardPlayTestHelper.Board(game.Player1, LootHoarder);
			FixtureGameBuilder.Kill(game, hoarder);
			Assert.Single(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_940");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void UndeathSentence_SummoningDeathrattle_SummonsAgain()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion creeper = CardPlayTestHelper.Board(game.Player1, Creeper);
			FixtureGameBuilder.Kill(game, creeper);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_940");
			Assert.Equal(4, game.Player1.BoardZone.Count);
		}

		// ---------------- MAW_002 Habeas Corpses ----------------

		[Fact]
		public void HabeasCorpses_DiscoversADeadFriendlyMinion_WithRush_ThatDiesAtEndOfTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			string[] dead = { BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Raider };
			foreach (string id in dead)
				FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, id));
			Assert.Empty(game.Player1.BoardZone);
			CardPlayTestHelper.PlayFromHand(game, "MAW_002");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.Contains(c.Id, dead));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Minion revived = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(picked.Card.Id, revived.Card.Id);
			Assert.True(revived.IsRush);
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.BoardZone);
		}

		// ---------------- TOY_826 Threads of Despair ----------------

		[Fact]
		public void ThreadsOfDespair_AFriendlyMinionDies_DealsOneToAllMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion raider = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raider);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TOY_826");
			FixtureGameBuilder.Kill(game, raider);
			Assert.Equal(1, croc.Damage);
			Assert.Equal(1, yeti.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void ThreadsOfDespair_AnEnemyMinionDies_AlsoDealsOneToAllMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TOY_826");
			FixtureGameBuilder.Kill(game, yeti);
			Assert.Equal(1, croc.Damage);
		}

		[Fact]
		public void ThreadsOfDespair_OnlyMinionsOnTheBoardGetTheDeathrattle()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TOY_826");
			Minion later = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.Kill(game, later);
			Assert.Equal(0, yeti.Damage);
		}

		// ---------------- ETC_417 Blackrock 'n' Roll ----------------

		[Fact]
		public void BlackrockNRoll_MinionsInDeckGainAttackAndHealthEqualToTheirCost()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			var deck = CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Wisp);
			var inHand = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "ETC_417");
			var yeti = (Minion)deck[0];
			var croc = (Minion)deck[2];
			var wisp = (Minion)deck[3];
			Assert.Equal(8, yeti.AttackDamage);
			Assert.Equal(9, yeti.Health);
			Assert.Equal(4, croc.AttackDamage);
			Assert.Equal(5, croc.Health);
			Assert.Equal(1, wisp.AttackDamage);
			Assert.Equal(1, wisp.Health);
			Assert.Equal(4, inHand.AttackDamage);
			Assert.Equal(4, game.Player1.DeckZone.Count);
		}

		// ---------------- TSC_631 Schooling ----------------

		[Fact]
		public void Schooling_AddsThreePiranhaSwarmersToYourHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "TSC_631");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone.Cast<Minion>(), m =>
			{
				Assert.Equal("Piranha Swarmer", m.Card.Name);
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
			});
		}

		// ---------------- YOP_019 Conjure Mana Biscuit ----------------

		[Fact]
		public void ConjureManaBiscuit_AddsABiscuit_ThatRefreshesTwoManaCrystals()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "YOP_019");
			IPlayable biscuit = Assert.Single(game.Player1.HandZone);
			Assert.Equal("YOP_019t", biscuit.Card.Id);
			Assert.Equal(0, biscuit.Cost);
			Assert.Equal(8, game.Player1.RemainingMana);
			CardPlayTestHelper.Play(game, biscuit);
			Assert.Equal(10, game.Player1.RemainingMana);
		}

		// ---------------- SW_405 Sketchy Information ----------------

		[Fact]
		public void SketchyInformation_DrawsADeathrattleCard_AndTriggersItsDeathrattle()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, LootHoarder, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "SW_405");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, LootHoarder));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Croc));
			Assert.Empty(game.Player1.DeckZone);
		}

		[Fact]
		public void SketchyInformation_DeathrattleCardCostingFive_IsNotDrawn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, Belcher, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "SW_405");
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- TOY_851 Bottomless Toy Chest ----------------

		[Fact]
		public void BottomlessToyChest_DiscoversACardFromYourDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			string[] deck = { BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Wisp };
			CardPlayTestHelper.Deck(game.Player1, deck);
			CardPlayTestHelper.PlayFromHand(game, "TOY_851");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.Contains(c.Id, deck));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, picked.Card.Id));
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void BottomlessToyChest_WithSpellDamage_GetsTwoCopies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			string[] deck = { BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Wisp };
			CardPlayTestHelper.Deck(game.Player1, deck);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Kobold);
			CardPlayTestHelper.PlayFromHand(game, "TOY_851");
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, picked.Card.Id));
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		// ---------------- WW_411 Stick Up ----------------

		[Fact]
		public void StickUp_DiscoversAQuickdrawCardFromAnotherClass()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "WW_411");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(1, c[GameTag.QUICKDRAW]);
				Assert.NotEqual(CardClass.ROGUE, c.Class);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(picked.Card.Id, Assert.Single(game.Player1.HandZone).Card.Id);
		}

		// ---------------- REV_945 Sketchy Stranger ----------------

		[Fact]
		public void SketchyStranger_Battlecry_DiscoversASecretFromAnotherClass()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			var stranger = FixtureGameBuilder.PlayMinion(game, "REV_945");
			Assert.Equal(2, stranger.AttackDamage);
			Assert.Equal(2, stranger.Health);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.True(c.IsSecret);
				Assert.NotEqual(CardClass.MAGE, c.Class);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(picked.Card.Id, Assert.Single(game.Player1.HandZone).Card.Id);
		}

		// ---------------- EDR_270 Horn of Plenty ----------------

		[Fact]
		public void HornOfPlenty_DiscoversANatureSpellCostingTwoLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "EDR_270");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.Equal(Nature, c[GameTag.SPELL_SCHOOL]);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(picked.Card.Id, got.Card.Id);
			Assert.Equal(System.Math.Max(0, got.Card.Cost - 2), got.Cost);
		}

		// ---------------- DINO_426 Ritual of Life ----------------

		[Fact]
		public void RitualOfLife_DiscoversAThreeCostMinion_AndSummonsATwoThreeCopy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, "DINO_426");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.Equal(3, c.Cost);
			});
			// Lightspawn (EX1_335) keeps Attack equal to Health, so a 2/3 copy of it is 3/3.
			int index = System.Array.FindIndex(choices, c => c.Id != "EX1_335");
			IPlayable picked = CardPlayTestHelper.Pick(game, index);
			Minion copy = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(picked.Card.Id, copy.Card.Id);
			Assert.Equal(2, copy.AttackDamage);
			Assert.Equal(3, copy.Health);
		}

		// ---------------- GDB_479 Nebula ----------------

		[Fact]
		public void Nebula_DiscoversTwoEightCostMinions_SummonedWithTauntAndElusive()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			game.SetRandomSeed(1);
			CardPlayTestHelper.PlayFromHand(game, "GDB_479");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.Equal(8, c.Cost);
			});
			CardPlayTestHelper.Pick(game);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.Equal(8, c.Cost);
			});
			CardPlayTestHelper.Pick(game);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal(8, m.Card.Cost);
				Assert.True(m.HasTaunt);
				Assert.True(m.CantBeTargetedBySpells);
			});
		}

		// ---------------- AV_405 Contraband Stash , finding regression ----------------

		// Wild seed 1395: a Paladin discovered Contraband Stash; for a non-Rogue the Stash itself is a card from
		// another class, causing it to replay itself indefinitely. Stash now excludes itself.
		[Fact]
		public void ContrabandStash_PlayedByANonRogue_DoesNotReplayItself()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "CS2_033"); // Mage Water Elemental, other class.
			game.Player1.UsedMana = 0;

			CardPlayTestHelper.PlayFromHand(game, "AV_405");

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_033"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.GraveyardZone, "AV_405"));
		}
	}
}
