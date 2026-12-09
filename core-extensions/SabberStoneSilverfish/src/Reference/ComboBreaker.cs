// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using SabberStoneSilverfish.Compatibility;

namespace SabberStoneSilverfish.Reference
{
	/// <summary>
	/// Per-oracle, immutable-after-construction combo lookup. It intentionally
	/// does not expose Silverfish's mutable global singleton.
	/// </summary>
	public sealed class ComboBreaker
	{
		private readonly HashSet<string> _comboFinishers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			"CS2_011", // Savage Roar
			"CS2_046", // Bloodlust
			"EX1_144", // Shadowstep
			"EX1_571"  // Force of Nature
		};

		// Reference getPenalityForDestroyingCombo, pinned source lines 459-484.
		public int GetPenaltyForDestroyingCombo(string cardId, SilverfishBoardView board)
		{
			if (string.IsNullOrWhiteSpace(cardId) || board == null)
				return 0;

			string id = cardId.Trim();
			if ((id.Equals("CS2_011", StringComparison.OrdinalIgnoreCase) ||
				 id.Equals("CS2_046", StringComparison.OrdinalIgnoreCase)) &&
				(board.FriendlyBoard?.Count ?? 0) <= 1)
				return 200;

			return 0;
		}

		public int GetPlayValue(string cardId)
		{
			return 0;
		}

		public bool IsInCombo(string cardId)
		{
			return !string.IsNullOrWhiteSpace(cardId) && _comboFinishers.Contains(cardId.Trim());
		}
	}
}
