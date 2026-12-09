// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>the Reborn cards of Escape from Violet Hold.</summary>
	internal static class RebornCardsGen
	{
		private static readonly Dictionary<PlayReq, int> FriendlyMinion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [CAP_804] Specter Specialist - Battlecry: Give a friendly minion Reborn. If it already has Reborn, summon a copy of it.
			cards["CAP_804"] = new CardDef(FriendlyMinion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					if (target[GameTag.REBORN] > 0)
					{
						if (c.BoardZone.IsFull)
							return;
						Minion copy = (Minion)Generic.Copy(c, (IPlayable)s, target, Zone.PLAY, summon: false);
						Generic.SummonBlock.Invoke(g, copy, -1, (IPlayable)s);
					}
					else
						target[GameTag.REBORN] = 1;
				})
			});

			// [CAP_806] Raith Van Geist - Battlecry: Resurrect your minions that were Reborn this game. They attack random enemy minions.
			cards["CAP_806"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M85.ResurrectReborn(g, c, (IPlayable)s))
			});
		}
	}
}
