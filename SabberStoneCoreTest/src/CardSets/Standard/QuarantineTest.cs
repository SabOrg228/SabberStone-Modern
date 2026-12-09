// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Acceptance tests for seven previously quarantined cards. Every card effect
	/// is exercised through Controller.Options() and Game.Process().
	/// </summary>
	public sealed class QuarantineTest
	{
		private const string Yeti = "CS2_182";
		private const string Backstab = "CS2_072";
		private const string ArcaneShot = "DS1_185";

		private static int Damage(ICharacter character) => character[GameTag.DAMAGE];

		// ---------------- GDB_472 Talgath ----------------

		[Fact]
		public void Talgath_DoublesDamageOnlyWhileAnEnemyMinionIsUndamaged()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion target = CardPlayTestHelper.Board(game.Player2, Yeti);
			FixtureGameBuilder.PlayMinion(game, "GDB_472");

			CardPlayTestHelper.PlayFromHand(game, "CS2_008", target);
			Assert.Equal(2, Damage(target));

			CardPlayTestHelper.PlayFromHand(game, "CS2_008", target);
			Assert.Equal(3, Damage(target));
		}

		[Fact]
		public void Talgath_SilencedEnemyTargetStillTakesDoubleDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player2, Yeti);
			FixtureGameBuilder.PlayMinion(game, "GDB_472");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", target);
			Assert.True(target.IsSilenced);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", target);

			Assert.Equal(2, Damage(target));
		}

		[Fact]
		public void Talgath_SilencedSourceStopsDoublingDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player2, Yeti);
			Minion talgath = FixtureGameBuilder.PlayMinion(game, "GDB_472");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", talgath);
			Assert.True(talgath.IsSilenced);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", target);

			Assert.Equal(1, Damage(target));
		}

		[Fact]
		public void Talgath_ComboAddsBackstabAfterAnotherCardThisTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			FixtureGameBuilder.PlayMinion(game, Yeti);
			FixtureGameBuilder.PlayMinion(game, "GDB_472");

			IPlayable backstab = Assert.Single(game.Player1.HandZone, card => card.Card.Id == Backstab);
			Assert.Equal(0, backstab.Cost);
		}

		// ---------------- AV_226 Ice Trap ----------------

		[Fact]
		public void IceTrap_ReturnsTheOpponentsSpellWithOneMoreCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "AV_226");
			Assert.Single(game.Player1.SecretZone);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
			CardPlayTestHelper.Play(game, fireball, game.Player1.Hero);

			Assert.Equal(0, Damage(game.Player1.Hero));
			IPlayable returned = Assert.Single(game.Player2.HandZone);
			Assert.Equal("CS2_029", returned.Card.Id);
			Assert.Equal(5, returned.Cost);
			Assert.NotSame(fireball, returned);
			Assert.Empty(game.Player1.SecretZone);
			game.Player2.UsedMana = 0;
			CardPlayTestHelper.Play(game, returned, game.Player1.Hero);
			Assert.Equal(6, Damage(game.Player1.Hero));
			Assert.Equal(5, game.Player2.UsedMana);
		}

		[Fact]
		public void IceTrap_DoesNotTriggerOnAnEnemyMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "AV_226");
			CardPlayTestHelper.EndTurn(game);

			IPlayable yeti = CardPlayTestHelper.Hand(game, Yeti, game.Player2);
			CardPlayTestHelper.Play(game, yeti);

			Assert.Single(game.Player1.SecretZone);
			Assert.Same(yeti, Assert.Single(game.Player2.BoardZone));
		}

		// ---------------- BT_493 Priestess of Fury ----------------

		[Fact]
		public void PriestessOfFury_DealsExactlySixRandomlySplitAmongEnemiesAtTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			FixtureGameBuilder.PlayMinion(game, "BT_493");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "NEW1_030");

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(6, Damage(game.Player2.Hero) + Damage(enemy));
			Assert.Equal(0, Damage(game.Player1.Hero));
		}

		// ---------------- EDR_481 Mythical Runebear ----------------

		[Fact]
		public void MythicalRunebear_HasTauntAndDoesNotCopyBelowFourAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion bear = FixtureGameBuilder.PlayMinion(game, "EDR_481");

			Assert.Equal(3, bear.AttackDamage);
			Assert.Equal(4, bear.Health);
			Assert.True(bear.HasTaunt);
			Assert.Single(game.Player1.BoardZone);
		}

		[Fact]
		public void MythicalRunebear_AtFourAttackSummonsACopy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion bear = (Minion)CardPlayTestHelper.Hand(game, "EDR_481");
			bear.AttackDamage = 4;
			CardPlayTestHelper.Play(game, bear);

			Minion[] bears = game.Player1.BoardZone.Where(minion => minion.Card.Id == "EDR_481").ToArray();
			Assert.Equal(2, bears.Length);
			Assert.All(bears, copy =>
			{
				Assert.Equal(4, copy.Health);
				Assert.True(copy.HasTaunt);
			});
		}

		// ---------------- NX2_027 Fleshshaper ----------------

		[Fact]
		public void Fleshshaper_HasTauntAndDoesNotCopyBelowFiveArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion fleshshaper = FixtureGameBuilder.PlayMinion(game, "NX2_027");

			Assert.Equal(3, fleshshaper.AttackDamage);
			Assert.Equal(8, fleshshaper.Health);
			Assert.True(fleshshaper.HasTaunt);
			Assert.Single(game.Player1.BoardZone);
		}

		[Fact]
		public void Fleshshaper_AtFiveArmorSummonsACopy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			game.Player1.Hero.Armor = 5;
			FixtureGameBuilder.PlayMinion(game, "NX2_027");

			Minion[] fleshshapers = game.Player1.BoardZone.Where(minion => minion.Card.Id == "NX2_027").ToArray();
			Assert.Equal(2, fleshshapers.Length);
			Assert.All(fleshshapers, copy =>
			{
				Assert.Equal(3, copy.AttackDamage);
				Assert.Equal(8, copy.Health);
				Assert.True(copy.HasTaunt);
			});
		}

		// ---------------- REV_021 Kael'thas Sinstrider ----------------

		[Fact]
		public void Kaelthas_EveryThirdMinionEachTurnCostsZeroAndSpellsDoNotCount()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "REV_021");
			CardPlayTestHelper.PassRound(game);

			IPlayable first = CardPlayTestHelper.Hand(game, Yeti);
			IPlayable second = CardPlayTestHelper.Hand(game, Yeti);
			IPlayable third = CardPlayTestHelper.Hand(game, Yeti);
			game.AuraUpdate();
			Assert.Equal(4, first.Cost);
			Assert.Equal(4, second.Cost);
			Assert.Equal(4, third.Cost);

			CardPlayTestHelper.Play(game, first);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(4, second.Cost);
			Assert.Equal(4, third.Cost);
			CardPlayTestHelper.Play(game, second);
			Assert.Equal(0, third.Cost);
			CardPlayTestHelper.Play(game, third);
			Assert.Equal(8, game.Player1.UsedMana);
		}

		// ---------------- WW_813 Starshooter ----------------

		[Fact]
		public void Starshooter_AfterYourHeroAttacksAddsArcaneShot()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "WW_813");
			Assert.Equal(2, game.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(3, game.Player1.Hero.Weapon.Durability);

			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.Equal(2, Damage(game.Player2.Hero));
			Assert.Equal(2, game.Player1.Hero.Weapon.Durability);
			IPlayable shot = Assert.Single(game.Player1.HandZone, card => card.Card.Id == ArcaneShot);
			Assert.Equal(1, shot.Cost);
		}

		[Fact]
		public void Starshooter_DoesNotTriggerAfterAMinionAttacks()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "WW_813");
			Minion attacker = CardPlayTestHelper.Board(game.Player1, Yeti);

			CardPlayTestHelper.Attack(game, attacker, game.Player2.Hero);

			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == ArcaneShot);
			Assert.Equal(3, game.Player1.Hero.Weapon.Durability);
		}
	}
}
