// SPDX-License-Identifier: AGPL-3.0-or-later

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
using L = SabberStoneCore.CardSets.Standard.LocationMechanics;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Damage / destroy / armor / discard and cost / aura cards.
	/// </summary>
	internal static class MiscCardsGen
	{
		private static int Hit(IEntity source, ICharacter target, int amount, bool spellDamage) =>
			Generic.DamageCharFunc.Invoke((IPlayable)source, target, amount, spellDamage);

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [CS3_022] Fogsail Freebooter - Battlecry: If you have a weapon equipped, deal 2 damage.
			// The target is offered only with a weapon equipped.
			cards["CS3_022"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } }, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is ICharacter target && c.Hero.Weapon != null)
						Hit(s, target, 2, false);
				})
			})
			{
				TargetingAvailability = (c, card) => c.Hero.Weapon != null
			};

			// [ETC_356] Altered Chord - Lifesteal. Deal $6 damage to a minion. Costs (3) less if you're Overloaded.
			cards["ETC_356"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new DamageTask(6, EntityType.TARGET, true),
				Aura = new AdaptiveCostEffect(p => p.Controller.OverloadLocked > 0 ? 3 : 0)
			});

			// [MAW_027] Call to the Stand - Your opponent summons a random minion from their hand.
			cards["MAW_027"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Controller op = c.Opponent;
					if (op.BoardZone.IsFull)
						return;
					IPlayable pick = M74.RandomOf(g, op.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList());
					if (pick == null)
						return;
					op.HandZone.Remove(pick);
					Generic.SummonBlock.Invoke(g, (Minion)pick, -1, s);
				})
			});

			// [ONY_035] Spawn of Deathwing - Battlecry: Destroy a random enemy minion. Discard a random card.
			cards["ONY_035"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M74.RandomOf(g, M74.Row(c.Opponent).Where(m => !m.ToBeDestroyed).ToList())?.Destroy();
					IPlayable card = M74.RandomOf(g, c.HandZone.ToList());
					if (card != null)
						Generic.DiscardBlock.Invoke(c, card);
				})
			});

			// [RLK_208] Fel'dorei Warband - Deal $4 damage. If your deck has no minions, summon four 1/1 Illidari with Rush.
			cards["RLK_208"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(4, EntityType.TARGET, true),
					new CustomTask((g, c, s, t, st) =>
					{
						if (c.DeckZone.All(p => p.Card.Type != CardType.MINION))
							new SummonTask("BT_036t", 4).Process(g, c, s, t, st);
					}))
			});

			// [RLK_656] Chitinous Plating - Gain 4 Armor. At the start of your next turn, gain 4 more.
			// Same shape as AV_109: the enchantment sits on the player, fires once and goes away.
			cards["RLK_656"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ArmorTask(4),
					new AddEnchantmentTask("RLK_656e", EntityType.CONTROLLER))
			});
			cards["RLK_656e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = ComplexTask.Create(
						new ArmorTask(4),
						RemoveEnchantmentTask.Task)
				}
			});

			// [RLK_921] Sanguine Soldier - Divine Shield. Battlecry: Deal 2 damage to your hero.
			cards["RLK_921"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(2, EntityType.HERO)
			});

			// [TLC_620] Fortify - Gain 3 Armor. Deal damage equal to your Armor to an enemy minion.
			cards["TLC_620"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					c.Hero.GainArmor((IPlayable)s, 3);
					if (t is ICharacter target)
						Hit(s, target, c.Hero.Armor, true);
				})
			});

			// [AV_116] Arcane Brilliance - Add a copy of a 7, 8, 9, and 10-Cost spell in your deck to your hand.
			cards["AV_116"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (int cost in new[] { 7, 8, 9, 10 })
					{
						IPlayable pick = M74.RandomOf(g, c.DeckZone.Where(p => p.Card.Type == CardType.SPELL && p.Cost == cost).ToList());
						if (pick != null)
							M63.AddToHand(c, s, pick.Card);
					}
				})
			});

			// [BE_251] Cosmic Springs - (Location) Draw a card. If it's not a minion, refresh two Mana Crystals.
			L.Untargeted("BE_251");
			cards["BE_251"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = Generic.Draw(c);
					if (drawn != null && drawn.Card.Type != CardType.MINION)
						c.UsedMana = System.Math.Max(0, c.UsedMana - 2);
				})
			});

			// [AV_141t] Lokholar the Ice Lord - Rush, Windfury. Costs (5) less if you have 15 Health or less.
			cards["AV_141t"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.Hero.Health <= 15 ? 5 : 0)
			});

			// [TID_080] Inkveil Ambusher - Stealth. Has +3 Attack and Immune while attacking.
			// Immune comes from the card's IMMUNE_WHILE_ATTACKING tag; the Attack is an enchantment applied when the
			// attack starts and removed after it (Gladiator's Longbow pattern), so it is there when damage is dealt.
			cards["TID_080"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new AddEnchantmentTask("TID_080e2", EntityType.SOURCE)
				}
			});
			cards["TID_080e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3)),
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.ENCHANTMENT_TARGET,
					SingleTask = RemoveEnchantmentTask.Task
				}
			});

			// [TLC_605] Tar Tyrant - Taunt, Lifesteal. Has +6 Attack during your opponent's turn.
			cards["TLC_605"] = new CardDef(new Power
			{
				Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => p.Controller == p.Game.CurrentOpponent ? 6 : 0)
			});

			// [TOY_000] Tar Slime - Taunt. Has +2 Attack during your opponent's turn.
			cards["TOY_000"] = new CardDef(new Power
			{
				Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => p.Controller == p.Game.CurrentOpponent ? 2 : 0)
			});
		}
	}
}
