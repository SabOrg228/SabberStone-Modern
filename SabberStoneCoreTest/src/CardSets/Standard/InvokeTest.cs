// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Invoke Galakrond family. Every Invoke test keeps a Galakrond in the
	/// deck, so the invoked power is resolved from the Galakrond and not from the
	/// hero-class fallback (which is pinned separately by InvokeFoundationTest).
	/// </summary>
	public sealed class InvokeTest
	{
		private static readonly string[] Lackeys =
			{ "DAL_613", "DAL_614", "DAL_615", "DAL_739", "DAL_741", "ULD_616", "DRG_052" };

		[Fact]
		public void DRG_019_Scion_Of_Ruin_Summons_Two_Copies_After_Two_Invokes()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Invoked(game.Player1, 2);
			CardPlayTestHelper.PlayFromHand(game, "DRG_019");
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.BoardZone, "DRG_019"));
		}

		[Fact]
		public void DRG_019_Scion_Of_Ruin_Without_Two_Invokes_Stays_Alone()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Invoked(game.Player1, 1);
			CardPlayTestHelper.PlayFromHand(game, "DRG_019");
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "DRG_019"));
		}

		[Fact]
		public void DRG_021_Ritual_Chopper_Invoke_Gives_Plus3_For_This_Turn_Only()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PutGalakrondInDeck(game.Player1, "DRG_650");
			CardPlayTestHelper.PlayFromHand(game, "DRG_021");

			Assert.Equal("DRG_021", game.Player1.Hero.Weapon?.Card.Id);
			Assert.Equal(1, game.Player1[GameTag.INVOKE_COUNTER]);
			Assert.Equal(4, game.Player1.Hero.AttackDamage); // weapon 1 + Galakrond's Might 3

			CardPlayTestHelper.PassRound(game);
			Assert.Equal(1, game.Player1.Hero.AttackDamage); // the +3 expired, weapon counted once
		}

		[Fact]
		public void DRG_027_Umbral_Skulker_Adds_Three_Coins_After_Two_Invokes()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Invoked(game.Player1, 2);
			CardPlayTestHelper.PlayFromHand(game, "DRG_027");
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.HandZone, "GAME_005"));
		}

		[Fact]
		public void DRG_050_Devoted_Maniac_Invokes_Rogue_Galakrond_For_A_Lackey()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PutGalakrondInDeck(game.Player1, "DRG_610");
			CardPlayTestHelper.PlayFromHand(game, "DRG_050");
			Assert.Equal(1, game.Player1[GameTag.INVOKE_COUNTER]);
			Assert.Single(game.Player1.HandZone);
			Assert.Contains(game.Player1.HandZone[0].Card.Id, Lackeys);
		}

		[Fact]
		public void DRG_202_Dragonblight_Cultist_Invokes_Then_Counts_Other_Minions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PutGalakrondInDeck(game.Player1, "DRG_600");
			CardPlayTestHelper.Board(game.Player1, "CS2_120");
			var cultist = (Minion)CardPlayTestHelper.PlayFromHand(game, "DRG_202");

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "DRG_238t12t2")); // Galakrond's Malice
			Assert.Equal(1 + 3, cultist.AttackDamage); // croc + two imps
		}

		[Fact]
		public void DRG_203_Veiled_Worshipper_Draws_Three_After_Two_Invokes()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_120", "CS2_120", "CS2_120", "CS2_120");
			CardPlayTestHelper.Invoked(game.Player1, 2);
			CardPlayTestHelper.PlayFromHand(game, "DRG_203");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void DRG_218_Corrupt_Elementalist_Invokes_Twice()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PutGalakrondInDeck(game.Player1, "DRG_620");
			CardPlayTestHelper.PlayFromHand(game, "DRG_218");
			Assert.Equal(2, game.Player1[GameTag.INVOKE_COUNTER]);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "DRG_238t14t3")); // Galakrond's Fury x2
		}

		[Fact]
		public void DRG_242_Shield_Of_Galakrond_Invokes_Priest_Galakrond()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.PutGalakrondInDeck(game.Player1, "DRG_660");
			CardPlayTestHelper.PlayFromHand(game, "DRG_242");
			Assert.Equal(1, game.Player1[GameTag.INVOKE_COUNTER]);
			IPlayable added = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardClass.PRIEST, added.Card.Class);
			Assert.Equal(CardType.MINION, added.Card.Type);
		}

		[Fact]
		public void DRG_300_Fate_Weaver_Reduces_Hand_Costs_After_Two_Invokes()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.Invoked(game.Player1, 2);
			CardPlayTestHelper.PlayFromHand(game, "DRG_300");
			Assert.Equal(3, fireball.Cost);
		}

		[Fact]
		public void DRG_300_Fate_Weaver_Without_Two_Invokes_Keeps_Costs()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "DRG_300");
			Assert.Equal(4, fireball.Cost);
		}

		[Fact]
		public void DRG_303_Disciple_Of_Galakrond_Invokes()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.PutGalakrondInDeck(game.Player1, "DRG_660");
			CardPlayTestHelper.PlayFromHand(game, "DRG_303");
			Assert.Equal(1, game.Player1[GameTag.INVOKE_COUNTER]);
			IPlayable added = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardClass.PRIEST, added.Card.Class);
		}
	}
}
