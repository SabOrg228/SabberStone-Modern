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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class CreationCardsGen
	{
		private const GameTag ForefatherHandChoice = (GameTag)104002;

		private static readonly string[] DragonPool =
		{
			"END_022", "CORE_NEW1_023", "EDR_571", "TTN_924", "TIME_056", "TIME_045", "CATA_305",
			"CATA_898", "DRG_211", "CORE_EX1_043", "TIME_856", "TRL_526", "TIME_720", "TIME_051",
			"BOT_066", "DEEP_006", "BRM_025", "CATA_723", "SCH_711"
		};

		private static readonly string[] UndeadPool =
		{
			"RLK_503", "RLK_538", "RLK_958", "CORE_EX1_012", "CORE_WON_096", "RLK_511", "JAM_021",
			"ICC_913", "ULD_185", "CORE_NEW1_020", "ULD_205", "ICC_700", "CORE_OG_149", "END_031",
			"ULD_275", "ICC_820", "TIME_617", "JAM_007", "CATA_898", "DINO_435"
		};

		private static Card[] Three(Game game, IEnumerable<string> ids)
		{
			List<string> left = ids.ToList();
			var result = new List<Card>(3);
			for (int i = 0; i < 3 && left.Count > 0; i++)
			{
				int index = game.Random.Next(left.Count);
				result.Add(Cards.FromId(left[index]));
				left.RemoveAt(index);
			}
			if (result.Count > 1)
				game.OnRandomHappened(true);
			return result.ToArray();
		}

		private static Card MarkForefatherHand(Card card, bool isHandCard)
		{
			Card copy = card.Clone();
			if (isHandCard)
				copy.Tags[ForefatherHandChoice] = 1;
			return copy;
		}

		private static Card[] ForefatherOffers(Game game, Controller controller)
		{
			var offers = new List<Card>(3);
			List<IPlayable> hand = controller.Opponent.HandZone.ToList();
			List<IPlayable> deck = controller.Opponent.DeckZone.ToList();

			if (hand.Count > 0)
			{
				IPlayable handCard = hand[game.Random.Next(hand.Count)];
				offers.Add(MarkForefatherHand(handCard.Card, true));
			}

			for (int i = 0; i < 2 && deck.Count > 0; i++)
			{
				int index = game.Random.Next(deck.Count);
				offers.Add(MarkForefatherHand(deck[index].Card, false));
				deck.RemoveAt(index);
			}

			Card[] fallbackPool = GoldwingMinionsCardsGen.FormatPool(game).ToArray();
			while (offers.Count < 3 && fallbackPool.Length > 0)
				offers.Add(MarkForefatherHand(fallbackPool[game.Random.Next(fallbackPool.Length)], false));

			for (int i = offers.Count - 1; i > 0; i--)
			{
				int index = game.Random.Next(i + 1);
				Card swap = offers[i];
				offers[i] = offers[index];
				offers[index] = swap;
			}
			if (offers.Count > 1)
				game.OnRandomHappened(true);
			return offers.ToArray();
		}

		private static Card CreateCreation(Card first, Card second)
		{
			Card token = Cards.FromId("CATA_470t1");
			Card creation = Card.CreateVictorNefariusCreationCard(in first, in second, true).WithIdentity(token.Id, token.AssetId);
			creation.Name = token.Name;
			creation.Tags[GameTag.OVERRIDECARDNAME] = token.AssetId;
			creation.SetRaces(first.GetRawRace() == Race.ALL || second.GetRawRace() == Race.ALL
				? new[] { Race.ALL }
				: new[] { Race.DRAGON, Race.UNDEAD });
			creation.Power = ComposePower(first, second);
			creation.Implemented = creation.Power != null;
			return creation;
		}

		private static ISimpleTask CombineTasks(params ISimpleTask[] tasks)
		{
			ISimpleTask[] present = tasks.Where(task => task != null).ToArray();
			if (present.Length == 0)
				return null;
			return present.Length == 1 ? present[0] : ComplexTask.Create(present);
		}

		private static Trigger CombineTriggers(Trigger first, Trigger second)
		{
			if (first == null)
				return second;
			if (second == null)
				return first;
			return new MultiTrigger(first, second);
		}

		private static IAura CombineAuras(IAura first, IAura second)
		{
			if (first == null)
				return second;
			if (second == null)
				return first;
			return new MultiAura(first, second);
		}

		private static Enchant CombineEnchants(Enchant first, Enchant second)
		{
			if (first == null)
				return second;
			if (second == null)
				return first;

			return new Enchant(first.Effects.Concat(second.Effects).ToArray())
			{
				UseScriptTag = first.UseScriptTag || second.UseScriptTag,
				IsOneTurnEffect = first.IsOneTurnEffect || second.IsOneTurnEffect,
				RemoveWhenPlayed = first.RemoveWhenPlayed || second.RemoveWhenPlayed
			};
		}

		private static SelfCondition CombineConditions(SelfCondition first, SelfCondition second)
		{
			if (first == null)
				return second;
			if (second == null)
				return first;
			return new SelfCondition(playable => first.Eval(playable) && second.Eval(playable));
		}

		private static Func<IPlayable, int> CombineHandStats(Power first, Power second)
		{
			if (first?.HandStatBase == null)
				return second?.HandStatBase;
			if (second?.HandStatBase == null)
				return first.HandStatBase;
			return playable => first.HandStatBase(playable) + second.HandStatBase(playable);
		}

		private static Power ComposePower(Card first, Card second)
		{
			Power firstPower = first.Power;
			Power secondPower = second.Power;
			if (firstPower == null && secondPower == null)
				return null;
			ISimpleTask ordinary = CombineTasks(firstPower?.PowerTask, secondPower?.PowerTask);
			ISimpleTask combo = CombineTasks(firstPower?.ComboTask, secondPower?.ComboTask);
			// PlayCard chooses ComboTask instead of PowerTask on a combo-active play. A
			// generated card must still resolve its ordinary text before its Combo text.
			if (ordinary != null && combo != null)
				combo = ComplexTask.Create(ordinary, combo);

			return new Power
			{
				InfoCardId = first.Id,
				PowerTask = ordinary,
				DeathrattleTask = CombineTasks(firstPower?.DeathrattleTask, secondPower?.DeathrattleTask),
				ComboTask = combo,
				TopdeckTask = CombineTasks(firstPower?.TopdeckTask, secondPower?.TopdeckTask),
				OverkillTask = CombineTasks(firstPower?.OverkillTask, secondPower?.OverkillTask),
				Trigger = CombineTriggers(firstPower?.Trigger, secondPower?.Trigger),
				Aura = CombineAuras(firstPower?.Aura, secondPower?.Aura),
				Enchant = CombineEnchants(firstPower?.Enchant, secondPower?.Enchant),
				TargetingCondition = CombineConditions(firstPower?.TargetingCondition, secondPower?.TargetingCondition),
				HandStatBase = CombineHandStats(firstPower, secondPower)
			};
		}

		private static readonly ISimpleTask FinishCreation = new CustomTask((game, controller, source, target, stack) =>
		{
			if (target == null || stack?.Playables == null || stack.Playables.Count == 0)
				return;

			Card creation = CreateCreation(stack.Playables[0].Card, target.Card);
			IPlayable entity = Entity.FromCard(controller, creation, new EntityData
			{
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			if (controller.HandZone.Any(p => p != source && p.Card.Type == CardType.MINION && p.Card.IsRace(Race.DRAGON)))
				Effects.ReduceCost(3).ApplyTo(entity);
			Generic.AddHandPhase.Invoke(controller, entity);
		});

		private static readonly ISimpleTask OfferUndead = new CustomTask((game, controller, source, target, stack) =>
		{
			if (target == null)
				return;
			Generic.CreateChoiceCards.Invoke(controller, source, new[] { target }, ChoiceType.GENERAL, ChoiceAction.STACK,
				Three(game, UndeadPool), FinishCreation);
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["CATA_470"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
					Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
						Three(game, DragonPool), OfferUndead))
			});

			cards["CATA_470t1"] = new CardDef();
			// CORE_GIL_191t is the pinned CORE alias of the original Imp token.
			cards["CORE_GIL_191t"] = new CardDef();

			cards["TIME_720"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (source is Minion minion)
						Effects.Health_N(minion.Health).ApplyTo(minion);
				})
			});

			cards["TIME_051"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (source is Minion minion)
						Effects.Attack_N(minion.AttackDamage).ApplyTo(minion);
				})
			});

			cards["JAM_021"] = new CardDef(new Power
			{
				ComboTask = ComplexTask.Poisonous(EntityType.SOURCE)
			});

			cards["TIME_041"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					Card[] offers = ForefatherOffers(game, controller);
					if (offers.Length == 3)
						Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers,
							new CustomTask((game2, controller2, source2, target2, stack2) =>
							{
								if (target2 != null && target2[ForefatherHandChoice] > 0 && source2 is Minion)
									new AddEnchantmentTask("TIME_041e2", EntityType.SOURCE).Process(game2, controller2, source2, target2, stack2);
							}));
				})
			});
			cards["TIME_041e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Health_N(4))
			});

			cards["DED_504"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int amount = Math.Max(2, source[GameTag.TAG_SCRIPT_DATA_NUM_1]);
					new SummonTask("CORE_GIL_191t", amount).Process(game, controller, source, target, stack);
				}),
				Trigger = new Trigger(TriggerType.TRADE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
						source[GameTag.TAG_SCRIPT_DATA_NUM_1] = Math.Min(7,
							Math.Max(2, source[GameTag.TAG_SCRIPT_DATA_NUM_1]) + 2))
				}
			});
		}
	}
}
