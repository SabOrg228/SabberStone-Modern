// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using static SabberStoneCoreTest.CardSets.Standard.CardPlayTestHelper;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class WildDeckInteractionTest
	{
		private static Game Start(string code, params string[] band)
		{
			var deck = DeckSerializer.Deserialize(code);
			var cards = deck.GetCards().SelectMany(kv => Enumerable.Repeat(kv.Key, kv.Value)).ToList();
			Assert.Equal(FormatType.FT_WILD, deck.Format);
			Assert.Equal(band.Length == 0 ? 30 : 40, cards.Count);
			var game = new Game(new GameConfig
			{
				RandomSeed = 255130, StartPlayer = 1, FormatType = deck.Format,
				Player1HeroClass = deck.GetHero().Class, Player2HeroClass = CardClass.PRIEST,
				Player1Deck = cards, Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
				Player1DeckRuleChoices = band.Length == 0 ? null : new Dictionary<string, List<Card>>
				{
					["ETC_080"] = band.Select(Cards.FromId).ToList()
				},
				FillDecks = false, Shuffle = false, SkipMulligan = true, Logging = false
			});
			game.StartGame();
			var p = game.Player1;
			if (cards.Any(c => c.Id == "JAIL_504"))
			{
				Assert.Same(game.Player2, game.CurrentPlayer);
				Assert.Single(p.HandZone, c => c.Card.Id == "GAME_005");
				End(game);
			}
			Assert.Same(p, game.CurrentPlayer);
			p.BaseMana = 10;
			// Prepare a known hand from the actual list after start-of-game effects.
			foreach (var card in p.HandZone.ToArray())
			{
				p.HandZone.Remove(card);
				if (card.Card.Id != "GAME_005") p.DeckZone.Add(card);
			}
			return game;
		}

		private static IPlayable Take(Game g, string id)
		{
			var p = g.Player1;
			var card = p.DeckZone.First(c => c.Card.Id == id);
			p.DeckZone.Remove(card);
			p.HandZone.Add(card);
			return card;
		}

		private static void End(Game g) =>
			Assert.True(g.Process(g.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));

		private static void Choose(Game g, int id) =>
			Assert.True(g.Process(g.CurrentPlayer.Options().OfType<ChooseTask>().Single(o => o.Choices.Single() == id)));

		[Fact]
		public void CrowleyDoublesExistingAndNewCannoneersAfterWeaponDamage()
		{
			var g = Start("AAEBAQcIgrACkbwCvuIE69YHstgHp+AHq+AH8OAHC/sP6bADpLYDlaoFtNEF/KgGrcUGpuAHqOAHqeAH++AHAAA=");
			var p = g.Player1;
			var enemy = g.Player2.Hero;
			var hits = new List<int>();
			enemy.TakeDamageTrigger += _ => hits.Add(enemy.Damage);
			var captain = Take(g, "CAP_106");
			var cannon = Take(g, "CAP_103");
			Play(g, Take(g, "CAP_102"));
			Assert.Equal(4, p.HandZone.Count);
			Assert.Equal(2, Count(p.BoardZone, "CAP_107t"));
			Play(g, cannon);
			Attack(g, p.Hero, enemy);
			Assert.Equal(new[] { 3, 4, 5 }, hits);
			End(g);
			Assert.Equal(7, enemy.Damage);
			End(g);
			Play(g, captain);
			Assert.Equal(4, Count(p.BoardZone, "CAP_107t"));
			hits.Clear();
			Attack(g, p.Hero, enemy);
			Assert.Equal(Enumerable.Range(10, 9), hits);
			Assert.Null(p.Hero.Weapon);
			End(g);
			Assert.Equal(26, enemy.Damage);
		}

		[Theory]
		[InlineData(6)]
		[InlineData(7)]
		public void DefileKillsTheBoarFromDinomancer(int prior)
		{
			var g = Start("AAEBAf0GBNftA+WwBN+CB4XrBw38D43HAufLAvjQArW5A9P5A7i4BdP6BYSeBvejBoSZB9a+B9LgBwAA");
			var p = g.Player1;
			var boar = Take(g, "SW_075");
			var occultist = Take(g, "CATA_490");
			var dino = Take(g, "UNG_830");
			var defile = Take(g, "ICC_041");
			for (int i = 0; i < prior; i++) Board(p, "SW_075");
			Play(g, Take(g, "ICC_041"));
			Assert.Empty(p.BoardZone);
			Play(g, occultist);
			Choose(g, boar.Id);
			Assert.Equal(boar.Id, Assert.Single(p.DiscardedEntities));
			Assert.Null(p.Hero.Weapon);
			End(g);
			End(g);
			Play(g, dino);
			// Two Boars and a 2/3/4-health ladder sustain Defile through the 5/5.
			Board(p, "SW_075");
			Board(p, "SW_075");
			foreach (string id in new[] { "CS2_172", "CS2_120", "CS2_147" })
				Board(g.Player2, id);
			Play(g, defile);
			Assert.Empty(g.Player2.BoardZone);
			Assert.Empty(p.BoardZone);
			Assert.Equal(prior + 3, p.GraveyardZone.Count(x => x.Card.Id == "SW_075" && x.Id != boar.Id));
			if (prior == 6)
				Assert.Null(p.Hero.Weapon);
			else
			{
				Assert.Equal("SW_075t", p.Hero.Weapon.Card.Id);
				Assert.Equal((15, 3), (p.Hero.Weapon.AttackDamage, p.Hero.Weapon.Durability));
				Attack(g, p.Hero, g.Player2.Hero);
				Assert.Equal(15, g.Player2.Hero.Damage);
				Assert.Equal(0, g.Player2.BaseMana);
			}
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void OdynStacksArmorWithTheChosenBandSpell(bool blockFirst)
		{
			string[] band = { "BOT_042", "ICC_091", "MAW_032" };
			var g = Start("AAEBAQcQ6awCjs4C9s8Cj84D9tYD5bAEl+8E/cQFpfYFofsF0Z4G7KkGusEGquoGw4MH7o8HDM/nAvmMBIy3BO/OBI7UBMSSBYuUBp+eBo6/BuqnB/yvB5TZBwABA47OAv3EBfT1Av3EBaPvBP3EBQAA", band);
			var p = g.Player1;
			Assert.Equal(40, p.Hero.Health);
			var block = Take(g, "CORE_EX1_606");
			var odyn = Take(g, "TTN_811");
			Play(g, Take(g, "ETC_080"));
			Assert.Equal(band.OrderBy(x => x), ChoiceCards(g).Select(c => c.Id).OrderBy(x => x));
			Choose(g, p.Choice.Choices.Single(id => g.IdEntityDic[id].Card.Id == "BOT_042"));
			var project = Assert.Single(p.HandZone, c => c.Card.Id == "BOT_042");
			Assert.Equal(2, project.Cost);
			End(g);
			End(g);
			Play(g, odyn);
			End(g);
			End(g);
			int size = p.DeckZone.Count;
			Play(g, blockFirst ? block : project);
			Assert.Equal(blockFirst ? (5, 5) : (6, 8), (p.Hero.Armor, p.Hero.AttackDamage));
			Play(g, blockFirst ? project : block);
			Assert.Equal(size - 1, p.DeckZone.Count);
			Assert.Equal((11, 13), (p.Hero.Armor, p.Hero.AttackDamage));
			Assert.Equal(6, g.Player2.Hero.Armor);
			Attack(g, p.Hero, g.Player2.Hero);
			Assert.Equal((0, 7), (g.Player2.Hero.Armor, g.Player2.Hero.Damage));
			End(g);
			End(g);
			Assert.Equal((11, 2), (p.Hero.Armor, p.Hero.AttackDamage));
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void ShadowKeepsDrawDiscountButDoesNotReusePreparation(bool prepare)
		{
			var g = Start("AAEBAaIHCIK0AvPdA+6eBq2nBqCzBsGXB6XYB4jZBwvtAvW7AufdA72ABPefBLezBMGhBd/DBYzWBpCDB8P4BwAA");
			var p = g.Player1;
			var shadow = Take(g, "CORE_RLK_567");
			var spell = Take(g, "TOY_519");
			var prep = Take(g, "CORE_EX1_145");
			var swindle = Take(g, "DMF_515");
			var coin = Take(g, "CFM_630");
			Play(g, Take(g, "TOY_510"));
			Assert.Equal("TOY_510", shadow.Card.Id);
			int digCost = shadow.Cost;
			Play(g, coin);
			Assert.Equal("CFM_630", shadow.Card.Id);
			Assert.Equal(0, shadow.Cost);
			Play(g, swindle);
			Assert.Equal("DMF_515", shadow.Card.Id);
			int swindleCost = shadow.Cost;
			Assert.Equal(4, p.NumCardsDrawnThisTurn);
			Assert.Equal(4, spell.Cost);
			if (prepare)
			{
				Play(g, prep);
				Assert.Equal("CORE_EX1_145", shadow.Card.Id);
				Assert.Equal(2, spell.Cost);
			}
			int before = p.RemainingMana;
			Play(g, spell);
			Assert.Equal(2, p.BoardZone.Count);
			Assert.Equal("TOY_519", shadow.Card.Id);
			int shown = shadow.Cost;
			int mana = p.RemainingMana;
			Play(g, shadow);
			int paid = mana - p.RemainingMana;
			Assert.Equal(4, p.BoardZone.Count);
			Assert.All(p.BoardZone, m => Assert.Equal(4, m.Card.Cost));
			Assert.Equal((1, 2, 4, 4), (digCost, swindleCost, shown, paid));
			Assert.Equal(before - (prepare ? 6 : 8), p.RemainingMana);
		}

		[Fact]
		public void AxeFindsFirstPortalAndFourthDeathReturnsChargingBroxigar()
		{
			var g = Start("AAEBAea5Awz8owOVzQP39gPu7QScmgbungbEuAb8wAaKqgeSqgeTqgfisQcJqbwD8skDztID9fYDivcDn/EG4/EGkr8Hk+gHAAA=");
			var p = g.Player1;
			var original = Assert.Single(p.SetasideZone, x => x.Card.Id == "TIME_020");
			var axe = Take(g, "TIME_020t1");
			// A thin deck guarantees that the next turn draws the shuffled Portal.
			foreach (var c in p.DeckZone.Where(x => x.Card.Id != "TIME_020t2").ToArray())
				p.DeckZone.Remove(c);
			Assert.Single(p.DeckZone);
			Play(g, axe);
			Attack(g, p.Hero, Board(g.Player2, "CS2_171"));
			Assert.Empty(p.DeckZone);
			End(g);
			End(g);
			for (int n = 1; n <= 4; n++)
			{
				var portal = Assert.Single(p.HandZone);
				Assert.Equal($"TIME_020t{n + 1}", portal.Card.Id);
				Assert.Contains(original, p.SetasideZone);
				Play(g, portal);
				var demon = Assert.Single(g.Player2.BoardZone);
				Assert.Equal($"TIME_020t{n + 1}t", demon.Card.Id);
				Assert.Equal((n, 1), (demon.AttackDamage, demon.Health));
				if (n > 1) UseHeroPower(g);
				Attack(g, p.Hero, demon);
				Assert.Empty(g.Player2.BoardZone);
				if (n < 4)
				{
					Assert.Equal($"TIME_020t{n + 2}", Assert.Single(p.DeckZone).Card.Id);
					Assert.Empty(p.HandZone);
					End(g);
					End(g);
				}
			}
			Assert.Empty(p.DeckZone);
			Assert.Same(original, Assert.Single(p.HandZone));
			Assert.DoesNotContain(original, p.SetasideZone);
			Play(g, original);
			Attack(g, (Minion)original, g.Player2.Hero);
			Assert.Equal(12, g.Player2.Hero.Damage);
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void OccultistDiscardsHandAndDukeGetsOneBonus(bool held)
		{
			var g = Start("AAEBAf0GBM4H1LMCj4ID9qEGDbW5A9XRA9DhA5iSBauSBZXKBteXB4SZB6StB8ayB9a+B9m+B8+/BwAA");
			var p = g.Player1;
			var hand = Take(g, "BT_300");
			var duke = (Minion)Take(g, "CATA_493");
			var occultist = Take(g, "CATA_490");
			if (!held)
			{
				p.HandZone.Remove(duke);
				p.DeckZone.Add(duke);
			}
			var drawn = p.DeckZone.Reverse().Take(3).Select(c => c.Id).ToArray();
			Play(g, occultist);
			Choose(g, hand.Id);
			Assert.Equal(1, p.NumDiscardedThisGame);
			Assert.Equal(hand.Id, Assert.Single(p.DiscardedEntities));
			Assert.Equal(drawn, p.HandZone.Skip(held ? 1 : 0).Select(c => c.Id));
			Assert.Contains(duke, p.HandZone);
			Assert.Equal((4, 4), (duke.AttackDamage, duke.Health));
			Play(g, duke);
			Assert.Equal((4, 4), (duke.AttackDamage, duke.Health));
			Assert.Equal(3, p.RemainingMana);
		}
	}
}
