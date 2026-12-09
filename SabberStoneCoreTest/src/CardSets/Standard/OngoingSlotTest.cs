// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Playable has one OngoingEffect slot. AT_049 Thunder Bluff Valiant attaches OngoingEnchant AT_049e to
	/// its totem, occupying the slot where EX1_565 Flametongue Totem stores its AdjacentAura. The aura remained
	/// in Game.Auras without an owner: silence removed only the OngoingEnchant, leaving neighbors at +2.
	/// After the totem died, cloning restored the aura in the dead totem's slot.
	/// </summary>
	public class OngoingSlotTest
	{
		// Hunter: Steady Shot has no target, any hero power triggers Inspire.
		internal static Game NewGame()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = CardClass.HUNTER,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = TestUtils.VanillaDeck(),
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			return game;
		}

		internal static IPlayable Play(Game game, string cardId, ICharacter target = null)
		{
			return Play(game, Generic.DrawCard(game.CurrentPlayer, Cards.FromId(cardId)), target);
		}

		internal static IPlayable Play(Game game, IPlayable card, ICharacter target = null)
		{
			PlayerTask task = game.CurrentPlayer.Options()
				.OfType<PlayCardTask>()
				.Where(o => ReferenceEquals(o.Source, card) && ReferenceEquals(o.Target, target))
				.OrderByDescending(o => o.ZonePosition)
				.First();
			game.Process(task);
			return card;
		}

		private static void HeroPower(Game game)
		{
			game.Process(game.CurrentPlayer.Options().First(o => o.PlayerTaskType == PlayerTaskType.HERO_POWER));
		}

		internal static void EndTurns(Game game)
		{
			game.Process(EndTurnTask.Any(game.CurrentPlayer));
			game.Process(EndTurnTask.Any(game.CurrentPlayer));
		}

		// Board: Wisp | Flametongue Totem | Thunder Bluff Valiant, then one Inspire on the next turn.
		private static (Minion wisp, Minion totem, Minion valiant) BuffedTotem(Game game)
		{
			var wisp = (Minion)Play(game, "CS2_231");
			var totem = (Minion)Play(game, "EX1_565");
			var valiant = (Minion)Play(game, "AT_049");
			EndTurns(game);
			HeroPower(game);
			return (wisp, totem, valiant);
		}

		[Fact]
		public void InspireBuffsTotemAndFlametongueAuraStays()
		{
			Game game = NewGame();
			(Minion wisp, Minion totem, Minion valiant) = BuffedTotem(game);

			// 251952 AT_049 is "Battlecry and Inspire", so the totem has +2 from the play too.
			Assert.Equal(totem.Card.ATK + 4, totem.AttackDamage);
			Assert.Equal(wisp.Card.ATK + 2, wisp.AttackDamage);
			Assert.Equal(valiant.Card.ATK + 2, valiant.AttackDamage);

			EndTurns(game);
			HeroPower(game);

			Assert.Equal(totem.Card.ATK + 6, totem.AttackDamage);
			Assert.Equal(wisp.Card.ATK + 2, wisp.AttackDamage);
		}

		[Fact]
		public void SilencedFlametongueStopsBuffingNeighbours()
		{
			Game game = NewGame();
			(Minion wisp, Minion totem, Minion valiant) = BuffedTotem(game);

			Play(game, "CS2_203", totem); // Ironbeak Owl, placed right of the Valiant

			Assert.True(totem.IsSilenced);
			Assert.Equal(totem.Card.ATK, totem.AttackDamage);
			Assert.Equal(wisp.Card.ATK, wisp.AttackDamage);
			Assert.Equal(valiant.Card.ATK, valiant.AttackDamage);
			Assert.Null(totem.OngoingEffect);
			Assert.Equal(game.Hash(), game.Clone(resetRandomSeed: false).Hash());
		}

		[Fact]
		public void DeadFlametongueAuraIsNotResurrectedByClone()
		{
			Game game = NewGame();
			(Minion wisp, Minion totem, Minion _) = BuffedTotem(game);
			Assert.True(totem.Health <= 3);

			Play(game, "EX1_539", totem); // Kill Command, 3 damage

			Assert.Equal(Zone.GRAVEYARD, totem.Zone.Type);
			Assert.Equal(wisp.Card.ATK, wisp.AttackDamage);
			Assert.Null(totem.OngoingEffect);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Null(clone.IdEntityDic[totem.Id] is IPlayable p ? p.OngoingEffect : null);
			Assert.Equal(game.Hash(), clone.Hash());
		}
	}
}
