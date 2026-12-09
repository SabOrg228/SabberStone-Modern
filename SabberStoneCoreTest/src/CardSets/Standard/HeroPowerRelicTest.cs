// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>subsystems D (Hero Power) and E (Relics). Public path: Options() -> Process.</summary>
	public class HeroPowerRelicTest
	{
		private static void Refill(Game g) => g.CurrentPlayer.UsedMana = 0;

		private static Minion[] Mine(Game g) => g.Player1.BoardZone.GetAll().ToArray();

		// ---------------- D. Hero Power ----------------

		[Fact]
		public void StoryOfSulfuras_EightDamageTwice_IgnoresSpellDamage_ThenSwapsBack()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			HeroPower original = g.Player1.Hero.HeroPower;
			CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Kobold);
			CardPlayTestHelper.PlayFromHand(g, "TLC_632");
			Assert.Equal("TLC_632t", g.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.UseHeroPower(g);
			Assert.Equal(30 - 8, g.Player2.Hero.Health);
			Assert.Equal("TLC_632t", g.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.UseHeroPower(g);
			Assert.Equal(30 - 16, g.Player2.Hero.Health);
			Assert.Same(original, g.Player1.Hero.HeroPower);
		}

		[Fact]
		public void Yoink_OffersThreeOtherClassHeroPowers_AtZeroCost_ForTwoUses()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			HeroPower original = g.Player1.Hero.HeroPower;
			CardPlayTestHelper.PlayFromHand(g, "BAR_323");
			Card[] offered = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offered.Length);
			Assert.All(offered, c => Assert.True(c.Type == CardType.HERO_POWER && c.Class != CardClass.ROGUE, c.Id));
			Card picked = CardPlayTestHelper.Pick(g, 0).Card;
			Assert.Equal(picked.Id, g.Player1.Hero.HeroPower.Card.Id);
			Assert.Equal(0, g.Player1.Hero.HeroPower.Cost);
			int mana = g.Player1.RemainingMana;
			CardPlayTestHelper.Clear(g.Player2.BoardZone);
			CardPlayTestHelper.UseHeroPower(g, picked.RequiresTarget || picked.RequiresTargetIfAvailable ? g.Player2.Hero : null);
			Assert.Equal(mana, g.Player1.RemainingMana);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.UseHeroPower(g, picked.RequiresTarget || picked.RequiresTargetIfAvailable ? g.Player2.Hero : null);
			Assert.Same(original, g.Player1.Hero.HeroPower);
		}

		[Fact]
		public void ExarchNaielle_Tracking_DiscoversACardFromTheDeck()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Fireball);
			FixtureGameBuilder.PlayMinion(g, "GDB_846");
			Assert.Equal("GDB_846hp", g.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.UseHeroPower(g);
			Card[] offered = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offered.Length);
			Assert.All(offered, c => Assert.Contains(c.Id, new[] { BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Fireball }));
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(offered[0].Id, g.Player1.HandZone.Single().Card.Id);
			Assert.Equal(3, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void Algalon_Vision_PutsTheOpponentsTopCardOnTheBottom()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(g.Player2, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Yeti); // Yeti on top
			FixtureGameBuilder.PlayMinion(g, "TTN_717");
			Assert.Equal("TTN_717t", g.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.UseHeroPower(g);
			Assert.Equal(new[] { "TTN_717t2", "TTN_717t3" }, CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).ToArray());
			CardPlayTestHelper.Pick(g, 1);
			Assert.Equal(BoardAndWeaponFixture.Raptor, g.Player2.DeckZone.TopCard.Card.Id);
			Assert.Equal(new[] { BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor }, g.Player2.DeckZone.Select(p => p.Card.Id).ToArray());
		}

		[Fact]
		public void Algalon_Vision_KeepOnTopLeavesTheDeck()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(g.Player2, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(g, "TTN_717");
			CardPlayTestHelper.UseHeroPower(g);
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(new[] { BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Yeti }, g.Player2.DeckZone.Select(p => p.Card.Id).ToArray());
		}

		[Fact]
		public void RecklessApprentice_FiresTheHeroPowerAtEveryEnemy()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion a = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(g, "BAR_544");
			Assert.Equal(30 - 1, g.Player2.Hero.Health);
			Assert.Equal(5 - 1, a.Health);
			Assert.Equal(5 - 1, b.Health);
			Assert.Equal(30, g.Player1.Hero.Health);
			// The Hero Power itself is still unused this turn.
			Assert.Single(CardPlayTestHelper.HeroPowerOptions(g), o => o.Target == g.Player2.Hero);
		}

		[Fact]
		public void AmplifiedSnowflurry_NextHeroPowerIsFreeAndFreezes()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(g, "AV_115");
			Assert.Equal(0, g.Player1.Hero.HeroPower.Cost);
			int mana = g.Player1.RemainingMana;
			CardPlayTestHelper.UseHeroPower(g, yeti);
			Assert.Equal(mana, g.Player1.RemainingMana);
			Assert.Equal(5 - 1, yeti.Health);
			Assert.True(yeti.IsFrozen);
			Assert.Equal(2, g.Player1.Hero.HeroPower.Cost);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.UseHeroPower(g, g.Player2.Hero);
			Assert.False(g.Player2.Hero.IsFrozen);
		}

		[Fact]
		public void CharredChameleon_OnlyAfterTheHeroPower_GivesPlusOnePlusTwoAndRush()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion croc = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
			IPlayable early = CardPlayTestHelper.Hand(g, "FIR_908");
			Assert.Null(CardPlayTestHelper.PlayOption(g, early, croc));
			CardPlayTestHelper.Play(g, early);
			Assert.Equal(2, croc.AttackDamage);
			CardPlayTestHelper.UseHeroPower(g);
			CardPlayTestHelper.PlayFromHand(g, "FIR_908", croc);
			Assert.Equal(2 + 1, croc.AttackDamage);
			Assert.Equal(3 + 2, croc.Health);
			Assert.True(croc.IsRush);
		}

		[Fact]
		public void GroovyCat_BattlecryAndDeathrattle_EachAddOneHeroPowerAttack()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion cat = FixtureGameBuilder.PlayMinion(g, "ETC_385");
			CardPlayTestHelper.UseHeroPower(g);
			Assert.Equal(1 + 1, g.Player1.Hero.AttackDamage);
			FixtureGameBuilder.Kill(g, cat);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(0, g.Player1.Hero.AttackDamage);
			CardPlayTestHelper.UseHeroPower(g);
			Assert.Equal(1 + 2, g.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void GlowrootLure_CostsOneLessPerHeroPowerUseThisGame()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			IPlayable lure = CardPlayTestHelper.Hand(g, "EDR_477");
			Assert.Equal(6, lure.Cost);
			CardPlayTestHelper.UseHeroPower(g);
			Assert.Equal(5, lure.Cost);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.UseHeroPower(g);
			Assert.Equal(4, lure.Cost);
		}

		// ---------------- E. Relics ----------------

		[Fact]
		public void RelicOfPhantasms_EachRelicImprovesTheNext()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(g, "REV_943");
			Assert.All(Mine(g), m => Assert.Equal((1, 1), (m.AttackDamage, m.Health)));
			CardPlayTestHelper.PlayFromHand(g, "REV_834");
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, "REV_943");
			Minion[] spirits = Mine(g);
			Assert.Equal(4, spirits.Length);
			Assert.Equal((3, 3), (spirits[2].AttackDamage, spirits[2].Health));
			Assert.Equal((3, 3), (spirits[3].AttackDamage, spirits[3].Health));
		}

		[Fact]
		public void RelicOfExtinction_DamageGrowsWithTheLevel()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion senjin = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Senjin); // 3/5, the only enemy minion
			CardPlayTestHelper.PlayFromHand(g, "REV_834");
			Assert.Equal(5 - 1 * 2, senjin.Health);
			CardPlayTestHelper.Clear(g.Player2.BoardZone);
			Minion hound = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.CoreHound); // 9/5
			CardPlayTestHelper.PlayFromHand(g, "REV_834");
			Assert.Equal(5 - 2 * 2, hound.Health);
		}

		[Fact]
		public void RelicOfDimensions_DrawsTwoCheaperByTheLevel()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(g, "REV_834");
			CardPlayTestHelper.PlayFromHand(g, "REV_508");
			Assert.Equal(new[] { 4 - 2, 4 - 2 }, g.Player1.HandZone.Select(p => p.Cost).ToArray());
		}

		[Fact]
		public void RelicVault_NextRelicThisTurnCastsTwice()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Location vault = LocationAndEnchantFixture.PlayLocation(g, "REV_942");
			LocationAndEnchantFixture.Activate(g, vault);
			CardPlayTestHelper.PlayFromHand(g, "REV_943");
			Minion[] spirits = Mine(g).Where(m => m.Card.Id == "REV_943t").ToArray();
			Assert.Equal(new[] { 1, 1, 2, 2 }, spirits.Select(m => m.AttackDamage).ToArray());
			CardPlayTestHelper.PlayFromHand(g, "REV_943");
			Assert.Equal(6, Mine(g).Count(m => m.Card.Id == "REV_943t"));
			Assert.Equal(3, Mine(g).Last().AttackDamage);
		}

		[Fact]
		public void RelicVault_UnusedExpiresAtTheEndOfTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Location vault = LocationAndEnchantFixture.PlayLocation(g, "REV_942");
			LocationAndEnchantFixture.Activate(g, vault);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, "REV_943");
			Assert.Equal(2, Mine(g).Count(m => m.Card.Id == "REV_943t"));
		}

		[Fact]
		public void Xymox_DiscoversAndCastsOneRelic()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			FixtureGameBuilder.PlayMinion(g, "REV_937");
			Assert.Equal(new[] { "REV_508", "REV_834", "REV_943" }, CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).ToArray());
			CardPlayTestHelper.Pick(g, 2);
			Assert.Equal(2, Mine(g).Count(m => m.Card.Id == "REV_943t"));
			Assert.Equal((1, 1), (Mine(g).Last().AttackDamage, Mine(g).Last().Health));
		}

		[Fact]
		public void Xymox_Infused_CastsAllThreeRelics()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			Minion senjin = CardPlayTestHelper.Board(g.Player2, "CS2_179");
			FixtureGameBuilder.PlayMinion(g, "REV_937t");
			// Cast order (assumption, no replay): Dimensions (level 0), Extinction (1), Phantasms (2).
			Assert.Equal(new[] { 4 - 1, 4 - 1 }, g.Player1.HandZone.Select(p => p.Cost).ToArray());
			Assert.Equal(5 - 2 * 2, senjin.Health);
			Assert.Equal(new[] { 3, 3 }, Mine(g).Where(m => m.Card.Id == "REV_943t").Select(m => m.AttackDamage).ToArray());
		}
	}
}
