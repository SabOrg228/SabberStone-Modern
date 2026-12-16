// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using SabberStoneBasicAI.Search;
using SabberStoneBasicAI.Policy;
using System.Text.Json.Serialization;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCoreConsole.Trajectory;

namespace SabberStoneCoreConsole.Lab
{
	public sealed record Side(string Code = null, int? Hero = null, int[] Main = null, int[] Band = null,
		string Format = null, string Policy = "random", int? Seed = null)
	{
		internal Deck Read()
		{
			if (Code != null)
			{
				if (Hero != null || Main != null || Band != null || Format != null)
					throw new ArgumentException("Supply either a deck code or a saved list.");
				return DeckSerializer.Deserialize(Code);
			}
			if (Format != "Wild" || Hero == null || Main == null)
				throw new ArgumentException("Expected Wild format, hero and main DBF list.");
			var deck = new Deck
			{
				Format = FormatType.FT_WILD, HeroDbfId = Hero.Value,
				CardDbfIds = Main.GroupBy(id => id).ToDictionary(g => g.Key, g => g.Count())
			};
			deck.Band.AddRange(Band ?? Array.Empty<int>());
			return deck;
		}
	}

	public sealed record LabOptions(Side A, Side B, int Games = 1, int? Seed = null, bool Swap = false,
		int MaxTurns = 100, int MaxActions = 2000, int MaxSeconds = 60,
		int SearchWidth = 32, int SearchNodes = 5000, int SearchDepth = 10)
	{
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		public bool MeasureDecisions { get; init; }
	}

	public sealed record StartDeck(int Hero, int[] Main, int[] Band, string Policy, int Seed, string Side,
		string Format = "Wild");

	public sealed record DecisionTime(string Side, double Milliseconds);

	public sealed class Match
	{
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<object> Decisions { get; init; }
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<DecisionTime> Timings { get; init; }
		public int Index { get; init; }
		public int Seed { get; init; }
		public StartDeck Player1 { get; init; }
		public StartDeck Player2 { get; init; }
		public List<string> Actions { get; } = new();
		public int Turns { get; set; }
		public string FirstSide { get; set; }
		public string Status { get; set; }
		public string Error { get; set; }
		public TrajectoryOutcome Outcome { get; set; }
	}

	public static class LabRunner
	{
		internal sealed class Entry
		{
			public readonly Deck Deck;
			public readonly List<Card> Cards;
			public readonly Dictionary<string, List<Card>> Choices;
			public readonly StartDeck Expected;

			public Entry(Side side, string label)
			{
				if (side == null || side.Policy is not ("random" or "basic-aggro" or "silverfish"))
					throw new ArgumentException($"Missing side or unsupported policy on {label}.");
				Deck = side.Read();
				Cards = DeckRules.Import(Deck, out Choices, completeWild: true);
				Expected = new StartDeck(Deck.HeroDbfId,
					Deck.CardDbfIds.SelectMany(kv => Enumerable.Repeat(kv.Key, kv.Value)).Order().ToArray(),
					Deck.Band.Order().ToArray(), side.Policy, side.Seed ?? RandomNumberGenerator.GetInt32(int.MaxValue), label);
			}

			public static void Verify(Controller player, StartDeck expected)
			{
				var main = player.DeckZone.Select(e => e.Card.AssetId).Order();
				var band = player.SetasideZone.Where(e => e[GameTag.TAG_SCRIPT_DATA_NUM_2] == 90749)
					.Select(e => e.Card.AssetId).Order();
				if (player.Hero.Card.AssetId != expected.Hero || !main.SequenceEqual(expected.Main) ||
					!band.SequenceEqual(expected.Band))
					throw new InvalidOperationException($"Starting deck mismatch on {expected.Side}.");
			}
		}

		internal static void Validate(LabOptions options)
		{
			if (options.Games is < 1 or > 1000 || options.MaxTurns <= 0 || options.MaxActions <= 0 ||
				options.MaxSeconds <= 0 || options.SearchDepth <= 0 || options.SearchNodes <= 0 || options.SearchWidth <= 0)
				throw new ArgumentException("Expected 1..1000 games and positive limits.");
		}

		internal static Game CreateGame(Entry first, Entry second, int seed)
		{
			var game = new Game(new GameConfig
			{
				Player1HeroCard = first.Deck.GetHero(), Player1HeroClass = first.Deck.GetHero().Class,
				Player2HeroCard = second.Deck.GetHero(), Player2HeroClass = second.Deck.GetHero().Class,
				Player1Deck = new List<Card>(first.Cards), Player2Deck = new List<Card>(second.Cards),
				Player1DeckRuleChoices = first.Choices, Player2DeckRuleChoices = second.Choices,
				RandomSeed = seed, FormatType = FormatType.FT_WILD, StartPlayer = 1,
				FillDecks = false, Shuffle = true, SkipMulligan = false, Logging = false, History = false
			});
			Entry.Verify(game.Player1, first.Expected);
			Entry.Verify(game.Player2, second.Expected);
			return game;
		}

