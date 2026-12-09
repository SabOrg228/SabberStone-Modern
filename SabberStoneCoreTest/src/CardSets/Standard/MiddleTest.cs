// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class MiddleTest
	{
		[Fact]
		public void SorcerersApprentice_DoesNotReduceASpellBelowOne()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable frostbolt = CardPlayTestHelper.Hand(game, "CS2_024");
			IPlayable moonfire = CardPlayTestHelper.Hand(game, "CS2_008");
			Assert.Equal(2, frostbolt.Cost);
			Assert.Equal(0, moonfire.Cost);

			CardPlayTestHelper.PlayFromHand(game, "EX1_608");
			Assert.Equal(1, frostbolt.Cost);
			CardPlayTestHelper.PlayFromHand(game, "EX1_608");

			Assert.Equal(1, frostbolt.Cost);
			Assert.Equal(0, moonfire.Cost);
		}

		[Fact]
		public void BlazingInvocation_DiscoveredBattlecryMinionCostsOneLess()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "GIL_836");

			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			int index = Array.FindIndex(offers, card => card.Cost > 0);
			Assert.True(index >= 0, "Discover must offer a nonzero-cost Battlecry minion");
			Card offered = offers[index];
			IPlayable picked = CardPlayTestHelper.Pick(game, index);

			Assert.Equal(Math.Max(0, offered.Cost - 1), picked.Cost);
			Assert.Contains(picked, game.Player1.HandZone);
		}

		[Theory]
		[InlineData("GVG_035")]
		[InlineData("WON_011")]
		public void Malorne_GoesDormantAndAwakensAfterTwoFriendlyBeastsDie(string id)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion malorne = (Minion)CardPlayTestHelper.PlayFromHand(game, id);
			Assert.False(malorne.Untouchable);

			KillWithMoonfire(game, malorne);
			Assert.Same(game.Player1.BoardZone, malorne.Zone);
			Assert.True(malorne.Untouchable);

			Minion friendlyNonBeast = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			KillWithMoonfire(game, friendlyNonBeast);
			Assert.True(malorne.Untouchable);

			Minion enemyBeast = CardPlayTestHelper.Board(game.Player2, "CS2_172");
			KillWithMoonfire(game, enemyBeast);
			Assert.True(malorne.Untouchable);

			Minion firstBeast = CardPlayTestHelper.Board(game.Player1, "CS2_172");
			KillWithMoonfire(game, firstBeast);
			Assert.True(malorne.Untouchable);

			Minion secondBeast = CardPlayTestHelper.Board(game.Player1, "CS2_172");
			KillWithMoonfire(game, secondBeast);

			Assert.Same(game.Player1.BoardZone, malorne.Zone);
			Assert.False(malorne.Untouchable);
		}

		[Fact]
		public void MuseumCurator_DiscoveredDeathrattleCardCostsOneLess()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, "LOE_006");

			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			int index = Array.FindIndex(offers, card => card.Cost > 0);
			Assert.True(index >= 0, "Discover must offer a nonzero-cost Deathrattle card");
			Card offered = offers[index];
			IPlayable picked = CardPlayTestHelper.Pick(game, index);

			Assert.Equal(Math.Max(0, offered.Cost - 1), picked.Cost);
			Assert.Contains(picked, game.Player1.HandZone);
		}

		[Fact]
		public void TwigOfTheWorldTree_RefreshesCurrentManaWithoutIncreasingMaximum()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Weapon twig = (Weapon)CardPlayTestHelper.PlayFromHand(game, "LOOT_392");
			game.Player1.BaseMana = 7;
			game.Player1.UsedMana = 5;
			twig.Durability = 1;

			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.Same(game.Player1.GraveyardZone, twig.Zone);
			Assert.Equal(7, game.Player1.BaseMana);
			Assert.Equal(0, game.Player1.UsedMana);
			Assert.Equal(7, game.Player1.RemainingMana);
		}

		private static void KillWithMoonfire(Game game, Minion target)
		{
			target.Damage = target.BaseHealth - 1;
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", target);
		}
	}
}
