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
	/// <summary>
	/// Trinket Artist draws an Aura spell, temporary Mana has no cap,
	/// Chaos Strike (Wild) is CORE_BT_035, a Disguised minion played again by Rewind goes to its own board.
	/// Public path: Options() -> Game.Process(); explicit decks, empty hands, 10 mana, Wild format (FixtureGameBuilder fixture).
	/// </summary>
	public class TrinketArtistTest
	{
		private const string Yeti = "CS2_182";            // Chillwind Yeti 4/5
		private const string Coin = "GAME_005";
		private const string Innervate = "EX1_169";
		private const string Squire = "EX1_008";          // Divine Shield minion
		private const string Champion = "CS2_222";        // Stormwind Champion: a minion with an aura effect (tag AURA)
		private const string AuraSpell = "TTN_851";       // Resistance Aura: a spell with tag 3429
		private const string Detective = "JAIL_452";      // Disguised Detective 4/3, Overload (2) for the side it is played on

		private static Game NewGame(CardClass p1 = CardClass.MAGE)
		{
			Game g = FixtureGameBuilder.NewGame(p1);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 20).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 20).ToArray());
			return g;
		}

		// ---------------- TOY_882 Trinket Artist ----------------

		[Fact]
		public void TrinketArtist_DrawsTheAuraSpell_NotAMinionWithAnAuraEffect()
		{
			Game g = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.ClearDeck(g.Player1);
			CardPlayTestHelper.Deck(g.Player1, Yeti, Champion, Champion, AuraSpell, Squire);
			CardPlayTestHelper.PlayFromHand(g, "TOY_882");
			Assert.Equal(new[] { Squire, AuraSpell }, g.Player1.HandZone.Select(p => p.Card.Id).OrderBy(i => i).ToArray());
			Assert.Equal(3, g.Player1.DeckZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.DeckZone, Champion));
		}

		// ---------------- temporary Mana has no cap ----------------

		[Fact]
		public void TwoCoinsAtTenCrystals_GiveTwelveMana()
		{
			Game g = NewGame();
			Assert.Equal(10, g.Player1.BaseMana);
			Assert.Equal(10, g.Player1.RemainingMana);
			CardPlayTestHelper.PlayFromHand(g, Coin);
			Assert.Equal(11, g.Player1.RemainingMana);
			CardPlayTestHelper.PlayFromHand(g, Coin);
			Assert.Equal(2, g.Player1.TemporaryMana);
			Assert.Equal(12, g.Player1.RemainingMana);
			Assert.Equal(10, g.Player1.BaseMana);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(0, g.Player1.TemporaryMana);
			Assert.Equal(10, g.Player1.RemainingMana);
		}

		[Fact]
		public void InnervateAndCoinAtTenCrystals_GiveElevenAndTwelveMana()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, Innervate);
			Assert.Equal(11, g.Player1.RemainingMana);
			CardPlayTestHelper.PlayFromHand(g, Coin);
			Assert.Equal(12, g.Player1.RemainingMana);
		}

		// ---------------- BT_035 Chaos Strike (Wild) ----------------

		[Fact]
		public void ChaosStrike_Wild_GivesTheHeroTwoAttackThisTurn_AndDrawsACard()
		{
			Game g = NewGame(CardClass.DEMONHUNTER);
			Assert.Equal(FormatType.FT_WILD, g.FormatType);
			Assert.Contains(Cards.FromId("BT_035"), Cards.AllWild);
			int deck = g.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(g, "BT_035");
			Assert.Equal(2, g.Player1.Hero.AttackDamage);
			Assert.Equal(1, g.Player1.HandZone.Count);
			Assert.Equal(deck - 1, g.Player1.DeckZone.Count);
			CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
			Assert.Equal(28, g.Player2.Hero.Health);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(0, g.Player1.Hero.AttackDamage);
		}

		// ---------------- Disguised and Rewind ----------------

		/// <summary>
		/// No card has both the Disguised and the Rewind marker, so the Detective gets the Rewind tag for this test
		/// only (xunit runs the tests one after another: parallelizeTestCollections is off).
		/// </summary>
		[Fact]
		public void DisguisedDetective_PlayedOnTheEnemySide_RewindPlaysItAgainOnItsOwnBoard()
		{
			Card detective = Cards.FromId(Detective);
			Assert.Equal(0, detective[GameTag.REWIND]);
			detective.Tags[GameTag.REWIND] = 1;
			try
			{
				Game g = NewGame();
				CardPlayTestHelper.Board(g.Player2, Yeti);
				IPlayable source = CardPlayTestHelper.Hand(g, Detective);
				PlayCardTask task = g.CurrentPlayer.Options().OfType<PlayCardTask>()
					.First(o => ReferenceEquals(o.Source, source) && o.Disguised && o.ZonePosition == 1);
				Assert.True(g.Process(task));

				// Played on the enemy side by the player's choice: the opponent owns it and takes the Overload.
				Assert.Equal(new[] { Yeti, Detective }, g.Player2.BoardZone.Select(m => m.Card.Id).ToArray());
				Assert.Empty(g.Player1.BoardZone);
				Assert.Equal(2, g.Player2.OverloadOwed);
				Assert.Equal(0, g.Player1.OverloadOwed);
				Assert.Equal(new[] { RewindMechanics.KeepId, RewindMechanics.RewindId },
					CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).ToArray());

				Assert.Equal(RewindMechanics.RewindId, CardPlayTestHelper.Pick(g, 1).Card.Id);

				// Rewind restores the snapshot and plays the card again, on its own side.
				Assert.Equal(1, g.Player1.BoardZone.Count);
				Minion again = g.Player1.BoardZone[0];
				Assert.Equal(Detective, again.Card.Id);
				Assert.Equal(4, again.AttackDamage);
				Assert.Equal(3, again.Health);
				Assert.Equal(new[] { Yeti }, g.Player2.BoardZone.Select(m => m.Card.Id).ToArray());
				Assert.Equal(2, g.Player1.OverloadOwed);
				Assert.Equal(0, g.Player2.OverloadOwed);
				Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.SetasideZone, "JAIL_452a"));
				Assert.Equal(0, CardPlayTestHelper.Count(g.Player2.SetasideZone, "JAIL_452b"));
				Assert.Null(g.Player1.Choice);
			}
			finally
			{
				detective.Tags.Remove(GameTag.REWIND);
			}
		}
	}
}
