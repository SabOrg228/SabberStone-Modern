// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class MechanizedMagmaCardsGen
	{
		private const int FireSpellSchool = 2;   // SPELL_SCHOOL value (SpellSchoolMetadata)

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TLC_224] Mechanized Magma - Whenever you play a Fire spell, gain stats equal to its Cost.
			cards["TLC_224"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is Spell spell) || spell.Card[GameTag.SPELL_SCHOOL] != FireSpellSchool)
							return;
						int cost = spell.PlayedManaCost;
						if (cost <= 0)
							return;
						M74.Enchant(g, s, s, "TLC_224e", cost);
					})
				}
			});
			cards["TLC_224e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true }
			});
		}
	}
}
