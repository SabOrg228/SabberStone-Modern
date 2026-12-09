// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class AttackVictimsCardsGen
	{
		// Defeated Spirit is the native per-victim enchantment. CapturedCard participates in copies and clone hashes.
		internal static void RecordKill(IPlayable source, Minion victim)
		{
			if (source is Minion ursoc && ursoc.Card.Id == "EDR_819" && !ursoc.IsSilenced &&
				ursoc.Zone == ursoc.Controller.BoardZone)
			{
				Enchantment spirit = Enchantment.GetInstance(ursoc.Controller, ursoc, ursoc,
					Cards.FromId("EDR_819e"));
				spirit.CapturedCard = victim.Card;
				// GraveyardZone removes enchantments back-to-front; resurrect in the order victims were killed.
				ursoc.AppliedEnchantments.Remove(spirit);
				ursoc.AppliedEnchantments.Insert(0, spirit);
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["EDR_819"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion ursoc)) return;
					// Snapshot both boards. New minions from damage triggers are not additional targets.
					Minion[] targets = c.BoardZone.Concat(c.Opponent.BoardZone)
						.Where(m => m != ursoc && !m.Untouchable && !m.IsDead).ToArray();
					if (targets.Length > 1) g.OnRandomHappened(true);
					targets = targets.Shuffle(g.Random).ToArray();
					foreach (Minion target in targets)
					{
						if (ursoc.Zone != ursoc.Controller.BoardZone || ursoc.IsDead)
							break;
						if (target.Zone != target.Controller.BoardZone || target.IsDead) continue;
						// Replay: DEATHS follows the whole POWER block; no deaths between these attacks.
						Generic.AttackBlock(ursoc.Controller, ursoc, target, true, true);
					}
				})
			});
			// Each spirit contributes its resurrection to Ursoc's Deathrattle. Enchantment.Remove queues it
			// with this enchantment as target before clearing the corpse's enchantments.
			cards["EDR_819e"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Enchantment spirit) || spirit.CapturedCard == null || c.BoardZone.IsFull) return;
					var revived = (Minion)Entity.FromCard(c, spirit.CapturedCard);
					Generic.SummonBlock.Invoke(g, revived, c.BoardZone.Count, s);
				})
			});
		}
	}
}
