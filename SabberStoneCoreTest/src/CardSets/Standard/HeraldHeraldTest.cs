// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Herald. The player's tag 4327 counts Heralds; Herald summons the Soldier of the controller's
	/// class (Death Knight, Rogue, Shaman, Warlock, Warrior, Demon Hunter), scaled x1/x2/x4 by the count before the
	/// increment (0-1, 2-3, 4-5). The soldier's "when summoned" effect resolves first, the counter grows at the end
	/// of the card's effect. Every effect goes through Options() -> PLAY_CARD -> Game.Process.
	/// </summary>
	public class HeraldHeraldTest
	{
		private const string Envoy = "CATA_722";   // 5/5 Taunt, Battlecry: Herald (neutral)

		private static int Heralds(Game game) => game.Player1[GameTag.HERALD_COLOSSAL_AMOUNT];

		private static void SetHeralds(Game game, int count) => game.Player1[GameTag.HERALD_COLOSSAL_AMOUNT] = count;

		private static string[] Board(Game game) => game.Player1.BoardZone.Select(m => m.Card.Id).ToArray();

		private static Minion PlayAt(Game game, string id, int position)
		{
			game.Player1.UsedMana = 0;
			IPlayable minion = CardPlayTestHelper.Hand(game, id);
			PlayerTask task = game.Player1.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, minion) &&
				((PlayCardTask)o).ZonePosition == position);
			Assert.True(task != null, $"no PLAY_CARD option for {id} at {position}");
			Assert.True(game.Process(task));
			return (Minion)minion;
		}

		private static Minion Soldier(Game game, string id) => game.Player1.BoardZone.Single(m => m.Card.Id == id);

		// ---------------- subsystem ----------------

		[Theory]
		[InlineData(CardClass.DEATHKNIGHT, "CATA_780t")]
		[InlineData(CardClass.ROGUE, "CATA_158t")]
		[InlineData(CardClass.SHAMAN, "CATA_565t")]
		[InlineData(CardClass.WARLOCK, "CATA_725t")]
		[InlineData(CardClass.WARRIOR, "CATA_580t")]
		[InlineData(CardClass.DEMONHUNTER, "CATA_525t")]
		public void Herald_SummonsTheSoldierOfTheControllersClass_RightOfTheMinion(CardClass cls, string soldier)
		{
			Game game = MinionPlayFixture.NewGame(cls);
			PlayAt(game, Envoy, 0);
			Assert.Equal(new[] { Envoy, soldier }, Board(game));
			Assert.Equal(1, Heralds(game));
		}

		private static Game NewGameWithDeck(CardClass cls, params string[] extra)
		{
			List<Card> deck = TestUtils.VanillaDeck();
			foreach (string id in extra)
				deck.Add(Cards.FromId(id));
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = cls,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = deck,
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			return game;
		}

		// Replays: Mage with Obsessive Technician in the deck summoned Onyxia's soldier; Hunter with Maniacal Follower
		// summoned Sinestra's.
		[Theory]
		[InlineData(CardClass.MAGE, "CATA_780", "CATA_780t")]
		[InlineData(CardClass.HUNTER, "CATA_158", "CATA_158t")]
		[InlineData(CardClass.PALADIN, "CATA_580", "CATA_580t")]
		public void Herald_ClassWithoutASoldier_TakesTheClassOfAHeraldCardInTheDeck(CardClass cls, string inDeck, string soldier)
		{
			Game game = NewGameWithDeck(cls, inDeck);
			PlayAt(game, Envoy, 0);
			Assert.Equal(new[] { Envoy, soldier }, Board(game));
			Assert.Equal(1, Heralds(game));
		}

		// Replay: a Druid copying Cataclysmic War Axe (no Herald card in the deck) got Ragnaros's soldier.
		[Fact]
		public void Herald_ClassWithoutASoldier_NothingInTheDeck_TakesTheCardsOwnClass()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "CATA_580");
			Assert.Equal(new[] { "CATA_580t" }, Board(game));
			Assert.Equal((int)CardClass.WARRIOR, game.Player1[GameTag.HERALD_COLOSSAL_CLASS]);
		}

		// One replay: a Priest with Envoy of the End and no other Herald card got Warrior.
		[Fact]
		public void Herald_ClassWithoutASoldier_MultiClassCardAndNothingInTheDeck_TakesWarrior()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST);
			PlayAt(game, Envoy, 0);
			Assert.Equal(new[] { Envoy, "CATA_580t" }, Board(game));
		}

		[Theory]
		[InlineData(0, 1)]
		[InlineData(1, 1)]
		[InlineData(2, 2)]
		[InlineData(3, 2)]
		[InlineData(4, 4)]
		[InlineData(5, 4)]
		public void Herald_SoldierLevelFollowsTheCountBeforeTheIncrement(int before, int multiplier)
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			SetHeralds(game, before);
			PlayAt(game, Envoy, 0);
			Minion soldier = Soldier(game, "CATA_580t");  // 2/1, N = 2
			Assert.Equal(2 * multiplier, soldier.AttackDamage);
			Assert.Equal(1 * multiplier, soldier.Health);
			Assert.Equal(2 * multiplier, soldier[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			Assert.Equal(before + 1, Heralds(game));
		}

		[Fact]
		public void Herald_SoldiersAlreadyOnTheBoardAreNotUpgraded()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			PlayAt(game, Envoy, 0);
			PlayAt(game, Envoy, 0);
			PlayAt(game, Envoy, 0);
			Assert.Equal(3, Heralds(game));
			// newest first: counts before the increment were 2, 1, 0
			Minion[] soldiers = game.Player1.BoardZone.Where(m => m.Card.Id == "CATA_580t").ToArray();
			Assert.Equal(new[] { 4, 2, 2 }, soldiers.Select(s => s.AttackDamage).ToArray());
			Assert.Equal(new[] { 2, 1, 1 }, soldiers.Select(s => s.Health).ToArray());
		}

		[Fact]
		public void Herald_FromASpell_SummonsAtTheRightEndOfTheBoard()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_561");
			Assert.Equal(new[] { MinionPlayFixture.Raider, MinionPlayFixture.Yeti, "CATA_565t" }, Board(game));
		}

		[Fact]
		public void Herald_FromADeathrattle_SummonsOnThePlaceOfTheDeadMinion()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			Minion follower = CardPlayTestHelper.Board(game.Player1, "CATA_158");
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			FixtureGameBuilder.Kill(game, follower);
			Assert.Equal(new[] { MinionPlayFixture.Raider, "CATA_158t", MinionPlayFixture.Yeti }, Board(game));
			Assert.Equal(1, Heralds(game));
		}

		[Fact]
		public void Herald_OnAFullBoard_SummonsNoSoldier_ButStillCounts()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			for (int i = 0; i < 6; i++)
				CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			PlayAt(game, Envoy, 6);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.DoesNotContain("CATA_580t", Board(game));
			Assert.Equal(1, Heralds(game));
		}

		// ---------------- soldiers ----------------

		[Fact]
		public void SoldierOfSinestra_WhenSummoned_GetsARandomSpellOfAnotherClassCostingLess()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.ROGUE);
			PlayAt(game, Envoy, 0);
			IPlayable spell = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, spell.Card.Type);
			Assert.NotEqual(CardClass.ROGUE, spell.Card.Class);
			Assert.NotEqual(CardClass.NEUTRAL, spell.Card.Class);
			Assert.Equal(System.Math.Max(0, spell.Card.Cost - 1), spell.Cost);
		}

		[Theory]
		[InlineData(0, 1)]
		[InlineData(2, 2)]
		public void SoldierOfAzshara_WhenSummoned_GivesTheHeroAttackThisTurn(int before, int amount)
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEMONHUNTER);
			SetHeralds(game, before);
			PlayAt(game, Envoy, 0);
			Assert.Equal(amount, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Theory]
		[InlineData(0, 1)]
		[InlineData(2, 2)]
		[InlineData(4, 4)]
		public void SoldierOfAlAkir_AdjacentMinionsHaveAttack(int before, int amount)
		{
			Game game = MinionPlayFixture.NewGame(CardClass.SHAMAN);
			SetHeralds(game, before);
			Minion sentinel = PlayAt(game, "CATA_565", 0);
			Minion soldier = Soldier(game, "CATA_565t");
			Assert.Equal(sentinel.Card.ATK + amount, sentinel.AttackDamage);
			FixtureGameBuilder.Kill(game, soldier);
			Assert.Equal(sentinel.Card.ATK, sentinel.AttackDamage);
		}

		[Fact]
		public void SoldierOfAlAkir_Aura_SurvivesCloning()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.SHAMAN);
			SetHeralds(game, 2);
			Minion sentinel = PlayAt(game, "CATA_565", 0);
			Assert.Equal(sentinel.Card.ATK + 2, sentinel.AttackDamage);
			Game clone = game.Clone();
			var cloned = (Minion)clone.IdEntityDic[sentinel.Id];
			Assert.Equal(sentinel.Card.ATK + 2, cloned.AttackDamage);
			FixtureGameBuilder.Kill(clone, clone.Player1.BoardZone.Single(m => m.Card.Id == "CATA_565t"));
			Assert.Equal(sentinel.Card.ATK, cloned.AttackDamage);
			Assert.Equal(sentinel.Card.ATK + 2, sentinel.AttackDamage);
		}

		[Fact]
		public void SoldierOfRagnaros_Deathrattle_DealsItsLevelDamageToARandomEnemy()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			SetHeralds(game, 2);
			PlayAt(game, Envoy, 0);
			Minion soldier = Soldier(game, "CATA_580t");  // 4/2, N = 4
			FixtureGameBuilder.Kill(game, soldier);
			Assert.Equal(4, game.Player2.Hero.Damage);
		}

		[Fact]
		public void SoldierOfChogall_EndOfTurn_DestroysTheMinionToTheRight_AndGainsItsLevelAsStats()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARLOCK);
			PlayAt(game, Envoy, 0);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion soldier = Soldier(game, "CATA_725t");  // 1/1, N = 2
			CardPlayTestHelper.EndTurn(game);
			Assert.True(yeti.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
			Assert.Equal(3, soldier.AttackDamage);
			Assert.Equal(3, soldier.Health);
			Assert.Equal(new[] { Envoy, "CATA_725t" }, Board(game));
		}

		[Fact]
		public void SoldierOfChogall_NothingToTheRight_DoesNothing()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARLOCK);
			PlayAt(game, Envoy, 0);
			Minion soldier = Soldier(game, "CATA_725t");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, soldier.AttackDamage);
			Assert.Equal(1, soldier.Health);
		}

		[Fact]
		public void SoldierOfOnyxia_WhenSummoned_GetsARandomMinionOfItsLevelCost_ThatCostsHealthThisTurn()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEATHKNIGHT);
			SetHeralds(game, 1);   // N = 2 only while the count has not been incremented yet
			PlayAt(game, Envoy, 0);
			IPlayable minion = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, minion.Card.Type);
			Assert.Equal(2, minion.Card.Cost);
			Assert.True(minion.CostsHealth);
			CardPlayTestHelper.PassRound(game);
			Assert.False(minion.CostsHealth);
		}

		// ---------------- cards ----------------

		[Fact]
		public void ManiacalFollower_IsAStealthMinion_WhoseDeathrattleHeralds()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.ROGUE);
			Minion follower = (Minion)CardPlayTestHelper.PlayFromHand(game, "CATA_158");
			Assert.Equal(4, follower.AttackDamage);
			Assert.Equal(1, follower.Health);
			Assert.True(follower.HasStealth);
			Assert.Equal(0, Heralds(game));
			FixtureGameBuilder.Kill(game, follower);
			Assert.Equal(new[] { "CATA_158t" }, Board(game));
			Assert.Equal(1, Heralds(game));
		}

		[Fact]
		public void EnvoyOfTheEnd_IsATaunt()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			Minion envoy = PlayAt(game, Envoy, 0);
			Assert.Equal(5, envoy.AttackDamage);
			Assert.Equal(4, envoy.Health);
			Assert.True(envoy.HasTaunt);
		}

		[Fact]
		public void RiteOfTwilight_WithoutCombo_OnlyHeralds()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_785");
			Assert.Equal(new[] { "CATA_158t" }, Board(game));
			Assert.Equal(1, Heralds(game));
			Assert.Equal(0, game.Player2.BoardZone[0].Damage);
		}

		[Fact]
		public void RiteOfTwilight_Combo_DealsThreeDamageToTheTarget_ThenHeralds()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.ROGUE);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, "CATA_785", yeti);
			Assert.Equal(3, yeti.Damage);
			Assert.Contains("CATA_158t", Board(game));
			Assert.Equal(1, Heralds(game));
		}

		[Fact]
		public void FelInfusion_Heralds_AndGivesTheHeroLifestealThisTurn()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEMONHUNTER);
			LocationAndEnchantFixture.DealToOwnHero(game, 5);
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");  // Fiery War Axe
			CardPlayTestHelper.PlayFromHand(game, "CATA_530");
			Assert.Contains("CATA_525t", Board(game));
			Assert.True(game.Player1.Hero.HasLifeSteal);
			int damageBefore = game.Player1.Hero.Damage;
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			int dealt = game.Player2.Hero.Damage;
			Assert.True(dealt > 0);
			Assert.Equal(dealt, damageBefore - game.Player1.Hero.Damage);
			CardPlayTestHelper.PassRound(game);
			Assert.False(game.Player1.Hero.HasLifeSteal);
		}

		[Fact]
		public void RitualOfPower_Heralds_ThenGetsTwoBreezlings()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "CATA_561");
			Assert.Equal(new[] { "CATA_565t" }, Board(game));
			Assert.Equal(new[] { "CATA_561t", "CATA_561t" }, game.Player1.HandZone.Select(p => p.Card.Id).ToArray());
			Assert.True(game.Player1.HandZone.All(p => p.Card.Rush && p.Card.Cost == 1));
		}

		[Fact]
		public void SkywallSentinel_IsATaunt_WhoseSoldierBuffsIt()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.SHAMAN);
			Minion sentinel = PlayAt(game, "CATA_565", 0);
			Assert.True(sentinel.HasTaunt);
			Assert.Equal(new[] { "CATA_565", "CATA_565t" }, Board(game));
		}

		[Fact]
		public void CataclysmicWarAxe_EquipsTheAxe_AndHeralds()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "CATA_580");
			Weapon axe = game.Player1.Hero.Weapon;
			Assert.Equal("CATA_580", axe.Card.Id);
			Assert.Equal(3, axe.AttackDamage);
			Assert.Equal(2, axe.Durability);
			Assert.Equal(new[] { "CATA_580t" }, Board(game));
		}

		[Fact]
		public void ArmoredBloodletter_IsARushMinion_AndHeralds()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEMONHUNTER);
			Minion bloodletter = PlayAt(game, "CATA_525", 0);
			Assert.True(bloodletter.IsRush);
			Assert.Equal(3, bloodletter.AttackDamage);
			Assert.Equal(1, bloodletter.Health);
			Assert.Equal(new[] { "CATA_525", "CATA_525t" }, Board(game));
		}

		[Fact]
		public void ExperimentalAnimation_Heralds_ThenDealsFourToEnemyMinions()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEATHKNIGHT);
			SetHeralds(game, 1);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion raider = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Raider);
			Minion own = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_156");
			Assert.Equal(4, yeti.Damage);
			Assert.True(raider.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
			Assert.Equal(0, own.Damage);
			Assert.Equal(new[] { MinionPlayFixture.Yeti, "CATA_780t" }, Board(game));
			// the soldier's effect ran with the count before the increment
			IPlayable minion = Assert.Single(game.Player1.HandZone);
			Assert.Equal(2, minion.Card.Cost);
			Assert.Equal(2, Heralds(game));
		}

		[Fact]
		public void ScorchingRavager_Heralds_AndGivesTheSoldierRush()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			Minion ravager = PlayAt(game, "CATA_160", 0);
			Minion soldier = Soldier(game, "CATA_580t");
			Assert.True(soldier.IsRush);
			Assert.False(ravager.IsRush);
		}

		[Fact]
		public void ShadowswornDisciple_Heralds_AndItsDeathrattleHealsTheHero()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARLOCK);
			LocationAndEnchantFixture.DealToOwnHero(game, 5);
			Minion disciple = PlayAt(game, "CATA_725", 0);
			Assert.Equal(new[] { "CATA_725", "CATA_725t" }, Board(game));
			FixtureGameBuilder.Kill(game, disciple);
			Assert.Equal(2, game.Player1.Hero.Damage);
		}

		[Fact]
		public void ObsessiveTechnician_IsALifestealMinion_AndHeralds()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion technician = PlayAt(game, "CATA_780", 0);
			Assert.True(technician.HasLifeSteal);
			Assert.Equal(new[] { "CATA_780", "CATA_780t" }, Board(game));
			Assert.Equal(1, Heralds(game));
		}

		[Fact]
		public void ShrineOfTwilight_OnActivation_Heralds_AndDrawsACard()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARLOCK);
			Location shrine = LocationAndEnchantFixture.PlayLocation(game, "CATA_492");
			Assert.Equal(0, Heralds(game));
			Assert.Empty(game.Player1.HandZone);
			LocationAndEnchantFixture.Activate(game, shrine);
			Assert.Equal(new[] { "CATA_492", "CATA_725t" }, Board(game));
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(1, Heralds(game));
			Assert.Equal(1, shrine.Durability);
		}
	}
}
