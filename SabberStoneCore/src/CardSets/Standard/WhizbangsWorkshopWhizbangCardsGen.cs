// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using CardEffects = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class WhizbangsWorkshopWhizbangCardsGen
	{
		private static readonly string[] Junk = { "GAME_005", "WW_001t", "EX1_014t", "CS2_082" };
		private static readonly SelfCondition Mech = new SelfCondition(card => CardEffects.IsMinionOf(card, Race.MECHANICAL));

		private static void FindDeathrattle(Game game, Controller controller, IEntity source)
		{
			Card[] past = controller.PlayHistory.Select(entry => entry.SourceCard)
				.Where(card => card.Power?.DeathrattleTask != null).Distinct().ToArray();
			Card[] offers = DiscoverTask.GetChoices(new[] { past }, 3, game.Random);
			if (offers.Length == 0)
				return;
			game.OnRandomHappened(past.Length > 1);
			Generic.CreateChoiceCards(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers,
				new ActivateDeathrattleTask(EntityType.TARGET));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["MIS_101"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (ReferenceEquals(s, c.Hero.Weapon) && c.TrySpendCorpses(3))
							CardEffects.Enchant(g, s, s, "MIS_101e");
					})
				}
			});
			cards["MIS_101e"] = new CardDef(new Power { Enchant = new Enchant(GameTag.DURABILITY, EffectOperator.ADD, 1) });

			cards["MIS_102"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => FindDeathrattle(g, c, s))
			});

			cards["MIS_701"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = DarkGiftCardsGen.PastPool()
						.Where(card => card.Type == CardType.MINION && card.Rarity == Rarity.LEGENDARY && Cards.CanGenerate(card))
						.ToArray();
					foreach (Minion minion in CardEffects.Row(c).Concat(CardEffects.Row(c.Opponent)).ToArray())
					{
						Card replacement = CardEffects.RandomOf(g, pool);
						if (replacement != null)
							Generic.TransformBlock(minion.Controller, replacement, minion);
					}
				})
			});

			cards["MIS_705"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = Pools.FormatPool(g).Where(card => card.Type == CardType.MINION && card.Taunt).ToArray();
					for (int i = 0; i < 5 && !c.HandZone.IsFull; ++i)
						EmeraldDreamMechanics.AddTemporary(g, c, s, CardEffects.RandomOf(g, pool));
				})
			});

			ISimpleTask addJunk = new CustomTask((g, c, s, t, st) =>
				Pools.AddToHand(c, s, Cards.FromId(CardEffects.RandomOf(g, Junk))));
			cards["MIS_706"] = new CardDef(new Power { PowerTask = addJunk, DeathrattleTask = addJunk });

			cards["MIS_902"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int armor = Math.Min(c.Hero.Armor, 5);
					c.Hero.Armor -= armor;
					for (int i = 0; i < armor; ++i)
						CardEffects.Enchant(g, s, c, "MIS_902e");
				})
			});
			cards["MIS_902e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = Mech,
					RemoveTrigger = (TriggerType.PLAY_MINION, Mech)
				}
			});
		}
	}
}
