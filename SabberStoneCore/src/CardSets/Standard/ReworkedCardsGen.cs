// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Group D reworked effects & REWORKED aligned to snapshot 251952.
	/// </summary>
	internal static class ReworkedCardsGen
	{
		internal static void AddAll(Dictionary<string, CardDef> cards)
		{
			// [CS1_130] Holy Smite - Deal $3 damage to a minion.
			cards["CS1_130"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new DamageTask(3, EntityType.TARGET, true)
			});


			// [CS1_112] Holy Nova - Deal $2 damage to all enemy minions. Restore #2 Health to all friendly characters.
			cards["CS1_112"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.OP_MINIONS, true),
					new HealTask(2, EntityType.FRIENDS))
			});

			// [EX1_365] Holy Wrath - Draw a card and deal damage equal to its Cost to a minion.
			cards["EX1_365"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new DrawTask(true),
					new GetGameTagTask(GameTag.COST, EntityType.STACK),
					new DamageNumberTask(EntityType.TARGET, true))
			});

			// [UNG_004] Dinosize - Set a minion's stats to 7/14.
			cards["UNG_004"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new AddEnchantmentTask("UNG_004e", EntityType.TARGET)
			});
			cards["UNG_004e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetAttack(7), Effects.SetMaxHealth(14))
			});

			// [AT_033] Burgle - Get 3 random cards (from your opponent's class).
			cards["AT_033"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Repeat(ComplexTask.AddRandomOpClassCardToHand, 3)
			});

			// [AT_024] Demonfuse - Give a Demon +3/+3.
			cards["AT_024"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_TARGET_WITH_RACE, (int)Race.DEMON }
			}, new Power
			{
				PowerTask = new AddEnchantmentTask("AT_024e", EntityType.TARGET)
			});

			// [AT_041] Knight of the Wild - Costs (1) less for each Beast you've summoned this game.
			cards["AT_041"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.NumBeastSummonedThisGame)
			});

			// [AT_063] Acidmaw - Whenever an enemy minion takes damage, destroy it.
			cards["AT_063"] = new CardDef(new Power
			{
				Trigger = TriggerBuilder
					.Type(TriggerType.TAKE_DAMAGE)
					.SetTask(new DestroyTask(EntityType.TARGET))
					.SetSource(TriggerSource.OP_MINIONS)
					.GetTrigger()
			});

			// [AT_075] Warhorse Trainer - Your Silver Hand Recruits have +2 Attack and Taunt.
			cards["AT_075"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, "AT_075e")
				{
					Condition = SelfCondition.IsSilverHandRecruit
				}
			});
			cards["AT_075e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.TauntEff)
			});

			// [EX1_572] Ysera - At the end of your turn, get two random Dream cards.
			cards["EX1_572"] = new CardDef(new[] { "DREAM_01", "DREAM_02", "DREAM_03", "DREAM_04", "DREAM_05" }, new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = ComplexTask.Create(
						new RandomEntourageTask(),
						new AddStackTo(EntityType.HAND),
						new RandomEntourageTask(),
						new AddStackTo(EntityType.HAND))
				}
			});

			// [EX1_614] Xavius - After you play a card, summon a 2/1 Satyr.
			cards["EX1_614"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new SummonTask("EX1_614t", SummonSide.RIGHT)
				}
			});

			// [OG_302] Usher of Souls - Whenever a minion dies, give your C'Thun +1/+1 (wherever it is).
			cards["OG_302"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.ALL_MINIONS,
					SingleTask = new RitualTask(1)
				}
			});

			// [OG_313] Addled Grizzly - After you summon a Beast, give it +1/+1.
			cards["OG_313"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
					Condition = SelfCondition.IsRace(Race.BEAST),
					SingleTask = new AddEnchantmentTask("OG_313e", EntityType.TARGET)
				}
			});

			// [CS2_103] Charge - Give a friendly minion +2 Attack and Charge.
			cards["CS2_103"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_FRIENDLY_TARGET, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new AddEnchantmentTask("CS2_103e2", EntityType.TARGET)
			});
			cards["CS2_103e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Charge)
			});

			// [EX1_084] Warsong Commander - Whenever you summon a minion with 3 or less Attack, give it Charge.
			cards["EX1_084"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.SUMMON)
				{
					TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
					Condition = new SelfCondition(p => p is Character ch && ch.AttackDamage <= 3),
					SingleTask = new AddEnchantmentTask("EX1_084e", EntityType.TARGET)
				}
			});
			cards["EX1_084e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Charge)
			});

			// [EX1_258] Unbound Elemental - After you play a card with Overload, gain +1/+1.
			cards["EX1_258"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsOverloadCard,
					SingleTask = new AddEnchantmentTask("EX1_258e", EntityType.SOURCE)
				}
			});

			// [EX1_625] Shadowform - Your Hero Power becomes 'Deal 2 damage.'
			cards["EX1_625"] = new CardDef(new Power
			{
				PowerTask = new ReplaceHeroPower(Cards.FromId("EX1_625t"))
			});

			// Re-sync aliases registered earlier by UnregisteredCardsGen to point to updated definitions
			(string alias, string src)[] aliases = new[]
			{
				("CORE_CS1_112", "CS1_112"),
				("CORE_CS1_130", "CS1_130"),
				("VAN_CS2_103", "CS2_103"),
				("VAN_EX1_084", "EX1_084"),
				("WON_003", "AT_041"),
				("WON_009", "OG_313"),
				("WON_024", "AT_063"),
				("WON_071", "AT_033"),
				("WON_093", "AT_024"),
				("WON_322", "OG_302")
			};
			foreach (var (alias, src) in aliases)
			{
				CardDef p = cards[src];
				cards[alias] = new CardDef(p.Entourage, p.PlayReqs, p.Power);
			}
		}
	}
}
