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

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// costs that follow the game state (prior card sets / DiscardFixture AdaptiveCostEffect pattern) and
	/// "your next X costs less" discounts (TSC_936e pattern: a hand aura on a controller enchantment).
	/// </summary>
	internal static class FanottemLordOfTheOperaCostsCardsGen
	{
		/// <summary>Controller enchantment: the next card matching <paramref name="condition"/> costs <paramref name="n"/> less.</summary>
		private static CardDef NextCardDiscount(int n, SelfCondition condition, TriggerType played) => new CardDef(new Power
		{
			Aura = new Aura(AuraType.HAND, Effects.ReduceCost(n))
			{
				Condition = condition,
				RemoveTrigger = (played, condition)
			}
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [JAM_030] Fanottem, Lord of the Opera - Taunt, Lifesteal. This card's Cost is equal to the amount of cards in your deck.
			cards["JAM_030"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.DeckZone.Count, EffectOperator.SET)
			});

			// [TID_077] Lightray - Taunt. Costs (1) less for each Paladin card you've played this game.
			cards["TID_077"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.PlayHistory.Count(e => e.SourceCard.Class == CardClass.PALADIN))
			});

			// [JAM_028] Blood Treant - Costs Health instead of Mana. 251952 has no CARD_COSTS_HEALTH tag on the card;
			// HandZone activates a health-cost AdaptiveEffect in hand (DeathKnightAdvanced pattern).
			cards["JAM_028"] = new CardDef(new Power
			{
				Aura = new AdaptiveEffect(new SelfCondition(_ => true), GameTag.CARD_COSTS_HEALTH)
			});

			// [TOY_519] Everything Must Go! - Summon two random 4-Cost minions. Costs (1) less for each card you've drawn this turn.
			cards["TOY_519"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					ComplexTask.SummonRandomMinion(GameTag.COST, 4),
					ComplexTask.SummonRandomMinion(GameTag.COST, 4)),
				Aura = new AdaptiveCostEffect(p => p.Controller.NumCardsDrawnThisTurn)
			});

			// [YOD_032] Frenzied Felwing - Costs (1) less for each damage dealt to your opponent this turn.
			cards["YOD_032"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.Opponent.Hero.DamageTakenThisTurn)
			});

			// [GDB_320] Eredar Brute - Taunt, Lifesteal. Costs (1) less for each enemy minion.
			cards["GDB_320"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.Opponent.BoardZone.Count(m => !(m is Location)))
			});

			// [TOY_907] Safety Goggles - Gain 6 Armor. Costs (0) if you don't have any Armor.
			cards["TOY_907"] = new CardDef(new Power
			{
				PowerTask = new ArmorTask(6),
				Aura = new AdaptiveCostEffect(p => 0, EffectOperator.SET,
					new SelfCondition(me => me.Controller.Hero.Armor == 0))
			});

			// [GDB_333] Space Pirate - Deathrattle: Your next weapon costs (1) less.
			cards["GDB_333"] = new CardDef(new Power
			{
				DeathrattleTask = new AddEnchantmentTask("GDB_333e", EntityType.CONTROLLER)
			});
			cards["GDB_333e"] = NextCardDiscount(1, SelfCondition.IsWeapon, TriggerType.PLAY_CARD);

			// [REV_374] Shadowborn - Deathrattle: Reduce the Cost of the highest Cost Shadow spell in your hand by (3).
			cards["REV_374"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable spell = c.HandZone
						.Where(p => p is Spell && p.Card[GameTag.SPELL_SCHOOL] == TheUnseenAtlasDrawCardsGen.ShadowSpellSchool)
						.OrderByDescending(p => p.Cost).FirstOrDefault();
					if (spell != null)
						Generic.AddEnchantmentBlock(g, Cards.FromId("REV_374e"), (IPlayable)s, spell);
				})
			});
			cards["REV_374e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(3)) });

			// [REV_939] Serrated Bone Spike - Deal $3 damage to a minion. If it dies, your next card this turn costs (2) less.
			cards["REV_939"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.TARGET, true),
					new ConditionTask(EntityType.TARGET, new SelfCondition(me => me is Minion m && m.ToBeDestroyed)),
					new FlagTask(true, new AddEnchantmentTask("REV_939e2", EntityType.CONTROLLER)))
			});
			cards["REV_939e2"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) { RemoveTrigger = (TriggerType.PLAY_CARD, null) },
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
			});

			// [ETC_106] Frequency Oscillator - Battlecry: The next Mech you play costs (1) less.
			cards["ETC_106"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("ETC_106e", EntityType.CONTROLLER)
			});
			cards["ETC_106e"] = NextCardDiscount(1, SelfCondition.IsRace(Race.MECHANICAL), TriggerType.PLAY_MINION);

			// [BAR_074] Far Watch Post - Can't attack. After your opponent draws a card, it costs (1) more (up to 10).
			cards["BAR_074"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is IPlayable drawn && drawn.Zone == drawn.Controller.HandZone && drawn.Cost < 10)
							Generic.AddEnchantmentBlock(g, Cards.FromId("BAR_074e"), (IPlayable)s, drawn);
					})
				}
			});
			cards["BAR_074e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AddCost(1)) });
		}
	}
}
