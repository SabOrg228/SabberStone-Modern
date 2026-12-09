// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class IcecrownTest
	{
		[Theory]
		[InlineData(1, "ICC_832pa", 3, 0)]
		[InlineData(2, "ICC_832pb", 0, 3)]
		public void PlagueLord_HeroPowerOptionResolvesItsLinkedChild(int choice, string childId,
			int armorGain, int attackGain)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "ICC_832", chooseOne: 1);

			HeroPower power = game.Player1.Hero.HeroPower;
			Assert.Equal("ICC_832p", power.Card.Id);
			Assert.Equal(new[] { "ICC_832pa", "ICC_832pb" },
				power.ChooseOnePlayables.Select(option => option.Card.Id));
			Assert.Equal(childId, power.ChooseOnePlayables[choice - 1].Card.Id);

			PlayerTask task = CardPlayTestHelper.HeroPowerOptions(game).Single(option => option.ChooseOne == choice);
			int armorBefore = game.Player1.Hero.Armor;
			int attackBefore = game.Player1.Hero.AttackDamage;

			Assert.True(game.Process(task));
			Assert.Equal(armorBefore + armorGain, game.Player1.Hero.Armor);
			Assert.Equal(attackBefore + attackGain, game.Player1.Hero.AttackDamage);
			Assert.Equal(1, game.Player1.RemainingMana);
		}

		[Fact]
		public void Valeera_ShadowReflectionCopiesEachPlayedCardAndCanBePlayed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.ClearDeck(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "ICC_827");

			Assert.Equal("ICC_827p", game.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "ICC_827t");
			CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			IPlayable shadowCopy = Assert.Single(game.Player1.HandZone,
				card => card.Card.Id == "CS2_182");
			Assert.Equal(4, shadowCopy.Card.ATK);
			Assert.Equal(5, shadowCopy.Card.Health);

			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			IPlayable latestCopy = Assert.Single(game.Player1.HandZone,
				card => card.Card.Id == "CS2_231");
			Assert.Equal(0, latestCopy.Cost);
			CardPlayTestHelper.Play(game, latestCopy);

			Assert.Equal(2, game.Player1.BoardZone.Count(minion => minion.Card.Id == "CS2_231"));
			Minion playedCopy = game.Player1.BoardZone.Single(minion => minion.Id == latestCopy.Id);
			Assert.Equal("CS2_231", playedCopy.Card.Id);
			Assert.Equal(1, playedCopy.AttackDamage);
			Assert.Equal(1, playedCopy.Health);
			Assert.False(playedCopy.HasCharge);
			Assert.Empty(playedCopy.AppliedEnchantments);
		}

		[Fact]
		public void Valeera_ShadowReflectionLosesOldDiscountButKeepsTheActiveHandAura()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "GVG_006");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "ICC_827");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "BOT_907");
			IPlayable reflection = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "BOT_907");
			Assert.Equal(0, reflection.Cost);

			CardPlayTestHelper.PlayFromHand(game, "GVG_096");

			IPlayable newForm = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "GVG_096");
			Assert.Equal(reflection.Id, newForm.Id);
			Assert.Equal(3, newForm.Cost);
		}

		[Fact]
		public void FrostLichJaina_WaterElementalFreezesTheCharacterItDamages()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "ICC_833");

			Minion elemental = Assert.Single(game.Player1.BoardZone,
				minion => minion.Card.Id == "ICC_833t");
			Assert.Equal(3, elemental.AttackDamage);
			Assert.Equal(6, elemental.Health);
			Assert.True(elemental.HasLifeSteal);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			PlayerTask attack = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				ReferenceEquals(option.Source, elemental) && ReferenceEquals(option.Target, yeti));
			Assert.True(game.Process(attack));

			Assert.Equal(2, yeti.Health);
			Assert.True(yeti.IsFrozen);
			Assert.Equal(2, elemental.Health);
		}
	}
}
