// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Public-path tests for BE_036 M.O.T.H.E.R.</summary>
	public sealed class MotherTest
	{
		[Fact]
		public void Mother_BattlecryOffersEachCardStillInYourHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable leftOuter = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);
			IPlayable leftInner = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);
			IPlayable selected = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);
			IPlayable rightInner = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);
			IPlayable rightOuter = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);
			IPlayable mother = CardPlayTestHelper.Hand(game, "BE_036");

			CardPlayTestHelper.Play(game, mother);

			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(
				new[] { leftOuter.Id, leftInner.Id, selected.Id, rightInner.Id, rightOuter.Id },
				game.Player1.Choice.Choices);
		}

		[Fact]
		public void Mother_ReducesTheChosenCardAndContinuesWithLessReductionInBothDirections()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable leftOuter = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);
			IPlayable leftInner = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);
			IPlayable selected = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);
			IPlayable rightInner = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);
			IPlayable rightOuter = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);
			IPlayable mother = CardPlayTestHelper.Hand(game, "BE_036");

			CardPlayTestHelper.Play(game, mother);
			int choiceIndex = game.Player1.Choice.Choices.ToList().IndexOf(selected.Id);
			Assert.True(choiceIndex >= 0);
			CardPlayTestHelper.Pick(game, choiceIndex);

			Assert.Equal(4, leftOuter.Cost);
			Assert.Equal(3, leftInner.Cost);
			Assert.Equal(2, selected.Cost);
			Assert.Equal(3, rightInner.Cost);
			Assert.Equal(4, rightOuter.Cost);
		}
	}
}
