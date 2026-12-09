// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Shaman minions whose Battlecries inspect the
	/// spell schools played while the minion was held.
	/// </summary>
	internal static class SchoolsCardsGen
	{
		private const string Primus = "BE_171";
		private const string Scorchfist = "BE_303";

		private static bool HasTwoDifferentSchools(IPlayable card) =>
			M69.SpellsWhileHeld(card)
				.Select(spell => spell[GameTag.SPELL_SCHOOL])
				.Where(school => school > 0)
				.Distinct()
				.Take(2)
				.Count() >= 2;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [BE_171] Primus of Power - Taunt. Battlecry: If you've played two
			// different spell schools while holding this, summon a copy of this.
			M69.HoldingCards.Add(Primus);
			cards[Primus] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (HasTwoDifferentSchools((IPlayable)s))
						new SummonCopyTask(EntityType.SOURCE).Process(g, c, s, t, st);
				})
			});

			// [BE_303] Scorchfist Scholar - Battlecry: If you've played two
			// different spell schools while holding this, deal 4 damage to all enemies.
			M69.HoldingCards.Add(Scorchfist);
			cards[Scorchfist] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (HasTwoDifferentSchools((IPlayable)s))
						new DamageTask(4, EntityType.ENEMIES).Process(g, c, s, t, st);
				})
			});
		}
	}
}
