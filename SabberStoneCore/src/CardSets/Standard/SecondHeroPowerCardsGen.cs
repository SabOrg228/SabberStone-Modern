// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// the second Hero Power. Blood Doctor Thal'ena (JAIL_446) gives the hero a second Hero Power,
	/// Vampyr's Kiss (JAIL_446hp): "Give a minion +3 Attack", paid with 3 Corpses instead of Mana. The server keeps it as
	/// an entity of its own (ADDITIONAL_HERO_POWER_INDEX 1, referenced from the hero by ADDITIONAL_HERO_POWER_ENTITY_1)
	/// with its own exhaustion; the hero's own Hero Power stays, both are used in the same turn and both count in the
	/// player's activation counters (recorded games). Here it is <see cref="Hero.SecondHeroPower"/>:
	/// Controller.Options offers it, <see cref="Actions.Generic.HeroPower"/> uses it, the start of the turn refreshes it.
	/// </summary>
	internal static class SecondHeroPowerCardsGen
	{
		internal const string VampyrsKiss = "JAIL_446hp";

		/// <summary>Gives the hero the second Hero Power; a hero that already has one keeps it (no replay shows two Thal'enas).</summary>
		internal static void GiveSecondHeroPower(Controller c, Card card)
		{
			Hero hero = c.Hero;
			if (hero.SecondHeroPower != null)
				return;
			var power = (HeroPower)Entity.FromCard(c, card);
			power[GameTag.CREATOR] = hero.Id;
			hero.SecondHeroPower = power;
			// Like ReplaceHeroPower: a power with a trigger or an aura must be live.
			power.Power?.Trigger?.Activate(power);
			power.Power?.Aura?.Activate(power);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [JAIL_446] Blood Doctor Thal'ena - Battlecry: Get a second Hero Power that costs Corpses.
			cards["JAIL_446"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => GiveSecondHeroPower(c, Cards.FromId(VampyrsKiss)))
			});
			// [JAIL_446hp] Vampyr's Kiss - Give a minion +3 Attack. This costs Corpses (3) instead of Mana.
			// CardDefs 255130 holds no PlayRequirement for a Hero Power; the card text says "a minion".
			cards[VampyrsKiss] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power { PowerTask = new AddEnchantmentTask("JAIL_446hpe6", EntityType.TARGET) });
			// [JAIL_446hpe6] Vampyr's Kiss - +3 Attack (permanent in the replays: 5 -> 8 -> 11 over two turns).
			cards["JAIL_446hpe6"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) });
		}
	}
}
