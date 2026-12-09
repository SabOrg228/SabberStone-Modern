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
	/// <summary>
	/// discard family (Hand of Gul'dan and kin, Wicked Whispers, Ocular Occultist, Walking Dead,
	/// Platysaur, Chronoclaws). Behaviour read from the replays of the games (), numbers from 251952.
	/// </summary>
	internal static class DiscardCardsGen
	{
		/// <summary>"When you play or discard this, ..." — the same effect on play and on discard from hand.</summary>
		internal static CardDef OnPlayOrDiscard(Func<ISimpleTask> effect) => new CardDef(new Power
		{
			PowerTask = effect(),
			Trigger = new Trigger(TriggerType.DISCARD)
			{
				TriggerSource = TriggerSource.SELF,
				TriggerActivation = TriggerActivation.HAND,
				SingleTask = effect()
			}
		});

		private static readonly ISimpleTask DiscardHighestCostCard = ComplexTask.Create(
			new IncludeTask(EntityType.HAND),
			new FuncPlayablesTask(list =>
			{
				if (list.Count == 0)
					return list;
				list[0].Game.OnRandomHappened(true);
				list.Shuffle(list[0].Game.Random);
				int best = 0;
				for (int i = 1; i < list.Count; i++)
					if (list[i].Cost > list[best].Cost)
						best = i;
				return new[] { list[best] };
			}),
			new DiscardTask(EntityType.STACK));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [BT_300] Hand of Gul'dan - When you play or discard this, draw 3 cards.
			cards["BT_300"] = OnPlayOrDiscard(() => new DrawTask(3));

			// [CATA_499] Disposable Acolytes - When you play or discard this, summon two random 1-Cost minions.
			cards["CATA_499"] = OnPlayOrDiscard(() => new EnqueueTask(2, ComplexTask.SummonRandomMinion(GameTag.COST, 1)));

			// [WW_441] Furnace Fuel - When this is played, discarded, or destroyed, draw 2 cards.
			cards["WW_441"] = OnPlayOrDiscard(() => new DrawTask(2));

			// [DMF_119] Wicked Whispers - Discard your lowest Cost card. Give your minions +1/+1.
			cards["DMF_119"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					ComplexTask.DiscardLowestCostCard,
					new AddEnchantmentTask("DMF_119e", EntityType.MINIONS))
			});
			cards["DMF_119e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [CATA_490] Ocular Occultist - Taunt. Battlecry: Choose a card in your hand to discard.
			// A choice among the hand entities (same shape as RLK_711); the pick is discarded if it is still in hand.
			cards["CATA_490"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<int> hand = c.HandZone.Select(p => p.Id).ToList();
					if (hand.Count == 0)
						return;
					Generic.QueueChoice(c, new Choice(c)
					{
						ChoiceType = ChoiceType.GENERAL,
						ChoiceAction = ChoiceAction.STACK,
						Choices = hand,
						SourceId = s.Id,
						AfterChooseTask = new CustomTask((cg, cc, cs, ct, cst) =>
						{
							if (ct != null && ct.Controller == cc && ct.Zone?.Type == Zone.HAND)
								Generic.DiscardBlock.Invoke(cc, ct);
						})
					});
				})
			});

			// [RLK_532] Walking Dead - Taunt. If you discard this minion, summon it.
			// The server creates a copy (COPIED_FROM_ENTITY_ID), the discarded card stays in the graveyard.
			cards["RLK_532"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DISCARD)
				{
					TriggerSource = TriggerSource.SELF,
					TriggerActivation = TriggerActivation.HAND,
					SingleTask = new CopyTask(EntityType.SOURCE, Zone.PLAY)
				}
			});

			// [TLC_603] Platysaur - Battlecry: Draw a card. Deathrattle: Discard it.
			// The drawn entity is remembered on the minion; the deathrattle discards it only if it is still in hand.
			cards["TLC_603"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = Generic.Draw(c);
					if (drawn != null)
						s[GameTag.TAG_SCRIPT_DATA_NUM_1] = drawn.Id;
				}),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					int id = s[GameTag.TAG_SCRIPT_DATA_NUM_1];
					if (id > 0 && g.IdEntityDic.TryGetValue(id, out IPlayable drawn) &&
					    drawn.Controller == c && drawn.Zone?.Type == Zone.HAND)
						Generic.DiscardBlock.Invoke(c, drawn);
				})
			});

			// [END_016] Chronoclaws - After your hero attacks, discard your highest Cost card.
			cards["END_016"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = DiscardHighestCostCard
				}
			});
		}
	}
}
