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
using CardEffects = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class LateCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["LEG_RLK_753"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.TrySpendCorpses(1))
						CardEffects.Enchant(g, s, s, "RLK_753e");
				})
			});
			cards["RLK_753e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2))
			});

			cards["MAW_008"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Controller player in new[] { c, c.Opponent })
					{
						while (player.HandZone.Count < 5)
							if (Generic.Draw(player) == null)
								break;
					}
				})
			});

			cards["MAW_015"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
						GoldwingMinionsCardsGen.Summon(g, c, s, Cards.FromId("CS2_101t"));
					foreach (Minion recruit in c.BoardZone.Where(minion => minion.Card.Name == "Silver Hand Recruit").ToArray())
						CardEffects.Enchant(g, s, recruit, "MAW_015e");
				})
			});
			cards["MAW_015e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1))
			});

			cards["MAW_019"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion accused)
						CardEffects.Enchant(g, s, accused, "MAW_019e");
				})
			});
			cards["MAW_019e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.OP_MINIONS,
					OwnerCondition = (owner, sender) => owner is Enchantment accusation &&
						sender.Id != accusation.Target.Id,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Enchantment accusation && accusation.Target is Minion accused &&
							accused.Zone == accused.Controller.BoardZone && !accused.ToBeDestroyed)
							accused.Destroy();
					})
				}
			});

			cards["MAW_030"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int enemies = c.Opponent.BoardZone.Count(minion => !minion.Untouchable && !minion.IsDead);
					for (int i = 0; i < enemies; i++)
					{
						g.OnRandomHappened(true);
						string enchantment = g.Random.Next(3) switch
						{
							0 => "MAW_030e2",
							1 => "MAW_030e3",
							_ => "MAW_030e4"
						};
						CardEffects.Enchant(g, s, s, enchantment);
					}
				})
			});

			cards["MEND_041"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.NumMinionsPlayedPreviousOwnTurn == 0)
						c.UsedMana = Math.Max(0, c.UsedMana - 3);
				})
			});
			cards["MAW_030e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Rush)
			});
			cards["MAW_030e3"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1))
			});
			cards["MAW_030e4"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Windfury)
			});

			cards["MEND_302"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion[] enemies = c.Opponent.BoardZone
						.Where(minion => !minion.Untouchable && !minion.IsDead).ToArray();
					ISimpleTask damageWave = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1);
					var waveStack = new TaskStack();
					for (int i = 0; i < 3; i++)
						damageWave.Process(g, c, s, t, waveStack);
					if (enemies.Any(minion => minion.IsDead))
						for (int i = 0; i < 3; i++)
							damageWave.Process(g, c, s, t, waveStack);
				})
			});
		}
	}
}
