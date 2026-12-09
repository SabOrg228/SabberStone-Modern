// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// cheap minions, a weapon and a spell with triggers or one-turn effects
	/// (Broomstick, Trogg, Skipper, Distributor, Panner, Quick Pick, Liadrin, Starfish, Tour Guide, Trickster, Mistake, Showdown!).
	/// </summary>
	internal static class MinionsCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [SCH_311] Animated Broomstick - Rush. Battlecry: Give your other minions Rush.
			cards["SCH_311"] = new CardDef(new Power
			{
				PowerTask = new SetGameTagTask(GameTag.RUSH, 1, EntityType.MINIONS_NOSOURCE)
			});

			// [AV_137] Irondeep Trogg - After your opponent casts a spell, summon another Irondeep Trogg.
			cards["AV_137"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = new SummonTask("AV_137", SummonSide.RIGHT)
				}
			});

			// [YOD_022] Risky Skipper - After you play a minion, deal 1 damage to all minions.
			// replay turn 5: the Skipper damages itself on its own play. The engine validates
			// AFTER_PLAY_MINION triggers before the played minion's own trigger exists, so the self case
			// is the PowerTask (same net effect: it resolves before the after-play phase).
			cards["YOD_022"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(1, EntityType.ALLMINIONS),
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new DamageTask(1, EntityType.ALLMINIONS)
				}
			});

			// [TOY_518] Treasure Distributor - After you summon a Pirate, give it +1 Attack.
			cards["TOY_518"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsRace(Race.PIRATE),
					SingleTask = new AddEnchantmentTask("TOY_518e", EntityType.TARGET)
				}
			});
			cards["TOY_518e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [WW_391] Gold Panner - At the end of your turn, draw a card.
			cards["WW_391"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new DrawTask(1) }
			});

			// [DEEP_014] Quick Pick - After your hero attacks, draw a card.
			cards["DEEP_014"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new DrawTask(1)
				}
			});

			// [RLK_924] Blood Matriarch Liadrin - After you summon a minion with less Attack than this, give it Divine Shield and Rush.
			cards["RLK_924"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Minion liadrin && t is Minion summoned && summoned != liadrin && !summoned.ToBeDestroyed
							&& summoned.AttackDamage < liadrin.AttackDamage)
						{
							summoned.HasDivineShield = true;
							summoned[GameTag.RUSH] = 1;
						}
					})
				}
			});

			// [TSC_926] Smothering Starfish - Battlecry: Silence ALL other minions.
			cards["TSC_926"] = new CardDef(new Power
			{
				PowerTask = new SilenceTask(EntityType.ALLMINIONS_NOSOURCE)
			});

			// [SCH_312] Tour Guide - Battlecry: Your next Hero Power costs (0).
			cards["SCH_312"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("SCH_312e", EntityType.CONTROLLER)
			});
			cards["SCH_312e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0)),
				Trigger = new Trigger(TriggerType.INSPIRE)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = RemoveEnchantmentTask.Task
				}
			});

			// [TSC_936] Swiftscale Trickster - Battlecry: Your next spell this turn costs (0).
			cards["TSC_936"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("TSC_936e", EntityType.CONTROLLER)
			});
			cards["TSC_936e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.SetCost(0))
				{
					Condition = SelfCondition.IsSpell,
					RemoveTrigger = (TriggerType.CAST_SPELL, null)
				},
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
			});

			// [NX2_050] Mistake - This has all minion types (Race.ALL in the metadata; no Power, so Implemented stays true).
			cards["NX2_050"] = new CardDef();

			// [WW_051] Showdown! - Both players summon three 3/3 Outlaws. Give yours Rush.
			cards["WW_051"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Controller owner in new[] { c, c.Opponent })
						for (int i = 0; i < 3 && !owner.BoardZone.IsFull; i++)
						{
							var outlaw = (Minion)Entity.FromCard(owner, Cards.FromId("WW_051t"));
							Generic.SummonBlock.Invoke(g, outlaw, -1, s);
							if (owner == c)
								outlaw[GameTag.RUSH] = 1;
						}
				})
			});
		}
	}
}
