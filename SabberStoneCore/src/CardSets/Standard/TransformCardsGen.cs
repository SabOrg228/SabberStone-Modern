// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>"Cast 3 spells to turn into a minion" (JAIL_801/803/805).</summary>
	internal static class TransformCardsGen
	{
		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> EnemyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static ISimpleTask TransformAfterThree(string token) =>
			new CustomTask((g, c, s, t, st) =>
			{
				if (s is IPlayable card && card.Zone == c.HandZone && M69.SpellsWhileHeld(card).Count >= 3)
					new ChangeEntityTask(token).Process(g, c, s, t, st);
			});

		private static CardDef Transform(string token, string id, ISimpleTask effect, Dictionary<PlayReq, int> requirements = null)
		{
			M69.HoldingCards.Add(id);
			return new CardDef(requirements, new Power
			{
				PowerTask = effect,
				Trigger = new Trigger(TriggerType.SPELL_CAST_RESOLVED)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = TransformAfterThree(token)
				}
			});
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["JAIL_801"] = Transform("JAIL_801t", "JAIL_801",
				new DamageTask(4, EntityType.TARGET, true), AnyTarget);
			cards["JAIL_803"] = Transform("JAIL_803t", "JAIL_803",
				ComplexTask.Create(ComplexTask.Freeze(EntityType.TARGET), new DrawTask(2)), EnemyTarget);
			cards["JAIL_805"] = Transform("JAIL_805t", "JAIL_805",
				new DamageTask(2, EntityType.OP_MINIONS, true));

			// [JAIL_801t] Molten Gold Elemental - Battlecry: Deal 4 damage.
			cards["JAIL_801t"] = new CardDef(AnyTarget, new Power { PowerTask = new DamageTask(4, EntityType.TARGET, true) });

			// [JAIL_803t] Frostshatter Elemental - Battlecry: Freeze an enemy. Draw 2 cards.
			cards["JAIL_803t"] = new CardDef(EnemyTarget, new Power
			{
				PowerTask = ComplexTask.Create(ComplexTask.Freeze(EntityType.TARGET), new DrawTask(2))
			});

			// [JAIL_805t] Stormfury Elemental - Lifesteal. Battlecry: Deal 2 damage to all enemy minions.
			cards["JAIL_805t"] = new CardDef(new Power { PowerTask = new DamageTask(2, EntityType.OP_MINIONS, true) });
		}
	}
}
