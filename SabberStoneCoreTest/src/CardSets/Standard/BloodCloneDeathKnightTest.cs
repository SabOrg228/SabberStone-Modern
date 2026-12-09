// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Death Knight / Corpses cards.</summary>
	public class BloodCloneDeathKnightTest
	{
		[Fact]
		public void BloodClone_DiscoversAFiveCostMinionAndSummonsACopyForFiveCorpses()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			game.Player1.GainCorpses(5);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_451");
			Assert.NotNull(game.Player1.Choice);
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(0, game.Player1.Corpses);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == picked.Card.Id);
		}

		[Fact]
		public void DrinkBlood_DealsThreeAndRefreshesTheHeroPower()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			game.Player1.Hero.HeroPower.IsExhausted = true;
			CardPlayTestHelper.PlayFromHand(game, "JAIL_441", target);
			Assert.Equal(2, target.Health);
			Assert.False(game.Player1.Hero.HeroPower.IsExhausted);
		}

		[Fact]
		public void CorpseCannon_AfterHeroAttack_SummonsAFrailGhoul()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_450");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "HERO_11bpt");
		}

		[Fact]
		public void TowerOfGhouls_TakesDamage_SummonsTwoFrailGhouls()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion tower = FixtureGameBuilder.PlayMinion(game, "JAIL_440");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", tower);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "HERO_11bpt"));
		}
	}
}
