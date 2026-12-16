// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// 24 reprints share the final Power of their source. A twin game plays the
	/// source and the reprint from identical states and compares everything except the played
	/// card's own stats (the snapshot may carry newer stats than the engine's source card).
	/// </summary>
	public sealed class ReprintTest
	{
		public static IEnumerable<object[]> Reprints => new[]
		{
			new object[] { "CORE_AT_123", "AT_123" },
			new object[] { "CORE_BAR_812", "BAR_812" },
			new object[] { "CORE_DRG_024", "DRG_024" },
			new object[] { "CORE_DRG_256", "DRG_256" },
			new object[] { "CORE_DRG_403", "DRG_403" },
			new object[] { "CORE_EX1_383", "EX1_383" },
			new object[] { "CORE_LOE_039", "LOE_039" },
			new object[] { "CORE_TRL_345", "TRL_345" },
			new object[] { "CORE_ULD_133", "ULD_133" },
			new object[] { "CORE_ULD_165", "ULD_165" },
			new object[] { "CORE_ULD_178", "ULD_178" },
			new object[] { "CORE_ULD_280", "ULD_280" },
			new object[] { "CORE_WON_096", "LOE_023" },
			new object[] { "DMF_067", "CORE_DMF_067" },
			new object[] { "ETC_523", "CORE_ETC_523" },
			new object[] { "REV_308", "CORE_REV_308" },
			new object[] { "VAN_EX1_112", "EX1_112" },
			new object[] { "VAN_NEW1_016", "NEW1_016" },
			new object[] { "VAN_PRO_001", "PRO_001" },
			new object[] { "WON_096", "LOE_023" },
			new object[] { "WON_162", "GVG_046" },
			new object[] { "WON_318", "AT_034" },
			new object[] { "WON_325", "GVG_050" },
			new object[] { "WON_334", "AT_079" },
		};

		[Theory]
		[MemberData(nameof(Reprints))]
		public void Reprint_Is_Collectible_And_Shares_Final_Source_Power(string reprintId, string sourceId)
		{
			Card reprint = Cards.FromId(reprintId);
			Card source = Cards.FromId(sourceId);
			Assert.True(reprint.Collectible);
			Assert.True(reprint.Implemented);
			Assert.Equal(source.Name, reprint.Name);
			Assert.Equal(source.Type, reprint.Type);
			Assert.Equal(source.Class, reprint.Class);
			Assert.NotNull(source.Power);
			Assert.Same(source.Power, reprint.Power);
			if (reprintId.StartsWith("VAN_", System.StringComparison.Ordinal))
				Assert.DoesNotContain(reprint, Cards.AllWild);
			else
				Assert.Contains(reprint, Cards.AllWild);
		}

		[Theory]
		[MemberData(nameof(Reprints))]
		public void Reprint_Plays_Like_Its_Source_In_A_Twin_Game(string reprintId, string sourceId)
		{
			// the twin games roll random cards (Sky Raider's Pirate); seed 252101 does not roll the reprint itself.
			int seed = sourceId == "DRG_024" ? TwinSeedDrg024 : 251952;
			string expected = PlayFirstOption(sourceId, sourceId, seed);
			string actual = PlayFirstOption(reprintId, sourceId, seed);
			Assert.Equal(expected, actual);
		}

		internal const int TwinSeedDrg024 = 252101;

		private static string PlayFirstOption(string id, string sourceId, int seed = 251952)
		{
			Card card = Cards.FromId(id);
			CardClass cls = card.Class == CardClass.NEUTRAL ? CardClass.MAGE : card.Class;
			Game game = CardPlayTestHelper.NewGame(cls, seed: seed);
			CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.Board(game.Player2, "CS2_120");
			CardPlayTestHelper.Board(game.Player2, "CS2_231");
			IPlayable played = CardPlayTestHelper.Hand(game, id);

			PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == played);
			Assert.True(task != null, $"no PLAY_CARD option for {id}");
			Assert.True(game.Process(task));
			for (int i = 0; i < 3 && game.Player1.Choice != null; i++)
				CardPlayTestHelper.Pick(game);

			return Normalize(game, played, id, sourceId);
		}

		private static string Normalize(Game game, IPlayable played, string id, string sourceId)
		{
			string Id(IPlayable p) => p.Card.Id == id ? sourceId : p.Card.Id;
			string Char(Minion c) => c == played
				? $"[played {c.Zone?.Type}]"
				: $"{Id(c)}:{c.AttackDamage}/{c.Health}{(c.HasTaunt ? "T" : "")}{(c.HasDivineShield ? "D" : "")}";

			var parts = new List<string> { $"playedZone={played.Zone?.Type}" };
			foreach (Controller c in new[] { game.Player1, game.Player2 })
			{
				parts.Add($"hero={c.Hero.Health}+{c.Hero.Armor} atk={c.Hero.AttackDamage}");
				parts.Add($"weapon={(c.Hero.Weapon == null ? "-" : c.Hero.Weapon == played ? "[played]" : Id(c.Hero.Weapon))}");
				parts.Add($"power={c.Hero.HeroPower.Card.Id}");
				parts.Add("board=" + string.Join(",", c.BoardZone.Select(m => Char(m))));
				parts.Add("hand=" + string.Join(",", c.HandZone.Select(Id)));
				parts.Add("secrets=" + string.Join(",", c.SecretZone.Select(Id)));
				parts.Add($"deck={c.DeckZone.Count}");
			}
			return string.Join(" | ", parts);
		}
	}
}
