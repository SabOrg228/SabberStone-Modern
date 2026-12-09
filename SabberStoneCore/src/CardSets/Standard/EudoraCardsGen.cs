// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class EudoraCardsGen
	{
		private static readonly string[] TreasureIds =
		{
			"VAC_464t2", "VAC_464t3", "VAC_464t4", "VAC_464t5", "VAC_464t6",
			"VAC_464t7", "VAC_464t8", "VAC_464t9", "VAC_464t10", "VAC_464t11",
			"VAC_464t12", "VAC_464t14", "VAC_464t15", "VAC_464t16", "VAC_464t17",
			"VAC_464t18", "VAC_464t19", "VAC_464t20", "VAC_464t21", "VAC_464t22",
			"VAC_464t23", "VAC_464t24", "VAC_464t25", "VAC_464t26", "VAC_464t27",
			"VAC_464t28", "VAC_464t29", "VAC_464t30"
		};

		private const string Blade = "VAC_464t29";
		private const string Hilt = "VAC_464t30";

		private static Dictionary<PlayReq, int> MinionTarget(bool targetIfAvailable = false) =>
			new Dictionary<PlayReq, int>
			{
				{ targetIfAvailable ? PlayReq.REQ_TARGET_IF_AVAILABLE : PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			};

		private static readonly ISimpleTask StartSidequest = new CustomTask((game, controller, source, target, stack) =>
		{
			if (controller.SecretZone.IsFull || controller.SecretZone.Any(card => card.Card.Id == "VAC_464t")) return;
			Spell quest = Entity.FromCard(controller, Cards.FromId("VAC_464t")) as Spell;
			if (quest == null || !controller.SecretZone.CanAdd(quest)) return;
			quest.Power?.Trigger?.Activate(quest);
			controller.SecretZone.Add(quest);
			quest.IsExhausted = true;
		});

		private static Card[] Offers(Game game)
		{
			Card[] pool = TreasureIds.Select(Cards.FromId).Where(card => card != null).ToArray();
			Card[] result = DiscoverTask.GetChoices(new[] { pool }, 3, game.Random);
			if (result.Length > 1) game.OnRandomHappened(true);
			return result;
		}

		private static void AddToHand(Controller controller, IEntity source, string id)
		{
			if (controller.HandZone.IsFull) return;
			IPlayable card = Entity.FromCard(controller, Cards.FromId(id), new EntityData
			{
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			Generic.AddHandPhase.Invoke(controller, card);
		}

		private static readonly ISimpleTask ForgeQuelDelar = new CustomTask((game, controller, source, target, stack) =>
		{
			IPlayable blade = controller.HandZone.FirstOrDefault(card => card.Card.Id == Blade);
			IPlayable hilt = controller.HandZone.FirstOrDefault(card => card.Card.Id == Hilt);
			if (blade == null || hilt == null) return;
			// The two pieces are consumed by the combination and leave the hand.
			controller.SetasideZone.Add(controller.HandZone.Remove(blade));
			controller.SetasideZone.Add(controller.HandZone.Remove(hilt));
			AddToHand(controller, source, "VAC_464t31");
		});

		private static readonly ISimpleTask CompleteEudora = new CustomTask((game, controller, source, target, stack) =>
		{
			if (!(source is Spell quest) || quest.Zone != controller.SecretZone) return;
			quest.ActivatedTrigger?.Remove();
			quest.ActivatedTrigger = null;
			quest[GameTag.REVEALED] = 1;
			IPlayable removed = controller.SecretZone.Remove(quest);
			if (removed != null) controller.GraveyardZone.Add(removed);
		});

		private static readonly ISimpleTask EudoraReward = new CustomTask((game, controller, source, target, stack) =>
		{
			Card[] first = Offers(game);
			if (first.Length == 0) return;
			Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, first,
				new CustomTask((game2, controller2, source2, target2, stack2) =>
				{
					Card[] second = Offers(game2);
					if (second.Length == 0) return;
					Generic.CreateChoiceCards.Invoke(controller2, source2, null, ChoiceType.GENERAL,
						ChoiceAction.HAND, second,
						new CustomTask((game3, controller3, source3, target3, stack3) =>
						{
							// The hand trigger also handles pieces held before the reward.
							ForgeQuelDelar.Process(game3, controller3, source3, target3, stack3);
							CompleteEudora.Process(game3, controller3, source3, target3, stack3);
						}));
				}));
		});

		private static readonly ISimpleTask EudoraProgress = new CustomTask((game, controller, source, target, stack) =>
		{
			if (!(source is Spell quest) || quest.Zone != controller.SecretZone) return;
			quest.QuestProgress = Math.Min(quest.QuestTotalProgress, quest.QuestProgress + 1);
			if (quest.QuestProgress < quest.QuestTotalProgress) return;

			// Keep the sidequest visible while both Discover choices resolve.
			quest.ActivatedTrigger?.Remove();
			quest.ActivatedTrigger = null;
			game.TaskQueue.Enqueue(EudoraReward, controller, quest, null);
		});

		private static readonly ISimpleTask BeastlyBeauty = new CustomTask((game, controller, source, target, stack) =>
		{
			if (!(source is Minion minion) || minion.Zone != controller.BoardZone || minion.ToBeDestroyed ||
				!(game.CurrentEventData?.EventTarget is Minion)) return;
			new TransformTask("VAC_464t27t", EntityType.SOURCE).Process(game, controller, source, target, stack);
		});

		internal static void AddAll(Dictionary<string, CardDef> cards)
		{
			cards["VAC_464"] = new CardDef(new Power { PowerTask = StartSidequest });
			cards["VAC_464t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p is Playable played &&
						!Cards.IsClassOrNeutral(played.Card, played.Controller.HeroClass)),
					SingleTask = EudoraProgress
				}
			});

			// The equivalent native treasure definitions are loaded first. Reuse
			// their complete Power objects so dependent tokens and enchantments stay
			// on the same implementation path.
			Alias(cards, "VAC_464t2", "ONY_005ta1");
			Alias(cards, "VAC_464t3", "ONY_005ta2");
			Alias(cards, "VAC_464t4", "ONY_005ta3");
			Alias(cards, "VAC_464t5", "ONY_005ta4");
			Alias(cards, "VAC_464t6", "ONY_005ta5");
			Alias(cards, "VAC_464t7", "ONY_005ta6");
			Alias(cards, "VAC_464t8", "ONY_005ta7");
			Alias(cards, "VAC_464t9", "ONY_005ta8");
			Alias(cards, "VAC_464t10", "ONY_005ta10");
			Alias(cards, "VAC_464t11", "ONY_005ta11");
			Alias(cards, "VAC_464t12", "ONY_005ta13");
			Alias(cards, "VAC_464t14", "ONY_005tb1");
			Alias(cards, "VAC_464t15", "ONY_005tb2");
			Alias(cards, "VAC_464t16", "ONY_005tb4");
			Alias(cards, "VAC_464t17", "ONY_005tb5");
			Alias(cards, "VAC_464t18", "ONY_005tb7");
			Alias(cards, "VAC_464t19", "ONY_005tb8");
			Alias(cards, "VAC_464t20", "ONY_005tb9");
			Alias(cards, "VAC_464t21", "ONY_005tb12");
			Alias(cards, "VAC_464t22", "ONY_005tb13");
			Alias(cards, "VAC_464t23", "ONY_005tc1");
			Alias(cards, "VAC_464t24", "ONY_005tc2");
			Alias(cards, "VAC_464t25", "ONY_005tc3");
			Alias(cards, "VAC_464t26", "ONY_005ta12");
			Alias(cards, "VAC_464t28", "ONY_005tb14");
			Alias(cards, "VAC_464t31", "ONY_005tc7");

			cards["VAC_464t27"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = BeastlyBeauty
				}
			});
			cards["VAC_464t27t"] = new CardDef();
			cards["VAC_464t29"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ZONE)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = ForgeQuelDelar
				}
			});
			cards["VAC_464t30"] = new CardDef(MinionTarget(), new Power
			{
				PowerTask = new AddEnchantmentTask("ONY_005tc6e", EntityType.TARGET),
				Trigger = new Trigger(TriggerType.ZONE)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = ForgeQuelDelar
				}
			});
		}

		private static void Alias(Dictionary<string, CardDef> cards, string eudoraId, string nativeId)
		{
			cards[eudoraId] = cards[nativeId];
		}
	}
}
