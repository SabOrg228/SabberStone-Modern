// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Candidates from rnilva/SabberStone branch `working` (2024-08..2025-01, SabberStoneCore8): engine fixes whose
	/// pre-fix code matches ours. Each test checks the rule through the public game API.
	/// </summary>
	public class RnilvaForkFindingTest
	{
		private static Minion PlayMinion(Game game, string id) => (Minion)CardPlayTestHelper.PlayFromHand(game, id);

		// rnilva 0c33fdc7: GetGameTagTask on the missing second neighbour stopped the whole battlecry.
		[Fact]
		public void VoidTerror_EX1_304_EatsSingleNeighbour()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
			Minion yeti = PlayMinion(game, "CS2_182");
			Minion terror = PlayMinion(game, "EX1_304");

			Assert.True(yeti.IsDead);
			Assert.Equal(terror.Card.ATK + yeti.Card.ATK, terror.AttackDamage);
			Assert.Equal(terror.Card.Health + yeti.Card.Health, terror.Health);
		}

		// rnilva 866887c2: after a control change the stolen minion may sit at the same ZonePosition on the other
		// board, so AdjacentAura kept buffing it.
		[Fact]
		public void DireWolfAlpha_EX1_162_MindControlledNeighbourLosesBuff()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER, CardClass.PRIEST);
			Minion croc = PlayMinion(game, "CS2_120");
			PlayMinion(game, "EX1_162");
			Assert.Equal(croc.Card.ATK + 1, croc.AttackDamage);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "CS1_113", croc);

			Assert.Contains(croc, game.Player2.BoardZone);
			Assert.Equal(croc.Card.ATK, croc.AttackDamage);
		}

		[Fact]
		public void DireWolfAlpha_EX1_162_ShadowMadnessNeighbourLosesBuffAndRegainsIt()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER, CardClass.PRIEST);
			Minion croc = PlayMinion(game, "CS2_120");
			PlayMinion(game, "EX1_162");
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "EX1_334", croc);

			Assert.Contains(croc, game.Player2.BoardZone);
			Assert.Equal(croc.Card.ATK, croc.AttackDamage);

			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(croc, game.Player1.BoardZone);
			Assert.Equal(croc.Card.ATK + 1, croc.AttackDamage);
		}

		// rnilva d9ad4081 (TriggerOrderOfPlay): Alarm-o-Bot swaps into hand first, so Nightmare has nothing to
		// destroy; the minion returned to hand loses the enchantment.
		[Fact]
		public void AlarmOBot_EX1_006_SwappedToHandSurvivesNightmare()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID, CardClass.PRIEST);
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion bot = PlayMinion(game, "EX1_006");
			CardPlayTestHelper.PlayFromHand(game, "DREAM_05", bot);
			CardPlayTestHelper.Hand(game, "CS2_231"); // Wisp

			CardPlayTestHelper.PassRound(game);

			string Ids(System.Collections.Generic.IEnumerable<IPlayable> zone) => string.Join(",", zone.Select(p => p.Card.Id));
			Assert.True(game.Player1.BoardZone.Count == 1 && game.Player1.HandZone.Count == 1,
				$"board [{Ids(game.Player1.BoardZone)}] hand [{Ids(game.Player1.HandZone)}] graveyard [{Ids(game.Player1.GraveyardZone)}] op board [{Ids(game.Player2.BoardZone)}]");
			Minion onBoard = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("CS2_231", onBoard.Card.Id);
			IPlayable inHand = Assert.Single(game.Player1.HandZone);
			Assert.Equal("EX1_006", inHand.Card.Id);
			Assert.Equal(inHand.Card.ATK, ((Minion)inHand).AttackDamage);
			Assert.Equal(inHand.Card.Health, ((Minion)inHand).Health);
		}

		// rnilva 9c0cb94c / ccb1ff85 / bf714c6f: board and adjacent auras on a minion leaving the board.
		[Fact]
		public void RaidLeader_CS2_122_BouncedMinionHasBaseAttackInHand()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			PlayMinion(game, "CS2_122");
			Minion yeti = PlayMinion(game, "CS2_182");
			Assert.Equal(yeti.Card.ATK + 1, yeti.AttackDamage);

			CardPlayTestHelper.PlayFromHand(game, "EX1_049", yeti); // Youthful Brewmaster

			var inHand = (Minion)game.Player1.HandZone.Single(p => p.Card.Id == "CS2_182");
			Assert.Equal(inHand.Card.ATK, inHand.AttackDamage);
		}

		[Fact]
		public void DireWolfAlpha_EX1_162_BouncedNeighbourHasBaseAttackInHand()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			Minion croc = PlayMinion(game, "CS2_120");
			PlayMinion(game, "EX1_162");
			Assert.Equal(croc.Card.ATK + 1, croc.AttackDamage);

			CardPlayTestHelper.PlayFromHand(game, "EX1_049", croc);

			var inHand = (Minion)game.Player1.HandZone.Single(p => p.Card.Id == "CS2_120");
			Assert.Equal(inHand.Card.ATK, inHand.AttackDamage);
		}

		[Fact]
		public void DireWolfAlpha_EX1_162_RecycledNeighbourHasBaseAttackInDeck()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER, CardClass.DRUID);
			Minion croc = PlayMinion(game, "CS2_120");
			PlayMinion(game, "EX1_162");
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "GVG_031", croc); // Recycle

			var inDeck = (Minion)game.Player1.DeckZone.Single(p => p.Card.Id == "CS2_120");
			Assert.Equal(inDeck.Card.ATK, inDeck.AttackDamage);
		}

		// rnilva c9f65e5b: the adaptive cost effect stayed on Mountain Giant after it was played.
		[Fact]
		public void MountainGiant_EX1_105_BouncedCostFollowsHandSize()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			IPlayable giant = CardPlayTestHelper.Hand(game, "EX1_105");
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(game, "CS2_231");
			Assert.Equal(giant.Card.Cost - 9, giant.Cost);
			CardPlayTestHelper.Play(game, giant);

			CardPlayTestHelper.PlayFromHand(game, "EX1_049", (Minion)giant);

			IPlayable inHand = game.Player1.HandZone.Single(p => p.Card.Id == "EX1_105");
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Equal(inHand.Card.Cost - 9, inHand.Cost);
		}

		// rnilva 4b29d4a9 reproduced a wrong cost after the second of two Summoning Portals died.
		[Fact]
		public void SummoningPortal_EX1_315_TwoPortalsThenOneDies()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, CardClass.ROGUE);
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable golem = CardPlayTestHelper.Hand(game, "CS2_186");
			CardPlayTestHelper.PlayFromHand(game, "EX1_315");
			var portal2 = (Minion)CardPlayTestHelper.PlayFromHand(game, "EX1_315");

			Assert.Equal(1, yeti.Cost);
			Assert.Equal(golem.Card.Cost - 4, golem.Cost);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "CS2_076", portal2); // Assassinate

			Assert.True(portal2.IsDead);
			Assert.Equal(yeti.Card.Cost - 2, yeti.Cost);
			Assert.Equal(golem.Card.Cost - 2, golem.Cost);
		}
	}
}
