// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using SabberStoneCore.Model;

namespace SabberStoneCoreConsole.Lab
{
	public sealed record SupportRegistry(int Build, Dictionary<string, string> Effects,
		Dictionary<string, string> Pools, Dictionary<string, string> Combinations)
	{
		public void Validate()
		{
			if (Build != 255130 || Effects == null || Pools == null || Combinations == null)
				throw new ArgumentException("Expected a complete support registry for build 255130.");
		}

		public object Describe(StartDeck deck)
		{
			string key = deck.Hero + "/" + string.Join(",", deck.Main.Order()) + "/" + string.Join(",", deck.Band.Order());
			var ids = deck.Main.Concat(deck.Band).Distinct().Select(id => Cards.FromAssetId(id).Id).ToArray();
			return new
			{
				Build,
				Effects = ids.ToDictionary(id => id, id => Effects.GetValueOrDefault(id, "no_data")),
				Combinations = Combinations.GetValueOrDefault(key, "no_data"),
				Pools = ids.Where(Pools.ContainsKey).ToDictionary(id => id, id => Pools[id]),
				PoolWeights = "no_data"
			};
		}
	}

	public static class LabCommand
	{
		private static readonly JsonSerializerOptions Json = new()
		{
			PropertyNameCaseInsensitive = true,
			UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
		};

		public static int Run(string[] args)
		{
			using var stop = new CancellationTokenSource();
			void Cancel(object sender, ConsoleCancelEventArgs e) { e.Cancel = true; stop.Cancel(); }
			Console.CancelKeyPress += Cancel;
			try
			{
				if (args.Length < 2)
					throw new ArgumentException("Usage: --lab config.json [--check] [--registry support.json]");
				bool check = false, samples = false;
				SupportRegistry registry = null;
				for (int i = 2; i < args.Length; i++)
				{
					if (i == 2 && args.Length == 4 && args[i] == "--replay") break;
					if (args[i] == "--samples") samples = true;
					else if (args[i] == "--check") check = true;
					else if (args[i] == "--registry" && i + 1 < args.Length)
						registry = JsonSerializer.Deserialize<SupportRegistry>(File.ReadAllText(args[++i]), Json)
							?? throw new ArgumentException("Empty registry.");
					else throw new ArgumentException("Invalid lab argument: " + args[i]);
				}
				registry?.Validate();
				var options = JsonSerializer.Deserialize<LabOptions>(File.ReadAllText(args[1]), Json)
					?? throw new ArgumentException("Empty configuration.");
				if (args.Length == 4 && args[2] == "--replay")
					return LabReplay.Execute(options, args[3], stop.Token);
				int exit = 0;
				foreach (var match in LabRunner.Run(options, check, stop.Token, samples))
				{
					Console.WriteLine(JsonSerializer.Serialize(new
					{
						Options = options, Match = match,
						Support1 = registry?.Describe(match.Player1) ?? "no_data",
						Support2 = registry?.Describe(match.Player2) ?? "no_data"
					}));
					if (match.Status == "cancelled") return 130;
					if (match.Status == "error") return 2;
					if (match.Status != "completed" && match.Status != "checked") exit = 3;
				}
				return exit;
			}
			catch (Exception ex)
			{
				Console.Error.WriteLine(ex.Message);
				return 2;
			}
			finally { Console.CancelKeyPress -= Cancel; }
		}
	}
}
