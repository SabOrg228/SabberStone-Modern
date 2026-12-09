// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Rewind. The server keeps a snapshot from before the Rewind card is played; after the card
	/// resolves the player picks Keep Timeline (TIME_000ta) or Rewind Timeline (TIME_000tb). Rewind goes back to
	/// the snapshot, the random state rolls anew and the card is played again without a second choice; entity ids
	/// continue from the snapshot (recorded play).
	/// </summary>
	public class RewindTest
	{
		private static readonly string[] Timelines = { RewindMechanics.KeepId, RewindMechanics.RewindId };

		private static Game NewGame(CardClass p1 = CardClass.MAGE) => FixtureGameBuilder.NewGame(p1, CardClass.PRIEST);

		private static void AssertTimelineChoice(Game game) =>
			Assert.Equal(Timelines, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).ToArray());

		private static void Keep(Game game) => Assert.Equal(RewindMechanics.KeepId, CardPlayTestHelper.Pick(game, 0).Card.Id);

		private static void Rewind(Game game) => Assert.Equal(RewindMechanics.RewindId, CardPlayTestHelper.Pick(game, 1).Card.Id);

		// ---------------- the mechanism, on TIME_000 Semi-Stable Portal ----------------

		[Fact]
		public void SemiStablePortal_ResolvesThenOffersKeepOrRewind()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 251953);
			IPlayable portal = CardPlayTestHelper.Hand(game, "TIME_000");
			CardPlayTestHelper.Play(game, portal);
			IPlayable minion = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, minion.Card.Type);
			Assert.Equal(System.Math.Max(0, minion.Card.Cost - 3), minion.Cost);
			AssertTimelineChoice(game);
			Assert.Equal(2, game.Player1.UsedMana);
		}

		[Fact]
		public void Keep_LeavesTheTimeline()
		{
			Game game = NewGame();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TIME_000"));
			IPlayable minion = Assert.Single(game.Player1.HandZone);
			Keep(game);
			Assert.Null(game.Player1.Choice);
			Assert.Same(minion, Assert.Single(game.Player1.HandZone));
			Assert.Equal(2, game.Player1.UsedMana);
		}

		[Fact]
		public void Rewind_GoesBackToTheSnapshot_AndPlaysTheCardAgainWithNewRandom()
		{
			// registrations shift the minion pool: on 251952 the second timeline rolls DEEP_027, whose Choose One
			// option entity takes the id of the discarded Keep choice.
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 251953);
			IPlayable portal = CardPlayTestHelper.Hand(game, "TIME_000");
			CardPlayTestHelper.Play(game, portal);
			IPlayable first = Assert.Single(game.Player1.HandZone);
			int keepId = game.Player1.Choice.Choices[0];
			Rewind(game);

			Assert.Null(game.Player1.Choice);
			IPlayable second = Assert.Single(game.Player1.HandZone);
			Assert.NotSame(first, second);
			// Ids continue from the snapshot: the new minion takes the id the first one had.
			Assert.Equal(first.Id, second.Id);
			Assert.NotEqual(first.Card.Id, second.Card.Id);
			Assert.False(game.IdEntityDic.ContainsKey(keepId));
			Assert.Equal(2, game.Player1.UsedMana);
			IPlayable replayed = game.IdEntityDic[portal.Id];
			Assert.True(replayed.Zone is GraveyardZone);
			Assert.Equal(1, replayed[GameTag.USED_REWIND]);
		}

		[Fact]
		public void Rewind_DoesNotStackTheFirstOutcome()
		{
			// TIME_441 Aeon Rend: 4 damage to two random enemies. With only the enemy hero it is hit once per timeline.
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TIME_441"));
			Assert.Equal(26, game.Player2.Hero.Health);
			Rewind(game);
			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(4, game.Player1.UsedMana);
		}

		[Fact]
		public void Clone_WithAPendingChoice_RewindsOnItsOwn()
		{
			Game game = NewGame();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TIME_000"));
			Game clone = game.Clone(resetRandomSeed: false);
			string kept = game.Player1.HandZone[0].Card.Id;

			Rewind(clone);
			Assert.Null(clone.Player1.Choice);
			AssertTimelineChoice(game);
			Assert.Equal(kept, game.Player1.HandZone[0].Card.Id);

			Rewind(game);
			Assert.Equal(clone.Player1.HandZone[0].Card.Id, game.Player1.HandZone[0].Card.Id);
		}

		// ---------------- TIME_038 Mister Clocksworth: three Rewinds ----------------

		[Fact]
		public void Clocksworth_EachRewindPlaysTheVersionWithOneRewindLess()
		{
			// shifted the pool: with seed 251952 a random Khadgar (CORE_DAL_575) doubled the next Legendary summon.
			// BE_337 shifted it again: with 251953 a random Morchie (END_036) kept both Rewind outcomes.
			// shifted it again: with 251954 a random Khadgar (DAL_575) doubled JAIL_882; after Sinestra and Cho'gall
			// joined the pool, 251957 rolled CATA_550 (Colossal +5), which filled the board before the second Legendary.
			// 2026-11-12: 251958 rolled Wickerfang (CATA_139), whose Colossal legs fill the board; 251960 fits.
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 251961);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TIME_038"));
			Assert.Equal(3, game.Player1.BoardZone.Count);
			AssertTimelineChoice(game);
			foreach (string next in new[] { "TIME_038t1", "TIME_038t2", "TIME_038t3" })
			{
				Rewind(game);
				Assert.Equal(next, game.Player1.BoardZone[0].Card.Id);
				// Two random Legendaries; a Colossal one brings its appendages (shifted the pool: TSC_950).
				Assert.Equal(2, game.Player1.BoardZone.Skip(1).Count(m => m.Card.Collectible && m.Card.Rarity == Rarity.LEGENDARY));
				Assert.Equal(8, game.Player1.UsedMana);
				if (next != "TIME_038t3")
					AssertTimelineChoice(game);
			}
			Assert.Null(game.Player1.Choice);
		}

		// ---------------- TIME_EVENT_999 Sands of Time ----------------

		[Fact]
		public void SandsOfTime_AfterRewind_DiscoversFromYourClassOnly()
		{
			Game game = NewGame();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TIME_EVENT_999"));
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.Equal(CardType.SPELL, c.Type));
			CardPlayTestHelper.Pick(game);
			AssertTimelineChoice(game);
			Rewind(game);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.Equal(CardClass.MAGE, c.Class));
			CardPlayTestHelper.Pick(game);
			Assert.Null(game.Player1.Choice);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal("TIME_EVENT_999t", game.Player1.GraveyardZone.Last().Card.Id);
		}

		// ---------------- END_036 Morchie ----------------

		[Fact]
		public void Morchie_RewindKeepsBothOutcomes_WithoutAChoice()
		{
			// Assumption (no replay shows Morchie's aura): the effect resolves a second time on top of the first.
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player1, "END_036");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TIME_441"));
			Assert.Null(game.Player1.Choice);
			Assert.Equal(22, game.Player2.Hero.Health);
		}

		[Fact]
		public void Morchie_Battlecry_DiscoversRewindCards()
		{
			Game game = NewGame();
			FixtureGameBuilder.PlayMinion(game, "END_036");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.NotEqual(0, c[GameTag.REWIND]));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Same(picked, Assert.Single(game.Player1.HandZone));
		}
	}
}
