// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// BE_303 and BE_171. Both cards remember spell
	/// schools played while the card is held, and require two different schools.
	/// Every assertion is reached through Controller.Options() -> Game.Process().
	/// </summary>
	public class ScorchfistScholarSchoolsTest
	{
		private const string Primus = "BE_171";
		private const string Scorchfist = "BE_303";
		private const string ShadowWordPain = "CS2_234";

		private static Game New() => BoardAndWeaponFixture.NewGame(CardClass.SHAMAN, CardClass.MAGE);

		private static void CastDifferentSchools(Game game)
		{
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero); // Nature
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero); // Fire
		}

		private static void CastTwoShadowSpells(Game game)
		{
			Minion first = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			Minion second = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, ShadowWordPain, first);
			CardPlayTestHelper.PlayFromHand(game, ShadowWordPain, second);
		}

		[Fact]
		public void ScorchfistScholar_TwoDifferentSchoolsWhileHeld_DealsFourToAllEnemies()
		{
			Game game = New();
			IPlayable scholar = CardPlayTestHelper.Hand(game, Scorchfist);

			CastDifferentSchools(game);
			Assert.Contains(scholar, game.Player1.HandZone);

			CardPlayTestHelper.Play(game, scholar);

			Assert.Equal(19, game.Player2.Hero.Health);
		}

		[Fact]
		public void ScorchfistScholar_TwoSpellsOfOneSchoolWhileHeld_DoesNotDealFour()
		{
			Game game = New();
			IPlayable scholar = CardPlayTestHelper.Hand(game, Scorchfist);

			CastTwoShadowSpells(game);
			CardPlayTestHelper.Play(game, scholar);

			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void PrimusOfPower_TwoDifferentSchoolsWhileHeld_SummonsACopy()
		{
			Game game = New();
			IPlayable primus = CardPlayTestHelper.Hand(game, Primus);

			CastDifferentSchools(game);
			Assert.Contains(primus, game.Player1.HandZone);

			CardPlayTestHelper.Play(game, primus);

			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == Primus));
		}

		[Fact]
		public void PrimusOfPower_TwoSpellsOfOneSchoolWhileHeld_DoesNotSummonACopy()
		{
			Game game = New();
			IPlayable primus = CardPlayTestHelper.Hand(game, Primus);

			CastTwoShadowSpells(game);
			CardPlayTestHelper.Play(game, primus);

			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == Primus);
		}

		[Fact]
		public void ScorchfistScholar_SpellBeforeItEntersHand_IsNotCounted()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			IPlayable scholar = CardPlayTestHelper.Hand(game, Scorchfist);

			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			CardPlayTestHelper.Play(game, scholar);

			Assert.Equal(23, game.Player2.Hero.Health);
		}

		[Fact]
		public void PrimusOfPower_SpellBeforeItEntersHand_IsNotCounted()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			IPlayable primus = CardPlayTestHelper.Hand(game, Primus);

			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			CardPlayTestHelper.Play(game, primus);

			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == Primus);
		}

		[Fact]
		public void ScorchfistScholar_CloneAfterOneSchool_KeepsBranchesIndependent()
		{
			Game game = New();
			IPlayable scholar = CardPlayTestHelper.Hand(game, Scorchfist);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);

			Game clone = game.Clone(resetRandomSeed: false);
			IPlayable clonedScholar = clone.IdEntityDic[scholar.Id];

			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			CardPlayTestHelper.Play(game, scholar);
			CardPlayTestHelper.Play(clone, clonedScholar);

			Assert.Equal(19, game.Player2.Hero.Health);
			Assert.Equal(29, clone.Player2.Hero.Health);
		}

		[Fact]
		public void PrimusOfPower_CloneAfterOneSchool_KeepsBranchesIndependent()
		{
			Game game = New();
			IPlayable primus = CardPlayTestHelper.Hand(game, Primus);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);

			Game clone = game.Clone(resetRandomSeed: false);
			IPlayable clonedPrimus = clone.IdEntityDic[primus.Id];

			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			CardPlayTestHelper.Play(game, primus);
			CardPlayTestHelper.Play(clone, clonedPrimus);

			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == Primus));
			Assert.Single(clone.Player1.BoardZone, m => m.Card.Id == Primus);
		}
	}
}
