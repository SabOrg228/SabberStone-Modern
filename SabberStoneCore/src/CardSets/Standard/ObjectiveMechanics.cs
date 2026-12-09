// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// an Objective (OBJECTIVE = 2311) lies in the secret zone until it is over
	/// and takes a slot of the five, as on the server (replays: ZONE=SECRET on play, QUEST_PROGRESS counts up to
	/// QUEST_PROGRESS_TOTAL, ZONE=GRAVEYARD with the last step; two copies of one Objective may lie side by side).
	/// The effect itself stays in the enchantments of the controller that the spell creates (a clone restores their
	/// triggers). Every enchantment that an Objective spell puts on its controller while it is cast belongs to the spell:
	/// the counter among them (an enchantment created with a turn count) shows its steps on the spell, and the spell goes
	/// to the graveyard when the last of them is removed. One path for all Objective cards; a card needs no code of its own.
	/// </summary>
	internal static class ObjectiveMechanics
	{
		/// <summary>Enchantment tag: Id of the Objective spell that owns it (0 once released).</summary>
		internal const GameTag OfSpell = (GameTag)101010;
		/// <summary>Spell tag: enchantments of the spell that are still active.</summary>
		internal const GameTag Carriers = (GameTag)101011;
		/// <summary>Spell tag: Id of the counter enchantment whose TAG_SCRIPT_DATA_NUM_1 gives QUEST_PROGRESS.</summary>
		internal const GameTag CounterId = (GameTag)101012;
		/// <summary>Spell tag: the Objective is over and the spell is in the graveyard.</summary>
		internal const GameTag Over = (GameTag)101013;

		/// <summary>Called by AddEnchantmentBlock: the enchantment of an Objective spell on its controller becomes a carrier.</summary>
		internal static void Link(IPlayable creator, IEntity target, Enchantment enchantment, int counter)
		{
			if (!(creator is Spell spell) || !spell.IsObjective || !(target is Controller) ||
			    spell.Zone is SecretZone || spell[Over] != 0)
				return;
			enchantment[OfSpell] = spell.Id;
			spell[Carriers]++;
			if (counter <= 0 || spell[CounterId] != 0)
				return;
			spell[CounterId] = enchantment.Id;
			spell[GameTag.QUEST_PROGRESS_TOTAL] = counter;
			spell.QuestProgress = 0;
		}

		private static bool Owner(Enchantment enchantment, out Spell spell)
		{
			spell = null;
			int id = enchantment[OfSpell];
			return id != 0 && enchantment.Game.IdEntityDic.TryGetValue(id, out IPlayable entity) && (spell = entity as Spell) != null;
		}

		/// <summary>The counter moved: QUEST_PROGRESS of the spell is the number of steps made.</summary>
		internal static void Counted(Enchantment counter)
		{
			if (!Owner(counter, out Spell spell) || spell[CounterId] != counter.Id)
				return;
			int total = spell.QuestTotalProgress;
			spell.QuestProgress = Math.Max(0, Math.Min(total, total - counter[GameTag.TAG_SCRIPT_DATA_NUM_1]));
		}

		/// <summary>Called by Enchantment.Remove: the last carrier going away ends the Objective.</summary>
		internal static void Released(Enchantment carrier)
		{
			if (!Owner(carrier, out Spell spell))
				return;
			carrier[OfSpell] = 0;
			if (spell[CounterId] == carrier.Id)
				spell.QuestProgress = spell.QuestTotalProgress;
			if (--spell[Carriers] > 0)
				return;
			spell[Over] = 1;
			if (spell.Zone is SecretZone zone)
			{
				zone.Remove(spell);
				spell.Controller.GraveyardZone.Add(spell);
			}
		}

		/// <summary>After the cast: a live Objective goes into the secret zone, one that is over (or cannot fit) into the graveyard.</summary>
		internal static void Settle(Controller c, Spell spell)
		{
			if (spell[Over] == 0 && spell[Carriers] > 0 && c.SecretZone.CanAdd(spell))
			{
				c.SecretZone.Add(spell);
				return;
			}
			spell[Over] = 1;
			if (!(spell.Zone is GraveyardZone))
				c.GraveyardZone.Add(spell);
		}

		/// <summary>An Objective that a card creates (not played from hand): the spell comes into the secret zone with its counter.</summary>
		internal static void Begin(Game g, Controller c, Card objective, int turns)
		{
			if (c.SecretZone.IsFull)
				return;
			var spell = (Spell)Entity.FromCard(c, objective);
			Generic.AddEnchantmentBlock(g, objective, spell, c, turns);
			Settle(c, spell);
		}
	}
}
