// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Shared Location rules observed in Power.log.
	/// <list type="bullet">
	/// <item>An activation puts the location on cooldown until the start of its owner's next turn
	/// (LOCATION_ACTION_COOLDOWN 1 → 0 on game turn + 2).</item>
	/// <item>Reopen is a trigger of the location that clears the cooldown (LOCATION_ACTION_COOLDOWN = 0,
	/// EXHAUSTED = 0); the location can be activated again this turn.</item>
	/// <item>A location whose Durability reaches 0 dies in the DEATHS block and its Deathrattle triggers.</item>
	/// <item>Activation targets: locations print no PlayReq for them (a PlayReq would make the card itself need a
	/// target to be played), so a location whose target is not "any minion" is listed in <see cref="TargetRules"/>.
	/// </item>
	/// </list>
	/// </summary>
	internal static class LocationMechanics
	{
		/// <summary>Turns from an activation to the turn the location is ready again: the owner's next turn.</summary>
		internal const int CooldownTurns = 2;

		/// <summary>
		/// Activation target rules by location id. A rule that accepts a hero makes the hero an activation option;
		/// locations missing here keep the rule (any minion on either board).
		/// </summary>
		internal static readonly Dictionary<string, Func<Location, ICharacter, bool>> TargetRules =
			new Dictionary<string, Func<Location, ICharacter, bool>>();

		/// <summary>Locations activated without a target (Location.NeedsTarget).</summary>
		internal static void Untargeted(params string[] ids) => EmeraldDreamMechanics.UntargetedLocations.UnionWith(ids);

		internal static void Targets(string id, Func<Location, ICharacter, bool> rule) => TargetRules[id] = rule;

		internal static void Reopen(Location location)
		{
			if (location.Zone is BoardZone)
				location.ReadyTurn = 0;
		}

		/// <summary>A trigger of the location that reopens it.</summary>
		internal static Trigger ReopenTrigger(TriggerType type, TriggerSource source,
			Func<Location, IEntity, bool> condition = null)
		{
			return new Trigger(type)
			{
				TriggerSource = source,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Location location && (condition == null || condition(location, t)))
						Reopen(location);
				})
			};
		}

		/// <summary>
		/// Low Security Wing (JAIL_987): the card can't be played until its owner plays another card. The value is the
		/// owner's PlayHistory length that unlocks it.
		/// </summary>
		internal const GameTag LockedSince = (GameTag)90080;

		internal static bool IsLocked(IPlayable p) =>
			p[LockedSince] > 0 && p.Controller.PlayHistory.Count < p[LockedSince];

		/// <summary>
		/// Ruby Sanctum (CATA_301e): the next heal of its controller this turn deals damage instead. Called by
		/// Character.TakeHeal after a heal was turned into damage; the first one consumes the enchantment.
		/// </summary>
		internal static void OnHealTurnedToDamage(Controller c)
		{
			if (c.AppliedEnchantments == null)
				return;
			foreach (Enchantment e in c.AppliedEnchantments.ToArray())
				if (e.Card.Id == "CATA_301e")
				{
					e.Remove();
					return;
				}
		}

		internal static bool IsFriendlyMinion(Location location, ICharacter target) =>
			target is Minion && target.Controller == location.Controller;

		internal static bool IsEnemyMinion(Location location, ICharacter target) =>
			target is Minion && target.Controller != location.Controller;

		internal static bool IsCharacter(Location location, ICharacter target) => true;
	}
}
