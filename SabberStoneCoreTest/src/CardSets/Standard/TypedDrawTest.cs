// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// typed draws ("Draw a minion", "Draw 2 Taunt minions", "Draw a Mech") and the Combo cards
	/// of the same replay rank range. Decks are explicit: every drawn card is picked from a known pool.
	/// </summary>
	public class TypedDrawTest
	{
		// Pool: CS2_182 Yeti (vanilla minion), NEW1_022 Dread Corsair (Pirate, Taunt), CS2_146 Southsea Deckhand
		// (Pirate), CS2_172 Bloodfen Raptor (Beast), CS2_023 Arcane Intellect (spell), CS2_029 Fireball (spell),
		// GVG_078 Mechanical Yeti (Mech, 4 mana), CS2_106 Fiery War Axe (weapon).

		private static void Combo(Game game) => CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_231")); // 0-cost Wisp

		// ---------------- TOY_510 Dig for Treasure ----------------

		[Fact]
		public void DigForTreasure_DrawsAMinion_PirateGivesACoin()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_146");
			IPlayable card = CardPlayTestHelper.Hand(game, "TOY_510");
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_146"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "GAME_005"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_029"));
		}

		[Fact]
		public void DigForTreasure_NonPirate_NoCoin()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TOY_510"));
			Assert.Single(game.Player1.HandZone);
			Assert.Equal("CS2_182", game.Player1.HandZone[0].Card.Id);
		}

		[Fact]
		public void DigForTreasure_NoMinionInDeck_DrawsNothing()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TOY_510"));
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- TOY_352 Fetch! ----------------

		[Fact]
		public void Fetch_BeastMinion_AlsoDrawsASpell()
		{
			Game game = DiscardFixture.NewGame(CardClass.HUNTER, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_172");
			IPlayable card = CardPlayTestHelper.Hand(game, "TOY_352");
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_172"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_029"));
		}

		[Fact]
		public void Fetch_NonBeastMinion_NoSpell()
		{
			Game game = DiscardFixture.NewGame(CardClass.HUNTER, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TOY_352"));
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_029"));
		}

		[Fact]
		public void Fetch_BeastButNoSpellInDeck_DrawsJustTheBeast()
		{
			Game game = DiscardFixture.NewGame(CardClass.HUNTER, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_172");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TOY_352"));
			Assert.Single(game.Player1.HandZone);
			Assert.Equal("CS2_172", game.Player1.HandZone[0].Card.Id);
		}

		// ---------------- TOY_605 Quality Assurance ----------------

		[Fact]
		public void QualityAssurance_DrawsTwoTauntMinions()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_029", "NEW1_022", "CS2_150", "NEW1_022");
			IPlayable card = CardPlayTestHelper.Hand(game, "TOY_605");
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "NEW1_022"));
		}

		[Fact]
		public void QualityAssurance_OneTauntMinionInDeck_DrawsJustThat()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "NEW1_022");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TOY_605"));
			Assert.Single(game.Player1.HandZone);
			Assert.Equal("NEW1_022", game.Player1.HandZone[0].Card.Id);
		}

		// ---------------- WON_139 Timeline Accelerator ----------------

		[Fact]
		public void TimelineAccelerator_DrawsAMech_ItCostsTwoLess()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "GVG_078");
			var accelerator = (Minion)CardPlayTestHelper.PlayFromHand(game, "WON_139");
			Assert.Equal(2, accelerator.AttackDamage);
			Assert.Equal(2, accelerator.Health);
			IPlayable mech = game.Player1.HandZone.Single();
			Assert.Equal("GVG_078", mech.Card.Id);
			Assert.Equal(2, mech.Cost);
			Assert.Equal(1, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void TimelineAccelerator_NoMech_DrawsNothing()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "WON_139");
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- ETC_418 Instrument Tech ----------------

		[Fact]
		public void InstrumentTech_DrawsAWeapon()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_106", "CS2_029");
			var tech = (Minion)CardPlayTestHelper.PlayFromHand(game, "ETC_418");
			Assert.Equal(1, tech.AttackDamage);
			Assert.Equal(2, tech.Health);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal("CS2_106", game.Player1.HandZone[0].Card.Id);
		}

		// ---------------- DMF_515 Swindle ----------------

		[Fact]
		public void Swindle_WithoutCombo_DrawsOnlyASpell()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_029");
			IPlayable card = CardPlayTestHelper.Hand(game, "DMF_515");
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal("CS2_029", game.Player1.HandZone[0].Card.Id);
		}

		[Fact]
		public void Swindle_WithCombo_AlsoDrawsAMinion()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_029");
			Combo(game);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "DMF_515"));
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_029"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
		}

		// ---------------- RLK_573 Ghostly Strike ----------------

		[Fact]
		public void GhostlyStrike_DealsOne_NoComboNoDraw()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			DiscardFixture.FillDeck(game.Player1, 3);
			IPlayable card = CardPlayTestHelper.Hand(game, "RLK_573");
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.Play(game, card, game.Player2.Hero);
			Assert.Equal(29, game.Player2.Hero.Health);
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void GhostlyStrike_Combo_DrawsACard()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			DiscardFixture.FillDeck(game.Player1, 3);
			Combo(game);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "RLK_573"), game.Player2.Hero);
			Assert.Equal(29, game.Player2.Hero.Health);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- MIS_903 Dubious Purchase ----------------

		[Fact]
		public void DubiousPurchase_DrawsThree_WithoutComboKillsNothing()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			DiscardFixture.FillDeck(game.Player1, 5);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "MIS_903");
			Assert.Equal(4, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Same(game.Player2.BoardZone, enemy.Zone);
		}

		[Fact]
		public void DubiousPurchase_Combo_DestroysARandomEnemyMinion()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			DiscardFixture.FillDeck(game.Player1, 5);
			Minion a = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion b = CardPlayTestHelper.Board(game.Player2, "CS2_186");
			Minion mine = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Combo(game);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "MIS_903"));
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Single(game.Player2.BoardZone);
			Assert.Same(game.Player1.BoardZone, mine.Zone);
		}

		// ---------------- JAM_022 Deafen ----------------

		[Fact]
		public void Deafen_SilencesAMinion_NoComboNoDamage()
		{
			Game game = DiscardFixture.NewGame(CardClass.PRIEST, CardClass.MAGE);
			Minion taunt = CardPlayTestHelper.Board(game.Player2, "CS2_121"); // Frostwolf Grunt, Taunt
			IPlayable card = CardPlayTestHelper.Hand(game, "JAM_022");
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.Play(game, card, taunt);
			Assert.True(taunt.IsSilenced);
			Assert.False(taunt.HasTaunt);
			Assert.Equal(0, taunt.Damage);
		}

		[Fact]
		public void Deafen_Combo_AlsoDealsTwoDamage()
		{
			Game game = DiscardFixture.NewGame(CardClass.PRIEST, CardClass.MAGE);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Combo(game);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "JAM_022"), yeti);
			Assert.True(yeti.IsSilenced);
			Assert.Equal(2, yeti.Damage);
		}
	}
}
