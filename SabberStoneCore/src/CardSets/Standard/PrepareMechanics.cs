// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Prepare. Taken from the replays (BlockType DECK_ACTION, 5 samples on 3 dates): the second action
	/// over a card in hand. The player pays min(remaining mana, cost - 1) with a minimum of 1, the card gets a discount of
	/// paid + 1, and it can't be played during that turn (JAIL_907e02). The discount stays until the card is played
	/// (it is a cost effect of the entity). Prepare is not a played card: no play history, no triggers of played cards.
	/// </summary>
	internal static class PrepareMechanics
	{
		/// <summary>Engine-only tag of a prepared card: the discount it was given (0 = never prepared).</summary>
		internal const GameTag PreparedDiscount = (GameTag)90090;

		/// <summary>Engine-only tag of a prepared card: the game turn it was prepared on.</summary>
		internal const GameTag PreparedTurn = (GameTag)90091;

		/// <summary>
		/// Cards that are Prepare by their text but carry no PREPARE tag in build 255130 (the server hands the tag out at
		/// creation). JAIL_321/444/735 have it on the card; Wanted Poster sets it on the entity.
		/// </summary>
		private static readonly HashSet<string> NativePrepare = new HashSet<string>
		{
			"JAIL_718", "JAIL_435", "JAIL_913", "JAIL_998", "JAIL_909", "CATA_EVENT_400",
			"CATA_EVENT_401", "JAIL_395", "JAIL_457", "JAIL_890", "JAIL_912"
		};

		internal const string Jailbird = "JAIL_453";

		internal static bool HasPrepare(IPlayable p) => p[GameTag.PREPARE] > 0 || NativePrepare.Contains(p.Card.Id);

		/// <summary>A card prepared this turn can't be played until the next turn.</summary>
		internal static bool IsPreparing(IPlayable p) => p[PreparedDiscount] > 0 && p[PreparedTurn] == p.Game.Turn;

		internal static bool CanPrepare(Controller c, IPlayable p) =>
			c != null && p != null && c.Game.CurrentPlayer == c && c.Game.Step == Step.MAIN_ACTION &&
			c.RemainingMana >= 1 && p.Controller == c && p.Card.Implemented && p.Cost > 0 &&
			p[PreparedDiscount] == 0 && HasPrepare(p) && c.HandZone.Contains(p);

		/// <summary>Paid mana for a card of the given cost: min(mana, cost - 1), at least 1.</summary>
		internal static int Paid(int mana, int cost) => Math.Min(mana, Math.Max(1, cost - 1));

		internal static bool PrepareCard(Controller c, IPlayable p)
		{
			if (!CanPrepare(c, p)) return false;
			int paid = Paid(c.RemainingMana, p.Cost);
			int temporary = Math.Min(paid, c.TemporaryMana);
			c.TemporaryMana -= temporary;
			c.UsedMana += paid - temporary;
			c.TotalManaSpentThisGame += paid;
			SabberStoneCore.Actions.Generic.NotifyManaSpent(c, p, paid);

			int discount = paid + 1;
			Effects.ReduceCost(discount).ApplyTo(p);
			p[PreparedDiscount] = discount;
			p[PreparedTurn] = c.Game.Turn;

			// Jailbird: when you Prepare while holding this, reduce its Cost by the same amount.
			foreach (IPlayable bird in c.HandZone.Where(h => h != p && h.Card.Id == Jailbird).ToList())
				Effects.ReduceCost(discount).ApplyTo(bird);

			c.Game.AuraUpdate();
			return true;
		}
	}
}
