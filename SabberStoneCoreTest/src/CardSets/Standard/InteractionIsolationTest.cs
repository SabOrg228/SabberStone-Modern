// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using static SabberStoneCoreTest.CardSets.Standard.CardPlayTestHelper;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class InteractionIsolationTest
	{
		private static Game Wild(CardClass hero = CardClass.MAGE) =>
			NewGame(hero, format: FormatType.FT_WILD);

		private static void End(Game g) =>
			Assert.True(g.Process(g.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));

		private static void Choose(Game g, int id) =>
			Assert.True(g.Process(g.CurrentPlayer.Options().OfType<ChooseTask>().Single(o => o.Choices.Single() == id)));

		private static string Snapshot(Game g)
		{
			var options = g.CurrentPlayer.Options().Select(o =>
				$"{o.PlayerTaskType}/{o.Source?.Id}/{o.Target?.Id}/{o.ChooseOne}/{(o as PlayCardTask)?.ZonePosition}/" +
				(o is ChooseTask pick ? string.Join(",", pick.Choices) : ""));
			var rng = g.Random.Clone();
			return g.Hash() + "|" + string.Join(";", options) + $"|{rng.Next()}/{rng.Next()}";
		}

		private static void Fork(Game game, Action<Game> before, Action<Game> act, Action<Game> after)
		{
			before(game);
			string initial = Snapshot(game);
			var left = game.Clone(resetRandomSeed: false);
			var right = game.Clone(resetRandomSeed: false);
			foreach (var copy in new[] { left, right })
			{
				before(copy);
				Assert.Equal(initial, Snapshot(copy));
			}
			var tracked = game.Clone(resetRandomSeed: false, history: true);
			act(tracked);
			after(tracked);
			act(left);
			after(left);
			string result = Snapshot(left);
			before(game);
			before(right);
			Assert.Equal(initial, Snapshot(game));
			Assert.Equal(initial, Snapshot(right));
			act(right);
			after(right);
			Assert.Equal(result, Snapshot(right));
			Assert.Equal(result, Snapshot(left));
			before(game);
			Assert.Equal(initial, Snapshot(game));
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void NaturalDrawThenPlayKeepsDiscardBonusOnce(bool discard)
		{
			var game = Wild(CardClass.WARLOCK);
			int id = Deck(game.Player1, "CATA_493").Single().Id;
			if (discard)
			{
				var card = Hand(game, "CS2_182");
				PlayFromHand(game, "CATA_490");
				Choose(game, card.Id);
			}
			End(game);
			int count = discard ? 1 : 0;
			int stats = discard ? 4 : 2;
			Fork(game, g =>
			{
				Assert.Equal(count, g.Player1.NumDiscardedThisGame);
				Assert.Equal(id, g.Player1.DeckZone.TopCard.Id);
				Assert.Empty(g.Player1.HandZone);
			}, g =>
			{
				End(g);
				var duke = (Minion)Assert.Single(g.Player1.HandZone);
				Assert.Equal(id, duke.Id);
				Assert.Empty(g.Player1.DeckZone);
				Assert.Equal((stats, stats), (duke.AttackDamage, duke.Health));
				Assert.Equal(count, duke.AppliedEnchantments?.Count(e => e.Card.Id == "CATA_493e") ?? 0);
				Play(g, duke);
			}, g =>
			{
				var duke = (Minion)g.IdEntityDic[id];
				Assert.Contains(duke, g.Player1.BoardZone);
				Assert.Empty(g.Player1.HandZone);
				Assert.Equal((stats, stats), (duke.AttackDamage, duke.Health));
				Assert.Equal(6, g.Player1.RemainingMana);
			});
		}

		[Fact]
		public void DiscardChoiceGrowsOnlyTheLocalDuke()
		{
			var game = Wild(CardClass.WARLOCK);
			int id = Hand(game, "CATA_493").Id;
			int other = Hand(game, "CS2_182").Id;
			PlayFromHand(game, "CATA_490");
			void Check(Game g, int n)
			{
				var duke = (Minion)g.IdEntityDic[id];
				Assert.Equal(n, g.Player1.NumDiscardedThisGame);
				Assert.Equal((2 + 2 * n, 2 + 2 * n), (duke.AttackDamage, duke.Health));
				Assert.Equal(2 - n, g.Player1.HandZone.Count);
			}
			Fork(game, g => Check(g, 0), g => Choose(g, other), g => Check(g, 1));
		}

		[Fact]
		public void SilencingAuraRemovesOnlyLocalBonus()
		{
			var game = Wild();
			int id = Board(game.Player1, "CS2_182").Id;
			PlayFromHand(game, "CS2_222");
			void Check(Game g, int attack, int hp)
			{
				var m = (Minion)g.IdEntityDic[id];
				Assert.Equal((attack, hp), (m.AttackDamage, m.Health));
			}
			Fork(game, g => Check(g, 5, 6),
				g => PlayFromHand(g, "EX1_332", g.Player1.BoardZone.Single(m => m.Card.Id == "CS2_222")),
				g => Check(g, 4, 5));
		}

		[Fact]
		public void CounterspellConsumesOnlyLocalSecret()
		{
			var game = Wild();
			PlayFromHand(game, "EX1_287");
			End(game);
			Clear(game.Player2.HandZone);
			int id = Hand(game, "CS2_029", game.Player2).Id;
			Fork(game, g => Assert.Single(g.Player1.SecretZone),
				g => Play(g, g.IdEntityDic[id], g.Player1.Hero), g =>
				{
					Assert.Empty(g.Player1.SecretZone);
					Assert.Equal(30, g.Player1.Hero.Health);
					Assert.Equal(6, g.Player2.RemainingMana);
				});
		}

		[Fact]
		public void SidequestCountsOnlyLocalMana()
		{
			var game = Wild();
			int id = PlayFromHand(game, "DRG_323").Id;
			Fork(game, g => Assert.Equal(0, ((Spell)g.IdEntityDic[id]).QuestProgress),
				g => PlayFromHand(g, "CS2_029", g.Player2.Hero),
				g => Assert.Equal(4, ((Spell)g.IdEntityDic[id]).QuestProgress));
		}

		[Fact]
		public void ShadowTransformsOnlyInCastingBranch()
		{
			var game = Wild(CardClass.ROGUE);
			int id = Hand(game, "CORE_RLK_567").Id;
			PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Fork(game, g => Assert.Equal("CS2_008", g.IdEntityDic[id].Card.Id),
				g => PlayFromHand(g, "CS2_029", g.Player2.Hero),
				g => Assert.Equal("CS2_029", g.IdEntityDic[id].Card.Id));
		}

		[Fact]
		public void PendingDiscoverKeepsOffersAndResolvesOnce()
		{
			var game = Wild(CardClass.PALADIN);
			PlayFromHand(game, "TSC_069", Board(game.Player1, "CS2_120"));
			var ids = game.Player1.Choice.Choices.ToArray();
			Assert.Equal(3, ids.Select(i => game.IdEntityDic[i].Card.Id).Distinct().Count());
			Assert.Equal(3, ids.Length);
			var pool = Cards.FormatTypeCards(FormatType.FT_WILD)
				.Where(c => c.Type == CardType.MINION && c.IsRace(Race.BEAST) && Cards.IsClassOrNeutral(c, CardClass.PALADIN))
				.Select(c => c.Id).ToHashSet();
			Assert.All(ids, i => Assert.Contains(game.IdEntityDic[i].Card.Id, pool));
			string selected = game.IdEntityDic[ids[1]].Card.Id;
			Fork(game, g => Assert.Equal(ids, g.Player1.Choice.Choices), g => Choose(g, ids[1]), g =>
			{
				Assert.Null(g.Player1.Choice);
				Assert.Equal(selected, Assert.Single(g.Player1.HandZone).Card.Id);
			});
		}

		[Fact]
		public void DelayedDoomsayerClearsOnlyLocalBoard()
		{
			var game = Wild();
			PlayFromHand(game, "NEW1_021");
			End(game);
			Board(game.Player2, "CS2_182");
			Fork(game, g =>
			{
				Assert.Single(g.Player1.BoardZone);
				Assert.Single(g.Player2.BoardZone);
			}, End, g =>
			{
				Assert.Empty(g.Player1.BoardZone);
				Assert.Empty(g.Player2.BoardZone);
			});
		}

		[Fact]
		public void MissilesConsumeRandomnessOnlyInCastingBranch()
		{
			var game = Wild();
			int id = Board(game.Player2, "CS2_182").Id;
			int next = game.Random.Clone().Next();
			Fork(game, g => Assert.Equal(next, g.Random.Clone().Next()),
				g => PlayFromHand(g, "EX1_277"), g =>
				{
					Assert.NotEqual(next, g.Random.Clone().Next());
					Assert.Equal(32, g.Player2.Hero.Health + ((Minion)g.IdEntityDic[id]).Health);
				});
		}

		[Theory]
		[InlineData(true, 4)]
		[InlineData(false, 0)]
		public void VendorBattlecryRequiresPlay(bool play, int armor)
		{
			var game = Wild();
			var vendor = Hand(game, "YOP_032");
			if (play)
				Play(game, vendor);
			else
				PlayFromHand(game, "GVG_029");
			Assert.Empty(game.Player1.HandZone);
			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "YOP_032");
			Assert.Equal((armor, armor), (game.Player1.Hero.Armor, game.Player2.Hero.Armor));
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void CopiedDeathrattleSurvivesOnlyWithoutPolymorph(bool transform)
		{
			var game = Wild();
			var source = Board(game.Player1, "EX1_096");
			PlayFromHand(game, "EX1_564", source);
			var copy = game.Player1.BoardZone.Single(m => m.Id != source.Id);
			Assert.Equal(source.Card.Id, copy.Card.Id);
			if (transform)
				PlayFromHand(game, "CS2_022", copy);
			var victim = game.Player1.BoardZone.Single(m => m.Id != source.Id);
			Assert.Equal(transform ? "CS2_tk1" : "EX1_096", victim.Card.Id);
			Deck(game.Player1, "CS2_182");
			PlayFromHand(game, "CS2_008", victim);
			Assert.Same(source, Assert.Single(game.Player1.BoardZone));
			Assert.Equal(transform ? 0 : 1, game.Player1.HandZone.Count);
			Assert.Equal(transform ? 1 : 0, game.Player1.DeckZone.Count);
		}

		[Theory]
		[InlineData("FP1_002", "FP1_002t", false, 0, 2, 1)]
		[InlineData("FP1_002", "FP1_002t", false, 5, 2, 0)]
		[InlineData("FP1_002", "FP1_002t", true, 5, 1, 1)]
		[InlineData("OG_216", "OG_216a", false, 0, 2, 1)]
		[InlineData("OG_216", "OG_216a", false, 5, 2, 0)]
		[InlineData("OG_216", "OG_216a", true, 5, 1, 1)]
		[InlineData("EX1_534", "EX1_534t", false, 0, 2, 1)]
		[InlineData("VAN_EX1_534", "EX1_534t", false, 0, 2, 1)]
		[InlineData("EX1_534", "EX1_534t", false, 5, 2, 0)]
		[InlineData("VAN_EX1_534", "EX1_534t", false, 5, 2, 0)]
		[InlineData("EX1_534", "EX1_534t", true, 5, 1, 1)]
		[InlineData("VAN_EX1_534", "EX1_534t", true, 5, 1, 1)]
		public void DeathrattlesUseFreedSlotsInPlayOrder(string pair, string token, bool golemFirst,
			int survivors, int tokens, int golems)
		{
			var game = Wild(CardClass.WARLOCK);
			for (int i = 0; i < survivors; i++)
				Board(game.Player1, "CS2_182");
			var a = PlayFromHand(game, golemFirst ? "EX1_556" : pair);
			var b = PlayFromHand(game, golemFirst ? pair : "EX1_556");
			End(game);
			End(game);
			if (pair == "EX1_534" || pair == "VAN_EX1_534")
			{
				var lion = (Minion)(golemFirst ? b : a);
				PlayFromHand(game, "CS2_008", lion);
				PlayFromHand(game, "CS2_008", lion);
			}
			PlayFromHand(game, "CS2_062");
			var c = game.Player1;
			Assert.Contains(a, c.GraveyardZone);
			Assert.Contains(b, c.GraveyardZone);
			Assert.Equal(survivors + tokens + golems, c.BoardZone.Count);
			Assert.Equal(tokens, c.BoardZone.Count(m => m.Card.Id == token));
			Assert.Equal(golems, c.BoardZone.Count(m => m.Card.Id == "skele21"));
		}

		[Theory]
		[InlineData(false, 1)]
		[InlineData(true, 0)]
		public void ApprenticeAndPreparationChargeDisplayedCost(bool prepare, int cost)
		{
			var game = Wild(CardClass.ROGUE);
			var spell = Hand(game, "CS2_024");
			var next = Hand(game, "CS2_024");
			Assert.Equal(2, spell.Cost);
			PlayFromHand(game, "EX1_608");
			if (prepare)
				PlayFromHand(game, "EX1_145");
			Assert.Equal(cost, spell.Cost);
			int mana = game.Player1.RemainingMana;
			Play(game, spell, game.Player2.Hero);
			Assert.Equal(mana - cost, game.Player1.RemainingMana);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(1, next.Cost);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void ShadowMadnessReturnsOnlyLivingTarget(bool kill)
		{
			var game = Wild(CardClass.PRIEST);
			var target = Board(game.Player2, "EX1_096");
			Deck(game.Player1, "CS2_182");
			PlayFromHand(game, "EX1_334", target);
			Assert.Same(game.Player1, target.Controller);
			Assert.Empty(game.Player2.BoardZone);
			if (kill)
				PlayFromHand(game, "CS2_008", target);
			End(game);
			Assert.Empty(game.Player1.BoardZone);
			if (kill)
			{
				Assert.Empty(game.Player2.BoardZone);
				Assert.Equal("CS2_182", Assert.Single(game.Player1.HandZone).Card.Id);
			}
			else
			{
				Assert.Same(target, Assert.Single(game.Player2.BoardZone));
				Assert.Same(game.Player2, target.Controller);
				Assert.Empty(game.Player1.HandZone);
			}
		}

		[Fact]
		public void AmalgamHasNoDiscoverWithoutMinionType()
		{
			var game = Wild(CardClass.PALADIN);
			PlayFromHand(game, "TSC_069", Board(game.Player1, "CS2_182"));
			Assert.Null(game.Player1.Choice);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(2, game.Player1.BoardZone.Count);
		}

		[Theory]
		[InlineData(8, false)]
		[InlineData(9, true)]
		public void IntellectDrawsInOrderAndBurnsOnlyOverflow(int fillers, bool burn)
		{
			var game = Wild();
			var c = game.Player1;
			for (int i = 0; i < fillers; i++)
				Hand(game, "CS2_182");
			var cards = Deck(c, "EX1_096", "CS2_120");
			PlayFromHand(game, "CS2_023");
			Assert.Empty(c.DeckZone);
			Assert.Equal(10, c.HandZone.Count);
			Assert.Contains(cards[1], c.HandZone);
			Assert.Equal(!burn, c.HandZone.Contains(cards[0]));
			Assert.Equal(burn, c.GraveyardZone.Contains(cards[0]));
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void SilenceStripsBuffButKeepsExternalAura(bool buff)
		{
			var game = Wild();
			var target = Board(game.Player1, "CS2_182");
			PlayFromHand(game, "CS2_222");
			if (buff)
				PlayFromHand(game, "CS2_087", target);
			Assert.Equal(buff ? 8 : 5, target.AttackDamage);
			PlayFromHand(game, "EX1_332", target);
			Assert.Equal((5, 6), (target.AttackDamage, target.Health));
			Assert.True(target.IsSilenced);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void SolarEclipseNeverRedirectsDamageAfterLethal(bool lethal)
		{
			var game = Wild(CardClass.DRUID);
			var target = Board(game.Player2, lethal ? "CS2_231" : "CS2_182");
			PlayFromHand(game, "DMF_058");
			PlayFromHand(game, "CS2_008", target);
			if (lethal)
				Assert.Empty(game.Player2.BoardZone);
			else
				Assert.Equal(3, target.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(29, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void DummyCanHitOnlyTokensAlreadySummonedByEarlierDeathrattles(bool dummyFirst)
		{
			var game = Wild(CardClass.WARRIOR);
			PlayFromHand(game, dummyFirst ? "TOY_606" : "EX1_556");
			End(game);
			PlayFromHand(game, dummyFirst ? "EX1_556" : "TOY_606");
			End(game);
			PlayFromHand(game, "EX1_312");
			var owner = dummyFirst ? game.Player2 : game.Player1;
			var opponent = dummyFirst ? game.Player1 : game.Player2;
			Assert.Empty(opponent.BoardZone);
			if (dummyFirst)
				Assert.Equal("skele21", Assert.Single(owner.BoardZone).Card.Id);
			else
				Assert.Empty(owner.BoardZone);
			Assert.Equal((30, 30), (owner.Hero.Health, opponent.Hero.Health));
		}

		[Fact]
		public void QuestProgressStaysLocalToTheSummoningBranch()
		{
			var game = Wild(CardClass.PRIEST);
			int id = PlayFromHand(game, "UNG_940").Id;
			int minion = Hand(game, "EX1_096").Id;
			Fork(game, g => Assert.Equal(0, ((Spell)g.IdEntityDic[id]).QuestProgress),
				g => Play(g, g.IdEntityDic[minion]),
				g => Assert.Equal(1, ((Spell)g.IdEntityDic[id]).QuestProgress));
		}

		[Theory]
		[InlineData("YOD_033", 6)]
		[InlineData("VAC_524", 5)]
		public void TemporaryCostChangesChargeExactlyOnce(string effect, int expected)
		{
			var game = Wild();
			Clear(game.Player2.HandZone);
			string id = effect == "YOD_033" ? "YOP_032" : "CS2_029";
			var first = Hand(game, id, game.Player2);
			var second = Hand(game, id, game.Player2);
			int original = first.Cost;
			PlayFromHand(game, effect);
			End(game);
			Assert.Equal(expected, first.Cost);
			Play(game, first, id == "CS2_029" ? game.Player1.Hero : null);
			Assert.Equal(10 - expected, game.Player2.RemainingMana);
			End(game);
			End(game);
			Assert.Equal(original, second.Cost);
		}

		[Fact]
		public void DummyReselectsAfterLethalAndStopsAtEightDamage()
		{
			var game = Wild(CardClass.WARRIOR);
			var first = Board(game.Player2, "CS2_182");
			var second = Board(game.Player2, "CS2_182");
			var dummy = (Minion)PlayFromHand(game, "TOY_606");
			PlayFromHand(game, "EX1_161", dummy);
			Assert.Equal(8, first.Damage + second.Damage);
			Assert.Equal(2, game.Player2.BoardZone.Sum(m => m.Health));
			Assert.Equal(30, game.Player2.Hero.Health);
		}
	}
}
