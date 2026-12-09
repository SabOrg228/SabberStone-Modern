// SPDX-License-Identifier: AGPL-3.0-or-later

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
	/// Damage spells and minions. Every effect goes through the public
	/// path: Options() -> PLAY_CARD -> Game.Process. Tanks (20 health) keep random splits from killing anything,
	/// so the total damage stays exact.
	/// </summary>
	public class ShadowDanceDamageTest
	{
		private const string Ogre = "CS2_200";          // Boulderfist Ogre 6/7, 6 mana
		private const string Blessing = "CS2_092";      // Blessing of Kings: +4/+4
		private const string Frog = "hexfrog";          // Frog 0/1 Taunt (Pop-Up Book token)
		private const string Spirit = "SCH_253t";       // Spirit of Vengeance 3/3
		private const string Cinder = "TLC_249";        // Sizzling Cinder 2/1

		private static Minion Tank(Controller c, string id = Ogre)
		{
			Minion m = CardPlayTestHelper.Board(c, id);
			m.BaseHealth = 20;
			return m;
		}

		private static int Dealt(params Minion[] minions) => minions.Sum(m => m.Damage);

		private static int HeroLoss(Controller c) => 30 - c.Hero.Health;

		// ---------------- BE_071 Shadow Dance ----------------

		[Fact]
		public void ShadowDance_HitsOnlyUndamagedEnemies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion fresh = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion hurt = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			hurt.Damage = 1;
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_071");
			Assert.Equal(1, fresh.Damage);
			Assert.Equal(1, hurt.Damage);
			Assert.Equal(0, mine.Damage);
			Assert.Equal(1, HeroLoss(game.Player2));
		}

		[Fact]
		public void ShadowDance_DamagedEnemyHero_IsSkipped()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			game.Player2.Hero.Damage = 5;
			Minion fresh = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_071");
			Assert.Equal(1, fresh.Damage);
			Assert.Equal(25, game.Player2.Hero.Health);
		}

		// ---------------- BE_284 The Cold Dark Void ----------------

		[Fact]
		public void ColdDarkVoid_FourToTheTarget_TwoToBothNeighbors()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion m0 = Tank(game.Player2);
			Minion m1 = Tank(game.Player2);
			Minion m2 = Tank(game.Player2);
			Minion m3 = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "BE_284", m2);
			Assert.Equal(0, m0.Damage);
			Assert.Equal(2, m1.Damage);
			Assert.Equal(4, m2.Damage);
			Assert.Equal(2, m3.Damage);
		}

		[Fact]
		public void ColdDarkVoid_EdgeTarget_HasOneNeighbor_AndSpellDamageApplies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Tank(game.Player1, BoardAndWeaponFixture.Kobold);
			Minion m0 = Tank(game.Player2);
			Minion m1 = Tank(game.Player2);
			Minion m2 = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "BE_284", m0);
			Assert.Equal(5, m0.Damage);
			Assert.Equal(3, m1.Damage);
			Assert.Equal(0, m2.Damage);
		}

		[Fact]
		public void ColdDarkVoid_FizzlesWhenWretchedTutorKillsTheTargetFirst()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			FixtureGameBuilder.PlayMinion(game, "SCH_313");
			Minion left = Tank(game.Player1);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			Minion right = Tank(game.Player1);

			CardPlayTestHelper.PlayFromHand(game, "BE_284", target);

			Assert.Same(game.Player1.GraveyardZone, target.Zone);
			Assert.Equal(2, left.Damage);
			Assert.Equal(2, right.Damage);
		}

		// ---------------- BE_EVENT_102 Dark Terraforming ----------------

		[Fact]
		public void DarkTerraforming_LeftEdgeTarget_DamageFallsByOneForEachStep()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion[] row = Enumerable.Range(0, 6).Select(_ => Tank(game.Player2)).ToArray();
			CardPlayTestHelper.PlayFromHand(game, "BE_EVENT_102", row[0]);
			Assert.Equal(new[] { 5, 4, 3, 2, 1, 0 }, row.Select(m => m.Damage).ToArray());
		}

		[Fact]
		public void DarkTerraforming_MiddleTarget_ContinuesBothWays_IgnoringSpellDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Tank(game.Player1, BoardAndWeaponFixture.Kobold);
			Minion[] row = Enumerable.Range(0, 5).Select(_ => Tank(game.Player2)).ToArray();
			CardPlayTestHelper.PlayFromHand(game, "BE_EVENT_102", row[2]);
			Assert.Equal(new[] { 3, 4, 5, 4, 3 }, row.Select(m => m.Damage).ToArray());
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- BT_732 Scavenging Shivarra ----------------

		[Fact]
		public void ScavengingShivarra_SixDamageSplitAmongAllOtherMinions_BothSides()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion mine = Tank(game.Player1);
			Minion a = Tank(game.Player2);
			Minion b = Tank(game.Player2);
			var shivarra = (Minion)CardPlayTestHelper.PlayFromHand(game, "BT_732");
			Assert.Equal(6, Dealt(mine, a, b));
			Assert.Equal(0, shivarra.Damage);
			Assert.Equal(0, HeroLoss(game.Player1));
			Assert.Equal(0, HeroLoss(game.Player2));
		}

		[Fact]
		public void ScavengingShivarra_NoOtherMinions_HeroesAreNotHit()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			var shivarra = (Minion)CardPlayTestHelper.PlayFromHand(game, "BT_732");
			Assert.Equal(0, shivarra.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- BT_717 Burrowing Scorpid ----------------

		[Fact]
		public void BurrowingScorpid_Kill_GainsStealth()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			var scorpid = (Minion)CardPlayTestHelper.PlayFromHand(game, "BT_717", raider);
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.True(scorpid.HasStealth);
		}

		[Fact]
		public void BurrowingScorpid_TargetSurvives_NoStealth()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			var scorpid = (Minion)CardPlayTestHelper.PlayFromHand(game, "BT_717", yeti);
			Assert.Equal(2, yeti.Damage);
			Assert.False(scorpid.HasStealth);
		}

		// ---------------- DEEP_011 Burning Heart ----------------

		[Fact]
		public void BurningHeart_TargetSurvives_HeroGainsThreeAttackThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "DEEP_011", yeti);
			Assert.Equal(2, yeti.Damage);
			Assert.Equal(3, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void BurningHeart_TargetDies_NoAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, "DEEP_011", raider);
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		// ---------------- DMF_522 Minefield ----------------

		[Fact]
		public void Minefield_FiveDamageSplitAmongAllMinions_IgnoringSpellDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion kobold = Tank(game.Player1, BoardAndWeaponFixture.Kobold);
			Minion mine = Tank(game.Player1);
			Minion a = Tank(game.Player2);
			Minion b = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "DMF_522");
			Assert.Equal(5, Dealt(kobold, mine, a, b));
			Assert.Equal(0, HeroLoss(game.Player1));
			Assert.Equal(0, HeroLoss(game.Player2));
		}

		[Fact]
		public void Minefield_SingleMinion_TakesAllFive()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion only = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "DMF_522");
			Assert.Equal(5, only.Damage);
		}

		// ---------------- CATA_491 Eldritch Tentacles ----------------

		[Fact]
		public void EldritchTentacles_RepeatsThreeTwoOne_OnEveryMinion_ButNotHeroes()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion kobold = Tank(game.Player1, BoardAndWeaponFixture.Kobold);
			Minion mine = Tank(game.Player1);
			Minion theirs = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "CATA_491");
			Assert.Equal(6, kobold.Damage);
			Assert.Equal(6, mine.Damage);
			Assert.Equal(6, theirs.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void EldritchTentacles_EachRepeatHitsOnlyTheSurvivors()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion croc = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);     // 3 health: dies to the first hit
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);     // 5 health: dies to the second
			Minion ogre = CardPlayTestHelper.Board(game.Player2, Ogre);         // 7 health: survives 3+2+1 with 1 left
			CardPlayTestHelper.PlayFromHand(game, "CATA_491");
			Assert.True(DrawAndTargetFixture.Dead(croc));
			Assert.True(DrawAndTargetFixture.Dead(yeti));
			Assert.False(DrawAndTargetFixture.Dead(ogre));
			Assert.Equal(6, ogre.Damage);
		}

		// ---------------- CATA_581 Decimation ----------------

		[Fact]
		public void Decimation_DamageIsOnePlusTheNumberOfMinionsOnBothSides()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion mine = Tank(game.Player1);
			Minion a = Tank(game.Player2);
			Minion b = Tank(game.Player2);
			Minion c = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "CATA_581");
			Assert.Equal(5, mine.Damage);
			Assert.Equal(5, a.Damage);
			Assert.Equal(5, b.Damage);
			Assert.Equal(5, c.Damage);
			Assert.Equal(0, HeroLoss(game.Player1));
			Assert.Equal(0, HeroLoss(game.Player2));
		}

		[Fact]
		public void Decimation_SingleMinion_TakesTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion only = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "CATA_581");
			Assert.Equal(2, only.Damage);
		}

		// ---------------- CATA_978 Sindragosa's Triumph ----------------

		[Fact]
		public void SindragosasTriumph_ExcessDamage_ReducesTheCostOfACardInHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			IPlayable ogreInHand = CardPlayTestHelper.Hand(game, Ogre);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);     // 5 health: 8 damage leaves 3 excess
			CardPlayTestHelper.PlayFromHand(game, "CATA_978", yeti);
			Assert.True(DrawAndTargetFixture.Dead(yeti));
			Assert.Equal(3, ogreInHand.Cost);
		}

		[Fact]
		public void SindragosasTriumph_TargetSurvives_NoExcess_NoDiscount()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			IPlayable ogreInHand = CardPlayTestHelper.Hand(game, Ogre);
			Minion tank = Tank(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "CATA_978", tank);
			Assert.Equal(8, tank.Damage);
			Assert.Equal(6, ogreInHand.Cost);
		}

		// ---------------- EDR_468 Eggbasher ----------------

		[Fact]
		public void Eggbasher_DealsOneDamageAndGivesFourAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "EDR_468", yeti);
			Assert.Equal(1, yeti.Damage);
			Assert.Equal(8, yeti.AttackDamage);
		}

		[Fact]
		public void Eggbasher_CanTargetAFriendlyMinion_ButNotAHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			IPlayable eggbasher = CardPlayTestHelper.Hand(game, "EDR_468");
			Assert.False(DrawAndTargetFixture.CanTarget(game, eggbasher, game.Player2.Hero));
			CardPlayTestHelper.Play(game, eggbasher, mine);
			Assert.Equal(1, mine.Damage);
			Assert.Equal(8, mine.AttackDamage);
		}

		// ---------------- GDB_460 Divine Star ----------------

		[Fact]
		public void DivineStar_ThreeDamage_AndAMinionInHandGainsThreeHealth()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			var inHand = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "GDB_460", target);
			Assert.Equal(3, target.Damage);
			Assert.Equal(8, inHand.Health);
			Assert.Equal(2, spell.Cost);
		}

		[Fact]
		public void DivineStar_NoMinionInHand_OnlyDamages()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "GDB_460", target);
			Assert.Equal(3, target.Damage);
			Assert.Equal(1, game.Player1.HandZone.Count);
		}

		// ---------------- JAIL_225 Nab ----------------

		[Fact]
		public void Nab_Kill_ShufflesACopyThatCostsTwoIntoYourDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			yeti.Damage = 3;
			CardPlayTestHelper.PlayFromHand(game, "JAIL_225", yeti);
			Assert.True(DrawAndTargetFixture.Dead(yeti));
			IPlayable copy = Assert.Single(game.Player1.DeckZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, copy.Card.Id);
			Assert.Equal(2, copy.Cost);
		}

		[Fact]
		public void Nab_TargetSurvives_NothingIsShuffled()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_225", yeti);
			Assert.Equal(3, yeti.Damage);
			Assert.Empty(game.Player1.DeckZone);
		}

		// ---------------- TOY_370 Triplewick Trickster ----------------

		[Fact]
		public void TriplewickTrickster_OnlyTheHeroIsAnEnemy_TakesThreeHitsOfTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, "TOY_370");
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		[Fact]
		public void TriplewickTrickster_SixDamageAmongEnemyHeroAndMinions_FriendlyUntouched()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion mine = Tank(game.Player1);
			Minion theirs = Tank(game.Player2);
			FixtureGameBuilder.PlayMinion(game, "TOY_370");
			Assert.Equal(6, theirs.Damage + HeroLoss(game.Player2));
			Assert.Equal(0, mine.Damage);
			Assert.Equal(0, HeroLoss(game.Player1));
		}

		// ---------------- TOY_508 Pop-Up Book ----------------

		[Fact]
		public void PopUpBook_TwoDamage_AndSummonsTwoTauntFrogs()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "TOY_508", game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Minion[] frogs = game.Player1.BoardZone.ToArray();
			Assert.Equal(2, frogs.Length);
			Assert.All(frogs, f =>
			{
				Assert.Equal(0, f.AttackDamage);
				Assert.Equal(1, f.Health);
				Assert.True(f.HasTaunt);
			});
		}

		[Fact]
		public void PopUpBook_MinionTarget_TakesTwo_FrogsStillSummoned()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TOY_508", yeti);
			Assert.Equal(2, yeti.Damage);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Equal(0, game.Player2.BoardZone.Count(m => m.Card.Id == Frog));
		}

		// ---------------- TLC_221 Sizzling Swarm ----------------

		[Fact]
		public void SizzlingSwarm_ThreeDamage_SummonsThreeCinders()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "TLC_221", game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
			Minion[] cinders = BoardAndWeaponFixture.BoardOf(game.Player1, Cinder);
			Assert.Equal(3, cinders.Length);
			Assert.All(cinders, c =>
			{
				Assert.Equal(2, c.AttackDamage);
				Assert.Equal(1, c.Health);
			});
		}

		[Fact]
		public void SizzlingSwarm_MinionTarget_CindersAreSummonedForTheCaster()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion ogre = CardPlayTestHelper.Board(game.Player2, Ogre);
			CardPlayTestHelper.PlayFromHand(game, "TLC_221", ogre);
			Assert.Equal(3, ogre.Damage);
			Assert.Equal(3, BoardAndWeaponFixture.BoardOf(game.Player1, Cinder).Length);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player2, Cinder));
		}

		// ---------------- SCH_253 Cycle of Hatred ----------------

		[Fact]
		public void CycleOfHatred_ASpiritForEveryMinionKilled_OnBothSides()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion myRaider = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raider);
			Minion theirRaider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			Minion theirCroc = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion survivor = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "SCH_253");
			Assert.True(DrawAndTargetFixture.Dead(myRaider));
			Assert.True(DrawAndTargetFixture.Dead(theirRaider));
			Assert.True(DrawAndTargetFixture.Dead(theirCroc));
			Assert.Equal(3, survivor.Damage);
			Minion[] spirits = BoardAndWeaponFixture.BoardOf(game.Player1, Spirit);
			Assert.Equal(3, spirits.Length);
			Assert.All(spirits, s =>
			{
				Assert.Equal(3, s.AttackDamage);
				Assert.Equal(3, s.Health);
			});
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player2, Spirit));
		}

		[Fact]
		public void CycleOfHatred_NobodyDies_NoSpirits()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "SCH_253");
			Assert.Equal(3, mine.Damage);
			Assert.Equal(3, theirs.Damage);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, Spirit));
			Assert.Equal(1, game.Player1.BoardZone.Count);
		}

		// ---------------- SW_046 City Tax ----------------

		[Fact]
		public void CityTax_OneToEveryEnemyMinion_LifestealHealsTheHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			game.Player1.Hero.Damage = 10;
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion a = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "SW_046");
			Assert.Equal(1, a.Damage);
			Assert.Equal(1, b.Damage);
			Assert.Equal(0, mine.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(22, game.Player1.Hero.Health);
		}

		[Fact]
		public void CityTax_IsTradeable_ReturnsToTheDeckAndDrawsAReplacement()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat(BoardAndWeaponFixture.Croc, 59).ToArray());
			IPlayable tax = CardPlayTestHelper.Hand(game, "SW_046");
			PlayerTask trade = game.Player1.Options().SingleOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(o.Source, tax));
			Assert.NotNull(trade);
			Assert.True(game.Process(trade));
			Assert.True(tax.Zone is DeckZone);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Croc, drawn.Card.Id);
		}

		// ---------------- ETC_072 Beatboxer ----------------

		[Fact]
		public void Beatboxer_Combo_FourDamageSplitAmongAllEnemies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion mine = Tank(game.Player1);
			Minion theirs = Tank(game.Player2);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Wisp);
			FixtureGameBuilder.PlayMinion(game, "ETC_072");
			Assert.Equal(4, theirs.Damage + HeroLoss(game.Player2));
			Assert.Equal(0, mine.Damage);
			Assert.Equal(0, HeroLoss(game.Player1));
		}

		[Fact]
		public void Beatboxer_WithoutCombo_DealsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion theirs = Tank(game.Player2);
			FixtureGameBuilder.PlayMinion(game, "ETC_072");
			Assert.Equal(0, theirs.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- VAC_460 Oh, Manager! ----------------

		[Fact]
		public void OhManager_DealsTwo_NoCoinWithoutCombo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "VAC_460", game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Coin));
		}

		[Fact]
		public void OhManager_Combo_AlsoGetsACoin()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, "VAC_460", yeti);
			Assert.Equal(2, yeti.Damage);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Coin));
		}

		// ---------------- SCH_509 Brain Freeze ----------------

		[Fact]
		public void BrainFreeze_WithoutCombo_OnlyFreezes()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "SCH_509", yeti);
			Assert.True(yeti.IsFrozen);
			Assert.Equal(0, yeti.Damage);
		}

		[Fact]
		public void BrainFreeze_Combo_AlsoDealsThree()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, "SCH_509", yeti);
			Assert.True(yeti.IsFrozen);
			Assert.Equal(3, yeti.Damage);
		}

		// ---------------- AV_325 Undying Disciple ----------------

		[Fact]
		public void UndyingDisciple_Deathrattle_DealsItsAttackToEnemyMinionsOnly()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion disciple = FixtureGameBuilder.PlayMinion(game, "AV_325");
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.Kill(game, disciple);
			Assert.Equal(3, theirs.Damage);
			Assert.Equal(0, mine.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void UndyingDisciple_BuffedAttack_IsTheDeathrattleDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion disciple = FixtureGameBuilder.PlayMinion(game, "AV_325");
			CardPlayTestHelper.PlayFromHand(game, Blessing, disciple);
			Assert.Equal(7, disciple.AttackDamage);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion tank = Tank(game.Player2);
			CardPlayTestHelper.PassRound(game); // 6 + 4 mana already spent: Naturalize waits for the next turn
			FixtureGameBuilder.Kill(game, disciple);
			Assert.True(DrawAndTargetFixture.Dead(yeti));
			Assert.Equal(7, tank.Damage);
		}

		// ---------------- CORE_BT_201 Augmented Porcupine ----------------

		[Fact]
		public void AugmentedPorcupine_Deathrattle_TwoDamageSplitAmongEnemyHeroAndMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion porcupine = FixtureGameBuilder.PlayMinion(game, "CORE_BT_201");
			Minion mine = Tank(game.Player1);
			Minion theirs = Tank(game.Player2);
			FixtureGameBuilder.Kill(game, porcupine);
			Assert.Equal(2, theirs.Damage + HeroLoss(game.Player2));
			Assert.Equal(0, mine.Damage);
			Assert.Equal(0, HeroLoss(game.Player1));
		}

		[Fact]
		public void AugmentedPorcupine_BuffedAttack_IsTheSplitDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion porcupine = FixtureGameBuilder.PlayMinion(game, "CORE_BT_201");
			CardPlayTestHelper.PlayFromHand(game, Blessing, porcupine);
			Assert.Equal(6, porcupine.AttackDamage);
			FixtureGameBuilder.Kill(game, porcupine);
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		// ---------------- WON_325 Bouncing Blade (finding) ----------------

		/// <summary>
		/// Finding: Bouncing Blade (GVG_050 power, AuraTriggerCardsGen) picked a
		/// Dormant Thori'belore, "killed" it a second time and left it on the board with TO_BE_DESTROYED.
		/// A Dormant minion is untouchable and is not a random target.
		/// </summary>
		[Fact]
		public void BouncingBlade_SkipsADormantMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion thori = CardPlayTestHelper.Board(game.Player1, "RLK_604");
			CardPlayTestHelper.PlayFromHand(game, "EX1_161", thori); // Naturalize: Thori'belore dies and goes Dormant
			Assert.True(thori.Untouchable);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "WON_325");
			Assert.Equal(0, thori.Damage);
			Assert.False(thori.ToBeDestroyed);
			Assert.True(thori.Zone is BoardZone);
			Assert.True(yeti.Zone is GraveyardZone);
		}
	}
}
