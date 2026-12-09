// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Public-path tests for the armor family.</summary>
	public sealed class ArmorTest
	{
		[Fact]
		public void StoneGauntlet_ConvertsFiveHealthToArmorAfterTheHeroAttacks()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "BE_558");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(15, game.Player1.Hero.Damage);
			Assert.Equal(5, game.Player1.Hero.Armor);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void ShowOfForce_DealsThreeWhenArmorWasNotGainedThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_559", target);
			Assert.Equal(3, target.Damage);
			Assert.False(target.ToBeDestroyed);
		}

		[Fact]
		public void ShowOfForce_DestroysTheTargetAfterArmorWasGainedThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_572");
			CardPlayTestHelper.PlayFromHand(game, "BE_559", target);
			Assert.DoesNotContain(target, game.Player2.BoardZone);
		}

		[Fact]
		public void ShowOfForce_DestroysTheTargetAfterArmorWasGainedThenSpentThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "BE_572");
			CardPlayTestHelper.PlayFromHand(game, "BE_561");
			Location location = Assert.IsType<Location>(game.Player1.BoardZone.Single(p => p.Card.Id == "BE_561"));
			PlayerTask activate = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && ReferenceEquals(option.Source, location));
			Assert.True(game.Process(activate));
			Assert.Equal(0, game.Player1.Hero.Armor);

			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_559", target);

			Assert.DoesNotContain(target, game.Player2.BoardZone);
		}

		[Fact]
		public void ShowOfForce_DoesNotDestroyAfterArmorWasGainedOnAPreviousTurnAndSpentThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "BE_572");
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, game.Player1.Hero.Armor);

			CardPlayTestHelper.PlayFromHand(game, "BE_561");
			Location location = Assert.IsType<Location>(game.Player1.BoardZone.Single(p => p.Card.Id == "BE_561"));
			PlayerTask activate = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && ReferenceEquals(option.Source, location));
			Assert.True(game.Process(activate));
			Assert.Equal(0, game.Player1.Hero.Armor);

			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_559", target);

			Assert.Equal(3, target.Damage);
			Assert.Contains(target, game.Player2.BoardZone);
		}

		[Fact]
		public void ShowOfForce_CloneKeepsTheArmorGainCounterIndependent()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "BE_572");
			Game clone = game.Clone(resetRandomSeed: false);

			CardPlayTestHelper.PassRound(game);
			Minion originalTarget = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_559", originalTarget);
			Assert.Equal(3, originalTarget.Damage);
			Assert.Contains(originalTarget, game.Player2.BoardZone);

			Minion cloneTarget = CardPlayTestHelper.Board(clone.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(clone, "BE_559", cloneTarget);
			Assert.DoesNotContain(cloneTarget, clone.Player2.BoardZone);
		}

		[Fact]
		public void ForgeOfOrigination_SpendsThreeArmorToBuffTheSummonedGolem()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			game.Player1.Hero.Armor = 3;
			CardPlayTestHelper.PlayFromHand(game, "BE_561");
			Location location = Assert.IsType<Location>(game.Player1.BoardZone.Single(p => p.Card.Id == "BE_561"));
			Assert.Equal(CardType.LOCATION, location.Card.Type);
			Assert.True(location.Card.Implemented);
			Assert.NotNull(location.Card.Power?.PowerTask);
			Assert.True(location.CanActivate);
			PlayerTask activate = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && ReferenceEquals(option.Source, location));
			Assert.True(game.Process(activate));
			Minion golem = Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "BE_561t"));
			Assert.Equal((6, 6, true), (golem.AttackDamage, golem.Health, golem.HasTaunt));
			Assert.Equal(0, game.Player1.Hero.Armor);
		}

		[Fact]
		public void AnvilOfReshaping_PaysItsTwoCostFromArmorAndGivesTemporaryAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			game.Player1.BaseMana = 0;
			game.Player1.Hero.Armor = 2;
			CardPlayTestHelper.PlayFromHand(game, "BE_042");
			Assert.Equal(0, game.Player1.Hero.Armor);
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			Assert.Equal(0, game.Player1.UsedMana);
		}

		[Fact]
		public void AnvilOfReshaping_IsNotOfferedWithoutEnoughArmor()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			game.Player1.Hero.Armor = 1;
			IPlayable anvil = CardPlayTestHelper.Hand(game, "BE_042");
			Assert.Null(CardPlayTestHelper.PlayOption(game, anvil));
		}

		[Fact]
		public void AnvilOfReshaping_UsesItsDiscountedCostWhenPaidWithArmor()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			game.Player1.Hero.Armor = 1;
			CardPlayTestHelper.PlayFromHand(game, "BE_008");
			IPlayable anvil = CardPlayTestHelper.Hand(game, "BE_042");
			Assert.Equal(2, anvil.Cost);

			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Yeti);
			Assert.Equal(1, anvil.Cost);
			int usedManaBefore = game.Player1.UsedMana;

			CardPlayTestHelper.Play(game, anvil);

			Assert.Equal(0, game.Player1.Hero.Armor);
			Assert.Equal(usedManaBefore, game.Player1.UsedMana);
			Assert.Equal(1, ((Playable)anvil).PlayedCost);
			Assert.Equal(0, ((Playable)anvil).PlayedManaCost);
		}

		[Fact]
		public void Lightcaller_LifestealsForBothHeroes()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			game.Player1.Hero.Damage = 10;
			game.Player2.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "BE_000");
			Weapon weapon = Assert.IsType<Weapon>(game.Player1.Hero.Weapon);
			Assert.Equal(CardType.WEAPON, weapon.Card.Type);
			Assert.True(weapon.Card.LifeSteal);
			Assert.True(weapon.HasLifeSteal);
			Assert.Equal(4, weapon.AttackDamage);
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			Assert.True(game.Player1.Hero.HasLifeSteal);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(24, game.Player1.Hero.Health);
			Assert.Equal(20, game.Player2.Hero.Health);
		}
	}
}
