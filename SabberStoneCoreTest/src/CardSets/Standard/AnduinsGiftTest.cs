// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Every check goes through Options() -> Game.Process().</summary>
	public class AnduinsGiftTest
	{
		private const string WarGolem = "CS2_186";   // 7/7, 7 mana

		[Fact]
		public void AnduinsGift_OffersThreeTemporaryPriestSpells()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(g, "GIFT_12");
			Card[] offers = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(new[] { "CS2_004", "CS2_234", "CS1_113" }, offers.Select(o => o.Id).ToArray());
			CardPlayTestHelper.Pick(g, 2);
			IPlayable picked = Assert.Single(g.Player1.HandZone);
			Assert.Equal("CS1_113", picked.Card.Id);
			Assert.Equal(1, picked[GameTag.TEMPORARY]);
		}

		[Fact]
		public void Revolve_TransformsEveryMinionIntoOneOfTheSameCost()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);   // 4
			Minion croc = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);   // 2
			Minion enemy = CardPlayTestHelper.Board(g.Player2, WarGolem);  // 7
			CardPlayTestHelper.PlayFromHand(g, "DMF_700");
			Assert.Equal(2, g.Player1.BoardZone.Count);
			Assert.Single(g.Player2.BoardZone);
			Assert.Equal(new[] { 4, 2 }, g.Player1.BoardZone.Select(m => m.Card.Cost).ToArray());
			Assert.Equal(7, g.Player2.BoardZone.Single().Card.Cost);
			Assert.True(yeti.Card.Id != BoardAndWeaponFixture.Yeti || croc.Card.Id != BoardAndWeaponFixture.Croc || enemy.Card.Id != WarGolem);
		}

		[Fact]
		public void LifeCycle_ReplacesTheDestroyedMinionInPlaceWithOneOfTheSameCost()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Croc);
			Minion target = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Senjin);   // 4
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.PlayFromHand(g, "TLC_235", target);
			Assert.Equal(3, g.Player2.BoardZone.Count);
			Assert.DoesNotContain(target, g.Player2.BoardZone);
			Assert.Equal(4, g.Player2.BoardZone[1].Card.Cost);
			Assert.Equal(BoardAndWeaponFixture.Croc, g.Player2.BoardZone[0].Card.Id);
			Assert.Equal(BoardAndWeaponFixture.Raptor, g.Player2.BoardZone[2].Card.Id);
		}

		[Fact]
		public void Ulfar_GivesOtherMinionsADeathrattleSummoningTheirCost()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);   // 4
			Minion ulfar = FixtureGameBuilder.PlayMinion(g, "CORE_CATA_006");
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, yeti);
			Assert.DoesNotContain(yeti, g.Player1.BoardZone);
			Minion summoned = Assert.Single(g.Player1.BoardZone, m => m != ulfar);
			Assert.Equal(4, summoned.Card.Cost);
			Assert.False(ulfar.HasDeathrattle);
		}

		[Fact]
		public void Tyrande_NextThreeSpellsCastTwice()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(g, "EDR_464");
			for (int i = 1; i <= 4; i++)
			{
				g.Player1.UsedMana = 0;
				int before = g.Player2.Hero.Damage;
				CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player2.Hero);
				Assert.Equal(i <= 3 ? 2 : 1, g.Player2.Hero.Damage - before);
			}
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void HotSpringGlider_NextMurlocCostsOneLessAndKindredGivesDivineShield(bool kindred)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			if (kindred)
			{
				CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Raider);
				CardPlayTestHelper.PassRound(g);
			}
			IPlayable first = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Raider);
			IPlayable second = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Raider);
			IPlayable other = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Croc);
			Minion glider = FixtureGameBuilder.PlayMinion(g, "TLC_428");
			Assert.Equal(kindred, glider.HasDivineShield);
			Assert.Equal(0, first.Cost);
			Assert.Equal(2, other.Cost);
			CardPlayTestHelper.Play(g, first);
			Assert.Equal(1, second.Cost);
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void Theldurin_NoDuplicatesInTheStartingDeckGrantsImmuneAndAttacksAllEnemies(bool unique)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			if (unique)
			{
				IPlayable a = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
				IPlayable b = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Croc);
				g.Player1.StartingDeckIds.Clear();
				g.Player1.StartingDeckIds.Add(a.Id);
				g.Player1.StartingDeckIds.Add(b.Id);
			}
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Raptor);   // 3/2
			Minion theldurin = FixtureGameBuilder.PlayMinion(g, "WW_815");
			Assert.Equal(unique, theldurin.IsImmune);
			Assert.Equal(unique, !g.Player2.BoardZone.Contains(enemy));
			Assert.Equal(unique ? 3 : 0, g.Player2.Hero.Damage);
			Assert.Equal(0, theldurin.Damage);
		}

		[Fact]
		public void Archimonde_SummonsEveryDemonPlayedThatDidNotStartInTheDeck()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			g.Player1.StartingDeckIds.Clear();
			const string Voidwalker = "CS2_065";   // 1/3 Demon, 1 mana
			CardPlayTestHelper.PlayFromHand(g, Voidwalker);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Croc);
			Minion archimonde = FixtureGameBuilder.PlayMinion(g, "GDB_128");
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.BoardZone, Voidwalker));
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.BoardZone, BoardAndWeaponFixture.Croc));
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.BoardZone, "GDB_128"));
			Assert.NotNull(archimonde);
		}

		[Fact]
		public void TrienniumRex_KindredAndDeathrattleGetACheaperDeathrattleMinion()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Croc);   // a Beast on the previous turn: Kindred
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.Clear(g.Player1.HandZone);
			Minion rex = FixtureGameBuilder.PlayMinion(g, "END_015");
			IPlayable got = Assert.Single(g.Player1.HandZone);
			Assert.True(got.Card.Deathrattle);
			Assert.Equal(System.Math.Max(0, got.Card.Cost - 2), got.Cost);
			CardPlayTestHelper.Clear(g.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, rex);
			IPlayable second = Assert.Single(g.Player1.HandZone);
			Assert.True(second.Card.Deathrattle);
			Assert.Equal(System.Math.Max(0, second.Card.Cost - 2), second.Cost);
		}
	}
}
