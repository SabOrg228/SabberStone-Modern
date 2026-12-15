// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Kettle;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using static SabberStoneCoreTest.CardSets.Standard.CardPlayTestHelper;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class WildResolutionTest
	{
		[Theory]
		[InlineData("BRM_027")]
		public void Majordomo(string id)
		{
			var g = NewGame();
			var hero = g.Player1.Hero;
			var m = (Minion)PlayFromHand(g, id);
			Assert.Same(hero, g.Player1.Hero);
			PassRound(g);
			PlayFromHand(g, "EX1_622", m);
			Assert.Equal("BRM_027h", g.Player1.Hero.Card.Id);
			Assert.Equal(8, g.Player1.Hero.Health);
		}

		[Theory]
		[InlineData("CFM_672")]
		public void Goya(string id)
		{
			foreach (int copies in new[] { 0, 2 })
			{
				var g = NewGame();
				var c = g.Player1;
				var m = Board(c, "CS2_120");
				Deck(c, Enumerable.Repeat("CS2_120", copies).Append("CS2_200").ToArray());
				PlayFromHand(g, id, m);
				Assert.Contains(m, c.BoardZone);
				Assert.Equal(1 + copies, Count(c.BoardZone, "CS2_120"));
				Assert.Equal("CS2_200", Assert.Single(c.DeckZone).Card.Id);
			}
		}

		[Theory]
		[InlineData("LOOT_541")]
		public void Ransom(string id)
		{
			var g = NewGame();
			Clear(g.Player2.HandZone);
			Deck(g.Player1, "CS2_200", "CS2_120");
			Deck(g.Player2, "CS2_171");
			PlayFromHand(g, id);
			var ransom = Assert.Single(g.Player2.HandZone);
			Assert.Equal("LOOT_541t", ransom.Card.Id);
			Assert.Equal("CS2_171", g.Player1.DeckZone.TopCard.Card.Id);
			EndTurn(g);
			Play(g, ransom);
			Assert.Equal("CS2_200", g.Player1.DeckZone.TopCard.Card.Id);
		}

		[Theory]
		[InlineData("TOY_371")]
		public void Manufacturing(string id)
		{
			foreach (bool spells in new[] { false, true })
			{
				var g = NewGame();
				var c = g.Player1;
				var cards = Deck(c, "CS2_008", "CS2_029", "CS2_032", spells ? "CS2_029" : "CS2_120");
				PlayFromHand(g, id);
				Assert.Equal(cards.AsEnumerable().Reverse().Take(3).ToArray(), c.HandZone.ToArray());
				Assert.Equal(spells ? 1 : 4, cards[1].Cost);
			}
		}

		[Theory]
		[InlineData("UNG_011")]
		public void Hydrologist(string id)
		{
			var g = NewGame(CardClass.PALADIN, format: FormatType.FT_WILD);
			PlayFromHand(g, id);
			var choice = ChoiceCards(g)[1];
			Pick(g, 1);
			Assert.Equal(choice.Id, Assert.Single(g.Player1.SecretZone).Card.Id);
			Assert.Empty(g.Player1.HandZone);
		}

		[Theory]
		[InlineData("DRG_401")]
		public void Wizard(string id)
		{
			var g = NewGame();
			var a = g.Player1.Hero.HeroPower;
			var b = g.Player2.Hero.HeroPower;
			PlayFromHand(g, id);
			EndTurn(g);
			Assert.Same(a, g.Player2.Hero.HeroPower);
			EndTurn(g);
			Assert.Same(a, g.Player1.Hero.HeroPower);
			Assert.Same(b, g.Player2.Hero.HeroPower);
			Assert.Same(g.Player1, a.Controller);
		}

		[Theory]
		[InlineData("DRG_099")]
		public void KronxDraw(string id)
		{
			var g = NewGame();
			var cards = Deck(g.Player1, "DRG_600", "CS2_120");
			PlayFromHand(g, id);
			Assert.Same(cards[0], Assert.Single(g.Player1.HandZone));
		}

		[Theory]
		[InlineData("DRG_099")]
		public void Devastation(string id)
		{
			for (int i = 0; i < 4; i++)
			{
				var g = NewGame(CardClass.WARRIOR);
				var c = g.Player1;
				PlayFromHand(g, "DRG_600");
				PassRound(g);
				Clear(c.BoardZone);
				var a = Board(c, "CS2_200");
				var b = Board(g.Player2, "CS2_200");
				c.Hero.Damage = 7;
				var kronx = (Minion)PlayFromHand(g, id);
				Assert.Equal(new[] { "DRG_099t1", "DRG_099t2", "DRG_099t3", "DRG_099t4" }, ChoiceCards(g).Select(x => x.Id));
				Pick(g, i);
				Assert.Equal(i == 0 ? 2 : 7, c.Hero.Damage);
				Assert.Equal(i == 0 ? 5 : 0, g.Player2.Hero.Damage);
				Assert.Equal(i == 1 ? 3 : 2, c.BoardZone.Count);
				if (i == 1) Assert.True(c.BoardZone.Single(x => x.Card.Id == "DRG_099t2t").HasTaunt);
				Assert.Equal(i == 2 ? 8 : 6, a.AttackDamage);
				Assert.Equal(i == 2 ? 9 : i == 3 ? 2 : 7, a.Health);
				Assert.Equal(i == 3 ? 2 : 7, b.Health);
				Assert.Equal(6, kronx.Health);
			}
		}

		[Theory]
		[InlineData("BOT_543")]
		public void OmegaMind(string id)
		{
			foreach (int mana in new[] { 10, 9 })
			{
				var g = NewGame();
				var c = g.Player1;
				c.BaseMana = mana;
				c.Hero.Damage = 10;
				PlayFromHand(g, id);
				PlayFromHand(g, "CS2_029", g.Player2.Hero);
				Assert.Equal(mana == 10 ? 4 : 10, c.Hero.Damage);
				Assert.False(c.Hero.HasLifeSteal);
				PassRound(g);
				PlayFromHand(g, "CS2_029", g.Player2.Hero);
				Assert.Equal(mana == 10 ? 4 : 10, c.Hero.Damage);
			}
		}

		[Theory]
		[InlineData("EDR_874")]
		[InlineData("CATA_458")]
		public void PersonalDamage(string id)
		{
			var g = NewGame();
			var c = g.Player1;
			Deck(c, "EX1_173");
			if (id == "CATA_458") Hand(g, "CS2_008");
			PlayFromHand(g, id);
			Play(g, c.HandZone.First(x => x.Card.Id == "CS2_008"), g.Player2.Hero);
			Assert.Equal(2, g.Player2.Hero.Damage);
			PassRound(g);
			Play(g, c.HandZone.First(x => x.Card.Id == "EX1_173"), g.Player2.Hero);
			Assert.Equal(8, g.Player2.Hero.Damage);
			PlayFromHand(g, "CS2_008", g.Player2.Hero);
			Assert.Equal(9, g.Player2.Hero.Damage);
		}

		[Theory]
		[InlineData("REV_845")]
		public void Skeleton(string id)
		{
			var g = NewGame(format: FormatType.FT_WILD);
			var m = PlayFromHand(g, id);
			Assert.True(m.Card.Collectible);
			Assert.Equal(CardSet.REVENDRETH, m.Card.Set);
			Assert.Contains(m.Card, Cards.AllWild);
			Assert.Contains(m.Card, Cards.CostMinionCards(FormatType.FT_WILD)[2]);
		}

		[Theory]
		[InlineData("DAL_177")]
		public void Calling(string id)
		{
			foreach (bool enemy in new[] { false, true })
			{
				var g = NewGame(format: FormatType.FT_WILD);
				var c = enemy ? g.Player2 : g.Player1;
				var m = Board(c, "CS2_120");
				PlayFromHand(g, id, m);
				Assert.DoesNotContain(m, c.BoardZone);
				Assert.Equal(2, c.BoardZone.Count);
				Assert.All(c.BoardZone, x => Assert.Equal(2, x.Card.Cost));
			}
		}

		[Theory]
		[InlineData("BT_129")]
		public void Germination(string id)
		{
			var g = NewGame();
			var c = g.Player1;
			var m = Board(c, "CS2_120");
			PlayFromHand(g, "CS2_087", m);
			PlayFromHand(g, id, m);
			var copy = c.BoardZone.Single(x => x != m);
			Assert.Equal(m.AttackDamage, copy.AttackDamage);
			Assert.Equal(m.Health, copy.Health);
			Assert.True(copy.HasTaunt);
			Assert.False(m.HasTaunt);
		}

		[Theory]
		[InlineData("OG_118")]
		public void Renounce(string id)
		{
			var g = NewGame(CardClass.WARLOCK);
			var c = g.Player1;
			var neutral = Deck(c, "CS2_120", "EX1_308")[0];
			Hand(g, "EX1_308");
			Hand(g, "EX1_308");
			PlayFromHand(g, id);
			Assert.Equal(2, c.HandZone.Count);
			Assert.Equal(2, c.DeckZone.Count);
			Assert.Contains(neutral, c.DeckZone);
			Assert.All(c.HandZone.Concat(c.DeckZone).Where(x => x != neutral), x =>
			{
				Assert.Equal(c.Hero.HeroPower.Card.Class, x.Card.Class);
				Assert.Equal(System.Math.Max(0, x.Card.Cost - 1), x.Cost);
			});
		}

		[Theory]
		[InlineData("EDR_031")]
		public void BlockedTop(string id)
		{
			var g = NewGame();
			var c = g.Player1;
			for (int i = 0; i < 6; i++) Board(c, "CS2_120");
			Deck(c, "CS2_075", "CS2_075", "TOY_507", "CS2_120");
			PlayFromHand(g, id);
			EndTurn(g);
			Assert.Equal(3, g.Player2.Hero.Damage);
			Assert.Equal(3, c.DeckZone.Count);
		}

		[Theory]
		[InlineData("EDR_031")]
		public void Forest(string id)
		{
			var g = NewGame();
			var c = g.Player1;
			Deck(c, "EX1_015", "TOY_507", "CS2_120", "CS2_120");
			PlayFromHand(g, id);
			EndTurn(g);
			Assert.Equal("EX1_015", Assert.Single(c.DeckZone).Card.Id);
			Assert.Equal(1, Count(c.BoardZone, "TOY_507"));
		}

		[Theory]
		[InlineData("BAR_546")]
		public void Wildfire(string id)
		{
			var g = NewGame();
			PlayFromHand(g, id);
			UseHeroPower(g, g.Player2.Hero);
			Assert.Equal(2, g.Player2.Hero.Damage);
			PassRound(g);
			PlayFromHand(g, "ICC_833");
			PassRound(g);
			UseHeroPower(g, g.Player2.Hero);
			Assert.Equal(4, g.Player2.Hero.Damage);
		}

		[Theory]
		[InlineData("GIL_598")]
		public void Tess(string id)
		{
			var g = NewGame(CardClass.ROGUE);
			PlayFromHand(g, "DEEP_023");
			PlayFromHand(g, "UNG_923");
			PlayFromHand(g, id);
			Assert.Equal(1, Count(g.Player1.BoardZone, "DEEP_023"));
			Assert.Equal(10, g.Player1.Hero.Armor);
		}

		[Theory]
		[InlineData("GIL_537")]
		public void Arsenal(string id)
		{
			var g = NewGame();
			var weapon = Deck(g.Player1, "CS2_106", "CS2_120")[0];
			var m = Board(g.Player2, "CS2_200");
			var spell = PlayFromHand(g, id);
			Assert.Equal(3, m.Damage);
			Assert.Contains(weapon, g.Player1.DeckZone);
			var reveal = Assert.Single(g.PowerHistory.Full.OfType<PowerHistoryBlockStart>(),
				x => x.BlockType == BlockType.REVEAL_CARD && x.Source == spell.Id);
			Assert.Equal(weapon.Id, reveal.Target);
		}

		[Theory]
		[InlineData("GVG_112")]
		public void Mogor(string id)
		{
			int redirected = 0;
			for (int seed = 1; seed <= 20; seed++)
			{
				var g = NewGame(seed: seed);
				var m = Board(g.Player1, "CS2_120");
				var other = Board(g.Player2, "CS2_200");
				PlayFromHand(g, id);
				Attack(g, m, g.Player2.Hero);
				Assert.Equal(2, other.Damage + g.Player2.Hero.Damage);
				if (other.Damage == 2) redirected++;
				Assert.Equal(0, m[GameTag.FORGETFUL]);
			}
			Assert.InRange(redirected, 1, 19);
		}

		[Theory]
		[InlineData("SW_087")]
		public void Dreadsteed(string id)
		{
			foreach (bool enemy in new[] { true, false })
			{
				var g = NewGame();
				var c = enemy ? g.Player2 : g.Player1;
				var m = Board(c, "CS2_120");
				PlayFromHand(g, id, m);
				Assert.Equal(3, m.AttackDamage);
				Assert.Equal(4, m.Health);
				PlayFromHand(g, "CS2_029", m);
				var horse = Assert.Single(c.BoardZone);
				Assert.Equal("SW_087t", horse.Card.Id);
				EndTurn(g);
				PlayFromHand(g, "CS2_008", horse);
				Assert.Empty(c.BoardZone);
				EndTurn(g);
				Assert.Equal("SW_087t", Assert.Single(c.BoardZone).Card.Id);
			}
		}

		[Theory]
		[InlineData("SC_412")]
		public void Hellbat(string id)
		{
			var g = NewGame(CardClass.WARRIOR);
			var c = g.Player1;
			Hand(g, id);
			PlayFromHand(g, "CS2_029", Board(c, "GDB_100"));
			Assert.True(g.Process(c.Options().Single(x => x.PlayerTaskType == PlayerTaskType.LAUNCH_STARSHIP)));
			var bat = Assert.Single(c.HandZone);
			Assert.Equal("SC_412t", bat.Card.Id);
			PassRound(g);
			var yeti = (Minion)PlayFromHand(g, "CS2_182");
			Play(g, bat);
			Assert.Equal(6, yeti.AttackDamage);
			Assert.True(yeti.IsRush);
			Assert.Equal(4, ((Minion)bat).AttackDamage);
		}

		[Theory]
		[InlineData("UNG_061")]
		public void Shard(string id)
		{
			var g = NewGame(CardClass.ROGUE);
			var c = g.Player1;
			var shard = Hand(g, id);
			int initial = shard.Cost;
			Hand(g, "CS2_120");
			Hand(g, "CS2_075");
			Assert.Equal(initial, shard.Cost);
			Deck(c, "CS2_029", "CS2_029");
			PlayFromHand(g, "CS2_023");
			Assert.Equal(System.Math.Max(0, initial - 3), shard.Cost);
			Assert.Equal(shard.Cost, Hand(g, id).Cost);
		}

		[Theory]
		[InlineData("ULD_209")]
		public void Mystery(string id)
		{
			foreach (int pick in new[] { 3, 0 })
			{
				var g = NewGame();
				PlayFromHand(g, id);
				var cards = ChoiceCards(g);
				Assert.Equal(4, cards.Length);
				Assert.Equal("ULD_209t", cards[3].Id);
				Pick(g, pick);
				var card = Assert.Single(g.Player1.HandZone).Card;
				Assert.Equal(CardType.SPELL, card.Type);
				Assert.NotEqual("ULD_209t", card.Id);
				if (pick == 0) Assert.Equal(cards[0].Id, card.Id);
			}
		}

		[Theory]
		[InlineData("CATA_161")]
		public void Nightmare(string id)
		{
			for (int i = 0; i < 3; i++)
			{
				var g = NewGame();
				var c = g.Player1;
				Board(g.Player2, "CS2_200");
				var a = (Minion)Hand(g, "CS2_120");
				var b = (Minion)Hand(g, "CS2_172");
				var m = i == 2 ? Board(c, "CS2_182") : null;
				var source = Hand(g, id);
				var targets = c.Options().Where(x => x.Source == source).Select(x => x.Target).Distinct().ToArray();
				Assert.Equal(i == 2 ? 3 : 2, targets.Length);
				Assert.Contains(a, targets);
				Assert.Contains(b, targets);
				Play(g, source, i == 0 ? a : i == 1 ? b : m);
				Assert.Equal(i == 0 ? 5 : 2, a.AttackDamage);
				Assert.Equal(i == 1 ? 6 : 3, b.AttackDamage);
				if (m != null) Assert.Equal(7, m.AttackDamage);
			}
		}

		[Theory]
		[InlineData("BG31_BOB")]
		public void Recruit(string id)
		{
			foreach (int index in new[] { 0, 1 })
			{
				var g = NewGame();
				Clear(g.Player2.HandZone);
				var a = Board(g.Player2, "CS2_120");
				var b = Board(g.Player2, "CS2_200");
				PlayFromHand(g, id);
				Pick(g, 1);
				Assert.Equal(new[] { a.Id, b.Id }, g.Player1.Choice?.Choices.ToArray());
				Assert.Empty(g.Player1.HandZone);
				Pick(g, index);
				Assert.Equal(index == 0 ? a.Card.Id : b.Card.Id, Assert.Single(g.Player1.HandZone).Card.Id);
				Assert.Equal(3, Count(g.Player2.HandZone, "GAME_005"));
				Assert.Equal(2, g.Player2.BoardZone.Count);
			}
		}

		[Theory]
		[InlineData("WW_337")]
		public void Mirage(string id)
		{
			var deck = Cards.AllWild.Where(x => x.Type == CardType.MINION).GroupBy(x => x.Id).Select(x => x.First()).Take(30).ToList();
			var g = NewGame(CardClass.PALADIN, p1Deck: deck);
			var c = g.Player1;
			Deck(c, "CS2_171", "CS2_171", "CS2_008");
			PlayFromHand(g, id);
			Assert.Equal("WW_337t", Assert.Single(c.HandZone).Card.Id);
			PassRound(g);
			Play(g, c.HandZone.First(x => x.Card.Id == "CS2_171"));
			Assert.Equal(1, Count(c.BoardZone, "CS2_171"));
			Assert.Equal(1, Count(c.HandZone, "WW_337t"));
			PassRound(g);
			Assert.Equal(2, Count(c.HandZone, "CS2_171"));
		}

		[Theory]
		[InlineData("DMF_004")]
		public void Roasting(string id)
		{
			var g = NewGame(seed: 45);
			var c = g.Player1;
			for (int i = 0; i < 10; i++) PlayFromHand(g, "GAME_005");
			c.Hero.Armor = g.Player2.Hero.Armor = 10000;
			g.SetRandomSeed(45);
			PlayFromHand(g, id);
			Assert.Equal(19410, c.Hero.Armor + g.Player2.Hero.Armor);
			Assert.Equal(PlayState.WON, c.PlayState);
		}

		[Theory]
		[InlineData("WON_145")]
		[InlineData("CORE_WON_145")]
		public void StandardPack(string id)
		{
			var g = NewGame();
			var avatar = PlayFromHand(g, id);
			var sets = new[] { CardSet.EMERALD_DREAM, CardSet.THE_LOST_CITY, CardSet.TIME_TRAVEL,
				CardSet.CATACLYSM, CardSet.ESCAPEFROM_VIOLET_HOLD, CardSet.BE };
			var pack = g.IdEntityDic.Values.Where(x => x[GameTag.CREATOR] == avatar.Id && x.Card.Collectible).ToArray();
			Assert.Equal(5, pack.Length);
			Assert.All(pack, x => Assert.Contains(x.Card.Set, sets));
		}

		[Theory]
		[InlineData("JAIL_703")]
		public void Sorry(string id)
		{
			var g = NewGame();
			var m = (Minion)PlayFromHand(g, id);
			Assert.Equal(0, g.Player1[(GameTag)91052]);
			PlayFromHand(g, "CS2_029", m);
			PassRound(g);
			Assert.Equal(1, g.Player1[(GameTag)91052]);
			Assert.Equal(0, g.Player2[(GameTag)91052]);
		}

		[Theory]
		[InlineData("AV_285", 5)]
		[InlineData("TTN_460", 5)]
		[InlineData("TOY_500", 10)]
		[InlineData("VAC_520", 2)]
		[InlineData("CATA_585", 8)]
		[InlineData("REV_369", 6)]
		[InlineData("DED_517", 8)]
		[InlineData("TOY_640", 5)]
		[InlineData("VAC_526", 7)]
		public void Damage(string id, int amount)
		{
			foreach (int bonus in new[] { 0, 1 })
			foreach (int seed in new[] { 1, 2, 3 })
			{
				var g = NewGame(seed: seed);
				var c = g.Player1;
				if (bonus == 1) Board(c, "EX1_012");
				var m = Board(g.Player2, "JAM_030");
				bool targeted = id == "CATA_585" || id == "DED_517" || id == "TOY_640" || id == "VAC_526";
				if (id == "CATA_585") m.Damage = 1;
				int start = m.Damage;
				PlayFromHand(g, id, targeted ? m : null);
				int dealt = m.Damage - start;
				if (id == "TOY_500" && bonus == 1 && c.BoardZone.Count == 0) dealt++;
				Assert.Equal(amount + bonus, dealt);
			}
		}

		[Theory]
		[InlineData("AV_281")]
		[InlineData("RLK_815")]
		public void ConditionalDamage(string id)
		{
			foreach (bool active in new[] { false, true })
			foreach (int bonus in new[] { 0, 1 })
			{
				var g = NewGame();
				if (active && id == "RLK_815") PlayFromHand(g, "CS2_008", Board(g.Player1, "CS2_231"));
				if (bonus == 1) Board(g.Player1, "EX1_012");
				Deck(g.Player1, active ? "AV_285" : "CS2_029");
				PlayFromHand(g, id);
				int extra = !active ? 0 : id == "AV_281" ? 1 : 2;
				Assert.Equal(2 + extra + (active ? 2 : 1) * bonus, g.Player2.Hero.Damage);
			}
		}

		[Theory]
		[InlineData("EDR_482")]
		public void Apple(string id)
		{
			var g = NewGame();
			var c = g.Player1;
			c.Hero.Damage = 15;
			Board(c, "EX1_012");
			PlayFromHand(g, id);
			Assert.Equal(3, c.Hero.Damage);
			PassRound(g);
			Assert.Equal(6, c.Hero.Damage);
			PassRound(g);
			Assert.Equal(9, c.Hero.Damage);
			PassRound(g);
			Assert.Equal(9, c.Hero.Damage);
		}

	}
}
