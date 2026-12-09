// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using static SabberStoneCoreTest.CardSets.Standard.OngoingSlotTest;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// DEEP_019 Crimson Expanse copies a damaged minion through Generic.Copy(..., Zone.PLAY). On a full board,
	/// no summon occurs, but Copy still clones the original's aura. Without its owner, Stormwind Champion's
	/// aura grants every minion another +1/+1, while the cloned game loses the aura.
	/// </summary>
	public class CopyAuraTest
	{
		// Known signature ArgumentOutOfRangeException@Enchants.AuraEffects..ctor (w4514): a location shares the
		// BoardZone with minions, and Stormwind Champion's aura tried to buff it.
		[Fact]
		public void LocationIsNotBuffedByMinionAura()
		{
			Game game = NewGame();
			var champion = (Minion)Play(game, "CS2_222");
			var wisp = (Minion)Play(game, "CS2_231");
			EndTurns(game);
			IPlayable location = Play(game, "DEEP_019");

			Assert.Equal(Zone.PLAY, location.Zone.Type);
			Assert.Equal(wisp.Card.ATK + 1, wisp.AttackDamage);
			Assert.Null(location.AuraEffects);
			EndTurns(game);
			Play(game, "CS2_222"); // a second Champion: AddAll over a board with the location
			Assert.Equal(wisp.Card.ATK + 2, wisp.AttackDamage);
			Assert.Equal(champion.Card.ATK + 1, champion.AttackDamage);
			Assert.Null(location.AuraEffects);
			Assert.Equal(game.Hash(), game.Clone(resetRandomSeed: false).Hash());
		}

		[Fact]
		public void CopyOnFullBoardDoesNotCloneTheAura()
		{
			Game game = NewGame();
			var champion = (Minion)Play(game, "CS2_222");
			Play(game, "CS2_189", champion); // Elven Archer: 1 damage
			for (int i = 0; i < 4; i++)
				Play(game, "CS2_231");
			EndTurns(game);
			IPlayable location = Play(game, "DEEP_019");
			Assert.True(game.Player1.BoardZone.IsFull);
			Assert.True(champion.Damage > 0);
			Minion[] others = game.Player1.BoardZone.Where(m => m != champion && m.Card.Type == CardType.MINION).ToArray();

			game.Process(game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
				ReferenceEquals(o.Source, location) && ReferenceEquals(o.Target, champion)));

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.All(others, m => Assert.Equal(m.Card.ATK + 1, m.AttackDamage));
			Assert.All(game.Auras, a => Assert.Equal(Zone.PLAY, a.Owner.Zone?.Type));
			Assert.Equal(game.Hash(), game.Clone(resetRandomSeed: false).Hash());
		}
	}
}
