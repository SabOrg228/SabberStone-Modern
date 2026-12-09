// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// subsystems B (Leyline) and C (Animal Companion). Public path: Options() -> PLAY_CARD -> Process.
	/// </summary>
	public class LeylineCompanionTest
	{
		private static readonly string[] Companions = { "NEW1_032", "NEW1_033", "NEW1_034" };

		private static void Refill(Game g) => g.CurrentPlayer.UsedMana = 0;

		private static Minion[] Mine(Game g) => g.Player1.BoardZone.GetAll().ToArray();

		// ---------------- Leyline ----------------

		[Fact]
		public void BurstingLeyline_FourDamageToTheMinion_ExcessHitsTheEnemyHero()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion croc = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Croc); // 2/3
			CardPlayTestHelper.PlayFromHand(g, "MEND_500");
			Assert.True(croc.IsDead || croc.Zone.Type == Zone.GRAVEYARD);
			Assert.Equal(30 - 1, g.Player2.Hero.Health);
		}

		[Fact]
		public void BurstingLeyline_WithoutEnemyMinions_CannotBePlayed()
		{
			// Replays: PlayReq error REQ_MINIMUM_ENEMY_MINIONS ( MEND_500 --options).
			Game g = BoardAndWeaponFixture.NewGame();
			IPlayable leyline = CardPlayTestHelper.Hand(g, "MEND_500");
			Assert.Null(CardPlayTestHelper.PlayOption(g, leyline));
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Croc);
			Assert.NotNull(CardPlayTestHelper.PlayOption(g, leyline));
		}

		[Fact]
		public void BurstingLeyline_RepeatAfterTheBoardIsCleared_HitsNothing()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(g, "MEND_503"); // Surge Needle: +1 cast
			Minion raptor = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Raptor); // 3/2: first cast kills it, excess 2 hits the hero
			CardPlayTestHelper.PlayFromHand(g, "MEND_500");
			Assert.Equal(Zone.GRAVEYARD, raptor.Zone.Type);
			Assert.Equal(30 - 2, g.Player2.Hero.Health);
		}

		[Fact]
		public void LeyWalker_SurgeNeedle_Runesaber_ImproveLeylinesForTheRestOfTheGame()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			IPlayable bursting = CardPlayTestHelper.Hand(g, "MEND_500");
			Assert.Equal(4, bursting.Cost);
			FixtureGameBuilder.PlayMinion(g, "MEND_501");
			Assert.Equal(3, bursting.Cost);
			FixtureGameBuilder.PlayMinion(g, "MEND_503");
			Refill(g);
			FixtureGameBuilder.PlayMinion(g, "MEND_506");
			Minion yeti = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti); // 4/5: the first cast of 5 kills it exactly
			CardPlayTestHelper.Play(g, bursting);
			Assert.Equal(Zone.GRAVEYARD, yeti.Zone.Type);
			Assert.Equal(30, g.Player2.Hero.Health);   // no excess; the second cast finds no minion and hits nothing
		}

		[Fact]
		public void CrystallizedLeyline_SummonsASixCostMinion_SevenWithRunesaber()
		{
			// The full native pool includes the cards registered by later batches.
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 251955);
			CardPlayTestHelper.PlayFromHand(g, "MEND_502");
			Minion[] first = Mine(g).Where(m => !m.Card.ColossalLimb).ToArray();
			Assert.Single(first);
			Assert.Equal(6, first[0].Card.Cost);
			Refill(g);
			FixtureGameBuilder.PlayMinion(g, "MEND_506");
			Minion[] beforeSecond = Mine(g);
			CardPlayTestHelper.PlayFromHand(g, "MEND_502");
			Minion[] second = Mine(g).Where(m => !beforeSecond.Contains(m) && !m.Card.ColossalLimb).ToArray();
			Assert.Single(second);
			Assert.Equal(7, second[0].Card.Cost);
		}

		[Fact]
		public void LeylineNexus_DrawnCardCostsOneLess()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "MEND_504");
			IPlayable drawn = g.Player1.HandZone.Single();
			Assert.Equal(BoardAndWeaponFixture.Yeti, drawn.Card.Id);
			Assert.Equal(3, drawn.Cost);
		}

		[Fact]
		public void Arcanomicon_GivesTheThreeLeylines_AndUnblockCutsTheirCostByTwo()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(g, "MEND_505");
			Assert.Equal(new[] { "MEND_500", "MEND_502", "MEND_504" }, g.Player1.HandZone.Select(p => p.Card.Id).OrderBy(x => x).ToArray());
			Card[] upgrades = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(new[] { "MEND_505t", "MEND_505t2", "MEND_505t3" }, upgrades.Select(c => c.Id).ToArray());
			CardPlayTestHelper.Pick(g, 1);
			Assert.Equal(2, g.Player1.HandZone.Single(p => p.Card.Id == "MEND_500").Cost);
			Assert.Equal(3, g.Player1.HandZone.Single(p => p.Card.Id == "MEND_502").Cost);
			Assert.Equal(0, g.Player1.HandZone.Single(p => p.Card.Id == "MEND_504").Cost);
		}

		[Fact]
		public void LeyWalker_Deathrattle_GetsARandomLeyline()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion walker = FixtureGameBuilder.PlayMinion(g, "MEND_501");
			FixtureGameBuilder.Kill(g, walker);
			Assert.Single(g.Player1.HandZone, p => new[] { "MEND_500", "MEND_502", "MEND_504" }.Contains(p.Card.Id));
		}

		// ---------------- Animal Companion ----------------

		[Fact]
		public void AnimalCompanion_WithoutReplacement_SummonsOneOfTheThree()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g, "NEW1_031");
			Assert.Contains(Mine(g).Single().Card.Id, Companions);
		}

		[Fact]
		public void TamePet_ReplacesFutureCompanionsWithAFourCostBeast_AndDraws()
		{
			// on 251952 the 4-Cost Beast pool rolls WW_375 Slagmaw, which is summoned Dormant (off GetAll).
			Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.PRIEST, 251953);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "MEND_300");
			Assert.Equal(BoardAndWeaponFixture.Yeti, g.Player1.HandZone.Single().Card.Id);
			CardPlayTestHelper.PlayFromHand(g, "NEW1_031");
			Minion beast = Mine(g).Single();
			Assert.Equal(4, beast.Card.Cost);
			Assert.True(beast.Card.IsRace(Race.BEAST));
		}

		[Fact]
		public void MigratingElekk_ThenRoamFree_OffersThreeSixCostBeasts()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			FixtureGameBuilder.PlayMinion(g, "MEND_303");
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, "MEND_307");
			Card[] offered = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offered.Length);
			Assert.All(offered, c => Assert.True(c.Cost == 6 && c.IsRace(Race.BEAST), c.Id));
			IPlayable picked = CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(picked.Card.Id, Mine(g).Last().Card.Id);
			Assert.Equal(2, Mine(g).Length);
		}

		[Fact]
		public void Talya_CompanionCardsSummonOneMore()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			FixtureGameBuilder.PlayMinion(g, "MEND_304");
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, "NEW1_031");
			Assert.Equal(3, Mine(g).Length);
			Assert.All(Mine(g).Skip(1), m => Assert.Contains(m.Card.Id, Companions));
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, "OG_211");
			Assert.Equal(7, Mine(g).Length);
		}

		[Fact]
		public void CallOfTheWild_AfterTamePet_SummonsThreeFourCostBeasts()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.PRIEST, 251953);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "MEND_300");
			CardPlayTestHelper.PlayFromHand(g, "OG_211");
			Minion[] summoned = g.Player1.BoardZone.ToArray(); // Dormant Beasts also occupy a board slot.
			Assert.Equal(3, summoned.Length);
			Assert.All(summoned, m =>
			{
				Assert.Equal(4, m.Card.Cost);
				Assert.True(m.Card.IsRace(Race.BEAST), m.Card.Id);
			});
		}

		[Fact]
		public void Spiritspeaker_OffersTheThreeCompanions()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			FixtureGameBuilder.PlayMinion(g, "MEND_301");
			Assert.Equal(Companions.OrderBy(x => x), CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).OrderBy(x => x));
			CardPlayTestHelper.Pick(g, 2);
			Assert.Equal(2, Mine(g).Length);
		}

		[Fact]
		public void Broll_AfterYouCastASpell_SummonsACompanion()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(g, "EDR_853");
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player2.Hero);
			Assert.Equal(2, Mine(g).Length);
			Assert.Contains(Mine(g)[1].Card.Id, Companions);
		}

		[Fact]
		public void OpenTheCages_TriggersAtTurnStartOnlyWithTwoMinions()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g, "DMF_123");
			CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PassRound(g);
			Assert.Single(Mine(g));
			Assert.Single(g.Player1.SecretZone);
			CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(3, Mine(g).Length);
			Assert.Contains(Mine(g)[2].Card.Id, Companions);
			Assert.Empty(g.Player1.SecretZone);
		}
	}
}
