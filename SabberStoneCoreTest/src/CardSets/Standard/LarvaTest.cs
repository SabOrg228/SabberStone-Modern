// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Rogue Combo and the Larva tokens. The tests use the public
	/// play path and assert the replay-backed pool (foreign classes only, no neutral t12).
	/// </summary>
	public class LarvaTest
	{
		private static readonly string[] ForeignLarvae =
		{
			"BE_720t1", "BE_720t2", "BE_720t4", "BE_720t5", "BE_720t6",
			"BE_720t7", "BE_720t8", "BE_720t9", "BE_720t10", "BE_720t11"
		};

		private static Game New() => FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.MAGE);

		private static void ActivateCombo(Game game) =>
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);

		private static List<IPlayable> LarvaeInHand(Game game) =>
			game.Player1.HandZone.Where(p => p.Card.Id.StartsWith("BE_720t")).ToList();

		private static void AssertForeignLarvae(Game game, int expected)
		{
			List<IPlayable> larvae = LarvaeInHand(game);
			Assert.Equal(expected, larvae.Count);
			Assert.All(larvae, larva =>
			{
				Assert.Contains(larva.Card.Id, ForeignLarvae);
				Assert.Equal(1, larva.Cost);
				Assert.True(larva.Combo);
			});
		}

		[Fact]
		public void BroodchamberTunneler_GetsOneForeignClassComboLarva()
		{
			Game game = New();

			FixtureGameBuilder.PlayMinion(game, "BE_720");

			AssertForeignLarvae(game, 1);
		}

		[Fact]
		public void AqirSwarmer_DeathrattleGetsTwoForeignClassComboLarvae()
		{
			Game game = New();
			Minion swarmer = FixtureGameBuilder.PlayMinion(game, "BE_722");

			FixtureGameBuilder.Kill(game, swarmer);

			AssertForeignLarvae(game, 2);
		}

		[Fact]
		public void Incubate_GetsThreeForeignClassComboLarvae()
		{
			Game game = New();

			CardPlayTestHelper.PlayFromHand(game, "BE_724");

			AssertForeignLarvae(game, 3);
		}

		[Fact]
		public void LarvaPool_ExcludesTheRogueAndNeutralTokens()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_724");

			List<string> ids = LarvaeInHand(game).Select(p => p.Card.Id).ToList();
			Assert.DoesNotContain("BE_720t3", ids);
			Assert.DoesNotContain("BE_720t12", ids);
			Assert.All(ids, id => Assert.Contains(id, ForeignLarvae));
		}

		[Fact]
		public void AqirGoliath_CostsTwoLessPerComboCardPlayedThisTurnAndDraws()
		{
			Game game = New();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Wisp);
			IPlayable goliath = CardPlayTestHelper.Hand(game, "BE_721");
			IPlayable combo = CardPlayTestHelper.Hand(game, "BE_720t5");

			Assert.Equal(8, goliath.Cost);
			ActivateCombo(game);
			CardPlayTestHelper.Play(game, combo);
			Assert.Equal(6, goliath.Cost);

			CardPlayTestHelper.Play(game, goliath);

			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == BoardAndWeaponFixture.Wisp);
		}

		[Fact]
		public void WanderingSeeker_DealsThreeAfterAComboCardOnly()
		{
			Game game = New();
			FixtureGameBuilder.PlayMinion(game, "BE_723");

			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(29, game.Player2.Hero.Health);

			CardPlayTestHelper.PlayFromHand(game, "BE_720t5");
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		[Fact]
		public void PaleLarva_RestoresTwoToTheSelectedFriendlyCharacter()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "CS2_062"); // Hellfire, three damage to all characters
			IPlayable larva = CardPlayTestHelper.Hand(game, "BE_720t1");

			CardPlayTestHelper.Play(game, larva, game.Player1.Hero);

			Assert.Equal(29, game.Player1.Hero.Health);
		}

		[Fact]
		public void BlueLarva_SummonsARandomBasicTotem()
		{
			Game game = New();
			ActivateCombo(game);
			IPlayable larva = CardPlayTestHelper.Hand(game, "BE_720t2");

			CardPlayTestHelper.Play(game, larva);

			Minion totem = Assert.Single(game.Player1.BoardZone, m => m.Card.Id != "BE_720t2");
			Assert.Contains(totem.Card.Id, Cards.BasicTotems.Select(card => card.Id));
		}

		[Fact]
		public void BrownLarva_GivesTheHeroAttackAndArmorForThisTurn()
		{
			Game game = New();
			ActivateCombo(game);
			IPlayable larva = CardPlayTestHelper.Hand(game, "BE_720t6");

			CardPlayTestHelper.Play(game, larva);

			Assert.Equal(1, game.Player1.Hero.AttackDamage);
			Assert.Equal(1, game.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void DarkLarva_SummonsAChargeGhoulThatDiesAtEndOfTurn()
		{
			Game game = New();
			ActivateCombo(game);
			IPlayable larva = CardPlayTestHelper.Hand(game, "BE_720t11");

			CardPlayTestHelper.Play(game, larva);

			Minion ghoul = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "HERO_11bpt");
			Assert.Equal((1, 1), (ghoul.AttackDamage, ghoul.Health));
			Assert.True(ghoul.HasCharge);
			CardPlayTestHelper.EndTurn(game);
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "HERO_11bpt");
		}

		[Fact]
		public void BlackLarva_EquipsTheOneTwoDagger()
		{
			Game game = New();
			ActivateCombo(game);
			IPlayable larva = CardPlayTestHelper.Hand(game, "BE_720t3");

			CardPlayTestHelper.Play(game, larva);

			Assert.NotNull(game.Player1.Hero.Weapon);
			Assert.Equal("CS2_082", game.Player1.Hero.Weapon.Card.Id);
			Assert.Equal(1, game.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(2, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void YellowLarva_SummonsASilverHandRecruit()
		{
			Game game = New();
			ActivateCombo(game);
			IPlayable larva = CardPlayTestHelper.Hand(game, "BE_720t4");

			CardPlayTestHelper.Play(game, larva);

			Minion recruit = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CS2_101t");
			Assert.Equal((1, 1), (recruit.AttackDamage, recruit.Health));
		}

		[Fact]
		public void PurpleLarva_DrawsACardAndDamagesItsHero()
		{
			Game game = New();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Wisp);
			ActivateCombo(game);
			IPlayable larva = CardPlayTestHelper.Hand(game, "BE_720t7");

			CardPlayTestHelper.Play(game, larva);

			Assert.Equal(28, game.Player1.Hero.Health);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == BoardAndWeaponFixture.Wisp);
		}

		[Fact]
		public void CyanLarva_DealsOneToTheChosenEnemyCharacter()
		{
			Game game = New();
			ActivateCombo(game);
			IPlayable larva = CardPlayTestHelper.Hand(game, "BE_720t8");

			CardPlayTestHelper.Play(game, larva, game.Player2.Hero);

			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void RedLarva_GainsTwoArmor()
		{
			Game game = New();
			ActivateCombo(game);
			IPlayable larva = CardPlayTestHelper.Hand(game, "BE_720t9");

			CardPlayTestHelper.Play(game, larva);

			Assert.Equal(2, game.Player1.Hero.Armor);
		}

		[Fact]
		public void NeonLarva_GivesTheHeroAttackForThisTurn()
		{
			Game game = New();
			ActivateCombo(game);
			IPlayable larva = CardPlayTestHelper.Hand(game, "BE_720t10");

			CardPlayTestHelper.Play(game, larva);

			Assert.Equal(1, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}
	}
}
