// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;
using static SabberStoneCoreTest.CardSets.Standard.CardPlayTestHelper;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class WildRulesTest
	{
		[Theory]
		[InlineData("BE_171")]
		[InlineData("MEND_303")]
		public void PrintedTaunt(string id)
		{
			var g = NewGame();
			var attacker = Board(g.Player2, "CS2_182");
			var card = Hand(g, id);
			if (id == "BE_171")
			{
				PlayFromHand(g, "CS2_008", g.Player2.Hero);
				PlayFromHand(g, "CS2_029", g.Player2.Hero);
			}
			Play(g, card);
			EndTurn(g);
			Assert.Equal(id == "BE_171" ? 2 : 1, g.Player1.BoardZone.Count);
			Assert.All(g.Player1.BoardZone, m => Assert.True(m.HasTaunt));
			Assert.DoesNotContain(g.Player2.Options(), o => o.Source == attacker && o.Target == g.Player1.Hero);
			Attack(g, attacker, g.Player1.BoardZone[0]);
		}

		[Theory]
		[InlineData("BOT_296")]
		[InlineData("DAL_770")]
		public void Omega(string id)
		{
			foreach (int mana in new[] { 9, 10 })
			{
				var g = NewGame();
				g.Player1.BaseMana = mana;
				var enemy = Board(g.Player2, "EX1_572");
				var card = (Minion)Hand(g, id);
				bool target = mana == 10 && id == "DAL_770";
				Assert.Equal(target, PlayOption(g, card, enemy) != null);
				Assert.Null(PlayOption(g, card, g.Player2.Hero));
				Play(g, card, target ? enemy : null);
				Assert.Equal(target ? 10 : 0, enemy.Damage);
				if (id == "BOT_296") Assert.Equal(mana == 10 ? 12 : 2, card.AttackDamage);
			}
		}

		[Theory]
		[InlineData("BT_714")]
		[InlineData("JAIL_803")]
		public void FreezeEnemy(string id)
		{
			var g = NewGame();
			var card = Hand(g, id);
			Assert.Null(PlayOption(g, card, g.Player1.Hero));
			Assert.NotNull(PlayOption(g, card, Board(g.Player2, "CS2_182")));
			Play(g, card, g.Player2.Hero);
			Assert.True(g.Player2.Hero.IsFrozen);
			Assert.Equal(id == "JAIL_803" ? 2 : 0, g.Player1.HandZone.Count);
		}

		[Theory]
		[InlineData("CFM_341")]
		[InlineData("GVG_078")]
		[InlineData("TRL_505")]
		[InlineData("BOT_700")]
		public void Deathrattle(string id)
		{
			var g = NewGame();
			var c = g.Player1;
			var enemy = Board(g.Player2, "CS2_182");
			Clear(g.Player2.HandZone);
			if (id == "BOT_700") Board(c, "GVG_085");
			if (id == "TRL_505")
			{
				Hand(g, "CS2_172");
				Hand(g, "CS2_172");
				Hand(g, "CS2_182");
			}
			PlayFromHand(g, id);
			var victim = Assert.Single(c.BoardZone);
			if (id == "BOT_700") Assert.Equal(3, victim.AttackDamage);
			PlayFromHand(g, "EX1_161", victim);
			switch (id)
			{
				case "CFM_341":
					Assert.Equal(1, enemy.Damage);
					Assert.Equal(0, g.Player2.Hero.Damage);
					break;
				case "GVG_078":
					Assert.StartsWith("PART_", Assert.Single(c.HandZone).Card.Id);
					Assert.Single(g.Player2.HandZone, x => x.Card.Id.StartsWith("PART_"));
					break;
				case "TRL_505":
					Assert.Equal(new[] { 1, 2, 4 }, c.HandZone.Select(x => x.Cost).OrderBy(x => x));
					break;
				case "BOT_700":
					Assert.Equal(2, c.BoardZone.Count);
					Assert.All(c.BoardZone, x => Assert.Equal("BOT_312t", x.Card.Id));
					break;
			}
		}

		[Theory]
		[InlineData("EX1_312")]
		[InlineData("CORE_EX1_312")]
		public void Nether(string id)
		{
			var g = NewGame();
			foreach (var c in new[] { g.Player1, g.Player2 })
			{
				Board(c, "REV_602");
				Board(c, "CS2_182");
			}
			PlayFromHand(g, id);
			Assert.Empty(g.Player1.BoardZone);
			Assert.Empty(g.Player2.BoardZone);

			var classic = NewGame();
			Board(classic.Player2, "REV_602");
			Board(classic.Player2, "CS2_182");
			PlayFromHand(classic, "VAN_EX1_312");
			Assert.Equal("REV_602", Assert.Single(classic.Player2.BoardZone).Card.Id);
		}

		[Theory]
		[InlineData("DAL_539")]
		[InlineData("GIL_530")]
		public void ConditionalDamage(string id)
		{
			foreach (bool active in new[] { false, true })
			{
				var g = NewGame();
				var enemy = Board(g.Player2, "CS2_182");
				Deck(g.Player1, active ? "CS2_182" : "CS2_171");
				Hand(g, active ? "NEW1_007" : "CS2_200");
				var card = Hand(g, id);
				Assert.Equal(active, PlayOption(g, card, enemy) != null);
				Play(g, card, active ? enemy : null);
				Assert.Equal(active ? (id == "DAL_539" ? 4 : 2) : 0, enemy.Damage);
			}
		}

		[Theory]
		[InlineData("DAL_551")]
		[InlineData("DAL_560")]
		[InlineData("TRL_514")]
		public void CountMinions(string id)
		{
			foreach (bool extra in new[] { false, true })
			{
				var g = NewGame();
				var side = id == "TRL_514" ? g.Player2 : g.Player1;
				Board(side, "REV_602");
				if (id == "TRL_514" || extra) Board(side, "CS2_231");
				if (id == "TRL_514" && extra) Board(side, "CS2_182");
				var m = (Minion)PlayFromHand(g, id);
				if (id == "DAL_551") Assert.Equal(extra ? 2 : 4, m.AttackDamage);
				if (id == "DAL_560") Assert.Equal(extra ? (6, 6) : (4, 4), (m.AttackDamage, m.Health));
				if (id == "TRL_514") Assert.Equal(extra ? 2 : 1, m.AttackDamage);
			}
		}

		[Theory]
		[InlineData("DAL_714")]
		public void Fence(string id)
		{
			foreach (string held in new[] { "CS2_231", "DEEP_023", "CS2_029" })
			{
				var g = NewGame(CardClass.ROGUE);
				Hand(g, held);
				var m = (Minion)PlayFromHand(g, id);
				Assert.Equal(held == "CS2_029", m.IsRush);
				Assert.Equal(held == "CS2_029" ? (3, 4) : (2, 3), (m.AttackDamage, m.Health));
			}
		}

		[Theory]
		[InlineData("DAL_723")]
		[InlineData("WON_064")]
		public void AttackRequirement(string id)
		{
			var g = NewGame();
			var c = g.Player1;
			var yeti = Board(g.Player2, "CS2_182");
			var small = Board(c, "CS2_231");
			var spell = Hand(g, id);
			c.BaseMana = 3;
			Assert.Equal(id == "DAL_723", PlayOption(g, spell, small) != null);
			Assert.Equal(id == "WON_064", PlayOption(g, spell, yeti) != null);
			c.BaseMana = 4;
			Play(g, spell, yeti);
			Assert.Empty(g.Player2.BoardZone);
			Assert.Equal(id == "DAL_723" ? 4 : 2, c.UsedMana);
		}

		[Theory]
		[InlineData("EX1_133")]
		[InlineData("VAN_EX1_133")]
		public void Blade(string id)
		{
			foreach (bool combo in new[] { false, true })
			{
				var g = NewGame(CardClass.ROGUE);
				if (combo) PlayFromHand(g, "CS2_231");
				PlayFromHand(g, id, g.Player2.Hero);
				Assert.Equal(combo ? 2 : 1, g.Player2.Hero.Damage);
			}
		}

		[Theory]
		[InlineData("GIL_130")]
		[InlineData("GIL_837")]
		[InlineData("GIL_838")]
		public void OddDeck(string id)
		{
			foreach (bool odd in new[] { false, true })
			{
				var g = NewGame();
				var c = g.Player1;
				var ally = Board(c, "CS2_182");
				Deck(c, "CS2_171", "CS2_182");
				if (odd) PassRound(g);
				int count = c.HandZone.Count;
				var m = (Minion)PlayFromHand(g, id);
				if (id == "GIL_130") Assert.Equal(odd ? (4, 8) : (2, 6), (m.AttackDamage, m.Health));
				if (id == "GIL_837") Assert.Equal(odd ? 10 : 5, ally.Health);
				if (id == "GIL_838") Assert.Equal(odd ? 1 : 0, c.HandZone.Count - count);
			}
		}

		[Theory]
		[InlineData("GIL_571")]
		public void DeadBeast(string id)
		{
			var g = NewGame();
			var card = Hand(g, id);
			PlayFromHand(g, "EX1_161", Board(g.Player2, "CS2_172"));
			Assert.Null(PlayOption(g, card));
			PlayFromHand(g, "EX1_161", Board(g.Player1, "CS2_231"));
			Assert.Null(PlayOption(g, card));
			PassRound(g);
			PlayFromHand(g, "EX1_161", Board(g.Player1, "CS2_172"));
			Play(g, card);
			Assert.Equal("CS2_172", Assert.Single(g.Player1.BoardZone).Card.Id);
		}

		[Theory]
		[InlineData("ICC_098")]
		public void EnemyDeath(string id)
		{
			var g = NewGame();
			var victim = Board(g.Player2, "EX1_556");
			PlayFromHand(g, "CS2_076", victim);
			PlayFromHand(g, id);
			var copy = Assert.Single(g.Player1.HandZone);
			Assert.Equal(victim.Card.Id, copy.Card.Id);
			Assert.NotSame(victim, copy);
			Assert.Equal("skele21", Assert.Single(g.Player2.BoardZone).Card.Id);
		}

		[Theory]
		[InlineData("ICC_702", 28)]
		[InlineData("EX1_182", 131)]
		[InlineData("BRM_030", 17)]
		[InlineData("DAL_774", 1)]
		public void RandomCardFilter(string id, int seed)
		{
			for (int i = seed; i < seed + (id == "ICC_702" ? 64 : 12); i++)
			{
				var g = NewGame(CardClass.ROGUE, id == "EX1_182" ? CardClass.ROGUE : CardClass.PRIEST,
					p1Deck: Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(), seed: i, format: FormatType.FT_WILD);
				var c = g.Player1;
				Deck(c, "CS2_182", "CS2_182");
				Deck(g.Player2, "CS2_182", "CS2_182");
				var source = PlayFromHand(g, id);
				switch (id)
				{
					case "ICC_702":
						PlayFromHand(g, "EX1_161", (Minion)source);
						var result = Assert.Single(c.HandZone);
						Assert.Equal(CardType.MINION, result.Card.Type);
						Assert.Equal(1, result.Card[GameTag.DEATHRATTLE]);
						break;
					case "EX1_182":
						Assert.False(Cards.IsClassOrNeutral(Assert.Single(c.HandZone).Card, CardClass.ROGUE));
						break;
					case "BRM_030":
						Assert.Equal(2, c.HandZone.Count);
						Assert.All(c.HandZone, x => Assert.True(x.Card.Type == CardType.SPELL && Cards.IsClassCard(x.Card, CardClass.PRIEST)));
						break;
					case "DAL_774":
						PlayFromHand(g, "CS2_008", g.Player2.Hero);
						var beast = Assert.Single(c.BoardZone, x => x != source);
						Assert.True(beast.Card.IsRace(Race.BEAST));
						Assert.Equal(3, beast.Card.Cost);
						break;
				}
			}
		}

		[Theory]
		[InlineData("LOOT_048")]
		public void ArmorThreshold(string id)
		{
			foreach (int armor in new[] { 2, 3 })
			{
				var g = NewGame();
				g.Player1.Hero.Armor = armor;
				var m = (Minion)PlayFromHand(g, id);
				PassRound(g);
				if (armor == 2) Assert.DoesNotContain(g.Player1.Options(), o => o.Source == m && o.Target == g.Player2.Hero);
				else
				{
					Attack(g, m, g.Player2.Hero);
					Assert.Equal(3, g.Player2.Hero.Damage);
				}
			}
		}

		[Theory]
		[InlineData("LOOT_389")]
		public void BrokenWeapon(string id)
		{
			var g = NewGame();
			PlayFromHand(g, "CS2_106");
			PlayFromHand(g, "CS2_106");
			PlayFromHand(g, id);
			Assert.Equal("CS2_106", Assert.Single(g.Player1.HandZone).Card.Id);

			var discarded = NewGame();
			Hand(discarded, "CS2_106");
			PlayFromHand(discarded, "EX1_308", discarded.Player2.Hero);
			Assert.Empty(discarded.Player1.HandZone);
			PlayFromHand(discarded, id);
			Assert.Empty(discarded.Player1.HandZone);
		}

		[Theory]
		[InlineData("LOOT_535")]
		public void Alanna(string id)
		{
			foreach (int n in new[] { 0, 1, 2, 3 })
			{
				var g = NewGame();
				for (int i = 0; i < n; i++)
				{
					PlayFromHand(g, "CS2_032");
					PassRound(g);
				}
				PlayFromHand(g, id);
				Assert.Equal(n, g.Player1.BoardZone.Count(x => x.Card.Id == "LOOT_535t"));
				Assert.Equal(id, g.Player1.BoardZone[(n + 1) / 2].Card.Id);
			}
		}

		[Theory]
		[InlineData("UNG_025")]
		public void Volcano(string id)
		{
			var g = NewGame();
			Board(g.Player2, "CS2_182");
			PlayFromHand(g, id);
			Assert.Equal(0, g.Player1.Hero.Damage + g.Player2.Hero.Damage);
			Assert.Empty(g.Player2.BoardZone);
		}

		[Theory]
		[InlineData("UNG_208")]
		public void Sentinel(string id)
		{
			foreach (bool active in new[] { false, true })
			{
				var g = NewGame();
				if (active) PlayFromHand(g, "UNG_809");
				PassRound(g);
				PlayFromHand(g, id);
				var tokens = g.Player1.BoardZone.Where(x => x.Card.Id == "UNG_208t").ToArray();
				Assert.Equal(active ? 2 : 0, tokens.Length);
				Assert.All(tokens, x => Assert.Equal((2, 3, true), (x.AttackDamage, x.Health, x.HasTaunt)));
			}
		}

		[Theory]
		[InlineData("UNG_833")]
		public void LowestCosts(string id)
		{
			for (int seed = 1; seed <= 8; seed++)
			{
				var g = NewGame(seed: seed);
				Hand(g, "CS2_231");
				Hand(g, "CS2_171");
				Hand(g, "CS2_171");
				Hand(g, "CS2_182");
				PlayFromHand(g, id);
				Assert.Equal(new[] { 1, 4 }, g.Player1.HandZone.Select(x => x.Cost));
			}
		}

		[Theory]
		[InlineData("VAN_EX1_507", 2, 1)]
		[InlineData("VAN_EX1_508", 1, 0)]
		public void Murlocs(string id, int attack, int health)
		{
			var g = NewGame();
			var own = Board(g.Player1, "EX1_506");
			var other = Board(g.Player2, "EX1_506");
			var source = (Minion)PlayFromHand(g, id);
			Assert.Equal(source.Card.ATK, source.AttackDamage);
			foreach (var m in new[] { own, other })
				Assert.Equal((2 + attack, 1 + health), (m.AttackDamage, m.Health));
			PlayFromHand(g, "EX1_161", source);
			Assert.Equal((2, 1), (other.AttackDamage, other.Health));
		}

		[Theory]
		[InlineData("VAN_EX1_560")]
		public void ShortTurns(string id)
		{
			var g = NewGame();
			PlayFromHand(g, id);
			Assert.Equal((15, 15), (g.Player1.TimeOut, g.Player2.TimeOut));
		}

		[Theory]
		[InlineData("TRL_570")]
		public void HealingThreshold(string id)
		{
			foreach (int damage in new[] { 2, 3 })
			{
				var g = NewGame();
				g.Player1.Hero.Damage = damage;
				PlayFromHand(g, id);
				PlayFromHand(g, "CS2_089");
				Assert.Equal(0, g.Player1.Hero.Damage);
				Assert.Equal(damage == 3 ? 1 : 0, g.Player1.HandZone.Count);
			}
		}

		[Theory]
		[InlineData("NEW1_003")]
		public void OwnDemon(string id)
		{
			var g = NewGame();
			g.Player1.Hero.Damage = 8;
			var card = Hand(g, id);
			Assert.Null(PlayOption(g, card, Board(g.Player2, "EX1_319")));
			Play(g, card, Board(g.Player1, "EX1_319"));
			Assert.Empty(g.Player1.BoardZone);
			Assert.Equal(3, g.Player1.Hero.Damage);
		}

		[Theory]
		[InlineData("UNG_067")]
		public void FourMinions(string id)
		{
			var g = NewGame(CardClass.ROGUE);
			PlayFromHand(g, id);
			for (int i = 0; i < 3; i++) PlayFromHand(g, "CS2_231");
			Assert.Empty(g.Player1.HandZone);
			PlayFromHand(g, "CS2_231");
			Assert.Equal("UNG_067t1", Assert.Single(g.Player1.HandZone).Card.Id);
			Assert.Empty(g.Player1.SecretZone);
			Play(g, g.Player1.HandZone[0]);
			Assert.All(g.Player1.BoardZone, m => Assert.Equal((5, 5), (m.AttackDamage, m.Health)));
		}

		[Theory]
		[InlineData("REV_252")]
		public void UntargetedClear(string id)
		{
			var g = NewGame();
			var card = Hand(g, id);
			Assert.Null(PlayOption(g, card).Target);
			Board(g.Player1, "CS2_182");
			Board(g.Player2, "CS2_172");
			Play(g, card);
			Assert.Single(g.Player1.BoardZone);
			Assert.Empty(g.Player2.BoardZone);
		}

		[Theory]
		[InlineData("DRG_204")]
		[InlineData("TID_075")]
		[InlineData("TLC_447")]
		[InlineData("JAIL_801")]
		[InlineData("JAIL_805")]
		public void SpellDamage(string id)
		{
			foreach (int bonus in new[] { 0, 1 })
			{
				var g = NewGame();
				var c = g.Player1;
				if (id == "TLC_447")
				{
					PlayFromHand(g, id, Board(g.Player2, "CS2_182"));
					PassRound(g);
				}
				c.Hero.Damage = 10;
				var enemy = Board(g.Player2, "EX1_572");
				if (bonus == 1) Board(c, "EX1_284");
				switch (id)
				{
					case "DRG_204":
						if (bonus == 1) Hand(g, "CS2_231");
						PlayFromHand(g, id);
						Assert.Equal((1 + bonus) * (1 + bonus), c.BoardZone.Sum(m => m.Damage) + enemy.Damage);
						break;
					case "TID_075":
						PlayFromHand(g, id);
						Assert.Equal(6, enemy.Damage);
						break;
					case "TLC_447":
						PlayFromHand(g, id, Board(g.Player2, "CS2_182"));
						Assert.Equal(2 + bonus, enemy.Damage);
						break;
					case "JAIL_801":
						PlayFromHand(g, id, enemy);
						Assert.Equal(4 + bonus, enemy.Damage);
						break;
					case "JAIL_805":
						PlayFromHand(g, id);
						Assert.Equal(2 + bonus, enemy.Damage);
						Assert.Equal(8 - bonus, c.Hero.Damage);
						break;
				}
			}
		}

		[Theory]
		[InlineData("YOD_005")]
		public void TwinspellBeast(string id)
		{
			var g = NewGame();
			var beast = Board(g.Player2, "CS2_172");
			var card = Hand(g, id);
			Assert.Null(PlayOption(g, card, Board(g.Player1, "CS2_182")));
			Play(g, card, beast);
			var copy = Assert.Single(g.Player1.HandZone);
			Assert.Equal("YOD_005ts", copy.Card.Id);
			Play(g, copy, beast);
			Assert.Equal((7, 6), (beast.AttackDamage, beast.Health));
			Assert.Empty(g.Player1.HandZone);
		}
	}
}
