// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class IgnisTest
	{
		private static void Forge(Game game, IPlayable card)
		{
			PlayerTask task = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.FORGE && ReferenceEquals(option.Source, card));
			Assert.True(game.Process(task));
		}

		private static IPlayable CraftWeapon(Game game, string baseId, string specialId, int seed, string traitId = null)
		{
			IPlayable forgeable = CardPlayTestHelper.Hand(game, "TTN_801");
			Forge(game, forgeable);
			Assert.Equal("TTN_801t", forgeable.Card.Id);
			CardPlayTestHelper.Play(game, forgeable);

			game.SetRandomSeed(seed);
			CardPlayTestHelper.PlayFromHand(game, "TTN_751");
			Card[] bases = CardPlayTestHelper.ChoiceCards(game);
			int baseIndex = bases.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == baseId).index;
			CardPlayTestHelper.Pick(game, baseIndex);

			Card[] traits = CardPlayTestHelper.ChoiceCards(game);
			int traitIndex = traitId == null ? 0 : traits.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == traitId).index;
			Card trait = traits[traitIndex];
			CardPlayTestHelper.Pick(game, traitIndex);
			Card[] specials = CardPlayTestHelper.ChoiceCards(game);
			int specialIndex = specials.Select((card, index) => new { card, index })
				.Single(x => x.card.Id == specialId).index;
			CardPlayTestHelper.Pick(game, specialIndex);

			IPlayable weapon = Assert.Single(game.Player1.HandZone);
			Assert.Equal(baseId, weapon.Card.Id);
			Assert.Equal(trait.AssetId, weapon.Card[GameTag.MODULAR_ENTITY_PART_1]);
			Assert.Equal(Cards.FromId(specialId).AssetId, weapon.Card[GameTag.MODULAR_ENTITY_PART_2]);
			// Forge and Ignis spent this turn's mana; the crafted weapon keeps its real cost.
			game.Player1.UsedMana = 0;
			return weapon;
		}

		[Fact]
		public void Ignis_CraftsAfterAPlayedForgedCardThisGame()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable forgeable = CardPlayTestHelper.Hand(game, "TTN_801");
			Forge(game, forgeable);
			CardPlayTestHelper.Play(game, forgeable);

			CardPlayTestHelper.PlayFromHand(game, "TTN_751");
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
		}

		[Fact]
		public void Ignis_TierTenBattlecryDealsSixDamageToAnEnemyHero()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable weapon = CraftWeapon(game, "TTN_060t2", "TTN_060t12t1", 251952);
			game.Player1.BaseMana = 20;
			game.Player1.UsedMana = 0;

			int before = game.Player2.Hero.Health;
			CardPlayTestHelper.Play(game, weapon, game.Player2.Hero);
			Assert.Equal(before - 6, game.Player2.Hero.Health);
		}

		[Fact]
		public void Ignis_TierTenWeaponDeathrattleDealsFourDamageWhenTheWeaponBreaks()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable weapon = CraftWeapon(game, "TTN_060t2", "TTN_060t7t1", 1);
			CardPlayTestHelper.Play(game, weapon);
			game.Player1.Hero.Weapon.Durability = 1;
			int attack = game.Player1.Hero.AttackDamage;
			int before = game.Player2.Hero.Health;

			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.Equal(before - attack - 4, game.Player2.Hero.Health);
			Assert.Null(game.Player1.Hero.Weapon);
		}

		[Fact]
		public void Ignis_CleaveUsesTheHeroAttackDamageAgainstBothNeighbours()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable weapon = CraftWeapon(game, "TTN_060t2", "TTN_060t12t1", 3, "TTN_060t6");
			CardPlayTestHelper.Play(game, weapon, game.Player2.Hero);
			Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			int attack = game.Player1.Hero.AttackDamage;
			int leftBefore = left.Health;
			int targetBefore = target.Health;
			int rightBefore = right.Health;

			CardPlayTestHelper.Attack(game, game.Player1.Hero, target);

			Assert.Equal(leftBefore - attack, left.Health);
			Assert.Equal(targetBefore - attack, target.Health);
			Assert.Equal(rightBefore - attack, right.Health);
		}

		[Fact]
		public void Ignis_ImmuneWhileAttackingProtectsTheHeroWithTheForgedTrait()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable weapon = CraftWeapon(game, "TTN_060t2", "TTN_060t13t1", 1, "TTN_060t9");
			CardPlayTestHelper.Play(game, weapon);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			int healthBefore = game.Player1.Hero.Health;

			CardPlayTestHelper.Attack(game, game.Player1.Hero, target);

			Assert.Equal(healthBefore, game.Player1.Hero.Health);
		}

		[Theory]
		[InlineData("TTN_060t", "TTN_060t13", 1)]
		[InlineData("TTN_060t1", "TTN_060t13t", 2)]
		[InlineData("TTN_060t2", "TTN_060t13t1", 3)]
		public void Ignis_AfterAttackDrawsTheTierAmount(string baseId, string specialId, int expectedDraws)
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable weapon = CraftWeapon(game, baseId, specialId, 1);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_172", "CS2_118", "CS2_119");
			game.Player1.BaseMana = 20;
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.Play(game, weapon);

			int handBefore = game.Player1.HandZone.Count;
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(expectedDraws, game.Player1.HandZone.Count - handBefore);
		}
	}
}
