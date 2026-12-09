// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Tourist cards that need a hook in shared code.</summary>
	internal static class TouristMechanics
	{
		/// <summary>
		/// Aranna, Thrill Seeker (VAC_501): damage the hero takes on its owner's turn goes to a random enemy character
		/// (replays: the enemy hero or a minion). Returns the character to hit instead, or null.
		/// </summary>
		internal static Character ArannaRedirect(Hero hero)
		{
			Controller c = hero.Controller;
			Game g = hero.Game;
			if (g.CurrentPlayer != c || !c.BoardZone.Any(m => m.Card.Id == "VAC_501" && !m.IsSilenced))
				return null;
			var enemies = new List<Character> { c.Opponent.Hero };
			enemies.AddRange(c.Opponent.BoardZone.Where(m => !(m is Location) && !m.ToBeDestroyed && !m.Untouchable));
			g.OnRandomHappened(true);
			return enemies[g.Random.Next(enemies.Count)];
		}
	}
}
