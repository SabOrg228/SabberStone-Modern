// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>counters and triggers.</summary>
	public class RioterCountersTest
	{
		[Fact]
		public void Rioter_FriendlySurvivesDamage_GainsOneAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "JAIL_029");
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", friend);
			Assert.Equal(5, friend.AttackDamage);
		}

		[Fact]
		public void CapturedArchmage_FifthDeath_CastsFireball()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.Board(game.Player1, "JAIL_974");
			for (int i = 0; i < 5; i++)
			{
				Minion m = game.Player1.BoardZone.First(x => x.Card.Id == "JAIL_974");
				FixtureGameBuilder.Kill(game, m);
				Assert.Equal(i == 4 ? 24 : 30, game.Player2.Hero.Health);
			}
		}

		[Fact]
		public void BlackMarketOverseer_DeathrattleMinionGetsRush()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			FixtureGameBuilder.PlayMinion(game, "JAIL_880");
			Minion deathrattle = FixtureGameBuilder.PlayMinion(game, "BE_861");
			Assert.True(deathrattle[GameTag.RUSH] > 0);
		}

		[Fact]
		public void BoneFlurry_DealsThreeAndThreeMoreAfterAFriendlyDeath()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_201");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_201");
			CardPlayTestHelper.PlayFromHand(game, "JAIL_445");
			Assert.Equal(3, game.Player2.Hero.Damage + first.Damage + second.Damage);
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti));
			CardPlayTestHelper.PlayFromHand(game, "JAIL_445");
			Assert.Equal(9, game.Player2.Hero.Damage + first.Damage + second.Damage);
		}

		[Fact]
		public void EnthralledShade_ReducesCopiedOpponentCards()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion shade = CardPlayTestHelper.Board(game.Player1, "JAIL_434");
			FixtureGameBuilder.PlayMinion(game, "JAM_023");
			IPlayable copied = Assert.Single(game.Player1.HandZone);
			Assert.Equal(4, copied.Cost);
			FixtureGameBuilder.Kill(game, shade);
			Assert.Equal(3, copied.Cost);
		}
	}
}
