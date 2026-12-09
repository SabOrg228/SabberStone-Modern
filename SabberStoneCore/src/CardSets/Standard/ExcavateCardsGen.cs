// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// five Excavate cards; Excavate itself is ExcavateMechanics (WW_001). The nine treasures that
	/// are implemented in FiveKeywordCardsGen.
	/// </summary>
	internal static class ExcavateCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [WW_002] Burrow Buster - Rush. Battlecry: Excavate a treasure.
			cards["WW_002"] = new CardDef(new Power { PowerTask = new ExcavateTask() });

			// [WW_442] Mo'arg Drillfist - Taunt. Deathrattle: Excavate a treasure.
			cards["WW_442"] = new CardDef(new Power { DeathrattleTask = new ExcavateTask() });

			// [WW_009] Cryopreservation - Freeze an enemy. Excavate a treasure.
			cards["WW_009"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(ComplexTask.Freeze(EntityType.TARGET), new ExcavateTask())
			});

			// [WW_352] Reap What You Sow - Deal $3 damage. Excavate a treasure.
			cards["WW_352"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(3, EntityType.TARGET, true), new ExcavateTask())
			});

			// [WW_378] Smokestack - Deal $1 damage to a minion. If it dies, Excavate a treasure.
			cards["WW_378"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(1, EntityType.TARGET, true),
					new ConditionTask(EntityType.TARGET, SelfCondition.IsDead),
					new FlagTask(true, new ExcavateTask()))
			});
		}
	}
}
