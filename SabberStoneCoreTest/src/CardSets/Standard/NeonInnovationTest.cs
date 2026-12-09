// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Every check goes through Options() -> Game.Process().</summary>
	public class NeonInnovationTest
	{
		[Fact]
		public void NeonInnovation_DiscoversAPaladinMechFromThePastWithFivePlusFive()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(g, "TIME_016");
			Card[] offers = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, o =>
			{
				Assert.Equal(CardType.MINION, o.Type);
				Assert.True(o.IsRace(Race.MECHANICAL));
				Assert.Equal(CardClass.PALADIN, o.Class);
				Assert.DoesNotContain(o, SabberStoneCore.Model.Cards.AllStandard);
			});
			CardPlayTestHelper.Pick(g);
			Minion picked = Assert.IsAssignableFrom<Minion>(Assert.Single(g.Player1.HandZone));
			Assert.Equal(offers[0].Id, picked.Card.Id);
			Assert.Equal(offers[0].ATK + 5, picked.AttackDamage);
			Assert.Equal(offers[0].Health + 5, picked.Health);
		}

		[Fact]
		public void DreamboundDisciple_NextHeroPowerIsFreeOnBattlecryAndAgainOnDeathrattle()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion disciple = FixtureGameBuilder.PlayMinion(g, "EDR_847");
			Assert.Equal(0, g.Player1.Hero.HeroPower.Cost);
			g.Player1.UsedMana = 0;
			CardPlayTestHelper.UseHeroPower(g);
			Assert.Equal(0, g.Player1.UsedMana);
			Assert.Equal(2, g.Player1.Hero.HeroPower.Cost);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, disciple);
			Assert.Equal(0, g.Player1.Hero.HeroPower.Cost);
		}

		[Fact]
		public void StoryOfUmbra_SummonsTheDiscoveredDeathrattleMinion()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(g, "DINO_415");
			Card[] offers = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, o => Assert.True(o.Type == CardType.MINION && o.Deathrattle && o.Cost >= 5));
			CardPlayTestHelper.Pick(g);
			Assert.Contains(g.Player1.BoardZone, m => m.Card.Id == offers[0].Id);
			Assert.Empty(g.Player1.HandZone);
		}
	}
}
