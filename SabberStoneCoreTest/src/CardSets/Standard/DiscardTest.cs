// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// fixture helpers on top of <see cref="FixtureGameBuilder"/> (explicit decks, empty hands, 10 mana, Wild).
	/// </summary>
	internal static class DiscardFixture
	{
		internal static Game NewGame(CardClass p1 = CardClass.WARLOCK, CardClass p2 = CardClass.MAGE) =>
			FixtureGameBuilder.NewGame(p1, p2);

		/// <summary>Soulfire from hand at the enemy hero: discards a random other card in hand.</summary>
		internal static void Soulfire(Game game)
		{
			IPlayable soulfire = CardPlayTestHelper.Hand(game, "EX1_308");
			CardPlayTestHelper.Play(game, soulfire, game.CurrentOpponent.Hero);
		}

		internal static bool Discarded(IPlayable card) => card.Zone is SabberStoneCore.Model.Zones.GraveyardZone;

		/// <summary>Fills the deck with vanilla Chillwind Yetis.</summary>
		internal static void FillDeck(Controller c, int count) =>
			CardPlayTestHelper.Deck(c, Enumerable.Repeat("CS2_182", count).ToArray());
	}

	/// <summary>
	/// Discard family seen in the Warlock games.
	/// </summary>
	public class DiscardTest
	{
		// ---------------- BT_300 Hand of Gul'dan ----------------

		[Fact]
		public void HandOfGuldan_Played_DrawsThree()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 5);
			IPlayable card = CardPlayTestHelper.Hand(game, "BT_300");
			Assert.Equal(6, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.Equal(4, game.Player1.RemainingMana);
		}

		[Fact]
		public void HandOfGuldan_Discarded_DrawsThree()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 5);
			IPlayable card = CardPlayTestHelper.Hand(game, "BT_300");
			DiscardFixture.Soulfire(game);
			Assert.True(DiscardFixture.Discarded(card));
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- CATA_499 Disposable Acolytes ----------------

		[Fact]
		public void DisposableAcolytes_Played_SummonsTwoOneCostMinions()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable card = CardPlayTestHelper.Hand(game, "CATA_499");
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(1, m.Card.Cost));
			Assert.Equal(8, game.Player1.RemainingMana);
		}

		[Fact]
		public void DisposableAcolytes_Discarded_SummonsTwoOneCostMinions()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable card = CardPlayTestHelper.Hand(game, "CATA_499");
			DiscardFixture.Soulfire(game);
			Assert.True(DiscardFixture.Discarded(card));
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(1, m.Card.Cost));
		}

		// ---------------- WW_441 Furnace Fuel ----------------

		[Fact]
		public void FurnaceFuel_Played_DrawsTwo()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 4);
			IPlayable card = CardPlayTestHelper.Hand(game, "WW_441");
			Assert.Equal(3, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void FurnaceFuel_Discarded_DrawsTwo()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 4);
			IPlayable card = CardPlayTestHelper.Hand(game, "WW_441");
			DiscardFixture.Soulfire(game);
			Assert.True(DiscardFixture.Discarded(card));
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		// ---------------- DMF_119 Wicked Whispers ----------------

		[Fact]
		public void WickedWhispers_DiscardsLowestCostCard_BuffsMinions()
		{
			Game game = DiscardFixture.NewGame();
			Minion boar = FixtureGameBuilder.PlayMinion(game, "CS2_182");
			IPlayable archer = CardPlayTestHelper.Hand(game, "CS2_189"); // 1 mana
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");   // 4 mana
			IPlayable whispers = CardPlayTestHelper.Hand(game, "DMF_119");
			Assert.Equal(1, whispers.Cost);
			CardPlayTestHelper.Play(game, whispers);
			Assert.True(DiscardFixture.Discarded(archer));
			Assert.Same(game.Player1.HandZone, yeti.Zone);
			Assert.Equal(5, boar.AttackDamage);
			Assert.Equal(6, boar.Health);
		}

		[Fact]
		public void WickedWhispers_TiedLowestCost_DiscardsExactlyOne()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable a = CardPlayTestHelper.Hand(game, "CS2_189");
			IPlayable b = CardPlayTestHelper.Hand(game, "CS2_189");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "DMF_119"));
			Assert.Equal(1, new[] { a, b }.Count(DiscardFixture.Discarded));
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void WickedWhispers_EmptyHand_StillBuffsAndOpponentUntouched()
		{
			Game game = DiscardFixture.NewGame();
			Minion mine = FixtureGameBuilder.PlayMinion(game, "CS2_182");
			Minion theirs = (Minion)CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "DMF_119"));
			Assert.Equal(5, mine.AttackDamage);
			Assert.Equal(4, theirs.AttackDamage);
		}

		[Fact]
		public void WickedWhispers_DiscardGoesThroughTheDiscardAction()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "DMF_119"));
			Assert.Equal(yeti.Id, game.Player1.LastCardDiscarded);
			Assert.Contains(yeti.Id, game.Player1.DiscardedEntities);
		}

		// ---------------- CATA_490 Ocular Occultist ----------------

		[Fact]
		public void OcularOccultist_Battlecry_ChoosesACardInHandToDiscard()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable archer = CardPlayTestHelper.Hand(game, "CS2_189");
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable occultist = CardPlayTestHelper.Hand(game, "CATA_490");
			CardPlayTestHelper.Play(game, occultist);
			var minion = (Minion)occultist;
			Assert.Equal(3, minion.AttackDamage);
			Assert.Equal(6, minion.Health);
			Assert.True(minion.HasTaunt);
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(new[] { archer.Id, yeti.Id }.OrderBy(i => i), game.Player1.Choice.Choices.OrderBy(i => i));
			CardPlayTestHelper.Pick(game, game.Player1.Choice.Choices.ToList().IndexOf(yeti.Id));
			Assert.True(DiscardFixture.Discarded(yeti));
			Assert.Same(game.Player1.HandZone, archer.Zone);
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void OcularOccultist_EmptyHand_NoChoice()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CATA_490"));
			Assert.Null(game.Player1.Choice);
			Assert.Single(game.Player1.BoardZone);
		}

		// ---------------- RLK_532 Walking Dead ----------------

		[Fact]
		public void WalkingDead_Discarded_SummonsItself()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable dead = CardPlayTestHelper.Hand(game, "RLK_532");
			DiscardFixture.Soulfire(game);
			Assert.Single(game.Player1.BoardZone);
			Assert.Equal("RLK_532", game.Player1.BoardZone[0].Card.Id);
			// the server creates a new entity (COPIED_FROM_ENTITY_ID), the discarded card stays in the graveyard
			Assert.NotSame(game.Player1.BoardZone[0], dead);
			Assert.True(DiscardFixture.Discarded(dead));
			Assert.True(game.Player1.BoardZone[0].HasTaunt);
		}

		[Fact]
		public void WalkingDead_PlayedNormally_StaysAMinion()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable dead = CardPlayTestHelper.Hand(game, "RLK_532");
			CardPlayTestHelper.Play(game, dead);
			Assert.Single(game.Player1.BoardZone);
			Assert.Equal(2, ((Minion)dead).AttackDamage);
			Assert.Equal(5, ((Minion)dead).Health);
		}

		[Fact]
		public void WalkingDead_DiscardedWithFullBoard_IsLost()
		{
			Game game = DiscardFixture.NewGame();
			for (int i = 0; i < 7; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable dead = CardPlayTestHelper.Hand(game, "RLK_532");
			DiscardFixture.Soulfire(game);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.DoesNotContain(dead, game.Player1.BoardZone);
		}

		// ---------------- TLC_603 Platysaur ----------------

		[Fact]
		public void Platysaur_BattlecryDrawsACard_DeathrattleDiscardsIt()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "TLC_603");
			CardPlayTestHelper.Play(game, card);
			var platysaur = (Minion)card;
			Assert.Equal(1, platysaur.AttackDamage);
			Assert.Equal(2, platysaur.Health);
			IPlayable drawn = game.Player1.HandZone.Single();
			Assert.Equal("CS2_182", drawn.Card.Id);

			FixtureGameBuilder.Kill(game, platysaur);
			Assert.True(DiscardFixture.Discarded(drawn));
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void Platysaur_DrawnCardAlreadyPlayed_DeathrattleDoesNothing()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			var platysaur = (Minion)CardPlayTestHelper.PlayFromHand(game, "TLC_603");
			IPlayable drawn = game.Player1.HandZone.Single();
			IPlayable other = CardPlayTestHelper.Hand(game, "CS2_189");
			CardPlayTestHelper.Play(game, drawn);
			FixtureGameBuilder.Kill(game, platysaur);
			Assert.Same(game.Player1.HandZone, other.Zone);
			Assert.False(DiscardFixture.Discarded(drawn));
		}

		[Fact]
		public void Platysaur_EmptyDeck_DrawsNothing_DeathrattleDiscardsNothing()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable bystander = CardPlayTestHelper.Hand(game, "CS2_189");
			var platysaur = (Minion)CardPlayTestHelper.PlayFromHand(game, "TLC_603");
			FixtureGameBuilder.Kill(game, platysaur);
			Assert.Same(game.Player1.HandZone, bystander.Zone);
		}

		// ---------------- END_016 Chronoclaws ----------------

		[Fact]
		public void Chronoclaws_AfterHeroAttacks_DiscardsHighestCostCard()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable weapon = CardPlayTestHelper.Hand(game, "END_016");
			Assert.Equal(4, weapon.Cost);
			CardPlayTestHelper.Play(game, weapon);
			var claws = (Weapon)weapon;
			Assert.Equal(4, claws.AttackDamage);
			Assert.Equal(3, claws.Durability);
			IPlayable cheap = CardPlayTestHelper.Hand(game, "CS2_189");
			IPlayable dear = CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.True(DiscardFixture.Discarded(dear));
			Assert.Same(game.Player1.HandZone, cheap.Zone);
		}

		[Fact]
		public void Chronoclaws_EmptyHand_AttackStillWorks()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "END_016"));
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(26, game.Player2.Hero.Health);
		}
	}
}
