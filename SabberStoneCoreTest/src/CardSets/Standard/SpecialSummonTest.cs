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
	/// family D: special cards and random summons (Blast from the Past, Ruinous Velocidrake,
	/// Paltry Flutterwing, Amber Warden, Flashback, Wishing Well). Public path: Options() -> Game.Process();
	/// explicit decks, empty hands, 10 mana, Wild format (the pool "from the past" is the Wild-only one).
	/// </summary>
	public class SpecialSummonTest
	{
		private const string Yeti = "CS2_182";            // Chillwind Yeti 4/5
		private const string Wisp = "CS2_231";            // 1/1
		private const string Coin = "GAME_005";
		private const string Shred = "TIME_025t";         // Shred of Time: 3 damage to your hero

		private static readonly string[] SpareParts =
			{ "PART_001", "PART_002", "PART_003", "PART_004", "PART_005", "PART_006", "PART_007" };

		private static Game NewGame(CardClass p1 = CardClass.MAGE, int seed = 251952)
		{
			Game g = FixtureGameBuilder.NewGame(p1, CardClass.PRIEST, seed);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 10).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 10).ToArray());
			return g;
		}

		private static int Count(IEnumerable<IPlayable> zone, string id) => zone.Count(p => p.Card.Id == id);

		private static HashSet<string> Standard() => new HashSet<string>(Cards.AllStandard.Select(c => c.Id));

		private static Minion[] Board(Controller c) => Enumerable.Range(0, c.BoardZone.Count).Select(i => c.BoardZone[i]).ToArray();

		// ---------------- WON_115 Blast from the Past ----------------

		[Fact]
		public void BlastFromThePast_GetsTwoSparePartsAndSummonsTwoBoomBots()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(g, "WON_115");
			Assert.Equal(6, g.Player1.RemainingMana);
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p => Assert.Contains(p.Card.Id, SpareParts));
			Minion[] bots = Board(g.Player1);
			Assert.Equal(2, bots.Length);
			Assert.All(bots, b =>
			{
				Assert.Equal("GVG_110t", b.Card.Id);
				Assert.Equal(1, b.AttackDamage);
				Assert.Equal(1, b.Health);
			});
			Assert.Empty(Board(g.Player2));
		}

		[Fact]
		public void BlastFromThePast_ShufflesOneBombIntoTheOpponentsDeckOnly()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(g, "WON_115");
			Assert.Equal(11, g.Player2.DeckZone.Count);
			Assert.Equal(1, Count(g.Player2.DeckZone, "BOT_511t"));
			Assert.Equal(10, g.Player1.DeckZone.Count);
			Assert.Equal(0, Count(g.Player1.DeckZone, "BOT_511t"));
		}

		// ---------------- TIME_029 Ruinous Velocidrake ----------------

		[Fact]
		public void Velocidrake_CastsAShredOfTimeFromTheDeckAndSummonsACopy()
		{
			Game g = NewGame();
			CardPlayTestHelper.Deck(g.Player1, Yeti, Shred, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TIME_029");
			Assert.Equal(0, Count(g.Player1.DeckZone, Shred));
			Assert.Equal(2, g.Player1.DeckZone.Count);
			Assert.Equal(3, g.Player1.Hero.Damage);
			Minion[] drakes = Board(g.Player1);
			Assert.Equal(2, drakes.Length);
			Assert.All(drakes, d =>
			{
				Assert.Equal("TIME_029", d.Card.Id);
				Assert.Equal(5, d.AttackDamage);
				Assert.Equal(5, d.Health);
				Assert.Equal(1, d[GameTag.RUSH]);
			});
			Assert.Equal(0, g.Player1.HandZone.Count);
		}

		[Fact]
		public void Velocidrake_WithoutAShredInTheDeckSummonsNothing()
		{
			Game g = NewGame();
			CardPlayTestHelper.Deck(g.Player1, Yeti, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TIME_029");
			Assert.Single(Board(g.Player1));
			Assert.Equal(0, g.Player1.Hero.Damage);
			Assert.Equal(2, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void Velocidrake_CastsOnlyOneShredOfTwo()
		{
			Game g = NewGame();
			CardPlayTestHelper.Deck(g.Player1, Shred, Yeti, Shred);
			CardPlayTestHelper.PlayFromHand(g, "TIME_029");
			Assert.Equal(1, Count(g.Player1.DeckZone, Shred));
			Assert.Equal(3, g.Player1.Hero.Damage);
			Assert.Equal(2, Board(g.Player1).Length);
		}

		// ---------------- TIME_058 Paltry Flutterwing ----------------

		[Fact]
		public void Flutterwing_Deathrattle_SummonsADormantTwoCostMinionThatWakesOnTheSecondTurnStart()
		{
			Game g = NewGame();
			Minion wing = CardPlayTestHelper.Board(g.Player1, "TIME_058");
			FixtureGameBuilder.Kill(g, wing);
			Assert.Equal(1, g.Player1.BoardZone.Count);
			Minion summoned = g.Player1.BoardZone[0];
			Assert.Equal(2, summoned.Card.Cost);
			Assert.Equal(CardType.MINION, summoned.Card.Type);
			Assert.True(summoned.Untouchable);
			CardPlayTestHelper.PassRound(g);
			Assert.True(summoned.Untouchable);
			CardPlayTestHelper.PassRound(g);
			Assert.False(summoned.Untouchable);
		}

		[Fact]
		public void Flutterwing_Deathrattle_TheSummonedMinionBelongsToTheOwnerOfTheDeadMinion()
		{
			Game g = NewGame();
			Minion wing = CardPlayTestHelper.Board(g.Player2, "TIME_058");
			CardPlayTestHelper.PlayFromHand(g, "EX1_161", wing);
			Assert.Equal(0, g.Player1.BoardZone.Count);
			Assert.Equal(1, g.Player2.BoardZone.Count);
			Assert.True(g.Player2.BoardZone[0].Untouchable);
		}

		// ---------------- TIME_052 Amber Warden ----------------

		[Theory]
		[InlineData(251952)]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		[InlineData(5)]
		public void AmberWarden_Deathrattle_SummonsARandomMinionFromThePast(int seed)
		{
			// Keep six distinct full-pool rolls that summon a single body without appendages.
			Game g = NewGame(CardClass.MAGE, seed + 4);
			HashSet<string> standard = Standard();
			Minion warden = CardPlayTestHelper.Board(g.Player1, "TIME_052");
			FixtureGameBuilder.Kill(g, warden);
			Assert.Equal(1, g.Player1.BoardZone.Count);
			Minion summoned = g.Player1.BoardZone[0];
			Assert.Equal(CardType.MINION, summoned.Card.Type);
			Assert.DoesNotContain(summoned.Card.Id, standard);
			Assert.Contains(summoned.Card, Cards.AllWild);
		}

		// ---------------- TIME_711 Flashback ----------------

		[Theory]
		[InlineData(251952)]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void Flashback_SummonsTwoOneCostMinionsFromThePast(int seed)
		{
			Game g = NewGame(CardClass.ROGUE, seed);
			HashSet<string> standard = Standard();
			CardPlayTestHelper.PlayFromHand(g, "TIME_711");
			Assert.Equal(8, g.Player1.RemainingMana);
			Minion[] minions = Board(g.Player1);
			Assert.Equal(2, minions.Length);
			Assert.All(minions, m =>
			{
				Assert.Equal(1, m.Card.Cost);
				Assert.Equal(CardType.MINION, m.Card.Type);
				Assert.DoesNotContain(m.Card.Id, standard);
				Assert.Equal(m.Card.ATK, m.AttackDamage);
			});
		}

		[Theory]
		[InlineData(251952)]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void Flashback_Combo_EachMinionGetsPlusOneAttack(int seed)
		{
			Game g = NewGame(CardClass.ROGUE, seed);
			CardPlayTestHelper.PlayFromHand(g, Coin);
			CardPlayTestHelper.PlayFromHand(g, "TIME_711");
			Minion[] minions = Board(g.Player1);
			Assert.Equal(2, minions.Length);
			Assert.All(minions, m =>
			{
				Assert.Equal(1, m.Card.Cost);
				Assert.Equal(m.Card.ATK + 1, m.AttackDamage);
			});
		}

		// ---------------- WW_415 Wishing Well ----------------

		[Theory]
		[InlineData(251952)]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		public void WishingWell_AfterYouPlayACoin_GetsALegendaryMinionOfAnotherClassCostingOne(int seed)
		{
			Game g = NewGame(CardClass.ROGUE, seed);
			CardPlayTestHelper.Board(g.Player1, "WW_415");
			CardPlayTestHelper.PlayFromHand(g, Coin);
			Assert.Equal(1, g.Player1.HandZone.Count);
			IPlayable got = g.Player1.HandZone[0];
			Assert.Equal(CardType.MINION, got.Card.Type);
			Assert.Equal(Rarity.LEGENDARY, got.Card.Rarity);
			Assert.NotEqual(CardClass.ROGUE, got.Card.Class);
			Assert.NotEqual(CardClass.NEUTRAL, got.Card.Class);
			Assert.Equal(1, got.Cost);
		}

		[Fact]
		public void WishingWell_OtherCardsAndTheOpponentsCoinDoNotTrigger()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(g.Player1, "WW_415");
			CardPlayTestHelper.PlayFromHand(g, Wisp);
			Assert.Equal(0, g.Player1.HandZone.Count);
			CardPlayTestHelper.EndTurn(g);
			int drawn = g.Player2.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(g, Coin);
			Assert.Equal(0, g.Player1.HandZone.Count);
			Assert.Equal(drawn, g.Player2.HandZone.Count);
		}
		// ---------------- CAP_004 Disguised Operator ----------------

		private static List<PlayCardTask> PlayOptions(Game g, IPlayable source) =>
			g.CurrentPlayer.Options().OfType<PlayCardTask>().Where(o => ReferenceEquals(o.Source, source)).ToList();

		private static void PlayEnemySide(Game g, IPlayable source, int position = 0)
		{
			PlayCardTask task = PlayOptions(g, source).First(o => o.Disguised && o.ZonePosition == position);
			Assert.True(g.Process(task));
		}

		[Fact]
		public void DisguisedOperator_HasAnOptionForEveryPositionOfBothBoards()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(g.Player1, Wisp);
			CardPlayTestHelper.Board(g.Player2, Wisp);
			CardPlayTestHelper.Board(g.Player2, Wisp);
			IPlayable operatorCard = CardPlayTestHelper.Hand(g, "CAP_004");
			List<PlayCardTask> options = PlayOptions(g, operatorCard);
			Assert.Equal(2, options.Count(o => !o.Disguised));
			Assert.Equal(3, options.Count(o => o.Disguised));
			Assert.Equal(new[] { 0, 1 }, options.Where(o => !o.Disguised).Select(o => o.ZonePosition).OrderBy(i => i));
			Assert.Equal(new[] { 0, 1, 2 }, options.Where(o => o.Disguised).Select(o => o.ZonePosition).OrderBy(i => i));
			Assert.Contains("enemy side", options.First(o => o.Disguised).ToString());
			Assert.DoesNotContain("enemy side", options.First(o => !o.Disguised).ToString());
		}

		[Fact]
		public void DisguisedOperator_NoEnemySideOptionWhenTheEnemyBoardIsFull()
		{
			Game g = NewGame(CardClass.ROGUE);
			for (int i = 0; i < 7; i++)
				CardPlayTestHelper.Board(g.Player2, Wisp);
			IPlayable operatorCard = CardPlayTestHelper.Hand(g, "CAP_004");
			List<PlayCardTask> options = PlayOptions(g, operatorCard);
			Assert.Single(options);
			Assert.False(options[0].Disguised);
		}

		[Fact]
		public void DisguisedOperator_WithAFullOwnBoardOnlyTheEnemySideIsLeft()
		{
			Game g = NewGame(CardClass.ROGUE);
			for (int i = 0; i < 7; i++)
				CardPlayTestHelper.Board(g.Player1, Wisp);
			IPlayable operatorCard = CardPlayTestHelper.Hand(g, "CAP_004");
			List<PlayCardTask> options = PlayOptions(g, operatorCard);
			Assert.Single(options);
			Assert.True(options[0].Disguised);
			Assert.True(g.Process(options[0]));
			Assert.Equal(7, g.Player1.BoardZone.Count);
			Assert.Equal(1, g.Player2.BoardZone.Count);
		}

		[Fact]
		public void DisguisedOperator_PlayedOnTheEnemySideBelongsToTheOpponentAndLeavesAMarkerThere()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(g.Player2, Wisp);
			IPlayable operatorCard = CardPlayTestHelper.Hand(g, "CAP_004");
			PlayEnemySide(g, operatorCard, 0);
			var operatorMinion = (Minion)operatorCard;
			Assert.Equal(g.Player2, operatorMinion.Controller);
			Assert.Equal(g.Player2.BoardZone, operatorMinion.Zone);
			Assert.Equal(0, operatorMinion.ZonePosition);
			Assert.Equal(0, g.Player1.BoardZone.Count);
			Assert.Equal(2, g.Player2.BoardZone.Count);
			Assert.Equal(1, Count(g.Player2.SetasideZone, "CAP_004b"));
			Assert.Equal(0, Count(g.Player1.SetasideZone, "CAP_004b"));
			Assert.Equal(0, Count(g.Player1.SetasideZone, "CAP_004a"));
			Assert.Equal(9, g.Player1.RemainingMana);
			Assert.Equal(0, operatorMinion[(GameTag)4693]);
		}

		[Fact]
		public void DisguisedOperator_PlayedOnTheEnemySideCountsAsThePlayersPlay()
		{
			Game g = NewGame(CardClass.ROGUE);
			IPlayable operatorCard = CardPlayTestHelper.Hand(g, "CAP_004");
			PlayEnemySide(g, operatorCard, 0);
			Assert.Equal(1, g.Player1.NumMinionsPlayedThisTurn);
			Assert.Equal(0, g.Player2.NumMinionsPlayedThisTurn);
			Assert.Equal(1, g.Player1.NumCardsPlayedThisTurn);
			Assert.Single(g.Player1.PlayHistory);
			Assert.Empty(g.Player2.PlayHistory);
			Assert.True(g.Player1.IsComboActive);
		}

		[Fact]
		public void DisguisedOperator_PlayedOnTheFriendlySideIsTheOrdinaryPlayWithADetectedMarker()
		{
			Game g = NewGame(CardClass.ROGUE);
			IPlayable operatorCard = CardPlayTestHelper.PlayFromHand(g, "CAP_004");
			var operatorMinion = (Minion)operatorCard;
			Assert.Equal(g.Player1, operatorMinion.Controller);
			Assert.Equal(g.Player1.BoardZone, operatorMinion.Zone);
			Assert.Equal(1, Count(g.Player1.SetasideZone, "CAP_004a"));
			Assert.Equal(0, Count(g.Player1.SetasideZone, "CAP_004b"));
			Assert.Equal(0, Count(g.Player2.SetasideZone, "CAP_004b"));
			Assert.Equal(1, g.Player1.NumMinionsPlayedThisTurn);
		}

		[Fact]
		public void DisguisedOperator_DeathrattleOnTheEnemySideMakesThePlayerDrawTwo()
		{
			Game g = NewGame(CardClass.ROGUE);
			IPlayable operatorCard = CardPlayTestHelper.Hand(g, "CAP_004");
			int hand2 = g.Player2.HandZone.Count, deck2 = g.Player2.DeckZone.Count;
			PlayEnemySide(g, operatorCard, 0);
			CardPlayTestHelper.PlayFromHand(g, "EX1_161", (Minion)operatorCard);
			Assert.Equal(2, g.Player1.HandZone.Count);
			// Naturalize itself makes the opponent (Player2) draw 2; the Deathrattle makes Player1 draw 2
			Assert.Equal(hand2 + 2, g.Player2.HandZone.Count);
			Assert.Equal(8, g.Player1.DeckZone.Count);
			Assert.Equal(deck2 - 2, g.Player2.DeckZone.Count);
		}

		[Fact]
		public void DisguisedOperator_DeathrattleOnTheFriendlySideMakesTheOpponentDrawTwo()
		{
			Game g = NewGame(CardClass.ROGUE);
			int hand2 = g.Player2.HandZone.Count, deck2 = g.Player2.DeckZone.Count;
			Minion operatorMinion = (Minion)CardPlayTestHelper.PlayFromHand(g, "CAP_004");
			CardPlayTestHelper.PlayFromHand(g, "EX1_161", operatorMinion);
			Assert.Equal(0, g.Player1.HandZone.Count);
			// Naturalize draws 2 for Player2 and the Deathrattle of Player1's own minion draws 2 more for Player2
			Assert.Equal(hand2 + 4, g.Player2.HandZone.Count);
			Assert.Equal(10, g.Player1.DeckZone.Count);
			Assert.Equal(deck2 - 4, g.Player2.DeckZone.Count);
		}

		[Fact]
		public void DisguisedOperator_PlayEventsOnTheEnemySideStayWithThePlayer_InShambles()
		{
			// Shattershambler: the player's next Deathrattle minion costs (1) less but dies when played.
			Game g = NewGame(CardClass.ROGUE);
			IPlayable operatorCard = CardPlayTestHelper.Hand(g, "CAP_004");
			CardPlayTestHelper.PlayFromHand(g, "TID_078");
			Assert.Equal(0, operatorCard.Cost);
			int mana = g.Player1.RemainingMana;
			PlayEnemySide(g, operatorCard, 0);
			Assert.Equal(mana, g.Player1.RemainingMana);
			Assert.IsType<GraveyardZone>(operatorCard.Zone);
			Assert.Equal(0, g.Player2.BoardZone.Count);
			Assert.Equal(2, g.Player1.HandZone.Count);
		}

		[Fact]
		public void PlainMinion_HasNoEnemySideOption()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(g.Player1, Wisp);
			CardPlayTestHelper.Board(g.Player2, Wisp);
			IPlayable yeti = CardPlayTestHelper.Hand(g, Yeti);
			List<PlayCardTask> options = PlayOptions(g, yeti);
			Assert.Equal(2, options.Count);
			Assert.All(options, o => Assert.False(o.Disguised));
			Assert.Equal(new[] { 0, 1 }, options.Select(o => o.ZonePosition).OrderBy(i => i));
		}

		// Regression: (Wild): Spellbender redirects a friendly-targeted Web of Deception to the secret owner's new
		// 1/3. The minion that is returned belongs to the player on the other side, so it goes to that hand.
		[Fact]
		public void WebOfDeception_RedirectedBySpellbender_ReturnsTheEnemyMinionToItsOwnerHand()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "tt_010");
			Assert.Single(g.Player1.SecretZone);
			CardPlayTestHelper.EndTurn(g);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, Yeti);
			IPlayable web = CardPlayTestHelper.Hand(g, "EDR_523", g.Player2);
			CardPlayTestHelper.Play(g, web, yeti);

			Assert.Empty(g.Player1.SecretZone);
			Assert.Empty(g.Player1.BoardZone);
			IPlayable returned = Assert.Single(g.Player1.HandZone, p => p.Card.Id == "tt_010a");
			Assert.Equal(g.Player1, returned.Controller);
			Assert.Equal(1, Count(g.Player2.BoardZone, Yeti));
			Minion spider = Assert.Single(g.Player2.BoardZone, m => m.Card.Id == "EDR_523t");
			Assert.Equal(4, spider.AttackDamage);
			Assert.Equal(4, spider.Health);
			Assert.True(spider.HasStealth);
		}
	}
}