		public static IEnumerable<Match> Run(LabOptions options, bool checkOnly = false, CancellationToken token = default, bool samples = false, LabReplay replay = null)
		{
			Validate(options);
			var a = new Entry(options.A, "A");
			var b = new Entry(options.B, "B");
			int seed = options.Seed ?? RandomNumberGenerator.GetInt32(int.MaxValue);
			for (int i = replay?.Index ?? 0; i < (checkOnly ? 1 : options.Games); i++)
			{
				int round = options.Swap ? i / 2 : i;
				var (first, second) = options.Swap && i % 2 == 1 ? (b, a) : (a, b);
				var match = new Match
				{
					Timings = options.MeasureDecisions ? new() : null,
					Decisions = samples ? new() : null,
					Index = i, Seed = unchecked(seed + round),
					Player1 = first.Expected with { Seed = unchecked(first.Expected.Seed + round) },
					Player2 = second.Expected with { Seed = unchecked(second.Expected.Seed + round) }
				};
				try
				{
					token.ThrowIfCancellationRequested();
					var game = CreateGame(first, second, match.Seed);
					if (checkOnly)
						match.Status = "checked";
					else
						Play(game, options, match, token, replay);
				}
				catch (OperationCanceledException) when (token.IsCancellationRequested)
				{
					match.Status = "cancelled";
				}
				catch (Exception ex)
				{
					match.Status = "error";
					match.Error = ex.Message;
				}
				yield return match;
				if (replay != null || match.Status is "cancelled" or "error")
					yield break;
			}
		}

		internal static string StopReason(Game game, LabOptions options, int count, Stopwatch clock)
		{
			if (game.State == State.COMPLETE) return "completed";
			if (count >= options.MaxActions) return "action_limit";
			if (game.Turn > options.MaxTurns) return "turn_limit";
			return clock.Elapsed.TotalSeconds >= options.MaxSeconds ? "game_time_limit" : null;
		}

		private static void Play(Game game, LabOptions options, Match match, CancellationToken token, LabReplay replay)
		{
			SearchLimits Limits() => new SearchLimits
			{
				MaxActionsPerTurn = options.SearchDepth, MaxWidth = options.SearchWidth, MaxNodes = options.SearchNodes
			};
			var p1 = Program.CreatePolicy(match.Player1.Policy, match.Player1.Seed, Limits());
			var p2 = Program.CreatePolicy(match.Player2.Policy, match.Player2.Seed, Limits());
			var clock = Stopwatch.StartNew();
			if (!TrajectoryRunner.StartWithFullKeep(game))
				throw new InvalidOperationException("process_failed_mulligan");
			match.Turns = game.Turn;
			match.FirstSide = game.FirstPlayer == game.Player1 ? match.Player1.Side : match.Player2.Side;
			replay?.Start(match);
			while (game.State != State.COMPLETE)
			{
				token.ThrowIfCancellationRequested();
				match.Status = StopReason(game, options, match.Actions.Count, clock);
				if (match.Status != null) break;
				var player = game.CurrentPlayer;
				var legal = player.Options();
				int step = match.Actions.Count;
				if (replay?.Fork == step)
				{
					var seat = player == game.Player1 ? match.Player1 : match.Player2;
					if (seat.Policy == replay.Policy)
						throw new ArgumentException("Choose a different bot.");
					var replacement = Program.CreatePolicy(replay.Policy, seat.Seed, Limits());
					if (player == game.Player1) p1 = replacement;
					else p2 = replacement;
					replay.Side = seat.Side;
				}
				long start = match.Timings == null ? 0 : Stopwatch.GetTimestamp();
				var failure = TrajectoryRunner.SelectAction(game, player == game.Player1 ? p1 : p2,
					legal, out var decision, out var action);
				match.Timings?.Add(new DecisionTime(player == game.Player1 ? match.Player1.Side : match.Player2.Side,
					Stopwatch.GetElapsedTime(start).TotalMilliseconds));
				if (failure != null)
					throw new InvalidOperationException(failure);
				token.ThrowIfCancellationRequested();
				if (clock.Elapsed.TotalSeconds >= options.MaxSeconds) { match.Status = "game_time_limit"; break; }
				var snapshot = match.Decisions == null ? null :
					BotDecision.Capture(game, step, legal).WithLabel(decision.ActionId);
				replay?.Before(step, snapshot, decision.ActionId);
				if (!game.Process(action))
					throw new InvalidOperationException("process_failed_action");
				if (replay != null)
					replay.After.Add(TrajectoryObservationProjector.Project(PolicyObservationFactory.Create(game, player.Id)));
				match.Decisions?.Add(snapshot);
				match.Actions.Add(decision.ActionId);
				match.Turns = game.Turn;
			}
			match.Status ??= "completed";
			match.Outcome = TrajectoryRunner.CreateOutcome(game, match.Status, game.Player1.Id);
			replay?.Finish(match);
		}
	}
}
