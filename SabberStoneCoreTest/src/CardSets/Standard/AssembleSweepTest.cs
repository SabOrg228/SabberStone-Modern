// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using System.Text;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Each root samples choices for every hero class across several seeds.
	/// Each choice is played or summoned, then taken through two turn transitions.
	/// </summary>
	public sealed class AssembleSweepTest
	{
		private static readonly string[] Roots =
			{ "BE_044", "BE_045", "BE_087", "BE_114", "BE_229", "BE_257", "BE_262", "BE_553", "BE_571", "BE_702", "BE_740", "BE_851" };

		private static readonly CardClass[] Classes =
		{
			CardClass.DEATHKNIGHT, CardClass.DEMONHUNTER, CardClass.DRUID, CardClass.HUNTER, CardClass.MAGE, CardClass.PALADIN,
			CardClass.PRIEST, CardClass.ROGUE, CardClass.SHAMAN, CardClass.WARLOCK, CardClass.WARRIOR
		};

		public static IEnumerable<object[]> Cases() =>
			from root in Roots from heroClass in Classes select new object[] { root, heroClass };

		[Theory]
		[MemberData(nameof(Cases))]
		public void Root_OffersPlayableChoices_ForEveryClassAndSeed(string root, CardClass heroClass)
		{
			var errors = new StringBuilder();
			foreach (int seed in new[] { 251952, 251953, 251954 })
			{
				for (int pick = 0; pick < 4; pick++)
				{
					try { Run(root, heroClass, seed, pick); }
					catch (System.Exception e)
					{
						errors.AppendLine($"seed {seed} pick {pick}: {e.GetType().Name}: {e.Message.Split('\n')[0]}");
						if (!(e is System.InvalidOperationException) || pick == 0) break;
					}
				}
			}
			Assert.True(errors.Length == 0, errors.ToString());
		}

		private static void Run(string root, CardClass heroClass, int seed, int pick)
		{
			Game g = FixtureGameBuilder.NewGame(heroClass, CardClass.PRIEST, seed);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat("CS2_182", 8).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat("CS2_182", 8).ToArray());
			CardPlayTestHelper.Board(g.Player2, "CS2_182");
			if (root == "BE_702") CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(g, root);
			Assert.NotNull(g.Player1.Choice);
			int count = g.Player1.Choice.Choices.Count;
			Assert.InRange(count, 1, 4);
			if (pick >= count)
				return;
			Assert.True(g.Process(g.Player1.Options().OfType<ChooseTask>().ElementAt(pick)));
			ResolveChoices(g);

			Minion assembled = Assert.Single(g.Player1.HandZone.OfType<Minion>().Concat(g.Player1.BoardZone),
				minion => minion[(GameTag)4957] == 1);
			if (assembled.Zone == g.Player1.HandZone)
			{
				g.Player1.UsedMana = 0;
				PlayerTask play = g.Player1.Options().FirstOrDefault(o =>
					o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, assembled));
				Assert.True(play != null, $"No play option for {assembled.Card.Id}: cost {assembled.Cost}, " +
					$"mana {g.Player1.RemainingMana}, board {g.Player1.BoardZone.Count}, " +
					$"enemy board {g.Player2.BoardZone.Count}, requirements {string.Join(", ", assembled.Card.PlayRequirements)}");
				Assert.True(g.Process(play));
				ResolveChoices(g);
			}

			for (int turn = 0; turn < 2; turn++)
			{
				PlayerTask endTurn = g.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
				Assert.True(g.Process(endTurn));
				ResolveChoices(g);
			}
		}

		private static void ResolveChoices(Game g)
		{
			for (int guard = 0; guard < 6 && g.CurrentPlayer.Choice != null; guard++)
				Assert.True(g.Process(g.CurrentPlayer.Options().OfType<ChooseTask>().First()));
			Assert.Null(g.CurrentPlayer.Choice);
		}
	}
}
