// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enchants;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// BE_036 M.O.T.H.E.R.
	/// </summary>
	internal static class MotherCardsGen
	{
		private const int SelectedReduction = 5;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// BE_036 M.O.T.H.E.R.: choose a card in hand.  The chosen card is
			// reduced by five; each card one position farther away is reduced by
			// one less, in both directions.  The choice helper keeps this on the
			// public Choice/Choose path and verifies that the card remains in hand.
			cards["BE_036"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IEntity source)
						HandAndPlayMechanics.ChooseInHand(c, source, c.HandZone, ReduceAround);
				})
			});
		}

		private static void ReduceAround(Game game, Controller controller, IEntity source, IPlayable selected)
		{
			int selectedPosition = selected.ZonePosition;
			foreach (IPlayable card in controller.HandZone.ToArray())
			{
				int reduction = SelectedReduction - Math.Abs(card.ZonePosition - selectedPosition);
				if (reduction > 0)
					Effects.ReduceCost(reduction).ApplyTo(card);
			}
		}
	}
}
