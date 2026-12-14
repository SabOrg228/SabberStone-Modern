// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using Xunit;
using static SabberStoneCoreTest.CardSets.Standard.CardPlayTestHelper;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class WildEffectsTest
	{
		[Theory]
		[InlineData("EX1_607", 1)]
		[InlineData("VAN_EX1_607", 1)]
		[InlineData("LOOT_060", 8)]
		[InlineData("DAL_371", 4)]
		[InlineData("DRG_106", 2)]
		[InlineData("DRG_205", 2)]
		[InlineData("DRG_219", 4)]
		[InlineData("DRG_006", 3)]
		[InlineData("YOG_508", 3)]
		[InlineData("TSC_651", 4)]
		[InlineData("DAL_716", 4)]
		[InlineData("TRL_313", 4)]
		[InlineData("DRG_500", 5)]
		[InlineData("WW_403", 3)]
		[InlineData("WW_325", 4)]
		[InlineData("NEW1_007", 5)]
		[InlineData("VAN_NEW1_007", 5)]
		[InlineData("BOT_246", 1)]
		[InlineData("DRG_307", 2)]
		[InlineData("DRG_249", 1)]
		[InlineData("JAM_013", 1)]
		[InlineData("TOY_602", 5)]
		[InlineData("EX1_137", 2)]
		[InlineData("VAN_EX1_137", 2)]
		public void SpellDamage(string id, int damage)
		{
			foreach (int bonus in new[] { 0, 1 })
			{
				var g = NewGame();
				var c = g.Player1;
				if (bonus == 1) Board(c, "CS2_142");
				var enemy = Board(g.Player2, "EX1_572");
				var spell = Hand(g, id);
				ICharacter victim = enemy;
				switch (id)
				{
					case "BOT_246":
					case "DRG_307":
					case "DRG_249":
						Play(g, spell);
						break;
					case "EX1_137":
					case "VAN_EX1_137":
						victim = g.Player2.Hero;
						Play(g, spell);
						break;
					case "JAM_013":
						var ally = Board(c, "CS2_182");
						Play(g, spell, ally);
						Assert.Equal(0, ally.Damage);
						break;
					case "TOY_602":
						victim = (Minion)Hand(g, "EX1_572");
						Play(g, spell);
						Assert.Contains((Minion)victim, c.BoardZone);
						break;
					default:
						Play(g, spell, enemy);
						break;
				}
				Assert.Equal(damage + bonus, victim.Damage);
			}
		}

		[Theory]
		[InlineData("DRG_006", 4)]
		[InlineData("DRG_205", 5)]
		[InlineData("DRG_219", 5)]
		[InlineData("DRG_307", 3)]
		[InlineData("DRG_500", 6)]
		public void HoldingDragon(string id, int damage)
		{
			var g = NewGame();
			var c = g.Player1;
			c.Hero.Damage = 10;
			var kobold = Board(c, "CS2_142");
			var enemy = Board(g.Player2, "CS2_200");
			var neighbor = Board(g.Player2, "CS2_200");
			Hand(g, "EX1_572");
			Play(g, Hand(g, id), id == "DRG_307" ? null : enemy);
			Assert.Equal(damage, enemy.Damage);
			Assert.Equal(id == "DRG_219" || id == "DRG_307" ? damage : 0, neighbor.Damage);
			Assert.Equal(id == "DRG_006" ? 4 : 0, g.Player2.Hero.Damage);
			Assert.Equal(id == "DRG_205" ? 5 : 10, c.Hero.Damage);
			Assert.Equal(id == "DRG_500" ? 5 : 0, c.Hero.Armor);
			Assert.Equal(0, kobold.Damage);
		}

		[Theory]
		[InlineData("BOT_067")]
		[InlineData("TOY_881")]
		[InlineData("RLK_605")]
		[InlineData("WW_325")]
		public void EitherBoard(string id)
		{
			var g = NewGame();
			var own = Board(g.Player1, "CS2_182");
			var enemy = Board(g.Player2, id == "TOY_881" ? "EX1_008" : "CS2_182");
			var card = Hand(g, id);
			Assert.Null(PlayOption(g, card, g.Player2.Hero));
			if (id == "TOY_881") Assert.Null(PlayOption(g, card, own));
			Play(g, card, id == "WW_325" ? own : enemy);
			switch (id)
			{
				case "BOT_067": Assert.True(enemy.IsRush); break;
				case "TOY_881": Assert.Equal((3, 4), (enemy.AttackDamage, enemy.Health)); break;
				case "RLK_605": Assert.Equal((5, 6), (enemy.AttackDamage, enemy.Health)); break;
				case "WW_325": Assert.Equal(4, own.Damage); break;
			}
		}

		[Fact]
		public void Hallucination()
		{
			var g = NewGame();
			var yeti = Board(g.Player1, "CS2_182");
			var ray = Board(g.Player1, "SC_783");
			var spell = Hand(g, "SC_757");
			Assert.Null(PlayOption(g, spell, yeti));
			Play(g, spell, ray);
			Assert.Equal(2, Count(g.Player1.BoardZone, "SC_783"));
		}

		[Theory]
		[InlineData("BOT_291")]
		[InlineData("BOT_550")]
		[InlineData("GIL_584")]
		public void CostFilter(string id)
		{
			foreach (bool eligible in new[] { false, true })
			{
				var g = NewGame();
				var c = g.Player1;
				if (id == "BOT_550")
					Hand(g, eligible ? "NEW1_007" : "CS2_200");
				else if (id == "GIL_584")
					Deck(c, eligible ? new[] { "CS2_172", "CS2_200" } : new[] { "CS2_029" });
				else
					Deck(c, eligible ? new[] { "NEW1_007" } : new[] { "CS2_200", "CS2_008" });
				Play(g, Hand(g, id));
				if (id == "BOT_550")
				{
					var m = Assert.Single(c.BoardZone);
					Assert.Equal(eligible ? (4, 4) : (3, 3), (m.AttackDamage, m.Health));
				}
				else if (eligible) Assert.Equal(id == "GIL_584" ? "CS2_172" : "NEW1_007", Assert.Single(c.HandZone).Card.Id);
				else Assert.Empty(c.HandZone);
			}
		}

		[Theory]
		[InlineData("GVG_015")]
		[InlineData("WON_095")]
		public void ShadowDraw(string id)
		{
			foreach (bool lethal in new[] { false, true })
			{
				var g = NewGame();
				Deck(g.Player1, "EX1_622", "CS2_029");
				Play(g, Hand(g, id), Board(g.Player2, lethal ? "CS2_231" : "CS2_182"));
				Assert.Equal(lethal ? 1 : 0, Count(g.Player1.HandZone, "EX1_622"));
				Assert.Equal(1, Count(g.Player1.DeckZone, "CS2_029"));
			}
		}

		[Theory]
		[InlineData("FP1_025")]
		[InlineData("WON_335")]
		public void Reincarnate(string id)
		{
			var g = NewGame();
			var yeti = Board(g.Player2, "CS2_182");
			Play(g, Hand(g, "CS2_008"), yeti);
			Play(g, Hand(g, id), yeti);
			var revived = Assert.Single(g.Player2.BoardZone);
			Assert.NotSame(yeti, revived);
			Assert.Equal(("CS2_182", 5), (revived.Card.Id, revived.Health));
			Assert.Empty(g.Player1.BoardZone);
		}

		[Theory]
		[InlineData("LOE_050", 1)]
		[InlineData("LOE_089", 3)]
		public void OnDeath(string id, int count)
		{
			var g = NewGame();
			Play(g, Hand(g, id));
			var m = Assert.Single(g.Player1.BoardZone);
			Play(g, Hand(g, "CS2_029"), m);
			Assert.Equal(count, g.Player1.BoardZone.Count);
			foreach (var token in g.Player1.BoardZone)
				if (count == 1) Assert.Equal(1, token.Card.Cost);
				else Assert.Equal((2, 2), (token.AttackDamage, token.Health));
		}

		[Theory]
		[InlineData("GIL_653", 6, 6)]
		[InlineData("FP1_023", 4, 8)]
		[InlineData("GIL_125", 7, 8)]
		public void SingleRecipient(string id, int attack, int health)
		{
			var g = NewGame();
			var ally = Board(g.Player1, "CS2_182");
			var source = Hand(g, id);
			Play(g, source);
			if (id == "GIL_653") Play(g, Hand(g, "CS2_106"));
			if (id == "FP1_023") Play(g, Hand(g, "CS2_029"), (Minion)source);
			Assert.Equal((attack, health), (ally.AttackDamage, ally.Health));
		}

		[Theory]
		[InlineData("TRL_131")]
		[InlineData("TRL_360")]
		public void OwnPlaysOnly(string id)
		{
			var g = NewGame();
			Play(g, Hand(g, id));
			for (int i = 0; i < 2; i++)
			{
				var c = g.CurrentPlayer;
				if (id == "TRL_131")
				{
					Play(g, Hand(g, "CS2_008", c), c.Opponent.Hero);
					Assert.Equal(1, Count(g.Player1.BoardZone, "TRL_131t"));
				}
				else
				{
					var m = (Minion)Hand(g, "CS2_120", c);
					Play(g, m);
					Assert.Equal(1 - i, m.Damage);
				}
				if (i == 0) EndTurn(g);
			}
		}

		[Fact]
		public void Scaleworm()
		{
			foreach (bool dragon in new[] { false, true })
			{
				var g = NewGame();
				Hand(g, dragon ? "EX1_572" : "CS2_182");
				Play(g, Hand(g, "GIL_601"));
				var m = Assert.Single(g.Player1.BoardZone);
				Assert.Equal(dragon ? 5 : 4, m.AttackDamage);
				Assert.Equal(dragon, m.IsRush);
			}
		}

		[Fact]
		public void Apple()
		{
			var g = NewGame();
			Play(g, Hand(g, "GIL_663"));
			Assert.Equal(2, Count(g.Player1.HandZone, "GIL_663t"));
		}

		[Fact]
		public void CobaltGuardian()
		{
			var g = NewGame();
			var guardian = (Minion)Hand(g, "GVG_062");
			Play(g, guardian);
			var mech = (Minion)Hand(g, "GVG_103");
			Play(g, mech);
			Assert.True(guardian.HasDivineShield);
			Assert.False(mech.HasDivineShield);
		}

		[Fact]
		public void Junkbot()
		{
			var g = NewGame();
			var mech = Board(g.Player1, "GVG_103");
			Play(g, Hand(g, "GVG_106"));
			Play(g, Hand(g, "CS2_029"), mech);
			var bot = Assert.Single(g.Player1.BoardZone);
			Assert.Equal((3, 7), (bot.AttackDamage, bot.Health));
		}

		[Fact]
		public void GrimRally()
		{
			var g = NewGame();
			var own = Board(g.Player1, "CS2_182");
			var foe = Board(g.Player2, "CS2_182");
			Play(g, Hand(g, "TRL_249"), Board(g.Player1, "CS2_231"));
			Assert.Equal((5, 6), (own.AttackDamage, own.Health));
			Assert.Equal((4, 5), (foe.AttackDamage, foe.Health));
		}

		[Fact]
		public void FlightMaster()
		{
			var g = NewGame();
			for (int i = 0; i < 6; i++) Board(g.Player1, "CS2_231");
			Play(g, Hand(g, "DAL_747"));
			Assert.Equal(7, g.Player1.BoardZone.Count);
			Assert.Equal("DAL_747t", Assert.Single(g.Player2.BoardZone).Card.Id);
		}

		[Fact]
		public void EmptyCrystal()
		{
			var g = NewGame();
			g.Player1.BaseMana = 6;
			Deck(g.Player1, "EX1_572");
			Play(g, Hand(g, "DRG_318"));
			Assert.Equal(7, g.Player1.BaseMana);
			Assert.Equal(4, g.Player1.RemainingMana);
		}

		[Fact]
		public void DeathRevenant()
		{
			var g = NewGame();
			Play(g, Hand(g, "CS2_008"), Board(g.Player2, "CS2_182"));
			Play(g, Hand(g, "CS2_008"), Board(g.Player1, "CS2_182"));
			Play(g, Hand(g, "ICC_450"));
			var m = g.Player1.BoardZone.Single(x => x.Card.Id == "ICC_450");
			Assert.Equal((5, 5), (m.AttackDamage, m.Health));
		}

		[Fact]
		public void Vendetta()
		{
			foreach (bool other in new[] { false, true })
			{
				var g = NewGame(CardClass.ROGUE);
				var spell = Hand(g, "DAL_716");
				Hand(g, other ? "CS2_029" : "CS2_182");
				var target = Board(g.Player2, "CS2_182");
				Play(g, spell, target);
				Assert.Equal(other ? 0 : 4, g.Player1.UsedMana);
			}
		}

		[Fact]
		public void Scorch()
		{
			var g = NewGame();
			Deck(g.Player1, "TRL_313");
			var held = Hand(g, "TRL_313");
			Play(g, Hand(g, "UNG_809"));
			PassRound(g);
			var drawn = g.Player1.HandZone.Single(p => p.Card.Id == "TRL_313" && p != held);
			Assert.Equal(1, held.Cost);
			Assert.Equal(1, drawn.Cost);
			Play(g, drawn, Board(g.Player2, "CS2_182"));
			Assert.Equal(1, g.Player1.UsedMana);
		}

		[Fact]
		public void AwakenSkipsDormant()
		{
			var g = NewGame();
			var sleeper = (Minion)Hand(g, "BT_121");
			Play(g, sleeper);
			Assert.True(sleeper.Untouchable);
			Play(g, Hand(g, "DRG_249"));
			Assert.Equal(0, sleeper.Damage);
		}

		[Theory]
		[InlineData("NEW1_007")]
		[InlineData("VAN_NEW1_007")]
		public void StarfallArea(string id)
		{
			var g = NewGame();
			Board(g.Player1, "CS2_142");
			var enemy = Board(g.Player2, "CS2_182");
			var spell = Hand(g, id);
			var task = g.Player1.Options().First(o => o.Source == spell && o.Target == null && o.ChooseOne > 0);
			Assert.True(g.Process(task));
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(0, g.Player2.Hero.Damage);
		}
	}
}
