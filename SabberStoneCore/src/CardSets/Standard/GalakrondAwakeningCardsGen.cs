// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using Board = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class GalakrondAwakeningCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["YOD_006"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new TempManaTask(1)
				}
			});
			cards["YOD_014"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion defender && defender.AttackDamage > 0)
						defender.TakeDamage((IPlayable)s, defender.AttackDamage);
				})
			});
			cards["YOD_017"] = new CardDef(new Power
			{
				ComboTask = new CustomTask((g, c, s, t, st) =>
				{
					int draws = c.NumCardsPlayedThisTurn - 1;
					for (int i = 0; i < draws && !c.Hero.ToBeDestroyed && !c.Opponent.Hero.ToBeDestroyed; i++)
						Generic.Draw(c);
				})
			});
			cards["YOD_018"] = new CardDef(new Power
			{
				PowerTask = Pools.Discover(card => card.Type == CardType.MINION && card[GameTag.BATTLECRY] > 0,
					afterPick: new CustomTask((g, c, s, picked, st) =>
					{
						if (picked.Zone == c.HandZone)
							Board.Enchant(g, s, picked, "YOD_018e");
					}))
			});
			cards["YOD_018e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) });
		}
	}
}
