// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class CustomCardsTest
	{
		[Fact]
		public void Watfin_OffersTwoOrdinaryMinionsAndOnePermanentlyModifiedMinion_AndRewardsTheCorrectPick()
		{
			var changes = new HashSet<int>();
			for (int seed = 1; seed <= 60; seed++)
			{
				Game g = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, seed);
				Minion watfin = (Minion)CardPlayTestHelper.PlayFromHand(g, "JAIL_EVENT_100");
				Card[] offers = CardPlayTestHelper.ChoiceCards(g);
				Assert.Equal(3, offers.Length);
				int index = Array.FindIndex(offers, p => p.Id.StartsWith("JAIL_EVENT_100t/"));
				Assert.InRange(index, 0, 2);
				Card custom = offers[index];
				int mutation = int.Parse(custom.Id.Split('/')[2]);
				changes.Add(mutation);
				Card original = Cards.FromAssetId(custom[GameTag.MODULAR_ENTITY_PART_1]);
				Assert.NotNull(original);
				Assert.Equal(CardType.MINION, original.Type);
				Assert.True(Cards.IsClassOrNeutral(original, CardClass.MAGE));
				Assert.Equal(original.ATK + (mutation == 1 ? 1 : 0), custom.ATK);
				Assert.Equal(original.Health + (mutation == 2 ? 1 : 0), custom.Health);
				Assert.Equal(Math.Max(0, original.Cost - (mutation == 0 ? 1 : 0)), custom.Cost);
				if (mutation == 0) Assert.Equal(original.Cost - 1, custom.Cost);
				if (mutation == 3)
				{
					var added = (Race)int.Parse(custom.Id.Split('/')[3]);
					Assert.False(original.IsRace(added));
					Assert.True(custom.IsRace(added));
				}
				if (mutation == 4) Assert.NotEqual(original.Name, custom.Name);
				Assert.All(offers.Where((p, i) => i != index), p => Assert.True(Cards.IsClassOrNeutral(p, CardClass.MAGE)));
				CardPlayTestHelper.Pick(g, index);
				Assert.Equal(4, watfin.AttackDamage);
				Assert.Equal(3, watfin.Health);
				IPlayable obtained = Assert.Single(g.Player1.HandZone);
				Assert.Same(custom, obtained.Card);
				Game clone = g.Clone(resetRandomSeed: false);
				Assert.Equal(custom.Id, Assert.Single(clone.Player1.HandZone).Card.Id);
				Assert.Equal(custom.ATK, Assert.Single(clone.Player1.HandZone).Card.ATK);
			}
			Assert.Equal(5, changes.Count);
		}

		[Fact]
		public void Watfin_SuspiciousChooseOneMinionKeepsItsOriginalOptionsAfterCloning()
		{
			// The full native minion pool includes the cards registered by later batches.
			// Keep a seed whose complete choice still contains the Choose One test card.
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST, 27539529);
			game.SetRandomSeed(16750);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_EVENT_100");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			int index = Array.FindIndex(offers, p => p.Id == "JAIL_EVENT_100t/GVG_030/0/0");
			Assert.InRange(index, 0, 2);
			var cub = Assert.IsType<Minion>(CardPlayTestHelper.Pick(game, index));
			Assert.Equal(1, cub.Cost);

			Game clone = game.Clone(resetRandomSeed: false);
			var copied = Assert.IsType<Minion>(clone.IdEntityDic[cub.Id]);
			CardPlayTestHelper.Play(game, cub, chooseOne: 1);
			CardPlayTestHelper.Play(clone, copied, chooseOne: 2);
			Assert.Equal((3, 2), (cub.AttackDamage, cub.Health));
			Assert.Equal((2, 3), (copied.AttackDamage, copied.Health));
		}

		[Fact]
		public void Watfin_DoesNotGainStatsWhenAnOrdinaryMinionIsPicked()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion watfin = (Minion)CardPlayTestHelper.PlayFromHand(g, "JAIL_EVENT_100");
			Card[] offers = CardPlayTestHelper.ChoiceCards(g);
			CardPlayTestHelper.Pick(g, Array.FindIndex(offers, p => !p.Id.StartsWith("JAIL_EVENT_100t/")));
			Assert.Equal(3, watfin.AttackDamage);
			Assert.Equal(2, watfin.Health);
			Assert.Single(g.Player1.HandZone);
		}
	}
}
