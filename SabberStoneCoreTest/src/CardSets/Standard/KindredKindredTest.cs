// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Kindred — a bonus if a card played on your previous turn shares a minion type or a spell school.
	/// </summary>
	public class KindredKindredTest
	{
		/// <summary>Plays <paramref name="id"/> now and comes back on the player's next turn.</summary>
		private static void PlayedLastTurn(Game game, string id, ICharacter target = null)
		{
			CardPlayTestHelper.PlayFromHand(game, id, target);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
		}

		// ---------------- subsystem ----------------

		[Fact]
		public void Kindred_OnlyThePreviousTurnCounts()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEMONHUNTER);
			Minion left = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.CoreHound);
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Croc);   // Beast, two turns before
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, "DINO_138");
			Assert.Equal(0, left.Damage);
		}

		[Fact]
		public void Kindred_ThisTurnDoesNotCount()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEMONHUNTER);
			Minion left = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.CoreHound);
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Croc);
			FixtureGameBuilder.PlayMinion(game, "DINO_138");
			Assert.Equal(0, left.Damage);
		}

		// ---------------- DINO_138 Diabolus Rex ----------------

		[Fact]
		public void DiabolusRex_Kindred_DealsSixToTheLeftAndRightMostEnemyMinions()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEMONHUNTER);
			PlayedLastTurn(game, MinionPlayFixture.Croc);
			Minion left = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.CoreHound);
			Minion middle = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.CoreHound);
			Minion right = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.CoreHound);
			FixtureGameBuilder.PlayMinion(game, "DINO_138");
			Assert.Equal(6, left.Damage);
			Assert.Equal(0, middle.Damage);
			Assert.Equal(6, right.Damage);
		}

		// ---------------- DINO_435 Crater Experiment ----------------

		[Fact]
		public void CraterExperiment_AllTypes_KindredWithAnyTypedMinion_SummonsACopy()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			PlayedLastTurn(game, MinionPlayFixture.Mech);
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			FixtureGameBuilder.PlayMinion(game, "DINO_435");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "DINO_435"));
		}

		[Fact]
		public void CraterExperiment_UntypedMinionLastTurn_NoCopy()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			PlayedLastTurn(game, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			FixtureGameBuilder.PlayMinion(game, "DINO_435");
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "DINO_435"));
		}

		// ---------------- TLC_223 Volcanic Thrasher ----------------

		[Fact]
		public void VolcanicThrasher_DrawsAFireSpell_KindredGivesItSpellDamagePlusTwo()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.SHAMAN);
			PlayedLastTurn(game, MinionPlayFixture.Elemental);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_029", MinionPlayFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "TLC_223");
			Assert.True(deck[0].Zone is HandZone);
			Assert.True(LocationAndEnchantFixture.HasEnchantment(deck[0], "TLC_223e"));
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.Play(game, deck[0], game.Player2.Hero);
			Assert.Equal(8, game.Player2.Hero.Damage);
		}

		[Fact]
		public void VolcanicThrasher_WithoutKindred_JustDraws()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.SHAMAN);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_029", MinionPlayFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "TLC_223");
			Assert.True(deck[0].Zone is HandZone);
			Assert.False(LocationAndEnchantFixture.HasEnchantment(deck[0], "TLC_223e"));
		}

		// ---------------- TLC_226 Conjured Bookkeeper ----------------

		[Fact]
		public void ConjuredBookkeeper_Kindred_SummonsACopy_DeathrattleDrawsASpell()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.MAGE);
			PlayedLastTurn(game, MinionPlayFixture.Elemental);
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Moonfire, MinionPlayFixture.Yeti);
			Minion keeper = FixtureGameBuilder.PlayMinion(game, "TLC_226");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "TLC_226"));
			FixtureGameBuilder.Kill(game, keeper);
			Assert.True(deck[0].Zone is HandZone);
		}

		// ---------------- TLC_243 Whirling Stormdrake ----------------

		[Fact]
		public void WhirlingStormdrake_Kindred_ImmuneThisTurn()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.MAGE);
			PlayedLastTurn(game, MinionPlayFixture.Elemental);
			Minion drake = FixtureGameBuilder.PlayMinion(game, "TLC_243");
			Assert.True(drake.IsImmune);
			Assert.True(drake.HasWindfury);
			CardPlayTestHelper.EndTurn(game);
			Assert.False(drake.IsImmune);
		}

		// ---------------- TLC_432 Dread Raptor ----------------

		[Fact]
		public void DreadRaptor_DrawsACheapDeathrattleMinion_KindredMakesItCostZero()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEATHKNIGHT);
			PlayedLastTurn(game, "TLC_432");   // Dread Raptor itself, Undead
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "EX1_029", "FP1_007", MinionPlayFixture.Yeti);   // Leper Gnome, Nerubian Egg
			FixtureGameBuilder.PlayMinion(game, "TLC_432");
			IPlayable drawn = Assert.Single(deck, p => p.Zone is HandZone);
			Assert.True(drawn.Card.Deathrattle);
			Assert.Equal(0, drawn.Cost);
		}

		// ---------------- TLC_600 Windpeak Wyrm ----------------

		[Fact]
		public void WindpeakWyrm_DealsFiveAndGainsFiveArmor_KindredCostsTwoLess()
		{
			// Snapshot 255130 nerfed Kindred from (3) to (2) less; replays before 15.10.2026 show the old 5 mana.
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARRIOR);
			PlayedLastTurn(game, MinionPlayFixture.Dragon);
			IPlayable wyrm = CardPlayTestHelper.Hand(game, "TLC_600");
			Assert.Equal(6, wyrm.Cost);
			CardPlayTestHelper.Play(game, wyrm, game.Player2.Hero);
			Assert.Equal(5, game.Player2.Hero.Damage);
			Assert.Equal(5, game.Player1.Hero.Armor);
		}

		[Fact]
		public void WindpeakWyrm_WithoutKindred_FullCost()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARRIOR);
			IPlayable wyrm = CardPlayTestHelper.Hand(game, "TLC_600");
			Assert.Equal(8, wyrm.Cost);
		}

		// ---------------- TLC_816 Gravedawn Sunbloom ----------------

		[Fact]
		public void GravedawnSunbloom_DrawsTwo_KindredWithAHolySpellCostsTwoLess()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PRIEST);
			PlayedLastTurn(game, "EX1_621");   // Circle of Healing (Holy)
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti);
			IPlayable sunbloom = CardPlayTestHelper.Hand(game, "TLC_816");
			Assert.Equal(2, sunbloom.Cost);
			CardPlayTestHelper.Play(game, sunbloom);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void GravedawnSunbloom_KindredNeedsTheSameSchool()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PRIEST);
			PlayedLastTurn(game, MinionPlayFixture.Moonfire, game.Player2.Hero);
			IPlayable sunbloom = CardPlayTestHelper.Hand(game, "TLC_816");
			Assert.Equal(4, sunbloom.Cost);
		}
	}
}
