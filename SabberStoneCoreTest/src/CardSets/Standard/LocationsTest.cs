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
	/// Locations. Server rules from recorded games (Power.log):
	/// an activation puts the location on cooldown until the start of its owner's next turn (game turn + 2);
	/// "reopen" clears the cooldown (LOCATION_ACTION_COOLDOWN = 0, EXHAUSTED = 0); a location whose Durability
	/// reaches 0 dies through the DEATHS block and its Deathrattle triggers.
	/// Every activation goes through Options() -> ACTIVATE_LOCATION -> Game.Process.
	/// </summary>
	public class LocationsTest
	{
		private static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST) => FixtureGameBuilder.NewGame(p1, p2);

		private static bool CanActivate(Game game, Location location) =>
			game.CurrentPlayer.Options().Any(o =>
				o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && ReferenceEquals(o.Source, location));

		private static List<ICharacter> ActivationTargets(Game game, Location location) =>
			game.CurrentPlayer.Options().Where(o =>
					o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && ReferenceEquals(o.Source, location))
				.Select(o => o.Target).ToList();

		private static string[] Ids(IEnumerable<IPlayable> zone) => zone.Select(p => p.Card.Id).ToArray();

		private static void Refill(Game game) => game.Player1.UsedMana = 0;

		/// <summary>Eye Beam (BT_801, Fel) at a fresh enemy minion.</summary>
		private static void CastFel(Game game) =>
			CardPlayTestHelper.PlayFromHand(game, "BT_801", CardPlayTestHelper.Board(game.Player2, "CS2_182"));

		// ---------------------------------------------------------------- cooldown

		[Fact]
		public void Cooldown_EndsAtTheStartOfTheOwnersNextTurn()
		{
			// REV_290 Cathedral of Atonement Give a minion +2/+1 and draw a card.
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Location cathedral = LocationAndEnchantFixture.PlayLocation(game, "REV_290");
			LocationAndEnchantFixture.Activate(game, cathedral, yeti);
			Assert.False(CanActivate(game, cathedral));
			CardPlayTestHelper.PassRound(game);
			Assert.True(CanActivate(game, cathedral), "the location must be ready on its owner's next turn");
		}

		// ---------------------------------------------------------------- WON_103

		[Fact]
		public void ChamberOfViscidus_ShowsThreeHandCards_DiscardsThePick_AndDrawsTwo()
		{
			Game game = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_172");
			foreach (string id in new[] { "CS2_029", "CS2_027", "EX1_015", "CS2_106", "CS2_108" })
				CardPlayTestHelper.Hand(game, id);
			Location chamber = LocationAndEnchantFixture.PlayLocation(game, "WON_103");
			List<int> handIds = game.Player1.HandZone.Select(p => p.Id).ToList();

			LocationAndEnchantFixture.Activate(game, chamber);
			Card[] shown = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, shown.Length);
			Assert.Equal(3, shown.Select(c => c.Id).Distinct().Count());
			Assert.All(shown, c => Assert.Contains(game.Player1.HandZone, p => p.Card.Id == c.Id));

			string discarded = shown[1].Id;
			CardPlayTestHelper.Pick(game, 1);
			Assert.Equal(6, game.Player1.HandZone.Count);
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == discarded);
			Assert.Contains(game.Player1.GraveyardZone, p => p.Card.Id == discarded && handIds.Contains(p.Id));
			Assert.Equal(2, game.Player1.HandZone.Count(p => p.Card.Id == "CS2_172" || p.Card.Id == "CS2_120"));
			Assert.Equal(1, chamber.Durability);
		}

		[Fact]
		public void ChamberOfViscidus_WithAnEmptyHand_StillDrawsTwo()
		{
			Game game = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_172");
			Location chamber = LocationAndEnchantFixture.PlayLocation(game, "WON_103");
			LocationAndEnchantFixture.Activate(game, chamber);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(new[] { "CS2_172", "CS2_120" }, Ids(game.Player1.HandZone));
		}

		// ---------------------------------------------------------------- SC_000 / SC_019: location Deathrattle

		[Fact]
		public void SpawningPool_GivesZerglings_AndItsDeathrattleGivesZergRush()
		{
			Game game = NewGame(CardClass.WARLOCK);
			Location pool = LocationAndEnchantFixture.PlayLocation(game, "SC_000");
			LocationAndEnchantFixture.Activate(game, pool);
			Assert.Equal(new[] { "SC_010" }, Ids(game.Player1.HandZone));
			Assert.Equal(1, pool.Durability);

			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion zergling = CardPlayTestHelper.Board(game.Player1, "SC_010");
			zergling.IsExhausted = true;
			yeti.IsExhausted = true;
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PassRound(game);
			zergling.IsExhausted = true;
			yeti.IsExhausted = true;
			LocationAndEnchantFixture.Activate(game, pool);
			Assert.True(pool.Zone is GraveyardZone, "Durability 0 kills the location");
			Assert.Contains(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				ReferenceEquals(o.Source, zergling) && ReferenceEquals(o.Target, enemy));
			Assert.DoesNotContain(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				ReferenceEquals(o.Source, yeti));

			CardPlayTestHelper.PassRound(game);
			Minion next = (Minion)CardPlayTestHelper.PlayFromHand(game, "SC_010");
			Assert.False(next.IsRush, "the Rush lasts only the turn the location died");
		}

		[Fact]
		public void UltraliskCavern_HitsAllEnemies_AndSummonsTheUltraliskWhenItDies()
		{
			Game game = NewGame(CardClass.WARLOCK);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Location cavern = LocationAndEnchantFixture.PlayLocation(game, "SC_019");
			int heroHealth = game.Player2.Hero.Health;
			for (int i = 0; i < 3; i++)
			{
				LocationAndEnchantFixture.Activate(game, cavern);
				if (i < 2) CardPlayTestHelper.PassRound(game);
			}
			Assert.Equal(heroHealth - 3, game.Player2.Hero.Health);
			Assert.Equal(2, enemy.Health);
			Assert.True(cavern.Zone is GraveyardZone);
			Minion ultralisk = game.Player1.BoardZone.Single(m => m.Card.Id == "SC_006");
			Assert.Equal(8, ultralisk.AttackDamage);
			Assert.True(ultralisk.IsRush);
		}

		// ---------------------------------------------------------------- reopen

		[Fact]
		public void KnickknackShack_ReopensWhenTheDrawnCardIsPlayedThisTurn()
		{
			Game game = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_027");
			Location shack = LocationAndEnchantFixture.PlayLocation(game, "VAC_334");
			CardPlayTestHelper.Hand(game, "CS2_029");
			LocationAndEnchantFixture.Activate(game, shack);
			IPlayable drawn = game.Player1.HandZone.Single(p => p.Card.Id == "CS2_027");
			Assert.False(CanActivate(game, shack));

			CardPlayTestHelper.Play(game, game.Player1.HandZone.First(p => p.Card.Id == "CS2_029"), game.Player2.Hero);
			Assert.False(CanActivate(game, shack), "another card does not reopen");
			CardPlayTestHelper.Play(game, drawn);
			Assert.True(CanActivate(game, shack));
			LocationAndEnchantFixture.Activate(game, shack);
			Assert.Equal(2, shack.Durability);
		}

		[Fact]
		public void KnickknackShack_DoesNotReopenWhenTheDrawnCardIsPlayedNextTurn()
		{
			Game game = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_027");
			Location shack = LocationAndEnchantFixture.PlayLocation(game, "VAC_334");
			LocationAndEnchantFixture.Activate(game, shack);
			IPlayable drawn = game.Player1.HandZone.Single(p => p.Card.Id == "CS2_027");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			LocationAndEnchantFixture.Activate(game, shack);
			CardPlayTestHelper.Play(game, drawn);
			Assert.False(CanActivate(game, shack));
		}

		[Fact]
		public void ParrotSanctuary_DiscountsTheNextBattlecryMinion_AndReopensAfterIt()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182");
			Location sanctuary = LocationAndEnchantFixture.PlayLocation(game, "VAC_409");
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable engineer = CardPlayTestHelper.Hand(game, "EX1_015");
			LocationAndEnchantFixture.Activate(game, sanctuary);
			Assert.Equal(4, yeti.Cost);
			Assert.Equal(1, engineer.Cost);
			CardPlayTestHelper.Play(game, yeti);
			Assert.False(CanActivate(game, sanctuary));
			Assert.Equal(1, engineer.Cost);
			CardPlayTestHelper.Play(game, engineer);
			Assert.True(CanActivate(game, sanctuary));
			IPlayable second = CardPlayTestHelper.Hand(game, "EX1_015");
			Assert.Equal(2, second.Cost);
		}

		[Fact]
		public void TidePools_DiscoversASpellCostingThreeOrLess_AndReopensAfterASpell()
		{
			Game game = NewGame(CardClass.MAGE);
			Location pools = LocationAndEnchantFixture.PlayLocation(game, "VAC_522");
			LocationAndEnchantFixture.Activate(game, pools);
			Card[] shown = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, shown.Length);
			Assert.All(shown, c => Assert.True(c.Type == CardType.SPELL && c.Cost <= 3, c.Id));
			CardPlayTestHelper.Pick(game);
			Assert.False(CanActivate(game, pools));
			CardPlayTestHelper.PlayFromHand(game, "CS2_027");
			Assert.True(CanActivate(game, pools));
		}

		[Fact]
		public void DangerousCliffside_SummonsTwoChargePirates_AndReopensAfterTheHeroAttacks()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			Location cliffside = LocationAndEnchantFixture.PlayLocation(game, "VAC_929");
			LocationAndEnchantFixture.Activate(game, cliffside);
			Minion[] pirates = game.Player1.BoardZone.Where(m => m.Card.Id == "VAC_926t").ToArray();
			Assert.Equal(2, pirates.Length);
			Assert.All(pirates, p => Assert.True(p.HasCharge));
			Assert.False(CanActivate(game, cliffside));
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.True(CanActivate(game, cliffside));
		}

		[Fact]
		public void HorizonsEdge_SplitsThreeDamageAmongEnemies_AndReopensAfterAFriendlyMinionDies()
		{
			Game game = NewGame(CardClass.DEATHKNIGHT);
			Location edge = LocationAndEnchantFixture.PlayLocation(game, "VAC_425");
			int before = game.Player2.Hero.Health;
			LocationAndEnchantFixture.Activate(game, edge);
			Assert.Equal(before - 3, game.Player2.Hero.Health);
			Assert.False(CanActivate(game, edge));
			Minion wisp = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			FixtureGameBuilder.Kill(game, wisp);
			Assert.True(CanActivate(game, edge));
		}

		[Fact]
		public void HikingTrail_DiscoversATauntMinion_AndReopensAfterGainingArmor()
		{
			Game game = NewGame(CardClass.DRUID);
			Location trail = LocationAndEnchantFixture.PlayLocation(game, "VAC_517");
			LocationAndEnchantFixture.Activate(game, trail);
			Card[] shown = CardPlayTestHelper.ChoiceCards(game);
			Assert.All(shown, c => Assert.True(c.Type == CardType.MINION && c[GameTag.TAUNT] == 1, c.Id));
			CardPlayTestHelper.Pick(game);
			Assert.False(CanActivate(game, trail));
			CardPlayTestHelper.UseHeroPower(game);
			Assert.True(CanActivate(game, trail));
		}

		[Fact]
		public void NespirahEnthralled_HitsACharacter_ReopensAfterAFelSpell_AndBecomesTheMinionWhenItDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, seed: 251953);
			Location nespirah = LocationAndEnchantFixture.PlayLocation(game, "CATA_527");
			Assert.Contains(game.Player2.Hero, ActivationTargets(game, nespirah));
			int before = game.Player2.Hero.Health;
			LocationAndEnchantFixture.Activate(game, nespirah, game.Player2.Hero);
			Assert.Equal(before - 1, game.Player2.Hero.Health);
			Assert.False(CanActivate(game, nespirah));

			Assert.Equal(7, Cards.FromId("BT_801")[GameTag.SPELL_SCHOOL]);
			CastFel(game);
			Assert.True(CanActivate(game, nespirah));
			for (int i = 0; i < 4; i++)
			{
				Refill(game);
				LocationAndEnchantFixture.Activate(game, nespirah, game.Player2.Hero);
				if (i < 3) CastFel(game);
			}
			Assert.True(nespirah.Zone is GraveyardZone);
			Minion unshackled = game.Player1.BoardZone.Single(m => m.Card.Id == "CATA_527t2");
			int hand = game.Player1.HandZone.Count;
			Refill(game);
			CastFel(game);
			IPlayable naga = game.Player1.HandZone.Last();
			Assert.Equal(hand + 1, game.Player1.HandZone.Count);
			Assert.True(naga.Card.IsRace(Race.NAGA), naga.Card.Id);
			Assert.Equal(1, naga.Cost);
			Assert.NotNull(unshackled);
		}

		// ---------------------------------------------------------------- the rest

		[Fact]
		public void FairyTaleForest_DrawsABattlecryMinion_ThatCostsOneLess()
		{
			Game game = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, "EX1_015", "CS2_182", "CS2_027");
			Location forest = LocationAndEnchantFixture.PlayLocation(game, "TOY_507");
			LocationAndEnchantFixture.Activate(game, forest);
			IPlayable engineer = game.Player1.HandZone.Single();
			Assert.Equal("EX1_015", engineer.Card.Id);
			Assert.Equal(1, engineer.Cost);
		}

		[Fact]
		public void RubySanctum_TurnsTheNextHealThisTurnIntoDamage()
		{
			Game game = NewGame(CardClass.PRIEST);
			Location sanctum = LocationAndEnchantFixture.PlayLocation(game, "CATA_301");
			LocationAndEnchantFixture.Activate(game, sanctum);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "AT_055", enemy);
			Assert.True(enemy.Zone is GraveyardZone, "Flash Heal (5) dealt 5 damage to the 4/5 instead");
			Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			friend.Damage = 3;
			CardPlayTestHelper.PlayFromHand(game, "AT_055", friend);
			Assert.Equal(0, friend.Damage);
		}

		[Fact]
		public void RubySanctum_ExpiresAtTheEndOfTheTurn()
		{
			Game game = NewGame(CardClass.PRIEST);
			Location sanctum = LocationAndEnchantFixture.PlayLocation(game, "CATA_301");
			LocationAndEnchantFixture.Activate(game, sanctum);
			CardPlayTestHelper.PassRound(game);
			Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			friend.Damage = 3;
			CardPlayTestHelper.PlayFromHand(game, "AT_055", friend);
			Assert.Equal(0, friend.Damage);
		}

		[Fact]
		public void PuppetTheatre_TargetsOnlyEnemyMinions_AndGivesAOneOneCopyCostingOne()
		{
			Game game = NewGame(CardClass.PRIEST);
			Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Location theatre = LocationAndEnchantFixture.PlayLocation(game, "MIS_919");
			List<ICharacter> targets = ActivationTargets(game, theatre);
			Assert.Equal(new ICharacter[] { enemy }, targets);
			LocationAndEnchantFixture.Activate(game, theatre, enemy);
			IPlayable copy = game.Player1.HandZone.Single();
			Assert.Equal("CS2_182", copy.Card.Id);
			Assert.Equal(1, copy.Cost);
			CardPlayTestHelper.Play(game, copy);
			var played = (Minion)copy;
			Assert.Equal(1, played.AttackDamage);
			Assert.Equal(1, played.Health);
			Assert.NotNull(friend);
		}

		[Theory]
		[InlineData("REV_990")]
		[InlineData("CORE_REV_990")]
		public void SanguineDepths_DealsOneAndGivesTwoAttack(string id)
		{
			Game game = NewGame(CardClass.WARRIOR);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Location depths = LocationAndEnchantFixture.PlayLocation(game, id);
			LocationAndEnchantFixture.Activate(game, depths, enemy);
			Assert.Equal(4, enemy.Health);
			Assert.Equal(6, enemy.AttackDamage);
		}

		[Fact]
		public void UnderbellyNetwork_SummonsARatThatDrawsWhenItDies()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120");
			Location network = LocationAndEnchantFixture.PlayLocation(game, "JAIL_877");
			LocationAndEnchantFixture.Activate(game, network);
			Minion rat = game.Player1.BoardZone.Single(m => m.Card.Id == "JAIL_877t");
			Assert.Equal(2, rat.AttackDamage);
			Assert.Equal(1, rat.Health);
			FixtureGameBuilder.Kill(game, rat);
			Assert.Equal(new[] { "CS2_120" }, Ids(game.Player1.HandZone));
		}

		[Fact]
		public void EruptingVolcano_DealsThree_OrSixAfterAFireSpellThisTurn()
		{
			Game game = NewGame(CardClass.WARRIOR);
			Location volcano = LocationAndEnchantFixture.PlayLocation(game, "CATA_584");
			int before = game.Player2.Hero.Health;
			LocationAndEnchantFixture.Activate(game, volcano);
			Assert.Equal(before - 3, game.Player2.Hero.Health);

			CardPlayTestHelper.PassRound(game);
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			before = game.Player2.Hero.Health;
			LocationAndEnchantFixture.Activate(game, volcano);
			Assert.Equal(before - 6, game.Player2.Hero.Health);
		}

		[Fact]
		public void Amirdrassil_ImprovesEachUse()
		{
			// This roll avoids summons that grant extra Armor or cards.
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST, 251955);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182");
			Location tree = LocationAndEnchantFixture.PlayLocation(game, "FIR_907");
			game.Player1.UsedMana = 9;
			LocationAndEnchantFixture.Activate(game, tree);
			Minion first = game.Player1.BoardZone.Single(m => !(m is Location));
			Assert.Equal(1, first.Card.Cost);
			Assert.Equal(1, game.Player1.Hero.Armor);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(8, game.Player1.UsedMana);

			CardPlayTestHelper.PassRound(game);
			game.Player1.UsedMana = 9;
			LocationAndEnchantFixture.Activate(game, tree);
			Minion second = game.Player1.BoardZone.Single(m => !(m is Location) && m != first);
			Assert.Equal(2, second.Card.Cost);
			Assert.Equal(3, game.Player1.Hero.Armor);
			Assert.Equal(1 + 1 + 2, game.Player1.HandZone.Count);
			Assert.Equal(7, game.Player1.UsedMana);
		}

		[Fact]
		public void ClutchOfCorruption_TargetsAFriendlyDragon_AndTheEggHatchesIntoACopy()
		{
			Game game = NewGame(CardClass.WARRIOR);
			Minion dragon = CardPlayTestHelper.Board(game.Player1, "NEW1_023");
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "NEW1_023");
			Location clutch = LocationAndEnchantFixture.PlayLocation(game, "EDR_454");
			Assert.Equal(new ICharacter[] { dragon }, ActivationTargets(game, clutch));
			LocationAndEnchantFixture.Activate(game, clutch, dragon);
			Minion egg = game.Player1.BoardZone.Single(m => m.Card.Id == "EDR_454t");
			Assert.Equal(0, egg.AttackDamage);
			Assert.Equal(2, egg.Health);
			FixtureGameBuilder.Kill(game, egg);
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "NEW1_023"));
		}

		[Fact]
		public void SpireOfSolitude_SummonsAHandSizedDemon_ThatAttacksAnEnemyMinion()
		{
			Game game = NewGame(CardClass.WARLOCK);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			foreach (string id in new[] { "CS2_029", "CS2_027", "EX1_015", "CS2_106", "CS2_108" })
				CardPlayTestHelper.Hand(game, id);
			Location spire = LocationAndEnchantFixture.PlayLocation(game, "JAIL_511");
			LocationAndEnchantFixture.Activate(game, spire);
			Minion demon = game.Player1.BoardZone.Single(m => m.Card.Id == "JAIL_511t");
			Assert.Equal(5, demon.AttackDamage);
			Assert.Equal(5, demon.BaseHealth);
			Assert.Equal(5, demon.Health); // Immune this turn: the counterattack does nothing
			Assert.True(enemy.IsDead || enemy.Zone is GraveyardZone);
		}

		[Fact]
		public void LowSecurityWing_GetsAShamanMinionLockedUntilAnotherCardIsPlayed()
		{
			Game game = NewGame(CardClass.SHAMAN);
			Location wing = LocationAndEnchantFixture.PlayLocation(game, "JAIL_987");
			LocationAndEnchantFixture.Activate(game, wing);
			IPlayable minion = game.Player1.HandZone.Single();
			Assert.Equal(CardType.MINION, minion.Card.Type);
			Assert.Equal(CardClass.SHAMAN, minion.Card.Class);
			Assert.Null(CardPlayTestHelper.PlayOption(game, minion));
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			Refill(game);
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, minion));
		}

		[Fact]
		public void HedgeMaze_TriggersAFriendlyDeathrattle()
		{
			Game game = NewGame(CardClass.DRUID);
			Minion golem = CardPlayTestHelper.Board(game.Player1, "EX1_556");
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "EX1_556");
			Location maze = LocationAndEnchantFixture.PlayLocation(game, "REV_333");
			Assert.Equal(new ICharacter[] { golem }, ActivationTargets(game, maze));
			LocationAndEnchantFixture.Activate(game, maze, golem);
			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "skele21");
			Assert.True(golem.Zone is BoardZone);
		}

		[Fact]
		public void WarpGate_DiscountsTheNextProtossMinionByThree()
		{
			Game game = NewGame(CardClass.MAGE);
			Location gate = LocationAndEnchantFixture.PlayLocation(game, "SC_751");
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable zealot = CardPlayTestHelper.Hand(game, "SC_751t");
			LocationAndEnchantFixture.Activate(game, gate);
			Assert.Equal(4, yeti.Cost);
			Assert.Equal(0, zealot.Cost);
			CardPlayTestHelper.Play(game, zealot);
			IPlayable next = CardPlayTestHelper.Hand(game, "SC_751t");
			Assert.Equal(3, next.Cost);
		}

		[Fact]
		public void MagicalDollhouse_GivesSpellDamageThisTurnOnly()
		{
			Game game = NewGame(CardClass.DRUID);
			Location dollhouse = LocationAndEnchantFixture.PlayLocation(game, "TOY_850");
			LocationAndEnchantFixture.Activate(game, dollhouse);
			Assert.Equal(1, game.Player1.CurrentSpellPower);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(0, game.Player1.CurrentSpellPower);
		}

		[Fact]
		public void ForgeOfWills_SummonsAGiantWithTheTargetsStatsAndRush()
		{
			Game game = NewGame(CardClass.WARLOCK);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Location forge = LocationAndEnchantFixture.PlayLocation(game, "TTN_465");
			Assert.Equal(new ICharacter[] { yeti }, ActivationTargets(game, forge));
			LocationAndEnchantFixture.Activate(game, forge, yeti);
			Minion giant = game.Player1.BoardZone.Single(m => m.Card.Id == "TTN_465t");
			Assert.Equal(4, giant.AttackDamage);
			Assert.Equal(5, giant.Health);
			Assert.True(giant.IsRush);
		}
	}
}
