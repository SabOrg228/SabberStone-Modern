// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class FuzzRegressionTest
	{
		[Fact]
		public void FacelessManipulatorCopiesMiniChiaDrakeWithItsChoiceOptions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID, format: FormatType.FT_WILD);
			IPlayable spell = Assert.Single(CardPlayTestHelper.Deck(game.Player1, "CS2_008"));
			var mini = (Minion)CardPlayTestHelper.PlayFromHand(game, "TOY_801t", chooseOne: 2);
			Assert.Same(game.Player1.HandZone, spell.Zone);
			IPlayable faceless = CardPlayTestHelper.Hand(game, "EX1_564");

			CardPlayTestHelper.Play(game, faceless, mini);

			Minion copy = game.Player1.BoardZone.Single(m => m.Id == faceless.Id);
			Assert.Equal("TOY_801t", copy.Card.Id);
			Assert.Equal(new[] { "TOY_801b", "TOY_801a" }, copy.ChooseOnePlayables.Select(p => p.Card.Id));
			Assert.Equal(1, copy.AttackDamage);
			Assert.Equal(1, copy.Health);
			Assert.Same(game.Player1.HandZone, spell.Zone);
		}

		[Fact]
		public void TheBeastWithinCastWithoutTargetDoesNotAttackWithAnEmptyList()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER, format: FormatType.FT_WILD);
			Minion victim = CardPlayTestHelper.Board(game.Player2, "CS2_171");
			var spell = (Spell)CardPlayTestHelper.Hand(game, "TRL_119");

			Generic.CastSpell(game.Player1, game, spell, null, 0);

			Assert.Equal(1, victim.Health);
			Assert.Equal(0, victim.Damage);
			Assert.Same(game.Player2.BoardZone, victim.Zone);
			Assert.Same(game.Player1.GraveyardZone, spell.Zone);
		}

		[Fact]
		public void BladedGauntletFollowsTheHeroAfterReplacement()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR, format: FormatType.FT_WILD);
			var gauntlet = (Weapon)CardPlayTestHelper.PlayFromHand(game, "LOOT_044");
			Hero oldHero = game.Player1.Hero;
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(2, oldHero.AttackDamage);
			CardPlayTestHelper.PassRound(game);

			var newHero = (Hero)CardPlayTestHelper.PlayFromHand(game, "BOT_238");

			Assert.Same(newHero, game.Player1.Hero);
			Assert.Same(gauntlet, newHero.Weapon);
			Assert.Equal(9, newHero.Armor);
			Assert.Equal(9, newHero.AttackDamage);
			Assert.Equal(0, oldHero.AttackDamage);
			Assert.DoesNotContain(game.Player1.Options(), o =>
				o.PlayerTaskType == PlayerTaskType.HERO_ATTACK && o.Target == game.Player2.Hero);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(9, clone.Player1.Hero.AttackDamage);
			Assert.Equal(game.Hash(), clone.Hash());
		}
	}
}
