// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using Xunit;

namespace SabberStoneCoreTest.Tasks
{
	/// <summary>
	/// RandomMinionTask with Amount &gt; 1 draws distinct cards from a copy of the pool. The loop
	/// guarded on the cached pool instead of the shrinking copy, so a pool smaller than Amount
	/// indexed an empty list. No current card reaches it through the public path (KAR_096 and
	/// GIL_ cost-1 draws use large pools), so the primitive is checked directly on a real game
	/// with the smallest Standard cost pool.
	/// </summary>
	public class RandomMinionTaskTest
	{
		[Fact]
		public void PoolSmallerThanAmountYieldsTheWholePool()
		{
			var smallest = Cards.CostMinionCards(FormatType.FT_STANDARD).OrderBy(kv => kv.Value.Count).First();
			int cost = smallest.Key;
			int poolSize = smallest.Value.Count;
			Assert.True(poolSize < 5, $"precondition: cost {cost} pool has {poolSize} minions");

			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.PRIEST,
				FillDecks = true,
				Logging = false
			});
			game.StartGame();

			var stack = new TaskStack();
			var task = new RandomMinionTask(GameTag.COST, cost, poolSize + 1);
			TaskState state = task.Process(game, game.Player1, game.Player1.Hero, null, stack);

			Assert.Equal(TaskState.COMPLETE, state);
			Assert.Equal(poolSize, stack.Playables.Count);
			Assert.Equal(smallest.Value.OrderBy(c => c.Id), stack.Playables.Select(p => p.Card).OrderBy(c => c.Id));
		}
	}
}
