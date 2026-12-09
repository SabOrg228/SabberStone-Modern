// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>the Cannoneer package.</summary>
	public class CannoneerTest
	{
		[Fact]
		public void HookNHeave_SummonsTwoCannoneersAndDiscoversAPirate()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "CAP_105");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "CAP_107t"));
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.All(offers, c => Assert.True(c.Type == CardType.MINION && c.IsRace(Race.PIRATE)));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Contains(picked, game.Player1.HandZone);
		}

		[Fact]
		public void LandHo_DrawsTwoAndSummonsTwoCannoneers()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "CAP_102");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "CAP_107t"));
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void HandCannon_AfterHeroAttack_TheCannoneersFire()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "CAP_102");
			CardPlayTestHelper.PlayFromHand(game, "CAP_103");
			int attack = game.Player1.Hero.Weapon.AttackDamage;
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(30 - attack - 2, game.Player2.Hero.Health);
		}

		[Fact]
		public void BlackpawsWhip_TwoCoins_CostsOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Hand(game, "GAME_005");
			CardPlayTestHelper.Hand(game, "GAME_005");
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
			IPlayable whip = CardPlayTestHelper.Hand(game, "JAIL_503");
			Assert.Equal(1, whip.Cost);
			CardPlayTestHelper.Play(game, whip);
		}

		[Fact]
		public void BallAndChain_DamagedMinionsGetTheDeathrattleBuff()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			friend.Damage = 2;
			CardPlayTestHelper.PlayFromHand(game, "JAIL_376");
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			Assert.Equal(5, friend.AttackDamage);
			Assert.Equal(5, friend.Health);
		}

		[Fact]
		public void TinyPal_ChoosesAmmoAndChangesItAfterAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_458");
			Assert.NotNull(game.Player1.Choice);
			CardPlayTestHelper.Pick(game, 1);
			Assert.Equal("JAIL_458t2", game.Player1.Hero.Weapon.Card.Id);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(30 - 2 - 1, game.Player2.Hero.Health);
			Assert.NotNull(game.Player1.Choice);
			CardPlayTestHelper.Pick(game, 0);
			Assert.Equal("JAIL_458t1", game.Player1.Hero.Weapon.Card.Id);
		}
	}
}
