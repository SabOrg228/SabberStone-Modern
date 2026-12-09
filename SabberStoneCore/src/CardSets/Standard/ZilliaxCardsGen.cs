// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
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
	internal static class ZilliaxCardsGen
	{
		private const string Zilliax = "TOY_330";
		private const int FirstModuleAsset = 104944;
		private const int LastModuleAsset = 104951;
		private const int TickingAsset = 104950;

		internal static readonly AdaptiveCostEffect TickingDiscount =
			new AdaptiveCostEffect(card => card.Controller.BoardZone.CountExceptUntouchables);

		internal static bool NeedsModules(Card card) =>
			card.Id == Zilliax && card[GameTag.MODULAR_ENTITY_PART_1] == 0;

		internal static bool HasTicking(Card card) =>
			card.Id == Zilliax && (card[GameTag.MODULAR_ENTITY_PART_1] == TickingAsset ||
				card[GameTag.MODULAR_ENTITY_PART_2] == TickingAsset);

		internal static Card Configure(Card card, Dictionary<string, List<Card>> picks)
		{
			if (!NeedsModules(card))
				return card;
			if (picks == null || !picks.TryGetValue(Zilliax, out var modules) || modules == null ||
				modules.Count != 2 || modules.Any(module => module == null || module.AssetId < FirstModuleAsset ||
					module.AssetId > LastModuleAsset) || modules[0].AssetId == modules[1].AssetId)
				throw new ArgumentException("Zilliax Deluxe 3000 requires two different functional modules.");

			Card first = modules[0];
			Card second = modules[1];
			var tags = new Dictionary<GameTag, int>(card.Tags)
			{
				[GameTag.COST] = first.Cost + second.Cost,
				[GameTag.ATK] = first.ATK + second.ATK,
				[GameTag.HEALTH] = first.Health + second.Health,
				[GameTag.MODULAR_ENTITY_PART_1] = first.AssetId,
				[GameTag.MODULAR_ENTITY_PART_2] = second.AssetId
			};
			foreach (GameTag tag in new[]
				{
					GameTag.BATTLECRY, GameTag.DEATHRATTLE, GameTag.ELUSIVE, GameTag.POISONOUS,
					GameTag.DIVINE_SHIELD, GameTag.TAUNT, GameTag.LIFESTEAL, GameTag.RUSH
				})
			{
				int value = Math.Max(first[tag], second[tag]);
				if (value > 0)
					tags[tag] = value;
			}

			Tag[] definition = tags.Select(pair => new Tag(pair.Key, pair.Value)).Concat(new[]
			{
				new Tag(GameTag.CARDNAME, card.Name),
				new Tag(GameTag.CARDTEXT, first.Text + "\n" + second.Text)
			}).ToArray();
			var configured = new Card(card.Id, card.AssetId, definition, new Dictionary<PlayReq, int>(),
				Array.Empty<string>(), Array.Empty<Tag>())
			{
				Implemented = true,
				Power = ComposePower(first.Power, second.Power)
			};
			return configured;
		}

		private static Power ComposePower(Power first, Power second)
		{
			Trigger trigger = first?.Trigger;
			if (second?.Trigger != null)
				trigger = trigger == null ? second.Trigger : new MultiTrigger(trigger, second.Trigger);
			return new Power
			{
				PowerTask = first?.PowerTask ?? second?.PowerTask,
				DeathrattleTask = first?.DeathrattleTask ?? second?.DeathrattleTask,
				Trigger = trigger,
				Aura = first?.Aura as Aura ?? second?.Aura as Aura
			};
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards[Zilliax] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_MUST_PLAY_OTHER_CARD_FIRST, 0 }
			}, null);
			cards["TOY_330t92"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (!controller.DeckZone.IsFull)
						Generic.ShuffleIntoDeck(controller, (IPlayable)source, Entity.FromCard(controller, source.Card));
				})
			});
			cards["TOY_330t93"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new DamageTask(3, EntityType.HERO) }
			});
			cards["TOY_330t94"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
						Generic.AddEnchantmentBlock(game, Cards.FromId("TOY_330t94e"), (IPlayable)source,
							source, ((Minion)source).AttackDamage))
				}
			});
			cards["TOY_330t94e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true }
			});
			cards["TOY_330t95"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, Effects.Attack_N(1))
			});
			cards["TOY_330t96"] = new CardDef();
			cards["TOY_330t97"] = new CardDef(new Power { PowerTask = new SummonCopyTask(EntityType.SOURCE) });
			cards["TOY_330t98"] = new CardDef(new Power { Aura = TickingDiscount });
			cards["TOY_330t99"] = new CardDef();
		}
	}
}
