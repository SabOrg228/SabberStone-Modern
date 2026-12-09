// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// EDR_818 Nythendra and EDR_818t Nythendric Beetle.
	/// Public path: Options() -> Game.Process() for play, spell and turn transitions.
	/// </summary>
	public class NythendraTest
	{
		private const string Nythendra = "EDR_818";
		private const string Beetle = "EDR_818t";

		private static Game NewGame() => BoardAndWeaponFixture.NewGame(CardClass.PALADIN, CardClass.PRIEST);

		[Fact]
		public void Nythendra_StatsAndBeetleToken_MetadataMatchSnapshot()
		{
			Game game = NewGame();
			Card root = Cards.FromId(Nythendra);
			Card token = Cards.FromId(Beetle);

			Assert.Equal(7, root.Cost);
			Assert.Equal(7, root.ATK);
			Assert.Equal(7, root.Health);
			Assert.True(root.IsRace(Race.UNDEAD));
			Assert.True(root.IsRace(Race.DRAGON));
			Assert.Equal(1, root[GameTag.TAUNT]);
			Assert.Equal(1, token.Cost);
			Assert.Equal(1, token.ATK);
			Assert.Equal(1, token.Health);
			Assert.True(token.IsRace(Race.UNDEAD));
			Assert.True(token.IsRace(Race.BEAST));
		}

		[Fact]
		public void Deathrattle_SummonsOneBeetlePerAttack_UpToBoardCapacity()
		{
			Game game = NewGame();
			Minion nythendra = FixtureGameBuilder.PlayMinion(game, Nythendra);
			CardPlayTestHelper.PlayFromHand(game, "EX1_360", nythendra); // Humility: set Attack to 1.
			Assert.Equal(1, nythendra.AttackDamage);

			FixtureGameBuilder.Kill(game, nythendra);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, Beetle));
			Minion beetle = game.Player1.BoardZone.Single();
			Assert.Equal(Beetle, beetle.Card.Id);
			Assert.Equal(1, beetle.AttackDamage);
			Assert.Equal(1, beetle.Health);
			Assert.True(beetle.IsExhausted);
			Assert.Same(game.Player1, beetle.Controller);
		}

		[Fact]
		public void Deathrattle_WithLeftNeighboursDyingTogether_SummonsAtTheBoardEnd()
		{
			// Regression: the old board position was out of range once the neighbours had left the board.
			Game game = NewGame();
			Minion nythendra = FixtureGameBuilder.PlayMinion(game, Nythendra);
			FixtureGameBuilder.PlayMinion(game, "CS2_231");   // Wisps go to the leftmost slot, Nythendra moves right
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "EX1_360", nythendra); // Humility: set Attack to 1.
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "EX1_312");   // Twisting Nether: destroy all minions

			Minion beetle = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(Beetle, beetle.Card.Id);
		}

		[Fact]
		public void Deathrattle_UsesAvailableBoardSlots_WhenAttackIsSeven()
		{
			Game game = NewGame();
			Minion nythendra = FixtureGameBuilder.PlayMinion(game, Nythendra);
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);

			FixtureGameBuilder.Kill(game, nythendra);

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, Beetle));
			Assert.All(game.Player1.BoardZone.Where(m => m.Card.Id == Beetle), m =>
			{
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
				Assert.True(m.IsExhausted);
			});
		}

		[Fact]
		public void Beetles_ReformOnlyAtTheirOwnersTurnStart_IntoOneNythendra()
		{
			Game game = NewGame();
			Minion nythendra = FixtureGameBuilder.PlayMinion(game, Nythendra);
			FixtureGameBuilder.Kill(game, nythendra);
			Assert.Equal(7, CardPlayTestHelper.Count(game.Player1.BoardZone, Beetle));

			CardPlayTestHelper.EndTurn(game); // opponent's turn starts; no reform yet.
			Assert.Equal(7, CardPlayTestHelper.Count(game.Player1.BoardZone, Beetle));

			CardPlayTestHelper.EndTurn(game); // owner's turn starts; all remaining Beetles combine.

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, Nythendra));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, Beetle));
			Minion reformed = game.Player1.BoardZone.Single();
			Assert.Equal(7, reformed.AttackDamage);
			Assert.Equal(7, reformed.Health);
			Assert.Equal(7, reformed.Cost);
			Assert.True(reformed.HasTaunt);
		}

		[Fact]
		public void Reform_ThreeRemainingBeetles_SumsToThreeByThree()
		{
			Game game = NewGame();
			Minion nythendra = FixtureGameBuilder.PlayMinion(game, Nythendra);
			nythendra.AttackDamage = 3;
			FixtureGameBuilder.Kill(game, nythendra);

			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.BoardZone, Beetle));
			CardPlayTestHelper.PassRound(game);

			Minion reformed = game.Player1.BoardZone.Single();
			Assert.Equal(Nythendra, reformed.Card.Id);
			Assert.Equal(3, reformed.AttackDamage);
			Assert.Equal(3, reformed.Health);
			Assert.Equal(3, reformed.Cost);
		}

		[Fact]
		public void Reform_SumsBuffedAndDamagedBeetleStats()
		{
			Game game = NewGame();
			Minion nythendra = FixtureGameBuilder.PlayMinion(game, Nythendra);
			nythendra.AttackDamage = 3;
			FixtureGameBuilder.Kill(game, nythendra);
			Minion[] beetles = game.Player1.BoardZone.Where(m => m.Card.Id == Beetle).ToArray();

			beetles[0].AttackDamage = 3;
			beetles[0].Health = 3;
			beetles[1].AttackDamage = 2;
			beetles[1].Health = 4;
			beetles[1].Damage = 1; // current health is 3, not the printed 4.

			CardPlayTestHelper.PassRound(game);

			Minion reformed = game.Player1.BoardZone.Single();
			Assert.Equal(6, reformed.AttackDamage);
			Assert.Equal(7, reformed.Health); // 3 + (4 - 1) + 1.
		}

		[Fact]
		public void SilencedBeetle_DoesNotReformWithoutAnotherBeetleTrigger()
		{
			Game game = NewGame();
			Minion beetle = CardPlayTestHelper.Board(game.Player1, Beetle);

			CardPlayTestHelper.PlayFromHand(game, "CS2_203", beetle); // Ironbeak Owl: silence a minion.
			Assert.True(beetle.IsSilenced);
			CardPlayTestHelper.PassRound(game);

			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, Nythendra));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, Beetle));
			Assert.Same(beetle, game.Player1.BoardZone.Single(m => m.Card.Id == Beetle));
		}

		[Fact]
		public void Reform_ConsumesBeetlesWithoutDeaths()
		{
			Game game = NewGame();
			Minion nythendra = FixtureGameBuilder.PlayMinion(game, Nythendra);
			nythendra.AttackDamage = 3;
			FixtureGameBuilder.Kill(game, nythendra);

			CardPlayTestHelper.PassRound(game);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, Nythendra));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.GraveyardZone, Beetle));
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.SetasideZone, Beetle));
		}

		[Fact]
		public void Reform_RemovesGrantedDeathrattlesWithoutSummoningTheirTokens()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID, CardClass.PRIEST);
			Minion nythendra = CardPlayTestHelper.Board(game.Player1, Nythendra);
			nythendra.AttackDamage = 3;
			FixtureGameBuilder.Kill(game, nythendra);
			int deathsBeforeReform = game.Player1.NumFriendlyMinionsThatDiedThisGame;
			CardPlayTestHelper.PlayFromHand(game, "EX1_158"); // Soul of the Forest.

			CardPlayTestHelper.PassRound(game);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, Nythendra));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, "EX1_158t"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.GraveyardZone, Beetle));
			Assert.Equal(deathsBeforeReform, game.Player1.NumFriendlyMinionsThatDiedThisGame);
		}

		[Fact]
		public void ReformedNythendra_RepeatsItsDeathrattle()
		{
			Game game = NewGame();
			Minion nythendra = FixtureGameBuilder.PlayMinion(game, Nythendra);
			nythendra.AttackDamage = 3;
			FixtureGameBuilder.Kill(game, nythendra);
			CardPlayTestHelper.PassRound(game);

			Minion reformed = game.Player1.BoardZone.Single();
			FixtureGameBuilder.Kill(game, reformed);

			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.BoardZone, Beetle));
		}

		[Fact]
		public void Clone_ReformStateIsIsolated()
		{
			Game game = NewGame();
			Minion nythendra = FixtureGameBuilder.PlayMinion(game, Nythendra);
			nythendra.AttackDamage = 3;
			FixtureGameBuilder.Kill(game, nythendra);
			Game clone = game.Clone(resetRandomSeed: false);

			CardPlayTestHelper.PassRound(clone);

			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.BoardZone, Beetle));
			Assert.Equal(1, CardPlayTestHelper.Count(clone.Player1.BoardZone, Nythendra));
			Minion cloneNythendra = clone.Player1.BoardZone.Single();
			Assert.Equal(3, cloneNythendra.AttackDamage);
			Assert.Equal(3, cloneNythendra.Health);
		}

		[Fact]
		public void Reform_UsesCurrentControllerTurnStart()
		{
			Game game = NewGame();
			Minion nythendra = FixtureGameBuilder.PlayMinion(game, Nythendra);
			nythendra.AttackDamage = 3;
			FixtureGameBuilder.Kill(game, nythendra);
			Minion transferred = game.Player1.BoardZone.First(m => m.Card.Id == Beetle);

			CardPlayTestHelper.EndTurn(game); // Player 2's turn: cast the public Mind Control action.
			CardPlayTestHelper.PlayFromHand(game, "CS1_113", transferred); // Mind Control.
			Assert.Same(game.Player2, transferred.Controller);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.BoardZone, Beetle));

			CardPlayTestHelper.EndTurn(game); // Player 1 combines its two remaining Beetles.
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, Nythendra));
			Assert.Equal(2, game.Player1.BoardZone.Single(m => m.Card.Id == Nythendra).AttackDamage);

			CardPlayTestHelper.EndTurn(game); // Player 2 combines its transferred Beetle.
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.BoardZone, Nythendra));
			Assert.Equal(1, game.Player2.BoardZone.Single(m => m.Card.Id == Nythendra).AttackDamage);
		}
	}
}
