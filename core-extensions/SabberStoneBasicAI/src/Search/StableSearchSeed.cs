// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace SabberStoneBasicAI.Search
{
	public static class StableSearchSeed
	{
		public static long Derive(long policySeed, string canonicalActionPath, int rolloutIndex)
		{
			string input = string.Format(
				CultureInfo.InvariantCulture,
				"{0}|{1}|{2}",
				policySeed,
				canonicalActionPath ?? string.Empty,
				rolloutIndex);

			byte[] bytes = Encoding.UTF8.GetBytes(input);
			using (var sha = SHA256.Create())
			{
				byte[] hash = sha.ComputeHash(bytes);
				return ((long)hash[0] << 56) |
				       ((long)hash[1] << 48) |
				       ((long)hash[2] << 40) |
				       ((long)hash[3] << 32) |
				       ((long)hash[4] << 24) |
				       ((long)hash[5] << 16) |
				       ((long)hash[6] << 8) |
				       (long)hash[7];
			}
		}

		public static long Derive(long policySeed, IReadOnlyList<ActionKey> actionPath, int rolloutIndex)
		{
			string path = actionPath != null && actionPath.Count > 0
				? string.Join("->", actionPath.Select(a => a != null ? a.ToActionId() : string.Empty))
				: string.Empty;
			return Derive(policySeed, path, rolloutIndex);
		}
	}
}
