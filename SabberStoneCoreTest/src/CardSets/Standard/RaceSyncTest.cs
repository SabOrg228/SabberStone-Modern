// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class RaceSyncTest
	{
		private static Game CreateGame()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.HUNTER,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = TestUtils.VanillaDeck(),
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			return game;
		}

		private static IPlayable Play(Game game, string id, ICharacter target = null)
		{
			IPlayable source = Generic.DrawCard(game.CurrentPlayer, Cards.FromId(id));
			PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, source) &&
				(target == null || ReferenceEquals(o.Target, target)));
			Assert.NotNull(task);
			Assert.True(game.Process(task));
			return source;
		}

		private static HashSet<Race> SnapshotRaces(IEnumerable<string> snapshotRaces)
		{
			var races = new HashSet<Race>();
			foreach (string race in snapshotRaces)
				if (Enum.TryParse(race, out Race known) && known != Race.BLANK)
					races.Add(known);
			return races;
		}

		[Fact]
		public void CollectibleMinions_HaveSnapshotRaces()
		{
			Race[] all = Enum.GetValues(typeof(Race)).Cast<Race>()
				.Where(r => r != Race.INVALID && r != Race.ALL && r != Race.BLANK).ToArray();
			// The fixture contains every MINION record from HearthstoneJSON build 255130, projected to ID and races.
			// SHA-256 of the source enUS snapshot: 06e61ce4afd2bce9c2ff53de8c2c1cc0080df27aa4743c8eee3d63894d10dc04.
			using FileStream fixture = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", "minion-races-255130.json"));
			var byId = JsonSerializer.Deserialize<Dictionary<string, string[]>>(fixture);
			Assert.Equal(11846, byId.Count);

			var mismatches = new List<string>();
			foreach (Card card in Cards.All.Where(c => c.Collectible && c.Type == CardType.MINION))
			{
				if (!byId.TryGetValue(card.Id, out string[] snapshotRaces))
					continue;
				HashSet<Race> want = SnapshotRaces(snapshotRaces);
				if (want.Contains(Race.ALL))
				{
					if (card.GetRawRace() != Race.ALL)
						mismatches.Add($"{card.Id}: ALL");
					continue;
				}
				Race[] have = all.Where(card.IsRace).ToArray();
				if (!want.SetEquals(have))
					mismatches.Add($"{card.Id}: [{string.Join(",", have)}] != [{string.Join(",", want)}]");
			}
			Assert.True(mismatches.Count == 0, $"{mismatches.Count}: {string.Join("; ", mismatches.Take(20))}");
		}

		[Fact]
		public void SecondRace_CountsForSynergy()
		{
			// Mecharoo is Mech + Beast in 255130: Kill Command deals 5 with it on board, not 3.
			Game game = CreateGame();
			Play(game, "BOT_445");
			int health = game.CurrentOpponent.Hero.Health;
			Play(game, "EX1_539", game.CurrentOpponent.Hero);
			Assert.Equal(health - 5, game.CurrentOpponent.Hero.Health);
		}

		[Fact]
		public void OldMinionWithoutXmlRace_IsUndead()
		{
			// Wisp is Undead in 255130. Wailing Banshee's Deathrattle: give a random friendly Undead +2/+1.
			Game game = CreateGame();
			var wisp = (Minion)Play(game, "CS2_231");
			var banshee = (Minion)Play(game, "RLK_957");
			Play(game, "CS2_029", banshee); // Fireball
			Assert.Equal(1, game.CurrentPlayer.BoardZone.Count);
			Assert.Equal(3, wisp.AttackDamage);
			Assert.Equal(2, wisp.Health);
		}

		[Fact]
		public void RacelessInSnapshot_HasNoRace()
		{
			// Vanilla Fire Elemental has no minion type in 255130.
			Assert.False(Cards.FromId("VAN_CS2_042").IsRace(Race.ELEMENTAL));
		}
	}
}
