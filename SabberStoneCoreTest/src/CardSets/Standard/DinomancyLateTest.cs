// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class DinomancyLateTest
	{
		[Fact]
		public void Dinomancy_GivesABeastThreeAttackAndHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.HUNTER);
			IPlayable dinomancy = CardPlayTestHelper.Hand(game, "UNG_917");
			PlayerTask playDinomancy = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && option.Source == dinomancy);
			Assert.True(game.Process(playDinomancy));

			Minion beast = CardPlayTestHelper.Board(game.Player1, "CS2_172");
			PlayerTask useDinomancy = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.HERO_POWER && option.Target == beast);
			Assert.True(game.Process(useDinomancy));

			Assert.Equal(6, beast.AttackDamage);
			Assert.Equal(5, beast.Health);
		}

		[Theory]
		[InlineData("UNG_034", "CS2_024", 2, 1)] // Frostbolt
		[InlineData("UNG_034", "CS2_004", 1, 1)] // Power Word: Shield
		[InlineData("UNG_034", "CS2_008", 0, 0)] // Moonfire
		public void RadiantElemental_TwoCopiesKeepSpellsAtLeastOneMana(
			string radiantElementalId, string spellId, int printedCost, int expectedCost)
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST, CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, radiantElementalId);
			FixtureGameBuilder.PlayMinion(game, radiantElementalId);
			Assert.Equal(2, game.Player1.BoardZone.Count(minion => minion.Card.Id == radiantElementalId));

			IPlayable spell = CardPlayTestHelper.Hand(game, spellId);
			Assert.Equal(printedCost, spell.Card.Cost);
			game.AuraUpdate();
			Assert.Equal(expectedCost, spell.Cost);
		}
	}
}
