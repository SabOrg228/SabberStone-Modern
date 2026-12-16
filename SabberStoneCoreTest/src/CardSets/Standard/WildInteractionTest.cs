// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;
using static SabberStoneCoreTest.CardSets.Standard.CardPlayTestHelper;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class WildInteractionTest
	{

		[Theory]
		[InlineData("BE_183")]
		[InlineData("JAIL_445")]
		[InlineData("JAIL_881")]
		public void SplitDamage(string id)
		{
			foreach (bool bonus in new[] { false, true })
			foreach (bool death in new[] { false, true })
			{
				var g = NewGame();
				if (death) PlayFromHand(g, "CS2_008", Board(g.Player1, "CS2_231"));
				if (bonus) Board(g.Player1, "EX1_012");
				PlayFromHand(g, id);
				int damage = id == "BE_183" ? 8 : id == "JAIL_881" ? 4 : 3;
				if (bonus) damage++;
				if (id == "JAIL_445" && death) damage *= 2;
				Assert.Equal(damage, g.Player2.Hero.Damage);
			}
		}

		[Theory]
		[InlineData("EX1_350")]
		[InlineData("VAN_EX1_350")]
		[InlineData("GIL_646")]
		public void HeroPowerMultiplier(string id)
		{
			foreach (var cls in new[] { CardClass.MAGE, CardClass.PRIEST })
			{
				var g = NewGame(cls);
				var c = g.Player1;
				c.Hero.Damage = 8;
				PlayFromHand(g, id);
				UseHeroPower(g, c.Hero);
				Assert.Equal(cls == CardClass.MAGE ? 10 : 4, c.Hero.Damage);
				PlayFromHand(g, "CS2_008", g.Player2.Hero);
				Assert.Equal(id == "GIL_646" ? 1 : 2, g.Player2.Hero.Damage);
			}
		}

		[Theory]
		[InlineData("DAL_799")]
		[InlineData("TRL_545")]
		public void HealingThreshold(string id)
		{
			int threshold = id == "DAL_799" ? 5 : 10;
			foreach (int healed in new[] { threshold - 1, threshold })
			{
				var g = NewGame();
				var c = g.Player1;
				c.Hero.Damage = healed;
				PlayFromHand(g, "CS2_007", c.Hero);
				PassRound(g);
				if (threshold == 10) PlayFromHand(g, "CS2_007", c.Hero);
				Assert.Equal(0, c.Hero.Damage);
				var m = (Minion)PlayFromHand(g, id);
				Assert.Equal(healed, c.AmountHealedThisGame);
				bool active = healed == threshold;
				Assert.Equal(active && threshold == 5 ? 2 : 1, Count(c.BoardZone, id));
				Assert.Equal(active && threshold == 10, m.HasTaunt);
				Assert.Equal(m.HasTaunt ? 8 : 4, m.AttackDamage);
				Assert.Equal(m.AttackDamage, m.Health);
			}
		}

		[Theory]
		[InlineData("NEW1_030")]
		[InlineData("VAN_NEW1_030")]
		public void DeathwingSurvives(string id)
		{
			var g = NewGame();
			Board(g.Player1, "CS2_182");
			Board(g.Player2, "CS2_182");
			Hand(g, "CS2_120");
			var dragon = PlayFromHand(g, id);
			Assert.Empty(g.Player1.HandZone);
			Assert.Empty(g.Player2.BoardZone);
			Assert.Same(dragon, Assert.Single(g.Player1.BoardZone));
		}

		[Theory]
		[InlineData("TRL_522")]
		[InlineData("ULD_170")]
		public void HeroOrMinionTarget(string id)
		{
			foreach (bool active in new[] { false, true })
			{
				var g = NewGame();
				var enemy = Board(g.Player2, "CS2_182");
				if (id == "TRL_522")
				{
					PlayFromHand(g, "CS2_008", g.Player1.Hero);
					if (active) PlayFromHand(g, "CS2_008", g.Player1.Hero);
				}
				else Board(g.Player1, active ? "DAL_613" : "CS2_120");
				var card = Hand(g, id);
				Assert.Equal(active, PlayOption(g, card, g.Player2.Hero) != null);
				Play(g, card, active ? enemy : null);
				Assert.Equal(active ? id == "ULD_170" ? 3 : 2 : 0, enemy.Damage);
				Assert.Equal(0, g.Player2.Hero.Damage);
			}
		}

		[Theory]
		[InlineData("ULD_162")]
		public void Recruiter(string id)
		{
			foreach (bool active in new[] { false, true })
			{
				var g = NewGame();
				var c = g.Player1;
				var other = Board(c, "CS2_182");
				var lackey = active ? Board(c, "DAL_613") : null;
				var card = Hand(g, id);
				Assert.Null(PlayOption(g, card, other));
				Assert.Null(PlayOption(g, card, Board(g.Player2, "DAL_613")));
				Play(g, card, lackey);
				Assert.Equal(0, Count(c.BoardZone, "DAL_613"));
				Assert.Equal(active ? 1 : 0, Count(c.BoardZone, "ULD_162t"));
			}
		}

		[Theory]
		[InlineData("UNG_022")]
		public void CopyOpponent(string id)
		{
			var g = NewGame();
			var enemy = Board(g.Player2, "CS2_182");
			PlayFromHand(g, id, enemy);
			var copy = g.Player1.BoardZone.Single(m => m.Card.Id == enemy.Card.Id);
			Assert.Equal(1, copy.AttackDamage);
			Assert.Equal(1, copy.Health);
			Assert.Equal(5, enemy.Health);
		}

		[Theory]
		[InlineData("LOOT_008")]
		public void DeckOwner(string id)
		{
			var g = NewGame();
			Deck(g.Player1, "CS2_171");
			Deck(g.Player2, "CS2_120");
			Board(g.Player1, "CS2_182");
			Board(g.Player2, "CS2_172");
			PlayFromHand(g, id);
			Assert.Empty(g.Player1.BoardZone);
			Assert.Empty(g.Player2.BoardZone);
			Assert.Single(g.Player1.DeckZone);
			Assert.Equal(3, g.Player2.DeckZone.Count);
			Assert.All(g.Player2.DeckZone, p => Assert.Same(g.Player2, p.Controller));
		}

		[Theory]
		[InlineData("LOOT_364")]
		public void Armor(string id)
		{
			var g = NewGame();
			var friend = Board(g.Player1, "CS2_182");
			var enemy = Board(g.Player2, "CS2_182");
			g.Player1.Hero.Armor = 3;
			PlayFromHand(g, id);
			Assert.Equal(0, g.Player1.Hero.Armor);
			Assert.Equal(3, friend.Damage);
			Assert.Equal(3, enemy.Damage);
		}

		[Theory]
		[InlineData("WON_049")]
		public void Coliseum(string id)
		{
			var g = NewGame();
			var a = Board(g.Player1, "CS2_182");
			Board(g.Player1, "CS2_120");
			Board(g.Player2, "CS2_120");
			var b = Board(g.Player2, "CS2_182");
			PlayFromHand(g, id);
			Assert.Same(a, Assert.Single(g.Player1.BoardZone));
			Assert.Same(b, Assert.Single(g.Player2.BoardZone));
		}

		[Theory]
		[InlineData("DRG_074")]
		public void TemporaryStealth(string id)
		{
			var g = NewGame();
			var mech = Board(g.Player1, "GVG_085");
			var yeti = Board(g.Player1, "CS2_182");
			PlayFromHand(g, id);
			EndTurn(g);
			Assert.True(mech.HasStealth);
			Assert.False(yeti.HasStealth);
			EndTurn(g);
			Assert.False(mech.HasStealth);
		}

		[Theory]
		[InlineData("ULD_239")]
		public void FlameWard(string id)
		{
			var g = NewGame();
			var attacker = Board(g.Player2, "CS2_172");
			var other = Board(g.Player2, "CS2_182");
			PlayFromHand(g, id);
			EndTurn(g);
			Attack(g, attacker, g.Player1.Hero);
			Assert.Equal(3, g.Player1.Hero.Damage);
			Assert.Equal(3, other.Damage);
			Assert.Single(g.Player2.BoardZone);
			Assert.Empty(g.Player1.SecretZone);
		}

		[Theory]
		[InlineData("ULD_173")]
		public void Overload(string id)
		{
			var g = NewGame();
			var m = Board(g.Player1, "CS2_182");
			PlayFromHand(g, id);
			Assert.Equal(4, m.AttackDamage);
			PlayFromHand(g, "EX1_238", g.Player2.Hero);
			Assert.Equal(6, m.AttackDamage);
			Assert.Equal(2, g.Player1.BoardZone.Single(x => x.Card.Id == id).AttackDamage);
			PassRound(g);
			Assert.Equal(6, m.AttackDamage);
			PassRound(g);
			Assert.Equal(4, m.AttackDamage);
		}

		[Theory]
		[InlineData("TRL_341")]
		public void TransformTreants(string id)
		{
			var g = NewGame();
			PlayFromHand(g, "BOT_420");
			PlayFromHand(g, id);
			Assert.Equal(2, Count(g.Player1.BoardZone, "TRL_341t"));
			Assert.All(g.Player1.BoardZone.Where(m => m.Card.Id == "TRL_341t"), m =>
			{
				Assert.Equal(5, m.AttackDamage);
				Assert.Equal(5, m.Health);
			});
		}

		[Theory]
		[InlineData("TLC_522")]
		public void FanOfKnives(string id)
		{
			foreach (bool combo in new[] { false, true })
			{
				var g = NewGame();
				var enemy = Board(g.Player2, "CS2_182");
				Deck(g.Player1, "CS2_120", "CS2_172");
				if (combo) PlayFromHand(g, "CS2_231");
				PlayFromHand(g, id);
				Assert.Equal(combo ? 2 : 1, enemy.Damage);
				Assert.Equal(combo ? 2 : 1, g.Player1.HandZone.Count);
			}
		}

		[Theory]
		[InlineData("LOOT_521")]
		public void RecruitMissingGroups(string id)
		{
			var g = NewGame();
			Deck(g.Player1, "CS2_182", "CS2_172");
			PlayFromHand(g, id);
			Assert.Equal(1, Count(g.Player1.BoardZone, "CS2_172"));
			Assert.Equal("CS2_182", Assert.Single(g.Player1.DeckZone).Card.Id);
		}

		[Theory]
		[InlineData("DRG_208")]
		public void Valdris(string id)
		{
			var g = NewGame();
			var c = g.Player1;
			for (int i = 0; i < 8; i++) Hand(g, "CS2_120");
			Deck(c, "CS2_171", "CS2_171", "CS2_171", "CS2_171");
			PlayFromHand(g, id);
			Assert.Equal(12, c.HandZone.Count);
			Assert.Equal(4, Count(c.HandZone, "CS2_171"));
		}

		[Theory]
		[InlineData("KAR_070")]
		public void Peddler(string id)
		{
			var g = NewGame(CardClass.ROGUE);
			var neutral = Hand(g, "EX1_284");
			var spell = Hand(g, "CS2_029");
			PlayFromHand(g, id);
			Assert.Equal(5, neutral.Cost);
			Assert.Equal(2, spell.Cost);
		}

		[Theory]
		[InlineData("DRG_322")]
		public void Dragoncaster(string id)
		{
			var g = NewGame();
			var dragon = Hand(g, "EX1_284");
			var first = Hand(g, "CS2_029");
			var second = Hand(g, "CS2_029");
			PlayFromHand(g, id);
			Assert.Equal(5, dragon.Cost);
			Assert.Equal(0, first.Cost);
			Play(g, first, g.Player2.Hero);
			Assert.Equal(4, second.Cost);
			var next = NewGame();
			Hand(next, "EX1_284");
			var unused = Hand(next, "CS2_029");
			PlayFromHand(next, id);
			PassRound(next);
			Assert.Equal(4, unused.Cost);
		}

		[Theory]
		[InlineData("BRM_018")]
		public void Consort(string id)
		{
			var g = NewGame();
			var dragon = Hand(g, "EX1_284");
			var next = Hand(g, "EX1_572");
			var consort = (Minion)PlayFromHand(g, id);
			PlayFromHand(g, "CS2_029", consort);
			Assert.Equal(3, dragon.Cost);
			PassRound(g);
			Play(g, dragon);
			Assert.Equal(7, g.Player1.RemainingMana);
			Assert.Equal(9, next.Cost);
		}

		[Theory]
		[InlineData("BOT_558")]
		public void TestSubject(string id)
		{
			var g = NewGame();
			Deck(g.Player1, "CS2_182");
			var m = (Minion)PlayFromHand(g, id);
			PlayFromHand(g, "CS2_009", m);
			PlayFromHand(g, "CS2_009", Board(g.Player1, "CS2_120"));
			PlayFromHand(g, "CS2_009", m);
			EndTurn(g);
			Play(g, Hand(g, "CS2_076", g.Player2), m);
			Assert.DoesNotContain(m, g.Player1.BoardZone);
			Assert.Empty(g.Player1.HandZone);
			Assert.Equal(2, Count(g.Player1.DeckZone, "CS2_009"));
			Assert.Equal(0, Count(g.Player1.DeckZone, "CS2_076"));
		}

		[Theory]
		[InlineData("UNG_851")]
		public void SingletonPack(string id)
		{
			foreach (bool singleton in new[] { false, true })
			{
				var g = NewGame();
				Deck(g.Player1, "CS2_182", singleton ? "CS2_120" : "CS2_182");
				PlayFromHand(g, id);
				Assert.Equal(singleton ? 1 : 0, Count(g.Player1.HandZone, "UNG_851t1"));
				Assert.Equal(singleton ? 0 : 1, Count(g.Player1.DeckZone, "UNG_851t1"));
			}
		}

		[Theory]
		[InlineData("DAL_565")]
		[InlineData("DAL_582")]
		[InlineData("DRG_320")]
		public void Portals(string id)
		{
			var g = NewGame();
			var c = g.Player1;
			ClearDeck(c);
			PlayFromHand(g, id);
			string token = id == "DRG_320" ? "DRG_320t" : "DAL_582t";
			Assert.Equal(id == "DRG_320" ? 7 : 3, Count(c.DeckZone, token));
			Deck(c, "CS2_182", token, token);
			PassRound(g);
			Assert.Equal("CS2_182", Assert.Single(c.HandZone).Card.Id);
			Assert.Empty(c.DeckZone);
			Assert.Equal(3, c.BoardZone.Count);
			Assert.All(c.BoardZone.Where(m => m.Card.Id != id), m =>
			{
				if (id == "DRG_320") Assert.True(m.Card.IsRace(Race.DRAGON));
				else Assert.Equal("DAL_582t2", m.Card.Id);
			});
		}

		[Theory]
		[InlineData("ULD_178")]
		[InlineData("CORE_ULD_178")]
		public void Siamat(string id)
		{
			var g = NewGame();
			var m = (Minion)PlayFromHand(g, id);
			var first = ChoiceCards(g);
			Assert.Equal(4, first.Length);
			Pick(g, System.Array.FindIndex(first, p => p.Id == "ULD_178a2"));
			var second = ChoiceCards(g);
			Assert.Equal(3, second.Length);
			Assert.DoesNotContain(second, p => p.Id == "ULD_178a2");
			Pick(g, System.Array.FindIndex(second, p => p.Id == "ULD_178a3"));
			Assert.True(m.HasDivineShield);
			Assert.True(m.HasTaunt);
		}

		[Theory]
		[InlineData("TOY_643")]
		public void Outcast(string id)
		{
			var g = NewGame(format: FormatType.FT_WILD);
			PlayFromHand(g, id);
			for (int i = 0; i < 2; i++)
			{
				var cards = ChoiceCards(g);
				Assert.Equal(3, cards.Select(p => p.Id).Distinct().Count());
				Assert.All(cards, p => Assert.True(p.IsRace(Race.DEMON)));
				Pick(g);
				Assert.Equal(i + 1, g.Player1.HandZone.Count);
			}
			Assert.Null(g.Player1.Choice);
		}

		[Theory]
		[InlineData("BOT_402")]
		public void Secrets(string id)
		{
			foreach (var cls in new[] { CardClass.ROGUE, CardClass.WARRIOR })
			{
				var g = NewGame(cls, format: FormatType.FT_WILD);
				PlayFromHand(g, id);
				var choices = ChoiceCards(g);
				Assert.Equal(3, choices.Length);
				Assert.All(choices, p => Assert.Equal(cls == CardClass.ROGUE ? cls : CardClass.HUNTER, p.Class));
				Pick(g);
			}
		}

		[Theory]
		[InlineData("LOE_076")]
		public void Finley(string id)
		{
			for (int seed = 1; seed <= 32; seed++)
			{
				var g = NewGame(seed: seed, format: FormatType.FT_WILD);
				PlayFromHand(g, id);
				Assert.DoesNotContain(ChoiceCards(g), p => p.Id == g.Player1.Hero.HeroPower.Card.Id);
				Pick(g);
			}
		}

		[Theory]
		[InlineData("TRL_156")]
		public void StolenSteel(string id)
		{
			for (int seed = 1; seed <= 64; seed++)
			{
				var g = FixtureGameBuilder.NewGame(CardClass.ROGUE, seed: seed);
				Assert.Equal(CardClass.ROGUE, g.CurrentPlayer.HeroClass);
				PlayFromHand(g, id);
				Assert.All(ChoiceCards(g), p =>
				{
					Assert.Equal(CardType.WEAPON, p.Type);
					Assert.NotEqual(CardClass.NEUTRAL, p.Class);
					Assert.NotEqual(CardClass.ROGUE, p.Class);
				});
				Pick(g);
			}
		}

		[Theory]
		[InlineData("OG_087")]
		[InlineData("WON_036")]
		public void ExpensiveSpell(string id)
		{
			var g = NewGame(seed: 7, format: FormatType.FT_WILD);
			PlayFromHand(g, id);
			var spell = g.Player1.GraveyardZone.OfType<Spell>().OrderBy(p => p.Id).First();
			Assert.True(spell.Card.Cost >= 5, spell.Card.Id);
		}
	}
}
