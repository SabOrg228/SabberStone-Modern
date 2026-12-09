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
	internal static class StormwindHooksCardsGen
	{
		private const GameTag PyromancerDamage = (GameTag)125505;
		private const int FireSchool = 2;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["SW_112"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, player, source, target, stack) =>
					player[PyromancerDamage] += 2)
			});
			cards["SW_436"] = new CardDef();
			cards["SW_436e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2))
			});
		}

		internal static void OnFireSpellCast(Controller player, Spell spell)
		{
			if (spell.Card[GameTag.SPELL_SCHOOL] != FireSchool)
				return;
			int bonus = player[PyromancerDamage];
			if (bonus > 0)
			{
				spell[PyromancerDamage] = bonus;
				player.NativeTags.Remove(PyromancerDamage);
			}
			else
				spell.NativeTags.Remove(PyromancerDamage);
		}

		internal static int FireSpellDamage(Spell spell) => spell[PyromancerDamage];

		internal static void OnHeroAttackGained(Hero hero, int amount)
		{
			if (amount <= 0)
				return;
			foreach (Minion claw in hero.Controller.BoardZone.Where(minion =>
						minion.Card.Id == "SW_436" && !minion.IsSilenced && !minion.ToBeDestroyed).ToArray())
				Generic.AddEnchantmentBlock(hero.Game, Cards.FromId("SW_436e"), claw, claw);
		}
	}
}
