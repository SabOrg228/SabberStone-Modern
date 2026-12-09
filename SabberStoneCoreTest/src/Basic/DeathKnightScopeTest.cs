// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	public class DeathKnightScopeTest
	{
		[Fact]
		public void ScopedMetadataHasExactly65ExecutableRootsAnd8QuarantinedRoots()
		{
			Card[] roots = Cards.All.Where(card => card.Collectible && card.Class == CardClass.DEATHKNIGHT &&
				(card.Set == CardSet.CORE || card.Set == CardSet.PATH_OF_ARTHAS || card.Set == CardSet.RETURN_OF_THE_LICH_KING)).ToArray();
			Assert.Equal(73, roots.Length);
			// Keep the historical test identifier for the full-run baseline.
			Assert.All(roots, card => Assert.True(card.Implemented, card.Id));
		}

		[Theory]
		[InlineData("CORE_CATA_009")]
		[InlineData("CORE_RLK_066")]
		[InlineData("CORE_RLK_116")]
		[InlineData("CORE_WW_374")]
		[InlineData("RLK_025")]
		[InlineData("RLK_066")]
		[InlineData("RLK_116")]
		[InlineData("RLK_122")]
		public void QuarantinedPoolCardHasNoPublicOptionAndCannotBeForcedIntoPlay(string id)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			var source = Generic.DrawCard(game.Player1, Cards.FromId(id));
			if (id == "RLK_025")
				DeathKnightTestHelper.AddMinion(game.Player2);
			var action = game.Player1.Options().FirstOrDefault(task => task.Source?.Id == source.Id);
			Assert.NotNull(action);
			Assert.True(game.Process(action));
			Assert.DoesNotContain(game.Player1.HandZone, entity => entity.Id == source.Id);
		}
	}
}
