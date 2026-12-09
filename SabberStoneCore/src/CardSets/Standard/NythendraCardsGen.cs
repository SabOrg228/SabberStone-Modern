// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class NythendraCardsGen
	{
		private const string Nythendra = "EDR_818";
		private const string Beetle = "EDR_818t";

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards[Nythendra] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask(SplitIntoBeetles)
			});

			cards[Beetle] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask(ReformBeetles)
				}
			});
		}

		private static void SplitIntoBeetles(Game game, Controller controller, IEntity source,
			IPlayable target, TaskStack stack)
		{
			if (!(source is Minion nythendra))
				return;

			int amount = Math.Max(0, nythendra.AttackDamage);
			for (int i = 0; i < amount && !controller.BoardZone.IsFull; i++)
			{
				Minion beetle = (Minion)Entity.FromCard(controller, Cards.FromId(Beetle),
					new EntityData
					{
						{ GameTag.ZONE, (int)Zone.PLAY },
						{ GameTag.DISPLAYED_CREATOR, nythendra.Id }
					});
				// Neighbours that died in the same death phase have left the board: clamp like SummonTask
				// (Regression:, ).
				int position = Math.Min(nythendra.LastBoardPosition, controller.BoardZone.Count);
				Generic.SummonBlock.Invoke(game, beetle, position, nythendra);
				beetle.IsExhausted = true;
			}
		}

		private static void ReformBeetles(Game game, Controller controller, IEntity source,
			IPlayable target, TaskStack stack)
		{
			if (!(source is Minion beetle) || beetle.Zone != controller.BoardZone || beetle.IsDead ||
				beetle.Untouchable)
				return;

			Minion[] beetles = controller.BoardZone
				.Where(m => m.Card.Id == Beetle && !m.IsDead && !m.Untouchable)
				.ToArray();
			if (beetles.Length == 0)
				return;

			int attack = beetles.Sum(m => m.AttackDamage);
			int health = beetles.Sum(m => m.Health);
			Minion initiator = beetle;
			foreach (Minion consumed in beetles)
			{
				controller.BoardZone.Remove(consumed);
				// Leave the board before removing enchantments. Enchantment.Remove
				// only queues a granted deathrattle when its target is in GRAVEYARD.
				controller.SetasideZone.Add(consumed);
				consumed.ActivatedTrigger?.Remove();
				if (consumed.AppliedEnchantments != null)
					foreach (Enchantment enchantment in consumed.AppliedEnchantments.ToArray())
						enchantment.Remove();
				if (consumed == initiator)
				{
					controller.SetasideZone.Remove(consumed);
					controller.GraveyardZone.Add(consumed);
				}
			}

			Minion reformed = (Minion)Entity.FromCard(controller, Cards.FromId(Nythendra),
				new EntityData { { GameTag.DISPLAYED_CREATOR, initiator.Id } });
			reformed.AttackDamage = attack;
			reformed.Health = health;
			reformed.Cost = beetles.Length;
			reformed.HasTaunt = true;
			Generic.SummonBlock.Invoke(game, reformed, controller.BoardZone.Count, initiator);
		}
	}
}
