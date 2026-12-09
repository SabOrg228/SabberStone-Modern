// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using MinionPlayFixture = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Shatter. A card with tag 4239 splits when it enters the hand: the first native half takes
	/// the leftmost slot, the second half (id + "t2") the right end, both at the cost of the original; with no room for
	/// both only the first half is kept. When the two halves become neighbours in the hand they combine back into
	/// the original with Shatter = 0 (replays of CATA_479). Hand entry queues the split after the current power; the
	/// combination is the first half's trigger on the events that remove a card from the hand.
	/// </summary>
	internal static class ShatterCardsGen
	{
		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		/// <summary>
		/// The original entering the hand with Shatter = 1 splits (Stolen Power creates it with Shatter = 0). The opening
		/// hand is the exception: the server deals and mulligans it whole and splits at the start of the first turn
		/// (MAIN_START_TRIGGERS, before the draw), which the TURN_START trigger of either player repeats here.
		/// </summary>
		internal static Trigger SplitTrigger() => new Trigger(TriggerType.TURN_START)
			{
				TriggerActivation = TriggerActivation.HAND,
				TriggerSource = TriggerSource.ALL,
				EitherTurn = true,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s[GameTag.SHATTER] == 1)
						Split(c, (IPlayable)s);
				})
			};

		// Draw/add-to-hand must return the original entity until its producing power has applied its modifications.
		// ClayByte: https://www.reddit.com/r/hearthstone/comments/1r0e5uz/new_keyword_shatter/
		internal static void OnEnterHand(IPlayable card)
		{
			if (card[GameTag.SHATTER] == 1 && !IsOpeningDeal(card.Game))
				card.Game.TaskQueue.Enqueue(new CustomTask((g, c, s, t, st) => Split(c, (IPlayable)s)),
					card.Controller, card, null);
		}

		/// <summary>The deal and the mulligan of the opening hand (steps before MAIN_READY of the first turn).</summary>
		private static bool IsOpeningDeal(Game g) => g.Step >= Step.BEGIN_FIRST && g.Step <= Step.MAIN_BEGIN;

		/// <summary>Neighbouring halves can appear only when a card between them leaves the hand.</summary>
		internal static Trigger MergeTrigger() => new MultiTrigger(
			new Trigger(TriggerType.AFTER_PLAY_CARD)
			{
				TriggerActivation = TriggerActivation.HAND,
				TriggerSource = TriggerSource.FRIENDLY,
				SingleTask = new CustomTask((g, c, s, t, st) => Merge(c))
			},
			new Trigger(TriggerType.DISCARD)
			{
				TriggerActivation = TriggerActivation.HAND,
				TriggerSource = TriggerSource.FRIENDLY,
				SingleTask = new CustomTask((g, c, s, t, st) => Merge(c))
			});

		private static IPlayable AddToHand(Controller c, Card card, IEntity creator, int position, EntityData tags = null)
		{
			tags = tags ?? new EntityData();
			tags[GameTag.DISPLAYED_CREATOR] = creator.Id;
			IPlayable entity = Entity.FromCard(c, card, tags);
			c.HandZone.Add(entity, position);
			return entity;
		}

		private static void Split(Controller c, IPlayable original)
		{
			if (!(original.Zone is HandZone) || original[GameTag.SHATTER] != 1)
				return;
			Card first = Cards.FromAssetId(original.Card[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			Card second = Cards.FromAssetId(original.Card[GameTag.TAG_SCRIPT_DATA_NUM_2]);
			// Copy while the original is still whole. Generic.Copy carries permanent cost, enchantments and turn effects;
			// auras are applied separately by HandZone.Add. The original becomes the left half, retaining its entity id.
			IPlayable right = null;
			if (!c.HandZone.IsFull)
				right = Generic.Copy(c, original, original, Zone.HAND);
			ChangeForm(c, original, first);
			for (int i = original.ZonePosition; i > 0; i--)
				c.HandZone.Swap(original, c.HandZone[i - 1]);
			if (right != null)
				ChangeForm(c, right, second);
			Merge(c);
			TimeCardsGen.OnShatter(c.Game, c);
		}

		private static void ChangeForm(Controller c, IPlayable card, Card form)
		{
			// All forms have the same base cost. Keep the permanent value, including reductions below zero;
			// ChangeEntityBlock rebuilds the aura cache, whose cost history need not exist on a copied entity.
			int? cost = ((Playable)card)._modifiedCost;
			Generic.ChangeEntityBlock(c, card, form, false);
			if (form[GameTag.SHATTERED] == 1)
				card.NativeTags.Remove(GameTag.SHATTER);
			((Playable)card)._modifiedCost = cost;
			((Playable)card)._costManager?.QueueUpdate();
		}

		/// <summary>Halves that stand next to each other in the hand become the original card again.</summary>
		internal static void Merge(Controller c)
		{
			HandZone hand = c.HandZone;
			for (int i = 0; i + 1 < hand.Count; i++)
			{
				IPlayable left = hand[i], right = hand[i + 1];
				if (left.Card[GameTag.SHATTERED] != 1)
					continue;
				Card original = Cards.FromAssetId(left.Card[(GameTag)2889]);
				if (original == null || original[GameTag.TAG_SCRIPT_DATA_NUM_1] != left.Card.AssetId ||
					original[GameTag.TAG_SCRIPT_DATA_NUM_2] != right.Card.AssetId)
					continue;
				IEffect[] costEffects = ((Playable)right).ShatterCostEffects?.ToArray();
				hand.Remove(right);
				c.SetasideZone.Add(right);
				ChangeForm(c, left, original);
				left[GameTag.SHATTER] = 0;
				// The two halves contribute their permanent modifications; hand auras are already on the left entity.
				if (costEffects != null)
					foreach (IEffect effect in costEffects)
						effect.ApplyTo(left);
				// A temporary reduction copied onto the right half must expire on the combined card too.
				foreach (var entry in c.Game.OneTurnEffects.Where(e => e.entityId == right.Id && e.effect.Tag == GameTag.COST).ToArray())
					c.Game.OneTurnEffects.Add((left.Id, entry.effect));
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [CATA_479] Flight Maneuvers - Shatter. Summon two 4/2 Drakes. Give your minions +1 Attack and Divine Shield.
			ISimpleTask drakes = new SummonTask("CATA_479t3", 2);
			ISimpleTask courage = new AddEnchantmentTask("CATA_479e", EntityType.MINIONS);
			cards["CATA_479"] = new CardDef(new Power { PowerTask = ComplexTask.Create(drakes, courage), Trigger = SplitTrigger() });
			cards["CATA_479t"] = new CardDef(new Power { PowerTask = new SummonTask("CATA_479t3", 2), Trigger = MergeTrigger() });
			cards["CATA_479t2"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("CATA_479e", EntityType.MINIONS) });
			cards["CATA_479t3"] = new CardDef();
			cards["CATA_479e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1))
			});

			// [CATA_134] Wildwood Circle - Shatter. Summon two 2/2 Treants. Give your minions "Deathrattle: Summon a 2/2 Treant."
			cards["CATA_134"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new SummonTask("CATA_134t3", 2), new AddEnchantmentTask("CATA_134e", EntityType.MINIONS)),
				Trigger = SplitTrigger()
			});
			cards["CATA_134t"] = new CardDef(new Power { PowerTask = new SummonTask("CATA_134t3", 2), Trigger = MergeTrigger() });
			cards["CATA_134t2"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("CATA_134e", EntityType.MINIONS) });
			cards["CATA_134t3"] = new CardDef();
			cards["CATA_134e"] = new CardDef(new Power { DeathrattleTask = new SummonTask("CATA_134t3") });

			// [CATA_489] Arcane Flow - Shatter. Deal 4 damage. Deal 2 damage to all enemies.
			cards["CATA_489"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(4, EntityType.TARGET, true), new DamageTask(2, EntityType.ENEMIES, true)),
				Trigger = SplitTrigger()
			});
			cards["CATA_489t"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new DamageTask(4, EntityType.TARGET, true),
				Trigger = MergeTrigger()
			});
			cards["CATA_489t2"] = new CardDef(new Power { PowerTask = new DamageTask(2, EntityType.ENEMIES, true) });

			// [CATA_202] Stolen Power - Get a random Shatter card from another class. (It's already combined.)
			cards["CATA_202"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card pick = MinionPlayFixture.RandomCard(g, p => p[GameTag.SHATTER] == 1 && p.Class != c.HeroClass &&
						p.Class != CardClass.NEUTRAL && p.Class != CardClass.INVALID);
					if (pick != null && !c.HandZone.IsFull)
						AddToHand(c, pick, s, -1, new EntityData { { GameTag.SHATTER, 0 } });
				})
			});
		}
	}
}
