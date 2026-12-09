// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	// Initial red slice. No card registration or substitute native pool is added here.
	// The four Assemble choices are established by the client's ASSEMBLE_CHOICES_COUNT.
	public sealed class SubsystemTest
	{
		private static void PickFirst(Game game)
		{
			PlayerTask choice = game.CurrentPlayer.Options()
				.First(o => o.PlayerTaskType == PlayerTaskType.CHOOSE);
			Assert.True(game.Process(choice));
		}

		private static void EndTurn(Game game)
		{
			PlayerTask end = Assert.Single(game.CurrentPlayer.Options(),
				o => o.PlayerTaskType == PlayerTaskType.END_TURN);
			Assert.True(game.Process(end));
		}

		[Fact]
		public void Fetcher_FourAssembleChoices_CreateFourCostMinionInHand()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable source = CardPlayTestHelper.PlayFromHand(game, "BE_044");
			Assert.Equal(3, source.Cost);
			Assert.Equal(3, game.Player1.UsedMana);
			Assert.Equal(4, CardPlayTestHelper.ChoiceCards(game).Length);
			PickFirst(game);
			Assert.Null(game.Player1.Choice);
			Minion assembled = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
			Assert.Equal(4, assembled.Cost);
			Assert.Equal(1, assembled[(GameTag)4957]); // Native ASSEMBLED_MINION.
		}

		[Fact]
		public void Fleshshape_HandBuffIncludesTheAssembledMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion existing = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "BE_571");
			Assert.Equal(3, game.Player1.UsedMana);
			Assert.Equal(4, CardPlayTestHelper.ChoiceCards(game).Length);
			PickFirst(game);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(existing.Card.ATK + 2, existing.AttackDamage);
			Assert.Equal(existing.Card.Health + 2, existing.Health);
			Minion assembled = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone,
				p => p.Id != existing.Id));
			Assert.Equal(assembled.Card.ATK + 2, assembled.AttackDamage);
			Assert.Equal(assembled.Card.Health + 2, assembled.Health);
		}

		[Fact]
		public void ThawFromIce_DiscountsAtOwnersTurnEndOnly()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "BE_257");
			Assert.Equal(2, game.Player1.UsedMana);
			Assert.Equal(4, CardPlayTestHelper.ChoiceCards(game).Length);
			PickFirst(game);
			Assert.Null(game.Player1.Choice);
			IPlayable assembled = Assert.Single(game.Player1.HandZone);
			Assert.True(assembled.Card.Class == CardClass.MAGE ||
				(assembled.Card[GameTag.MULTIPLE_CLASSES] & (1 << ((int)CardClass.MAGE - 1))) != 0);
			int cost = assembled.Cost;
			EndTurn(game);
			Assert.Equal(Math.Max(0, cost - 1), assembled.Cost);
			EndTurn(game);
			Assert.Equal(Math.Max(0, cost - 1), assembled.Cost);
			EndTurn(game);
			Assert.Equal(Math.Max(0, cost - 2), assembled.Cost);
		}


		// All thirteen Assemble roots are implemented (registered with a Power); Rajh joined once its pool was
		// established from replays (RajhTest).
		[Theory]
		[InlineData("BE_004")] [InlineData("BE_044")] [InlineData("BE_045")] [InlineData("BE_087")]
		[InlineData("BE_114")] [InlineData("BE_229")] [InlineData("BE_257")] [InlineData("BE_262")]
		[InlineData("BE_553")] [InlineData("BE_571")] [InlineData("BE_702")] [InlineData("BE_740")]
		[InlineData("BE_851")]
		public void AssembleRoots_DeferredAndAbsent(string id)
		{
			Assert.NotNull(Cards.FromId(id).Power);
		}

		[Fact]
		public void Nzoth_DiscountCountsDeathrattleSummons_AndMakesRealCostPlayable()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable nzoth = CardPlayTestHelper.Hand(game, "BE_017");
			Assert.Equal(15, nzoth.Cost);
			Assert.Null(CardPlayTestHelper.PlayOption(game, nzoth));
			for (int i = 0; i < 6; i++)
			{
				CardPlayTestHelper.PlayFromHand(game, "EX1_029"); // Leper Gnome: one real Deathrattle summon.
				Assert.Equal(14 - i, nzoth.Cost);
			}
			Assert.Equal(6, game.Player1.UsedMana);
			Assert.Null(CardPlayTestHelper.PlayOption(game, nzoth));
			EndTurn(game);
			EndTurn(game);
			Assert.Equal(0, game.Player1.UsedMana);
			CardPlayTestHelper.Play(game, nzoth);
			Assert.Equal(9, game.Player1.UsedMana);
			Assert.Same(game.Player1.BoardZone, nzoth.Zone);
		}
	}
}
