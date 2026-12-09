// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.SimpleTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Engine regression tests with deterministic fixtures.
	/// Each fixture rebuilds the failing state; the action under test goes through
	/// Options() -> Game.Process.
	/// </summary>
	public class FuzzDefectsTest
	{
		// Seed w3147459: Fel Reaver removes the deck, JAIL_398's Deathrattle kills the Devour target.
		[Fact]
		public void Devourer_TargetKilledByThePlayTrigger_FizzlesInsteadOfThrowing()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player2, "GVG_016");                 // Fel Reaver
			Minion pirate = CardPlayTestHelper.Board(game.Player2, "GDB_333"); // Space Pirate 2/1: the Devour target
			CardPlayTestHelper.Deck(game.Player2, "CS2_182", "CS2_182", "JAIL_398");

			IPlayable devourerCard = CardPlayTestHelper.Hand(game, "REV_017t");
			CardPlayTestHelper.Play(game, devourerCard, pirate);

			Assert.IsType<GraveyardZone>(pirate.Zone);
			Minion devourer = game.Player1.BoardZone.Single();
			Card form = Cards.FromId("REV_017t");
			Assert.Equal(form[GameTag.ATK], devourer.AttackDamage);
			// JAIL_398 already hit the board for 3 before the battlecry; the fizzle adds no stats.
			Assert.Equal(form[GameTag.HEALTH] - 3, devourer.Health);
		}

		// Seed w3179415: a copied/composed Deathrattle runs without its payload enchantment target.
		[Fact]
		public void VoodooDoll_DeathrattleWithoutThePayloadEnchantment_Fizzles()
		{
			Game game = CardPlayTestHelper.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");

			Card payload = Cards.FromId("GIL_614e2");
			game.TaskQueue.Enqueue(payload.Power.DeathrattleTask, game.Player1, yeti, null);
			game.TaskQueue.Process();

			Assert.False(yeti.ToBeDestroyed);
			Assert.IsType<BoardZone>(yeti.Zone);
		}

		// Seed w3077957: the CAST_SPELL trigger passed the triggering spell as the task target.
		[Fact]
		public void CastRandomSpell_TriggeringSpellItself_IsNotRecast()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			var triggering = (Spell)CardPlayTestHelper.Hand(game, "BOT_101");
			// PlaySpell marks the spell before the CAST_SPELL trigger fires
			// (LightOfTheNewMoonCardsGen.ManualSpellInProgress is internal).
			triggering[(GameTag)90620] = 1;

			new CastRandomSpellTask(c => c.Type == CardType.SPELL && c.Cost == 3)
				.Process(game, game.Player1, game.Player1.Hero, triggering);

			Assert.DoesNotContain(triggering, game.Player1.GraveyardZone);
			Assert.Contains(game.Player1.GraveyardZone, p => p.Card.Type == CardType.SPELL && p.Card.Cost == 3);
		}

		// Seed w3068271: a when-drawn damage task killed a minion with no death phase.
		[Fact]
		public void TopdeckDamage_WhenDrawn_RunsTheDeathPhase()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Minion wisp = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.Deck(game.Player2, "AT_130"); // Sea Reaver

			Generic.Draw(game.Player2);

			Assert.IsType<GraveyardZone>(wisp.Zone);
			Assert.Empty(game.Player2.BoardZone);
		}
		// Seed w3094947: a damage-triggered damage chain recursed into itself (Mythical Terror's
		// forced attacks). Bolf + Sinful Brand reproduces the same self-feeding loop.
		[Fact]
		public void NestedDamageChain_BolfAndSinfulBrand_StopsInsteadOfOverflowing()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			Minion bolf = CardPlayTestHelper.Board(game.Player2, "AT_124");
			CardPlayTestHelper.PlayFromHand(game, "REV_506", bolf); // Sinful Brand on the enemy Bolf
			int heroHealth = game.Player2.Hero.Health;

			CardPlayTestHelper.PlayFromHand(game, "CS2_189", bolf); // Elven Archer starts the damage chain

			Assert.IsType<GraveyardZone>(bolf.Zone);
			Assert.Equal(heroHealth, game.Player2.Hero.Health);
		}
	}
}
