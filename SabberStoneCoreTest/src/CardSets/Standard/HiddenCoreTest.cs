// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class HiddenCoreTest
	{
		[Fact]
		public void HiddenPrintings_RoundTripByBothIds_AndStayOutOfPools()
		{
			var hidden = Cards.AllIncludingHidden.Where(c => c.Set == CardSet.CORE_HIDDEN)
				.OrderBy(c => c.Id, StringComparer.Ordinal).ToArray();
			Assert.Equal(665, hidden.Length);
			// SHA-256 of sorted id=dbfId lines (UTF-8, LF) from snapshot 255130.
			string ids = string.Concat(hidden.Select(c => $"{c.Id}={c.AssetId}\n"));
			Assert.Equal("9772F9E594BB380EBAF650478F3DF1E4127C20949ABEB23428860A6767C77661",
				Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ids))));
			foreach (Card card in hidden)
			{
				Assert.Same(card, Cards.FromId(card.Id));
				Assert.Same(card, Cards.FromAssetId(card.AssetId));
				if (card.Collectible)
					Assert.True(card.Implemented, card.Id);
			}
			Assert.Equal(Cards.Count, Cards.All.Count());
			Assert.DoesNotContain(Cards.All.Concat(Cards.AllWild).Concat(Cards.AllStandard)
				.Concat(Cards.Wild.Values.SelectMany(pool => pool))
				.Concat(Cards.Standard.Values.SelectMany(pool => pool)), c => c.Set == CardSet.CORE_HIDDEN);
			Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => Cards.FromId("CORE_YOD_022"));
		}

		[Fact]
		public void AnimatedBerserker_TriggersOnlyOnTheNextMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			var berserker = (Minion)CardPlayTestHelper.PlayFromHand(game, "CORE_ICC_238");
			Assert.Equal("CORE_ICC_238", berserker.Card.Id);
			Assert.Equal(3, berserker.Health);
			var yeti = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			Assert.Equal(1, yeti.Damage);
			Assert.Equal(0, berserker.Damage);
		}

		[Fact]
		public void SpectralPillager_HiddenComboCanHitHeroesForOnePerPriorCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CS1_042");
			CardPlayTestHelper.PlayFromHand(game, "CS1_042");
			var hero = game.Player2.Hero;
			var normal = CardPlayTestHelper.Hand(game, "ICC_910");
			Assert.Equal(5, normal.Cost);
			Assert.Null(CardPlayTestHelper.PlayOption(game, normal, hero));
			CardPlayTestHelper.PlayFromHand(game, "CORE_ICC_910", hero);
			Assert.Equal(2, game.Player1.RemainingMana);
			Assert.Equal(2, hero.Damage);
		}

		[Fact]
		public void Nourish_UsesTheOriginalChooseOneOptions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			DiscardFixture.FillDeck(game.Player1, 5);
			CardPlayTestHelper.PlayFromHand(game, "CORE_EX1_164", chooseOne: 2);
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Flamereaper_HiddenWeaponDamagesAdjacentMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_186");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_186");
			Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_186");
			CardPlayTestHelper.PlayFromHand(game, "CORE_BT_271");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, target);
			Assert.Equal((5, 5, 5), (left.Damage, target.Damage, right.Damage));
		}

		[Fact]
		public void RelicVault_CanActivateWithoutTargetsAndDoubleTheHiddenRelic()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Location vault = LocationAndEnchantFixture.PlayLocation(game, "CORE_REV_942");
			LocationAndEnchantFixture.Activate(game, vault);
			CardPlayTestHelper.PlayFromHand(game, "CORE_REV_943");
			Assert.Equal(new[] { 1, 1, 2, 2 }, game.Player1.BoardZone
				.Where(m => m.Card.Id == "REV_943t").Select(m => m.AttackDamage).ToArray());
		}

		[Fact]
		public void HiddenLawyer_HasNoMinionType()
		{
			Assert.True(Cards.FromId("MAW_017").IsRace(Race.DRAENEI));
			Assert.False(Cards.FromId("CORE_MAW_017").IsRace(Race.DRAENEI));
		}

		[Fact]
		public void HiddenYsera_GivesTwoDreamCards()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "CORE_VAN_EX1_572");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, c => Assert.StartsWith("DREAM_", c.Card.Id));
		}
	}
}
