// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using System.Reflection;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.SimpleTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Deterministic regressions for Assemble effects.
	/// </summary>
	public sealed class FuzzFixesTest
	{
		private static readonly Func<Card, bool> OnlyDrown = c => c.Id == "TID_920";

		[Fact]
		public void Drown_CastRandomlyWithNoEnemyMinion_DoesNothing()
		{
			Game g = FixtureGameBuilder.NewGame();
			int deck = g.Player1.DeckZone.Count;
			new CastRandomSpellTask(OnlyDrown).Process(g, g.Player1, g.Player1.Hero, null);
			Assert.Equal(deck, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void BehemothsLure_NeverForcesADormantMinionToAttack()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion thori = CardPlayTestHelper.Board(g.Player2, "RLK_604");
			CardPlayTestHelper.PlayFromHand(g, "EX1_161", thori);
			Assert.True(thori.Untouchable);
			CardPlayTestHelper.Board(g.Player1, "TSC_216");
			CardPlayTestHelper.Board(g.Player1, "TSC_216t");
			CardPlayTestHelper.EndTurn(g);
			Assert.True(thori.Untouchable);
			Assert.Equal(0, thori.Damage);
			Assert.Equal(thori.Card.Health, thori.Health);
		}

		[Fact]
		public void SelfAttackTrigger_WithForcedAttackBottom_IsRejected()
		{
			// CS3_025 "Whenever this attacks" + BE_999 "attack a random enemy" re-enters its own
			// ATTACK trigger through Generic.AttackBlock and overflows the stack (seed 1083665).
			Assert.Throws<TargetInvocationException>(() =>
				CompositionEffectsTest.Compose("CS3_025", "CS3_025", "BE_999"));
			// Both halves still compose with themselves.
			Assert.NotNull(CompositionEffectsTest.Compose("CS3_025", "CS3_025", "CS3_025"));
			Assert.NotNull(CompositionEffectsTest.Compose("BE_999", "BE_999", "BE_999"));
		}

		[Fact]
		public void ComposedDeathrattleDiscover_OnTheOpponentsTurn_LeavesNoOpenChoice()
		{
			Game g = FixtureGameBuilder.NewGame();
			CompositionEffectsTest.Play(g, "END_026", "TIME_052", "JAIL_123");
			Minion ogre = CardPlayTestHelper.Board(g.Player2, "CS2_200");
			int hand = g.Player1.HandZone.Count;
			CardPlayTestHelper.EndTurn(g);
			ogre.IsExhausted = false;
			Minion composed = g.Player1.BoardZone.Single();
			CardPlayTestHelper.Attack(g, ogre, composed);
			Assert.DoesNotContain(composed, g.Player1.BoardZone);
			Assert.Null(g.Player1.Choice);
			Assert.Null(g.Player2.Choice);
			Assert.Equal(hand + 1, g.Player1.HandZone.Count);
		}
	}
}
