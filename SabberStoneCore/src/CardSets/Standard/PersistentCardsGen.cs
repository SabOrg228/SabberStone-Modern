// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// permanent controller effects.
	///
	/// The cards use controller enchantments so their effects remain active after
	/// the source minion leaves play.  BE_209 deliberately uses AFTER_SUMMON
	/// rather than a board aura: the card text applies only to Elementals summoned
	/// after Neptulon's Battlecry, not to Elementals already in play.
	/// </summary>
	internal static class PersistentCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// BE_852 Ammunae — For the rest of the game, after you play a
			// Deathrattle minion, summon a copy of it.
			cards["BE_852"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("BE_852e", EntityType.CONTROLLER)
			});
			cards["BE_852e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsDeathrattleMinion,
					SingleTask = new SummonCopyTask(EntityType.EVENT_SOURCE)
				}
			});

			// BE_209 Neptulon, Lord of Tides — For the rest of the game,
			// Elementals you summon have their stats set to 5/5.
			cards["BE_209"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("BE_209e2", EntityType.CONTROLLER)
			});
			cards["BE_209e2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsRace(Race.ELEMENTAL),
					SingleTask = new AddEnchantmentTask("BE_209e1", EntityType.TARGET)
				}
			});
			cards["BE_209e1"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetAttackHealth(5))
			});
		}
	}
}
