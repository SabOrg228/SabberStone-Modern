// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Bonus Effect. One of eight keywords, set straight on the minion (replays: a plain TAG_CHANGE,
	/// no enchantment, so Silence removes it). A pick may land on a keyword the minion already has; "N Bonus Effects"
	/// are N different ones. The order is that of the Chameleons of WW_810 (WW_810t1..t8).
	/// </summary>
	internal static class BonusMechanics
	{
		private static readonly IEffect[] Pool =
		{
			new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1),
			Effects.TauntEff,
			Effects.Rush,
			Effects.Windfury,
			Effects.CantBeTargetedBySpellsAndHeroPowers,
			new Effect(GameTag.POISONOUS, EffectOperator.SET, 1),
			Effects.Lifesteal,
			new Effect(GameTag.REBORN, EffectOperator.SET, 1)
		};

		internal const int Count = 8;
		internal const int Taunt = 1, Elusive = 4;
		internal static bool HasAny(Minion m) => m != null && (m.HasDivineShield || m.HasTaunt || m.IsRush ||
			m.HasWindfury || m.CantBeTargetedBySpells || m.Poisonous || m.HasLifeSteal || m[GameTag.REBORN] > 0);

		/// <summary>Engine-only tags of Twisted Monstrosity: its two current Bonus Effects (index + 1; 0 = native Taunt and Elusive).</summary>
		private const GameTag SwapA = (GameTag)90100, SwapB = (GameTag)90101;

		internal static IEffect Effect(int index) => Pool[index];

		internal static void Give(IEntity target, int index) => Pool[index].ApplyTo(target);

		/// <summary>Up to <paramref name="n"/> different Bonus Effects, at random.</summary>
		internal static List<int> Pick(Game g, int n)
		{
			var left = new List<int>();
			for (int i = 0; i < Count; i++)
				left.Add(i);
			var picked = new List<int>();
			while (picked.Count < n && left.Count > 0)
			{
				int at = g.Random.Next(left.Count);
				g.OnRandomHappened(left.Count > 1);
				picked.Add(left[at]);
				left.RemoveAt(at);
			}
			return picked;
		}

		/// <summary>Gives <paramref name="n"/> different random Bonus Effects.</summary>
		internal static void GiveRandom(Game g, IEntity target, int n = 1)
		{
			foreach (int index in Pick(g, n))
				Give(target, index);
		}

		/// <summary>Number of different races among the minions the controller played this game (the card itself and Amalgams excluded).</summary>
		internal static int DifferentRacesPlayed(Controller c, IEntity self)
		{
			var races = new HashSet<Race>();
			foreach (PlayHistoryEntry entry in c.PlayHistory)
			{
				if (entry.SourceId == self.Id || entry.SourceCard.Type != CardType.MINION ||
				    entry.SourceCard.GetRawRace() == Race.ALL)
					continue;
				foreach (Race race in Enum.GetValues(typeof(Race)))
					if (race != Race.INVALID && race != Race.ALL && entry.SourceCard.IsRace(race))
						races.Add(race);
			}
			return races.Count;
		}

		internal static void Take(Minion m, int index)
		{
			switch (index)
			{
				case 0: m.HasDivineShield = false; break;
				case 1: m.HasTaunt = false; break;
				case 2: m.IsRush = false; break;
				case 3: m.HasWindfury = false; break;
				case 4: m.CantBeTargetedBySpells = false; break;
				case 5: m.Poisonous = false; break;
				case 6: m.HasLifeSteal = false; break;
				default: m[GameTag.REBORN] = 0; break;
			}
		}

		/// <summary>Twisted Monstrosity (CATA_206): trades its two Bonus Effects for two other random ones.</summary>
		internal static void Swap(Game g, Minion m)
		{
			Take(m, m[SwapA] > 0 ? m[SwapA] - 1 : Taunt);
			Take(m, m[SwapB] > 0 ? m[SwapB] - 1 : Elusive);
			List<int> now = Pick(g, 2);
			m[SwapA] = now[0] + 1;
			m[SwapB] = now[1] + 1;
			Give(m, now[0]);
			Give(m, now[1]);
		}
	}
}
