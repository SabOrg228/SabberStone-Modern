// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using static SabberStoneCoreTest.CardSets.Standard.CardPlayTestHelper;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class CardRulesTest
	{
		[Theory]
		[InlineData("CAP_400", "CAP_400t2t", 2)]
		[InlineData("CAP_404", "CAP_400t2t", 2)]
		[InlineData("CORE_SW_439", "SW_439t", 4)]
		[InlineData("SW_439", "SW_439t", 4)]
		[InlineData("SW_097", "SW_097t", 2)]
		[InlineData("DMF_514", "DMF_514t", 3)]
		[InlineData("JAIL_386", "JAIL_386t", 5)]
		[InlineData("JAIL_442", "JAIL_443t", 4)]
		[InlineData("JAIL_443", "JAIL_443t", 8)]
		[InlineData("JAIL_879", "JAIL_879t", 2)]
		[InlineData("JAIL_881", "JAIL_881t", 2)]
		[InlineData("ONY_034", "ONY_034t", 3)]
		[InlineData("SW_311", "SW_311t", 3)]
		[InlineData("ULD_286", "ULD_286t", 3)]
		public void DrawChain(string root, string token, int count)
		{
			var game = NewGame();
			var c = game.Player2;
			Clear(c.HandZone);
			var deck = Deck(c, new[] { "CS2_172", "CS2_182" }.Concat(Enumerable.Repeat(token, count)).ToArray());
			if (root == "ULD_286")
				foreach (var card in deck.Skip(2))
					card[GameTag.TAG_SCRIPT_DATA_NUM_1] = Cards.FromId("CS2_172").AssetId;
			EndTurn(game);
			Assert.Same(deck[1], Assert.Single(c.HandZone));
			Assert.Same(deck[0], Assert.Single(c.DeckZone));
			switch (token)
			{
				case "CAP_400t2t": Assert.Equal(count, Count(game.Player1.BoardZone, token)); break;
				case "JAIL_386t": Assert.Equal(2 * count, c.Hero.Armor); break;
				case "JAIL_443t": Assert.Equal(2 * count, c.Hero.Damage); break;
				case "JAIL_881t": Assert.Equal(4 * count, game.Player1.Hero.Damage); break;
				case "SW_311t": Assert.Equal(2 * count, game.Player1.Hero.Damage); break;
				case "ONY_034t": Assert.Equal(1 + 2 + 3, c.Hero.Damage); break;
				default: Assert.Equal(count, c.BoardZone.Count); break;
			}
		}

		[Theory]
		[InlineData("CATA_EVENT_401", 3)]
		[InlineData("JAIL_395", 4)]
		[InlineData("JAIL_457", 4)]
		[InlineData("JAIL_890", 10)]
		[InlineData("JAIL_912", 7)]
		public void NativePrepare(string id, int cost)
		{
			var game = NewGame();
			var c = game.Player1;
			var card = Hand(game, id);
			Assert.Equal(cost, card.Cost);
			var task = Assert.Single(c.Options(), o => o.Source == card && o.PlayerTaskType == PlayerTaskType.PREPARE);
			Assert.True(game.Process(task));
			Assert.Equal(cost - 1, c.UsedMana);
			Assert.Equal(0, card.Cost);
			Assert.DoesNotContain(c.Options(), o => o.Source == card);
		}

		[Theory]
		[InlineData("OG_310")]
		[InlineData("WON_310")]
		[InlineData("DAL_049")]
		public void FriendlyOnly(string id)
		{
			var g = NewGame();
			Play(g, Hand(g, id));
			string summon = id == "DAL_049" ? "CS2_168" : "CS2_231";
			var own = Hand(g, summon);
			Play(g, own);
			bool angler = id == "DAL_049";
			Assert.Equal(!angler, g.Player1.BoardZone.Single(m => m.Card.Id == summon).HasDivineShield);
			Assert.Equal(angler ? 1 : 0, g.Player1.HandZone.Count);
			EndTurn(g);
			g.Player2.BaseMana = 10;
			Play(g, Hand(g, summon, g.Player2));
			Assert.False(g.Player2.BoardZone.Last().HasDivineShield);
			Assert.Equal(angler ? 1 : 0, g.Player1.HandZone.Count);
		}

		[Theory]
		[InlineData("EX1_062")]
		[InlineData("VAN_EX1_062")]
		public void OtherMurlocs(string id)
		{
			var g = NewGame();
			Board(g.Player2, "CS2_168");
			Board(g.Player2, "CS2_168");
			Play(g, Hand(g, id));
			var murk = g.Player1.BoardZone[0];
			Assert.Equal(4, murk.AttackDamage);
			Play(g, Hand(g, "CS2_168"));
			Assert.Equal(5, murk.AttackDamage);
		}

		[Theory]
		[InlineData("GIL_624", true, 3)]
		[InlineData("GIL_624", false, 6)]
		public void OnlyMinion(string id, bool enemy, int stats)
		{
			var g = NewGame();
			if (enemy) Board(g.Player2, "CS2_231");
			Play(g, Hand(g, id));
			var m = Assert.Single(g.Player1.BoardZone);
			Assert.Equal(stats, m.AttackDamage);
			Assert.Equal(stats, m.Health);
		}

		[Theory]
		[InlineData("DAL_554", true, 6)]
		[InlineData("DAL_554", false, 0)]
		public void EmptyDeck(string id, bool empty, int tokens)
		{
			var g = NewGame();
			if (empty)
			{
				ClearDeck(g.Player1);
				Hand(g, "CS2_231");
			}
			else Deck(g.Player1, "CS2_231");
			Play(g, Hand(g, id));
			Assert.Equal(tokens, Count(g.Player1.BoardZone, "DAL_554t"));
		}

		[Fact]
		public void MuckHunter()
		{
			var g = NewGame();
			Play(g, Hand(g, "GIL_682"));
			Assert.Equal(2, Count(g.Player2.BoardZone, "GIL_682t"));
			Assert.Single(g.Player1.BoardZone);
		}

		[Fact]
		public void DragonEggWhelp()
		{
			var g = NewGame();
			Play(g, Hand(g, "BRM_022"));
			Play(g, Hand(g, "CS2_008"), g.Player1.BoardZone[0]);
			var whelp = g.Player1.BoardZone[1];
			Assert.Equal("BRM_022t", whelp.Card.Id);
			Assert.Equal(2, whelp.AttackDamage);
			Assert.Equal(1, whelp.Health);
		}

		[Fact]
		public void Demonheart()
		{
			var g = NewGame();
			var target = Board(g.Player2, "CS2_200");
			Play(g, Hand(g, "GVG_019"), target);
			Assert.Equal(5, target.Damage);
		}

		[Fact]
		public void Jeeves()
		{
			var g = NewGame();
			Clear(g.Player2.HandZone);
			Deck(g.Player2, "CS2_172", "CS2_172", "CS2_172");
			Deck(g.Player1, "CS2_172", "CS2_172", "CS2_172", "CS2_172");
			Play(g, Hand(g, "GVG_094"));
			Assert.Empty(g.Player1.HandZone);
			EndTurn(g);
			Assert.Equal(3, g.Player1.HandZone.Count);
			Assert.Single(g.Player2.HandZone);
			EndTurn(g);
			Assert.Equal(3, g.Player2.HandZone.Count);
			Assert.Equal(4, g.Player1.HandZone.Count);
		}
	}
}
