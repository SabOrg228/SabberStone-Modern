// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using SabberStoneBasicAI.Policy;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCoreConsole.Trajectory;

namespace SabberStoneCoreConsole.Lab
{
	public interface IBot
	{
		BotAction Decide(BotDecision decision);
	}

	public interface IGameEnvironment : IDisposable
	{
		void Reset(LabOptions options);
		BotDecision Observe();
		TrajectoryAction[] LegalActions();
		StepResult Step(BotAction action);
		TrajectoryOutcome Outcome { get; }
	}

	public sealed record LocationView(int Id, int Durability);
	public sealed record PlayerView(int Player, string Hero, string Class, int Power, int Cost, LocationView[] Locations);
	public sealed record CardChoice(int Id, string Card);
	public sealed record StepResult(bool TurnEnded, TrajectoryOutcome Outcome);

	public sealed class BotAction
	{
		internal object Token { get; }
		public string ActionId { get; }
		internal BotAction(object token, string id) => (Token, ActionId) = (token, id);
	}

	public sealed record BotDecision(int Index, int Seat, TrajectoryObservation Observation,
		PlayerView Friendly, PlayerView Opponent, string[] Secrets, CardChoice[] Choices, TrajectoryAction[] Legal)
	{
		internal object Token { get; init; }
		public BotAction Choose(string actionId) => new(Token, actionId);

		private static PlayerView Details(Controller player) => new(player.Id, player.Hero.Card.Id,
			player.Hero.Card.Class.ToString(), player.Hero.HeroPower.Id, player.Hero.HeroPower.Cost,
			player.BoardZone.OfType<Location>().Select(l => new LocationView(l.Id, l.Durability)).ToArray());

		internal static BotDecision Capture(Game game, int index, List<PlayerTask> legal)
		{
			var player = game.CurrentPlayer;
			return new BotDecision(index, player == game.Player1 ? 1 : 2,
				TrajectoryObservationProjector.Project(PolicyObservationFactory.Create(game, player.Id)),
				Details(player), Details(player.Opponent), player.SecretZone.Select(s => s.Card.Id).ToArray(),
				player.Choice?.Choices.Select(id => new CardChoice(id, game.IdEntityDic[id].Card.Id)).ToArray(),
				legal.Select(TrajectoryRunner.ToAction).ToArray());
		}

		internal object WithLabel(string chosen) => new
		{
			Index, Seat, Observation, Friendly, Opponent, Secrets, Choices, Legal, Chosen = chosen
		};
	}

	// One host-owned game. Never pass the environment or its full-information forks to a bot.
	public sealed class GameEnvironment : IGameEnvironment
	{
		private Game game;
		private LabOptions options;
		private Stopwatch clock;
		private int count;
		private object token;
		private List<PlayerTask> legal;
		private bool disposed;

		public void Reset(LabOptions config)
		{
			ObjectDisposedException.ThrowIf(disposed, this);
			ArgumentNullException.ThrowIfNull(config);
			LabRunner.Validate(config);
			if (config.Games != 1)
				throw new ArgumentException("Reset expects one game, with A in seat 1.");
			var next = LabRunner.CreateGame(new LabRunner.Entry(config.A, "A"), new LabRunner.Entry(config.B, "B"),
				config.Seed ?? RandomNumberGenerator.GetInt32(int.MaxValue));
			var timer = Stopwatch.StartNew();
			if (!TrajectoryRunner.StartWithFullKeep(next))
				throw new InvalidOperationException("process_failed_mulligan");
			game = next;
			options = config;
			clock = timer;
			count = 0;
			Invalidate();
		}

		private void Invalidate()
		{
			token = new object();
			legal = null;
		}

		public TrajectoryOutcome Outcome
		{
			get
			{
				ObjectDisposedException.ThrowIf(disposed, this);
				if (game == null) throw new InvalidOperationException("Reset required.");
				var reason = LabRunner.StopReason(game, options, count, clock);
				return reason == null ? null : TrajectoryRunner.CreateOutcome(game, reason, game.Player1.Id);
			}
		}

		private List<PlayerTask> Current()
		{
			if (Outcome != null) throw new InvalidOperationException("Game stopped.");
			return legal ??= game.CurrentPlayer.Options();
		}

		public BotDecision Observe() => BotDecision.Capture(game, count, Current()) with { Token = token };
		public TrajectoryAction[] LegalActions() => Current().Select(TrajectoryRunner.ToAction).ToArray();

		public StepResult Step(BotAction action)
		{
			var candidates = Current();
			if (action == null || action.Token != token)
				throw new ArgumentException("Stale decision.", nameof(action));
			PlayerTask task = null;
			foreach (var candidate in candidates)
			{
				if (PolicyDecision.FormatActionId(candidate) != action.ActionId) continue;
				if (task != null) throw new ArgumentException("Ambiguous action.", nameof(action));
				task = candidate;
			}
			if (task == null) throw new ArgumentException("Illegal action.", nameof(action));
			int turn = game.Turn;
			Invalidate();
			try
			{
				if (!game.Process(task)) throw new InvalidOperationException("process_failed_action");
			}
			catch
			{
				game = null;
				throw;
			}
			count++;
			return new StepResult(game.Turn != turn, Outcome);
		}

		public GameEnvironment Fork()
		{
			Current();
			return new GameEnvironment
			{
				game = game.Clone(resetRandomSeed: false), options = options, clock = clock,
				count = count, token = new object()
			};
		}

		public void Dispose()
		{
			disposed = true;
			game = null;
			legal = null;
			options = null;
		}
	}
}
