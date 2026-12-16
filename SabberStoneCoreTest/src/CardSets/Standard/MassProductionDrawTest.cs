// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// draw / shuffle / self-damage family and the Casts When Drawn tokens
	/// (Bleed, Shred of Time, Parachute).
	/// </summary>
	public class MassProductionDrawTest
	{
		/// <summary>Plays Arcane Intellect to draw two cards through the public path.</summary>
		private static void DrawTwo(Game game) => CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_023"));

		/// <summary>Deck with one Yeti under <paramref name="topId"/> (cards are drawn from the end of the zone).</summary>
		private static IPlayable DeckWithOnTop(Game game, string topId)
		{
			return CardPlayTestHelper.Deck(game.Player1, "CS2_182", topId)[1];
		}

		// ---------------- MIS_707 Mass Production ----------------

		[Fact]
		public void MassProduction_DrawsTwo_HurtsHero_ShufflesTwoCopies()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 5);
			IPlayable card = CardPlayTestHelper.Hand(game, "MIS_707");
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(27, game.Player1.Hero.Health);
			Assert.Equal(3 + 2, game.Player1.DeckZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "MIS_707"));
		}

		[Fact]
		public void MassProduction_SpellDamageRaisesTheSelfDamage()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 5);
			CardPlayTestHelper.Board(game.Player1, "CS2_142"); // Spell Damage +1
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "MIS_707"));
			Assert.Equal(26, game.Player1.Hero.Health);
		}

		// ---------------- YOP_033 Backfire ----------------

		[Fact]
		public void Backfire_DrawsThree_HurtsHeroThree()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 5);
			IPlayable card = CardPlayTestHelper.Hand(game, "YOP_033");
			Assert.Equal(3, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(27, game.Player1.Hero.Health);
		}

		[Fact]
		public void Backfire_SpellDamageAppliesToOwnHero()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 5);
			CardPlayTestHelper.Board(game.Player1, "CS2_142");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "YOP_033"));
			Assert.Equal(26, game.Player1.Hero.Health);
		}

		// ---------------- DEEP_030 Elementium Geode ----------------

		[Fact]
		public void ElementiumGeode_Battlecry_DrawsAndHurtsHero_NotSpellDamage()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 3);
			CardPlayTestHelper.Board(game.Player1, "CS2_142");
			var geode = (Minion)CardPlayTestHelper.PlayFromHand(game, "DEEP_030");
			Assert.Equal(2, geode.AttackDamage);
			Assert.Equal(1, geode.Health);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(28, game.Player1.Hero.Health);
		}

		[Fact]
		public void ElementiumGeode_Deathrattle_DrawsAndHurtsHeroAgain()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 3);
			var geode = (Minion)CardPlayTestHelper.PlayFromHand(game, "DEEP_030");
			FixtureGameBuilder.Kill(game, geode);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(26, game.Player1.Hero.Health);
		}

		// ---------------- SW_311 Garrote / Bleed ----------------

		[Fact]
		public void Garrote_DamagesEnemyHero_ShufflesThreeBleeds()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			IPlayable card = CardPlayTestHelper.Hand(game, "SW_311");
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.DeckZone, "SW_311t"));
		}

		[Fact]
		public void Bleed_WhenDrawn_DamagesEnemyHero_AndLeavesTheHand()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			IPlayable bleed = DeckWithOnTop(game, "SW_311t");
			DrawTwo(game);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.DoesNotContain(bleed, game.Player1.HandZone);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- TIME_026 / TIME_027 / TIME_025t Shred of Time ----------------

		[Fact]
		public void EntropicContinuity_BuffsOwnMinions_ShufflesTwoShreds()
		{
			Game game = DiscardFixture.NewGame();
			Minion mine = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "TIME_026");
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(5, mine.AttackDamage);
			Assert.Equal(6, mine.Health);
			Assert.Equal(4, theirs.AttackDamage);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "TIME_025t"));
		}

		[Fact]
		public void ShredOfTime_WhenDrawn_Deals3ToOwnHero()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable shred = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "TIME_025t")[2];
			DrawTwo(game);
			Assert.Equal(27, game.Player1.Hero.Health);
			Assert.DoesNotContain(shred, game.Player1.HandZone);
		}

		[Fact]
		public void TachyonBarrage_SixDamageSplitAmongEnemies_ShufflesTwoShreds()
		{
			Game game = DiscardFixture.NewGame();
			Minion golem = CardPlayTestHelper.Board(game.Player2, "CS2_186"); // 7 Health absorbs every hit
			IPlayable card = CardPlayTestHelper.Hand(game, "TIME_027");
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(6, game.Player2.Hero.Damage + golem.Damage);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "TIME_025t"));
		}

		[Fact]
		public void TachyonBarrage_IgnoresSpellDamage_OnlyEnemiesTakeIt()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "CS2_142");
			Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_186");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TIME_027"));
			Assert.Equal(6, game.Player2.Hero.Damage);
			Assert.Equal(0, friend.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		// ---------------- VAC_940 Party Fiend ----------------

		[Fact]
		public void PartyFiend_SummonsTwoFelbeasts_HurtsHeroThree()
		{
			Game game = DiscardFixture.NewGame();
			var fiend = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_940");
			Assert.Equal(1, fiend.AttackDamage);
			Assert.Equal(1, fiend.Health);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "VAC_940t"));
			Assert.Equal(27, game.Player1.Hero.Health);
		}

		[Fact]
		public void PartyFiend_NearlyFullBoard_SummonsWhatFits()
		{
			Game game = DiscardFixture.NewGame();
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "VAC_940");
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "VAC_940t"));
		}

		// ---------------- VAC_933 Patches the Pilot / Parachute ----------------

		[Fact]
		public void PatchesThePilot_ShufflesSixParachutes()
		{
			Game game = DiscardFixture.NewGame();
			var patches = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_933");
			Assert.Equal(1, patches.AttackDamage);
			Assert.Equal(1, patches.Health);
			Assert.Equal(6, CardPlayTestHelper.Count(game.Player1.DeckZone, "VAC_933t"));
		}

		[Fact]
		public void Parachute_WhenDrawn_SummonsAChargePirate()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "VAC_933t");
			DrawTwo(game);
			Assert.Single(game.Player1.BoardZone);
			Minion pirate = game.Player1.BoardZone[0];
			Assert.Equal("VAC_926t", pirate.Card.Id);
			Assert.True(pirate.IsRace(Race.PIRATE));
			Assert.True(pirate.HasCharge);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		// ---------------- EDR_482 Rotten Apple ----------------

		[Fact]
		public void RottenApple_Restores12_ThenHurtsHeroAtTheEndOfThisAndTheNextOwnTurn()
		{
			Game game = DiscardFixture.NewGame();
			game.Player1.Hero.Damage = 20; // 10 Health
			IPlayable card = CardPlayTestHelper.Hand(game, "EDR_482");
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(22, game.Player1.Hero.Health);
			CardPlayTestHelper.EndTurn(game); // end of this turn: 3
			Assert.Equal(19, game.Player1.Hero.Health);
			CardPlayTestHelper.EndTurn(game); // opponent's turn: nothing
			Assert.Equal(19, game.Player1.Hero.Health);
			CardPlayTestHelper.EndTurn(game); // end of the next own turn: 3
			Assert.Equal(16, game.Player1.Hero.Health);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game); // the third own turn: the effect is over
			Assert.Equal(16, game.Player1.Hero.Health);
		}

		[Fact]
		public void RottenApple_CannotHealPastMaximum()
		{
			Game game = DiscardFixture.NewGame();
			game.Player1.Hero.Damage = 5;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "EDR_482"));
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		// ---------------- TTN_922 Gear Shift ----------------

		[Fact]
		public void GearShift_ShufflesTheTwoLeftMostHandCards_ThenDrawsThree()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			DiscardFixture.FillDeck(game.Player1, 10);
			IPlayable a = CardPlayTestHelper.Hand(game, "CS2_189");
			IPlayable b = CardPlayTestHelper.Hand(game, "CS2_168");
			IPlayable c = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable d = CardPlayTestHelper.Hand(game, "CS2_186");
			IPlayable card = CardPlayTestHelper.Hand(game, "TTN_922");
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.Play(game, card);
			// the two right-hand cards never leave; the left-most two are in deck or were drawn back
			Assert.Same(game.Player1.HandZone, c.Zone);
			Assert.Same(game.Player1.HandZone, d.Zone);
			Assert.Equal(2 + 3, game.Player1.HandZone.Count);
			Assert.Equal(10 + 2 - 3, game.Player1.DeckZone.Count);
			Assert.All(new[] { a, b }, p => Assert.True(
				p.Zone is SabberStoneCore.Model.Zones.DeckZone || p.Zone is SabberStoneCore.Model.Zones.HandZone));
		}

		[Fact]
		public void GearShift_OneCardInHand_ShufflesIt()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			DiscardFixture.FillDeck(game.Player1, 10);
			CardPlayTestHelper.Hand(game, "CS2_189");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TTN_922"));
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(10 + 1 - 3, game.Player1.DeckZone.Count);
		}
	}
}
