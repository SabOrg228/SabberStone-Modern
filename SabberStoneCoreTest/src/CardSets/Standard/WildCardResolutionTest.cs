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
	public class WildCardResolutionTest
	{
		private static Game Wild(CardClass hero) => NewGame(hero, format: FormatType.FT_WILD);

		private static void End(Game g) =>
			Assert.True(g.Process(g.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));

		[Fact]
		public void FreeFromAmberAndAtieshSummonOneMinionEach()
		{
			var g = Wild(CardClass.PRIEST);
			var p = g.Player1;
			var medivh = PlayFromHand(g, "KAR_097");
			Assert.Equal("KAR_097t", p.Hero.Weapon.Card.Id);
			Assert.Equal(3, p.Hero.Weapon.Durability);
			End(g);
			End(g);
			Assert.Same(medivh, Assert.Single(p.BoardZone));
			int mana = p.RemainingMana;
			PlayFromHand(g, "UNG_854");
			Assert.Equal(mana - 7, p.RemainingMana);
			Assert.Equal(1, p.NumOptionsPlayedThisTurn);
			var options = p.Options();
			Assert.Equal(3, options.Count);
			Assert.All(options, o => Assert.IsType<ChooseTask>(o));
			var pick = (ChooseTask)options.First();
			var selected = g.IdEntityDic[pick.Choices.Single()].Card;
			Assert.All(options.Cast<ChooseTask>(), option =>
			{
				var offer = g.IdEntityDic[option.Choices.Single()].Card;
				Assert.Equal(CardType.MINION, offer.Type);
				Assert.True(offer.Cost >= 8);
			});
			Assert.Contains(medivh, p.BoardZone);
			Assert.True(g.Process(pick));
			Assert.Null(p.Choice);
			Assert.Equal(3, p.BoardZone.Count);
			Assert.Contains(medivh, p.BoardZone);
			Assert.Single(p.BoardZone, m => m.Card.Id == selected.Id);
			Assert.Single(p.BoardZone, m => m.Card.Cost == 7);
			Assert.Equal(2, p.Hero.Weapon.Durability);
			Assert.Equal(2, p.NumOptionsPlayedThisTurn);
		}

		[Theory]
		[InlineData("LOOT_998k")]
		[InlineData("VAC_702t4")]
		public void GoldenKoboldReplacesDiscountedAndUndiscountedCards(string id)
		{
			var g = Wild(CardClass.ROGUE);
			var p = g.Player1;
			var spell = Hand(g, "CS2_029");
			var neutral = Hand(g, "CS2_182");
			PlayFromHand(g, "KAR_070");
			Assert.Equal(2, spell.Cost);
			Assert.Equal(4, neutral.Cost);
			int mana = p.RemainingMana;
			PlayFromHand(g, id);
			Assert.Equal(mana - 3, p.RemainingMana);
			Assert.Equal(2, p.HandZone.Count);
			Assert.DoesNotContain(p.HandZone, c => c.Id == spell.Id || c.Id == neutral.Id);
			Assert.All(p.HandZone, card =>
			{
				Assert.Equal(CardType.MINION, card.Card.Type);
				Assert.Equal(Rarity.LEGENDARY, card.Card.Rarity);
				Assert.Equal(Math.Max(0, card.Card.Cost - 1), card.Cost);
			});
		}

		[Theory]
		[InlineData("OG_123", CardType.MINION)]
		[InlineData("UNG_929", CardType.WEAPON)]
		[InlineData("LOOT_104", CardType.SPELL)]
		public void HandTransformClearsEmperorDiscount(string id, CardType type)
		{
			var g = Wild(CardClass.MAGE);
			var card = Hand(g, id);
			PlayFromHand(g, "BRM_028");
			for (int turn = 0; turn < 2; turn++)
			{
				var before = g.IdEntityDic[card.Id].Card;
				End(g);
				var discounted = g.Player1.HandZone.Single(c => c.Id == card.Id);
				Assert.Equal(before.Id, discounted.Card.Id);
				Assert.Equal(Math.Max(0, before.Cost - 1), discounted.Cost);
				End(g);
				var changed = g.Player1.HandZone.Single(c => c.Id == card.Id);
				// The fixed seed selects different forms on both turns.
				Assert.NotEqual(before.Id, changed.Card.Id);
				Assert.Equal(type, changed.Card.Type);
				Assert.Equal(changed.Card.Cost, changed.Cost);
				if (id == "LOOT_104")
					Assert.Equal(CardClass.MAGE, changed.Card.Class);
			}
		}

		[Fact]
		public void CursedBladeDoublesFireballDamage()
		{
			var g = Wild(CardClass.WARRIOR);
			PlayFromHand(g, "LOE_118");
			PlayFromHand(g, "CS2_029", g.Player1.Hero);
			Assert.Equal(18, g.Player1.Hero.Health);
		}

		[Fact]
		public void BuccaneerBuffsEachNewDaggerOnce()
		{
			var g = Wild(CardClass.ROGUE);
			PlayFromHand(g, "AT_029");
			UseHeroPower(g);
			var first = g.Player1.Hero.Weapon;
			Assert.Equal(2, first.AttackDamage);
			End(g);
			End(g);
			UseHeroPower(g);
			Assert.NotSame(first, g.Player1.Hero.Weapon);
			Assert.Equal(2, g.Player1.Hero.Weapon.AttackDamage);
		}

		[Theory]
		[InlineData(0, 0, 8)]
		[InlineData(3, 8, 0)]
		public void MogorsChampionCanHitEitherEnemy(int seed, int heroDamage, int minionDamage)
		{
			var g = Wild(CardClass.WARRIOR);
			var ogre = PlayFromHand(g, "AT_088");
			End(g);
			End(g);
			var other = Board(g.Player2, "CS2_182");
			g.SetRandomSeed(seed);
			Attack(g, (Minion)ogre, g.Player2.Hero);
			Assert.Equal(30 - heroDamage, g.Player2.Hero.Health);
			Assert.Equal(minionDamage, other.Damage);
		}

		[Theory]
		[InlineData(false, 28)]
		[InlineData(true, 30)]
		public void OwlRemovesLeperGnomeDeathrattle(bool silence, int health)
		{
			var g = Wild(CardClass.DRUID);
			var gnome = Board(g.Player2, "EX1_029");
			Assert.True(gnome.HasDeathrattle);
			if (silence)
				PlayFromHand(g, "CS2_203", gnome);
			Assert.Equal(!silence, gnome.HasDeathrattle);
			PlayFromHand(g, "CS2_008", gnome);
			Assert.Empty(g.Player2.BoardZone);
			Assert.Equal(health, g.Player1.Hero.Health);
		}

		[Fact]
		public void FesterootHulkGainsAttackTwice()
		{
			var g = Wild(CardClass.WARRIOR);
			var hulk = (Minion)PlayFromHand(g, "GIL_655");
			Assert.Equal(2, hulk.AttackDamage);
			Attack(g, Board(g.Player1, "CS2_231"), g.Player2.Hero);
			Assert.Equal(3, hulk.AttackDamage);
			Attack(g, Board(g.Player1, "CS2_231"), g.Player2.Hero);
			Assert.Equal(4, hulk.AttackDamage);
		}
	}
}
