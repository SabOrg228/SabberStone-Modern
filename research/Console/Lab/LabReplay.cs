// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;

namespace SabberStoneCoreConsole.Lab
{
	// Replay through the normal policy loop so the unchanged bot retains its RNG state.
	public sealed class LabReplay
	{
		private readonly JsonNode original;
		private readonly JsonArray rows;
		private readonly JsonArray actions;
		internal int Index { get; }
		internal int? Fork { get; }
		internal string Policy { get; }
		internal string Side { get; set; }
		internal List<object> After { get; } = new();

		private LabReplay(JsonNode input, LabOptions options)
		{
			original = input["Match"];
			actions = original["Actions"].AsArray();
			rows = original["Decisions"]?.AsArray();
			Index = original["Index"].GetValue<int>();
			Fork = input["Fork"]?.GetValue<int>();
			Policy = input["Policy"]?.GetValue<string>();
			if (Index < 0 || Index >= options.Games || options.Seed == null ||
				options.A?.Seed == null || options.B?.Seed == null)
				throw new ArgumentException("Missing seeds or invalid game index.");
			if (Fork.HasValue && (Fork < 0 || Fork >= actions.Count || Policy is not ("random" or "basic-aggro" or "silverfish")))
				throw new ArgumentException("Invalid fork or replacement policy.");
		}

		internal void Start(Match match)
		{
			var actual = JsonSerializer.SerializeToNode(match);
			foreach (string key in new[] { "Seed", "Player1", "Player2", "FirstSide" })
				if (!JsonNode.DeepEquals(original[key], actual[key]))
					throw new InvalidDataException("Starting mismatch: " + key);
		}

		internal void Before(int step, object snapshot, string action)
		{
			if (step > Fork) return;
			if (step >= actions.Count || (step != Fork && actions[step]?.GetValue<string>() != action))
				throw new InvalidDataException("Action mismatch: expected " +
					(step < actions.Count ? actions[step] : "end") + ", got " + action);
			if (rows == null) return;
			if (step >= rows.Count) throw new InvalidDataException("Missing observation.");
			var current = JsonSerializer.SerializeToNode(snapshot);
			var expected = rows[step];
			if (step == Fork) current["Chosen"] = expected["Chosen"]?.DeepClone();
			if (!JsonNode.DeepEquals(current, expected) || expected["Chosen"]?.GetValue<string>() != actions[step]?.GetValue<string>())
				throw new InvalidDataException("Recorded decision mismatch.");
		}

		internal void Finish(Match match)
		{
			if (Fork.HasValue)
			{
				if (Side == null || match.Actions.Count <= Fork) throw new InvalidDataException("Fork not reached.");
				return;
			}
			if (actions.Count != match.Actions.Count || (rows != null && rows.Count != actions.Count))
				throw new InvalidDataException("Decision count mismatch.");
			var actual = JsonSerializer.SerializeToNode(match);
			foreach (string key in new[] { "Turns", "Status", "Outcome" })
				if (!JsonNode.DeepEquals(original[key], actual[key]))
					throw new InvalidDataException("Final mismatch: " + key);
		}

		internal static int Execute(LabOptions options, string path, CancellationToken token)
		{
			var replay = new LabReplay(JsonNode.Parse(File.ReadAllText(path)), options);
			var match = LabRunner.Run(options, token: token, samples: true, replay: replay).Single();
			if (match.Status == "cancelled") return 130;
			if (match.Error != null)
			{
				Console.Error.WriteLine($"Decision {match.Actions.Count + 1}: {match.Error}");
				return 2;
			}
			Console.WriteLine(JsonSerializer.Serialize(new { Match = match, replay.After, replay.Side }));
			return match.Status == "completed" ? 0 : 3;
		}
	}
}
