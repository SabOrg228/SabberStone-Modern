// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Tests nine Excavate treasures (WW_001t3, WW_001t9,
	/// WW_001t14, WW_001t16, WW_001t23, WW_001t24, WW_001t27, DEEP_999t3, DEEP_999t5). Every effect goes through the
	/// public path: Options() -> PLAY_CARD -> Game.Process (and ChooseTask for Discover). The pools are the full native
	/// pool of the format (Wild here); they are never narrowed.
	/// </summary>
	public class ExcavateTreasureTest
	{
		private static Game NewGame() => FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);

		// ---------------- WW_001t3 / WW_001t9 / WW_001t14: Discover an N-Cost card, it costs (0) ----------------

		[Theory]
		[InlineData("WW_001t3", 2)]
		[InlineData("WW_001t9", 3)]
		[InlineData("WW_001t14", 5)]
		public void DiscoverTreasure_OffersCardsOfThatCost_PickedOneCostsZero(string id, int cost)
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, id);

			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card => Assert.Equal(cost, card.Cost));

			IPlayable picked = CardPlayTestHelper.Pick(game, 1);
			Assert.Null(game.Player1.Choice);
			Assert.IsType<HandZone>(picked.Zone);
			Assert.Equal(cost, picked.Card.Cost);
			Assert.Equal(0, picked.Cost);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- WW_001t16 Living Stone ----------------

		[Fact]
		public void LivingStone_TauntMinion_DeathrattleSummonsARandomTwoCostMinion()
		{
			Game game = NewGame();
			Minion stone = FixtureGameBuilder.PlayMinion(game, "WW_001t16");
			Assert.True(stone.HasTaunt);
			Assert.Equal(2, stone.Card.Cost);
			Assert.Equal(2, stone.AttackDamage);
			Assert.Equal(4, stone.Health);
			Assert.Single(game.Player1.BoardZone);

			FixtureGameBuilder.Kill(game, stone);

			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.NotSame(stone, summoned);
			Assert.Equal(2, summoned.Card.Cost);
		}

		// ---------------- WW_001t23 The Azerite Scorpion ----------------

		[Fact]
		public void AzeriteScorpion_Battlecry_GetsFourSpellsCheaperPerExcavate_NotBelowOne()
		{
			// This roll exercises the generated discount without an independent zero-cost condition
			// such as Ironbark at seven Mana Crystals; the full native pool remains eligible.
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 251959);
			IPlayable producer = CardPlayTestHelper.Hand(game, "WW_001");
			for (int i = 0; i < 4; i++)
				ExcavateMechanics.Excavate(game.Player1, producer);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			int excavated = ExcavateMechanics.Total(game.Player1);
			Assert.Equal(4, excavated);

			var spells = new System.Collections.Generic.List<(IPlayable Entity, Card Card, int Cost)>();
			for (int round = 0; round < 5; round++)
			{
				game.Player1.UsedMana = 0;
				Minion scorpion = FixtureGameBuilder.PlayMinion(game, "WW_001t23");
				Assert.Equal(5, scorpion.AttackDamage);
				Assert.Equal(5, scorpion.Health);
				// One generated Shatter spell occupies two slots after splitting .
				int halves = game.Player1.HandZone.Count(p => p.Card[GameTag.SHATTERED] == 1);
				Assert.Equal(0, halves % 2);
				Assert.Equal(4, game.Player1.HandZone.Count - halves / 2);
				// Read the cost while the spell is still in hand: an Outcast adaptive
				// cost (CORE_BT_801) is recomputed after the reference leaves the zone.
				spells.AddRange(game.Player1.HandZone.Select(p => (p, p.Card, p.Cost)));
				CardPlayTestHelper.Clear(game.Player1.HandZone);
			}

			foreach ((IPlayable entity, Card card, int cost) in spells)
			{
				string label = $"{card.Id}:{card.Cost}->{cost}";
				Assert.True(entity.Card.Type == CardType.SPELL, label);
				// BoardAndWeaponFixture: BAR_841 joined the spell pool and the seed now gives TOY_907 Safety Goggles,
				// which by its own text costs (0) while the hero has no Armor.
				if (card.Id == "TOY_907" && game.Player1.Hero.Armor == 0)
					Assert.True(cost == 0, label);
				else
					Assert.True(cost == Math.Max(card.Cost - excavated, Math.Min(card.Cost, 1)), label);
			}
			Assert.True(spells.Any(spell => spell.Card.Cost > 1 && spell.Cost < spell.Card.Cost),
				string.Join(",", spells.Select(spell => $"{spell.Card.Id}:{spell.Card.Cost}->{spell.Cost}")));
		}

		// ---------------- WW_001t24 The Azerite Hawk ----------------

		[Fact]
		public void AzeriteHawk_Battlecry_GetsARandomTitanCostingOne()
		{
			Game game = NewGame();
			FixtureGameBuilder.PlayMinion(game, "WW_001t24");

			IPlayable titan = Assert.Single(game.Player1.HandZone);
			Assert.True(titan.Card[GameTag.TITAN] > 0);
			Assert.True(titan.Card.Cost > 1);
			Assert.Equal(1, titan.Cost);
		}

		// ---------------- WW_001t27 The Azerite Ox ----------------

		[Fact]
		public void AzeriteOx_Battlecry_DiscoversTwoEightCostMinionsAndSummonsThem()
		{
			Game game = NewGame();
			Minion ox = FixtureGameBuilder.PlayMinion(game, "WW_001t27");
			Assert.Equal(5, ox.AttackDamage);

			for (int round = 1; round <= 2; round++)
			{
				Card[] offers = CardPlayTestHelper.ChoiceCards(game);
				Assert.Equal(3, offers.Length);
				Assert.All(offers, card =>
				{
					Assert.Equal(CardType.MINION, card.Type);
					Assert.Equal(8, card.Cost);
				});
				IPlayable picked = CardPlayTestHelper.Pick(game, 0);
				Assert.IsType<BoardZone>(picked.Zone);
				// a picked minion may summon more of its own (TID_711 does), so the count is a lower bound
				Assert.Contains((Minion)picked, game.Player1.BoardZone);
				Assert.True(game.Player1.BoardZone.Count >= 1 + round);
			}

			Assert.Null(game.Player1.Choice);
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- DEEP_999t3 World Pillar Fragment ----------------

		[Fact]
		public void WorldPillarFragment_DiscoversAnElementalToSummon_OthersGoToHand()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "DEEP_999t3");

			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.True(card.IsRace(Race.ELEMENTAL));
			});
			int[] ids = game.Player1.Choice.Choices.ToArray();

			IPlayable picked = CardPlayTestHelper.Pick(game, 1);
			Assert.Null(game.Player1.Choice);
			Assert.Same(picked, Assert.Single(game.Player1.BoardZone));
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(ids.Where(id => id != picked.Id),
				id => Assert.Same(game.Player1.HandZone, game.IdEntityDic[id].Zone));
		}

		// ---------------- DEEP_999t5 The Azerite Murloc ----------------

		[Fact]
		public void AzeriteMurloc_Battlecry_TransformsOtherFriendlyMinionsIntoThreeMoreCost_KeepingTheirCost()
		{
			Game game = NewGame();
			Minion croc = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Croc);   // 2 mana
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);   // 4 mana
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Croc);

			Minion murloc = FixtureGameBuilder.PlayMinion(game, "DEEP_999t5");

			Assert.Equal(5, murloc.AttackDamage);
			Assert.DoesNotContain(croc, game.Player1.BoardZone);
			Assert.DoesNotContain(yeti, game.Player1.BoardZone);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.Contains(murloc, game.Player1.BoardZone);
			Minion[] moved = game.Player1.BoardZone.Where(m => m != murloc).ToArray();
			Assert.Equal(5, moved[0].Card.Cost);
			Assert.Equal(2, moved[0].Cost);
			Assert.Equal(7, moved[1].Card.Cost);
			Assert.Equal(4, moved[1].Cost);
			Assert.Same(enemy, Assert.Single(game.Player2.BoardZone));
		}
	}
}
