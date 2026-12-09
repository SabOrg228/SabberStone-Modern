// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class SpaceTest
	{
		[Fact]
		public void IngeniousArtificer_RefreshesManaForTheNextDraeneiOnly()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "GDB_135");
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			Assert.Equal(4, game.Player1.UsedMana);
			FixtureGameBuilder.PlayMinion(game, "GDB_135");
			Assert.Equal(4, game.Player1.UsedMana);
			FixtureGameBuilder.PlayMinion(game, "GDB_463");
			Assert.Equal(4, game.Player1.UsedMana);
			FixtureGameBuilder.PlayMinion(game, "GDB_463");
			Assert.Equal(6, game.Player1.UsedMana);
		}

		[Fact]
		public void CelestialAura_TracksASoleMinionAndExpiresOnThirdFriendlyTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "GDB_140");
			Assert.Equal((10, 10), (yeti.AttackDamage, yeti.Health));
			Minion wisp = FixtureGameBuilder.PlayMinion(game, "CS2_231");
			Assert.Equal((4, 5), (yeti.AttackDamage, yeti.Health));
			Assert.Equal((1, 1), (wisp.AttackDamage, wisp.Health));
			FixtureGameBuilder.Kill(game, wisp);
			Assert.Equal((10, 10), (yeti.AttackDamage, yeti.Health));
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal((10, 10), (yeti.AttackDamage, yeti.Health));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal((4, 5), (yeti.AttackDamage, yeti.Health));
		}

		[Fact]
		public void CelestialAura_PreservesDamageAndClonesItsAdjustment()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			yeti.Damage = 2;
			CardPlayTestHelper.PlayFromHand(game, "GDB_140");
			Assert.Equal((10, 8), (yeti.AttackDamage, yeti.Health));
			CardPlayTestHelper.PlayFromHand(game, "CS2_087", yeti);
			Assert.Equal((13, 8), (yeti.AttackDamage, yeti.Health));
			Game clone = game.Clone(resetRandomSeed: false);
			Minion clonedYeti = Assert.Single(clone.Player1.BoardZone);
			Assert.Equal((13, 8), (clonedYeti.AttackDamage, clonedYeti.Health));
			FixtureGameBuilder.PlayMinion(clone, "CS2_231");
			Assert.Equal((7, 3), (clonedYeti.AttackDamage, clonedYeti.Health));
			Assert.Equal((13, 8), (yeti.AttackDamage, yeti.Health));
		}

		[Fact]
		public void CaptainsLog_DiscountsForFriendlyDraeneiAndDrawsTwo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_231", "CS2_182", "CS2_029");
			IPlayable log = CardPlayTestHelper.Hand(game, "GDB_228");
			Assert.Equal(4, log.Cost);
			FixtureGameBuilder.PlayMinion(game, "GDB_463");
			FixtureGameBuilder.PlayMinion(game, "GDB_463");
			Assert.Equal(2, log.Cost);
			CardPlayTestHelper.Play(game, log);
			Assert.Contains(deck[1], game.Player1.HandZone);
			Assert.Contains(deck[2], game.Player1.HandZone);
			Assert.Same(deck[0], game.Player1.DeckZone.TopCard);
		}

		[Fact]
		public void CrystallineGreatmace_BuffsOnlyDraeneiInHandAfterHeroAttacks()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable draenei = CardPlayTestHelper.Hand(game, "GDB_463");
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "GDB_231");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(4, ((Minion)draenei).AttackDamage);
			Assert.Equal(4, ((Minion)yeti).AttackDamage);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void UnyieldingVindicator_PassesNextDraeneiAttackToHeroForTheTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "GDB_232");
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
			FixtureGameBuilder.PlayMinion(game, "GDB_135");
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			FixtureGameBuilder.PlayMinion(game, "GDB_723");
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void DwarfPlanet_FillsOpenSpacesWithTwoCostMinionsThatAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion[] existing = Enumerable.Range(0, 6).Select(_ => CardPlayTestHelper.Board(game.Player1, "CS2_231")).ToArray();
			CardPlayTestHelper.PlayFromHand(game, "GDB_233");
			Minion summoned = Assert.Single(game.Player1.BoardZone, m => !existing.Contains(m));
			Assert.Equal(2, summoned.Card.Cost);
			Assert.Equal(1, summoned.NumAttacksThisTurn);
			Assert.All(existing, m => Assert.Equal(0, m.NumAttacksThisTurn));
		}

		[Fact]
		public void ExarchAkama_RefreshesOtherMinionsButNeverOtherAkamas()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion first = CardPlayTestHelper.Board(game.Player1, "GDB_235");
			Minion second = CardPlayTestHelper.Board(game.Player1, "GDB_235");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, second, game.Player2.Hero);
			CardPlayTestHelper.Attack(game, yeti, game.Player2.Hero);
			CardPlayTestHelper.Attack(game, first, game.Player2.Hero);
			Assert.Equal(1, first.NumAttacksThisTurn);
			Assert.Equal(1, second.NumAttacksThisTurn);
			CardPlayTestHelper.Attack(game, yeti, game.Player2.Hero);
			Assert.Equal(16, game.Player2.Hero.Health);
		}

		[Fact]
		public void ExarchAkama_GrantsAnAttackForEachTriggerWithoutRemovingSummoningSickness()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion akama = CardPlayTestHelper.Board(game.Player1, "GDB_235");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_039", akama);
			Minion newMinion = FixtureGameBuilder.PlayMinion(game, "CS2_231");

			CardPlayTestHelper.Attack(game, akama, game.Player2.Hero);
			CardPlayTestHelper.Attack(game, akama, game.Player2.Hero);
			Assert.DoesNotContain(game.Player1.Options(), option => option.Source == newMinion &&
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK);
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Attack(game, yeti, game.Player2.Hero);
			Assert.Equal(12, game.Player2.Hero.Health);
			Assert.DoesNotContain(game.Player1.Options(), option => option.Source == yeti &&
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK);
		}

		[Fact]
		public void ExarchAkama_GrantsRushMinionsAnotherAttackAgainstMinionsOnly()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion akama = CardPlayTestHelper.Board(game.Player1, "GDB_235");
			CardPlayTestHelper.PassRound(game);
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion third = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion turret = FixtureGameBuilder.PlayMinion(game, "GDB_105");
			CardPlayTestHelper.Attack(game, turret, first);
			CardPlayTestHelper.Attack(game, turret, second);
			CardPlayTestHelper.Attack(game, akama, game.Player2.Hero);
			Assert.DoesNotContain(game.Player1.Options(), option => option.Source == turret && option.Target == game.Player2.Hero);
			CardPlayTestHelper.Attack(game, turret, third);
			Assert.Equal(3, turret.NumAttacksThisTurn);
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		[Fact]
		public void ExarchAkama_LetsATitanUseAnotherAbility()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion akama = CardPlayTestHelper.Board(game.Player1, "GDB_235");
			CardPlayTestHelper.PassRound(game);
			Minion titan = FixtureGameBuilder.PlayMinion(game, "TTN_075");
			PlayerTask tax = Assert.Single(game.Player1.Options(), o =>
				o.Source == titan && o.PlayerTaskType == PlayerTaskType.TITAN_ABILITY && o.ChooseOne == 2);
			Assert.True(game.Process(tax));
			Assert.DoesNotContain(game.Player1.Options(), o => o.Source == titan && o.PlayerTaskType == PlayerTaskType.TITAN_ABILITY);

			CardPlayTestHelper.Attack(game, akama, game.Player2.Hero);
			PlayerTask damage = Assert.Single(game.Player1.Options(), o => o.Source == titan &&
				o.PlayerTaskType == PlayerTaskType.TITAN_ABILITY && o.ChooseOne == 1 && o.Target == game.Player2.Hero);
			Assert.True(game.Process(damage));
			Assert.Equal(17, game.Player2.Hero.Health);
			Assert.Equal(2, titan.NumAttacksThisTurn);
		}

		[Fact]
		public void StarVulpera_CanTargetOnlyAnEnemyStarshipPieceOrLaunchedShip()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.DRUID);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "GDB_101");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "GDB_101");
			Minion yeti = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable vulpera = CardPlayTestHelper.Hand(game, "GDB_340");
			Assert.Null(CardPlayTestHelper.PlayOption(game, vulpera, friendly));
			Assert.Null(CardPlayTestHelper.PlayOption(game, vulpera, yeti));
			CardPlayTestHelper.Play(game, vulpera, enemy);
			Minion construction = StarshipMechanics.Construction(game.Player2);
			Assert.NotNull(construction);
			IPlayable second = CardPlayTestHelper.Hand(game, "GDB_340");
			Assert.Null(CardPlayTestHelper.PlayOption(game, second, construction));
			CardPlayTestHelper.EndTurn(game);
			Minion launched = Launch(game);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Play(game, second, launched);
			Assert.Contains(launched, game.Player2.GraveyardZone);
		}

		[Fact]
		public void RedGiant_CountsCardsAdjacentAtTheTimeTheyArePlayed()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable far = CardPlayTestHelper.Hand(game, "CS2_231");
			IPlayable left = CardPlayTestHelper.Hand(game, "CS2_231");
			IPlayable giant = CardPlayTestHelper.Hand(game, "GDB_341");
			IPlayable right = CardPlayTestHelper.Hand(game, "CS2_231");
			CardPlayTestHelper.Play(game, far);
			Assert.Equal(8, giant.Cost);
			CardPlayTestHelper.Play(game, left);
			CardPlayTestHelper.Play(game, right);
			Assert.Equal(6, giant.Cost);
			CardPlayTestHelper.Play(game, giant);
			Assert.Equal(6, game.Player1.UsedMana);
		}

		[Theory]
		[InlineData(20, 22, 42)]
		[InlineData(20, 23, 20)]
		public void MystifiedTocha_ChecksCombinedCurrentHealth(int mine, int theirs, int expected)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 30 - mine;
			game.Player2.Hero.Damage = 30 - theirs;
			FixtureGameBuilder.PlayMinion(game, "GDB_440");
			Assert.Equal(expected, game.Player1.Hero.Health);
			Assert.Equal(theirs, game.Player2.Hero.Health);
		}

		[Fact]
		public void Anchorite_BonusesAnotherMinionByTheExcessHeal()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion anchorite = FixtureGameBuilder.PlayMinion(game, "GDB_441");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			yeti.Damage = 1;
			CardPlayTestHelper.UseHeroPower(game, yeti);
			Assert.Equal(6, yeti.Health);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.UseHeroPower(game, anchorite);
			Assert.Equal(4, anchorite.Health);
		}

		[Fact]
		public void Cosmonaut_PullsAndDiscountsTheChosenSpellFromTheDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_029", "CS2_032");
			int draws = game.Player1.NumCardsDrawnThisTurn;
			FixtureGameBuilder.PlayMinion(game, "GDB_443");
			Assert.Equal(new[] { "CS2_029", "CS2_032" }, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(id => id));
			int index = CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(c => c.Id == "CS2_032");
			CardPlayTestHelper.Pick(game, index);
			Assert.Same(deck[2], Assert.Single(game.Player1.HandZone));
			Assert.Equal(2, deck[2].Cost);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.Equal(draws + 1, game.Player1.NumCardsDrawnThisTurn);
		}

		[Fact]
		public void PlanetaryNavigator_DiscountsAndOverloadsForOneDraenei()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			IPlayable first = CardPlayTestHelper.Hand(game, "GDB_722");
			IPlayable second = CardPlayTestHelper.Hand(game, "GDB_463");
			FixtureGameBuilder.PlayMinion(game, "GDB_444");
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			Assert.Equal(1, first.Cost);
			Assert.Equal(0, game.Player1.OverloadOwed);
			CardPlayTestHelper.Play(game, first);
			Assert.Equal(2, second.Cost);
			Assert.Equal(2, game.Player1.OverloadOwed);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, game.Player1.OverloadLocked);
		}

		[Fact]
		public void GravitationalDisplacer_AddsOneMatchingLaunchedStarship()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			FixtureGameBuilder.Kill(game, FixtureGameBuilder.PlayMinion(game, "GDB_466"));
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "GDB_101"));
			CardPlayTestHelper.PassRound(game);
			Launch(game);
			Minion[] ships = game.Player1.BoardZone.Where(m => m.Card[GameTag.STARSHIP] > 0).ToArray();
			Assert.Equal(2, ships.Length);
			Assert.All(ships, ship => Assert.Equal((7, 6, true, 0), (ship.AttackDamage, ship.Health, ship.HasDivineShield, ship[GameTag.DORMANT])));
			Assert.All(ships, ship => Assert.Equal(new[] { "GDB_466", "GDB_101" }, StarshipMechanics.Pieces(ship).Select(c => c.Id)));
		}

		[Fact]
		public void ExarchMaladaar_UsesCorpsesForOneCardAndDoesNotSpendMana()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			game.Player1.GainCorpses(8);
			FixtureGameBuilder.PlayMinion(game, "GDB_470");
			FixtureGameBuilder.PlayMinion(game, "CS2_200");
			Assert.Equal(2, game.Player1.Corpses);
			Assert.Equal(6, game.Player1.UsedMana);
			FixtureGameBuilder.PlayMinion(game, "CS2_182");
			Assert.Equal(2, game.Player1.Corpses);
			Assert.Equal(10, game.Player1.UsedMana);
		}

		[Fact]
		public void ExarchMaladaar_ExpiresWithoutPayingForTrade()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			game.Player1.GainCorpses(8);
			IPlayable vulpera = CardPlayTestHelper.Hand(game, "GDB_340");
			FixtureGameBuilder.PlayMinion(game, "GDB_470");
			PlayerTask trade = Assert.Single(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.TRADE && o.Source == vulpera);
			Assert.True(game.Process(trade));
			Assert.Equal(8, game.Player1.Corpses);
			Assert.Equal(7, game.Player1.UsedMana);
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, "CS2_182");
			Assert.Equal(8, game.Player1.Corpses);
			Assert.Equal(4, game.Player1.UsedMana);
		}

		[Fact]
		public void ExarchMaladaar_OffersOnlyCardsAffordableWithTheAvailableCorpses()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			game.Player1.GainCorpses(2);
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "GDB_470");
			Assert.Null(CardPlayTestHelper.PlayOption(game, yeti));
			FixtureGameBuilder.PlayMinion(game, "CS2_120");
			Assert.Equal(0, game.Player1.Corpses);
			Assert.Equal(6, game.Player1.UsedMana);
			CardPlayTestHelper.Play(game, yeti);
			Assert.Equal(10, game.Player1.UsedMana);
		}

		[Fact]
		public void Headhunt_DealsTwoDamageAndAddsARegularCrewmateWithItsBonus()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "GDB_473", game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Minion crew = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
			Assert.StartsWith("GDB_471t", crew.Card.Id);
			Assert.Equal((4, 4, 4), (crew.Cost, crew.AttackDamage, crew.Health));
			Assert.Equal(1, crew.Card[GameTag.BATTLECRY]);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void Suffocate_DestroysOneNeighborOnlyWhileBuilding(bool building)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			if (building)
				FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "GDB_101"));
			Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "GDB_476", target);
			Assert.Contains(target, game.Player2.GraveyardZone);
			Assert.Equal(building ? 1 : 2, new[] { left, right }.Count(m => m.Zone == game.Player2.BoardZone));
		}

		[Fact]
		public void AssimilatingBlight_SummonsADiscoveredThreeCostDeathrattleWithReborn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(game, "GDB_478");
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), offered =>
			{
				Assert.Equal(CardType.MINION, offered.Type);
				Assert.Equal(3, offered.Cost);
				Assert.True(offered.Deathrattle);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(picked.Card.Id, summoned.Card.Id);
			Assert.Equal(1, summoned[GameTag.REBORN]);
		}

		[Fact]
		public void HologramOperator_GeneratesThreeTemporaryDraeneiThatExpire()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "GDB_723");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, card =>
			{
				Assert.Equal(CardType.MINION, card.Card.Type);
				Assert.True(card.Card.IsRace(Race.DRAENEI));
				Assert.Equal(1, card[GameTag.TEMPORARY]);
			});
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.HandZone);
		}

		private static Minion Launch(Game game)
		{
			PlayerTask launch = Assert.Single(game.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.LAUNCH_STARSHIP);
			Assert.True(game.Process(launch));
			return game.CurrentPlayer.BoardZone.First(m => m.Card[GameTag.STARSHIP] > 0);
		}
	}
}
