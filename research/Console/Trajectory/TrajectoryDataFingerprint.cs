// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Loader;

namespace SabberStoneCoreConsole.Trajectory
{
	public static class TrajectoryDataFingerprint
	{
		public static string Compute(string root, params string[] deckManifestPaths)
		{
			if (string.IsNullOrWhiteSpace(root))
				throw new ArgumentException("root_required", nameof(root));
			if (deckManifestPaths == null || deckManifestPaths.Length == 0)
				throw new ArgumentException("deck_manifest_required", nameof(deckManifestPaths));

			string fullRoot = Path.GetFullPath(root);
			var paths = new List<string>
			{
				Path.Combine(fullRoot, "data", "card-snapshots", "hearthstonejson", "251952", "manifest.json"),
				Path.Combine(fullRoot, "SabberStoneCore", "resources", "Data", "CardDefs.xml")
			};
			paths.AddRange(deckManifestPaths.Select(Path.GetFullPath));

			var entries = paths
				.Select(path => Path.GetRelativePath(fullRoot, path).Replace('\\', '/') + "=" + HashFile(path))
				.ToList();
			// CardLoader overrides CardDefs.xml stats from SnapshotStats, so the files alone miss a rebalance.
			// For decks without overridden stats, hash only the source files to match existing exports.
			string snapshotStats = HashSnapshotStats(deckManifestPaths);
			if (snapshotStats != null)
				entries.Add("snapshot-251952-stats=" + snapshotStats); // Existing exports include this key in the hash.
			entries.Sort(StringComparer.Ordinal);
			return ToHex(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", entries))));
		}

		private static string HashSnapshotStats(string[] deckManifestPaths)
		{
			Dictionary<string, Dictionary<GameTag, int>> table = SnapshotStats.Get();
			List<string> lines = deckManifestPaths
				.SelectMany(path => JObject.Parse(File.ReadAllText(path))["card_ids"]?.Values<string>() ?? Enumerable.Empty<string>())
				.Distinct(StringComparer.Ordinal)
				.Where(table.ContainsKey)
				.OrderBy(id => id, StringComparer.Ordinal)
				.Select(id => id + ":" + string.Join(",", table[id]
					.OrderBy(tag => (int)tag.Key)
					.Select(tag => ((int)tag.Key).ToString(CultureInfo.InvariantCulture) + "=" + tag.Value.ToString(CultureInfo.InvariantCulture))))
				.ToList();
			return lines.Count == 0 ? null : ToHex(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", lines))));
		}

		private static string HashFile(string path)
		{
			using (FileStream stream = File.OpenRead(path))
				return ToHex(SHA256.HashData(stream));
		}

		private static string ToHex(byte[] bytes)
		{
			return BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
		}
	}
}
