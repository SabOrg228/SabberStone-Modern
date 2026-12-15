// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>the Tripwire and Blight package.</summary>
	internal static class TripwireCardsGen
	{
		private static ISimpleTask SplitDamage() =>
			new CustomTask((g, c, s, t, st) =>
				new EnqueueTask(Generic.SpellDamageAmount((Spell)s, 4), ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1))
					.Process(g, c, s, t, st));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [JAIL_881] Arcane Tripwire - Deal 4 damage split among all enemies. Shuffle 2 spells into your deck that do it again when drawn.
			cards["JAIL_881"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					SplitDamage(),
					new CustomTask((g, c, s, t, st) =>
					{
						for (int i = 0; i < 2 && !c.DeckZone.IsFull; i++)
							Generic.ShuffleIntoDeck.Invoke(c, (IPlayable)s, Entity.FromCard(c, Cards.FromId("JAIL_881t")));
					}))
			});
			cards["JAIL_881t"] = new CardDef(new Power { TopdeckTask = SplitDamage() });

			// [JAIL_879] Beast Tripwire - Summon a random 5-Cost Beast. Shuffle 2 spells into your deck that do it again when drawn.
			cards["JAIL_879"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new CustomTask((g, c, s, t, st) => M85.Summon(g, c, s,
						M85.RandomMinionOfCost(g, 5, p => p.IsRace(Race.BEAST)))),
					new CustomTask((g, c, s, t, st) =>
					{
						for (int i = 0; i < 2 && !c.DeckZone.IsFull; i++)
							Generic.ShuffleIntoDeck.Invoke(c, (IPlayable)s, Entity.FromCard(c, Cards.FromId("JAIL_879t")));
					}))
			});
			cards["JAIL_879t"] = new CardDef(new Power
			{
				TopdeckTask = new CustomTask((g, c, s, t, st) => M85.Summon(g, c, s,
					M85.RandomMinionOfCost(g, 5, p => p.IsRace(Race.BEAST))))
			});

			// [JAIL_443] The Living Plague - Charge. Instead of damaging heroes, shuffle that many Blights instead.
			// The replacement itself lives in CoreMechanics.ReplaceDamage.
			cards["JAIL_443"] = new CardDef();
			cards["JAIL_443t"] = new CardDef(new Power
			{
				TopdeckTask = new CustomTask((g, c, s, t, st) => M85.Hit(s, c.Hero, 2, false))
			});
		}
	}
}
