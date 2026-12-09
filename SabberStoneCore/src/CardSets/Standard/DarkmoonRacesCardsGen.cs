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
using SabberStoneCore.Triggers;
using Board = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class DarkmoonRacesCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["YOP_009"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int cost = 1; cost <= 3 && !c.BoardZone.IsFull; cost++)
						SummonCardsGen.Resurrect(g, c, s, minion => minion.Card.Cost == cost);
				})
			});
			cards["YOP_013"] = new CardDef();
			cards["YOP_014"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero.Armor > 0)
						Board.Enchant(g, s, s, "YOP_014e");
				})
			});
			cards["YOP_014e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
			cards["YOP_016"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Spell secret = Board.RandomOf(g, c.HandZone.OfType<Spell>()
						.Where(spell => spell.IsSecret && c.SecretZone.CanAdd(spell)).ToArray());
					if (secret == null)
						return;
					c.HandZone.Remove(secret);
					Generic.CastSpell(c, g, secret, null, 0);
					Generic.Draw(c);
				})
			});
			var wave = new DamageTask(1, EntityType.OP_MINIONS, spellDmg: true);
			cards["YOP_023"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					wave.Process(g, c, s, t, st);
					if (c.OverloadLocked > 0 || c.OverloadOwed > 0)
					{
						g.DeathProcessingAndAuraUpdate();
						wave.Process(g, c, s, t, st);
					}
				})
			});
			cards["YOP_028"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion minion && minion.Card.IsRace(Race.BEAST))
							Pools.AddToHand(c, s, Pools.RandomCard(g, p =>
								p.Type == CardType.MINION && p.IsRace(Race.BEAST)));
					})
				}
			});
			cards["YOP_029"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int remaining = c.RemainingMana;
					Pools.Discover(card => card.Cost == remaining).Process(g, c, s, t, st);
				})
			});
		}
	}
}
