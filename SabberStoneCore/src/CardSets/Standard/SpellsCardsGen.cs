// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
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
	/// Spells (Raise Dead, Broxigar's Last Stand, Shimmer Shot, Ricochet Shot,
	/// Chaotic Consumption, Unleash the Crocolisks, Dark Alley Pact, Bat Mask, Ominous Nightmares, Invigorate,
	/// Cursed Chains, Crescendo, Healthstone).
	/// </summary>
	internal static class SpellsCardsGen
	{
		private static void SetStats(Minion minion, int attack, int health)
		{
			ATK.Effect(EffectOperator.SET, attack).ApplyTo(minion);
			Health.Effect(EffectOperator.SET, health).ApplyTo(minion);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [SCH_514] Raise Dead - Deal $3 damage to your hero. Return two friendly minions that died this game to your hand.
			cards["SCH_514"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.HERO, true),
					new IncludeTask(EntityType.GRAVEYARD),
					new FilterStackTask(SelfCondition.IsDead),
					new RandomTask(2, EntityType.STACK),
					new CopyTask(EntityType.STACK, Zone.HAND))
			});

			// [CATA_526] Broxigar's Last Stand - Deal $1 damage to all minions. Draw a card for each that died.
			cards["CATA_526"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(1, EntityType.ALLMINIONS, true),
					new CustomTask((g, c, s, t, st) =>
					{
						int died = g.Player1.BoardZone.Count(m => m.ToBeDestroyed) +
						           g.Player2.BoardZone.Count(m => m.ToBeDestroyed);
						for (int i = 0; i < died; i++)
							Generic.Draw(c);
					}))
			});

			// [DEEP_003] Shimmer Shot - Deal $1 damage. Summon a random minion of that Cost.
			// Replays: the summoned cost equals the damage (2 and 3 with Spell Damage).
			cards["DEEP_003"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(1, EntityType.TARGET, true),
					new FuncNumberTask(p => 1 + p.Controller.CurrentSpellPower),
					ComplexTask.SummonRandomMinionNumberTag(GameTag.COST))
			});

			// [RLK_818] Ricochet Shot - Deal $1 damage to three random enemies.
			cards["RLK_818"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new IncludeTask(EntityType.ENEMIES),
					new FilterStackTask(SelfCondition.IsNotDead),
					new RandomTask(3, EntityType.STACK),
					new DamageTask(1, EntityType.STACK, true))
			});

			// [TTN_932] Chaotic Consumption - Destroy a friendly minion to destroy an enemy minion.
			// Replays: the cast targets the friendly minion; the enemy minion is not chosen.
			cards["TTN_932"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_FRIENDLY_TARGET, 0 },
				{ PlayReq.REQ_MINIMUM_ENEMY_MINIONS, 1 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new DestroyTask(EntityType.TARGET),
					ComplexTask.DestroyRandomTargets(1, EntityType.OP_MINIONS))
			});

			// [TIME_873] Unleash the Crocolisks - Gain 10 Armor. Summon two 2/3 Beasts for your opponent.
			cards["TIME_873"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new ArmorTask(10), new SummonOpTask("TIME_873t", 2))
			});

			// [SW_085] Dark Alley Pact - Summon a Fiend with Taunt and stats equal to your hand size.
			cards["SW_085"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull) return;
					int size = c.HandZone.Count;
					var fiend = (Minion)Entity.FromCard(c, Cards.FromId("SW_085t"));
					Generic.SummonBlock.Invoke(g, fiend, -1, s);
					SetStats(fiend, size, size);
				})
			});

			// [DINO_402] Bat Mask - Set a friendly minion's stats to 1/1. Fill your board with copies of it.
			cards["DINO_402"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_FRIENDLY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target)) return;
					SetStats(target, 1, 1);
					while (!c.BoardZone.IsFull)
					{
						var copy = (Minion)Entity.FromCard(c, target.Card, new EntityData { { GameTag.DISPLAYED_CREATOR, s.Id } });
						Generic.SummonBlock.Invoke(g, copy, -1, s);
						SetStats(copy, 1, 1);
					}
				})
			});

			// [EDR_570] Ominous Nightmares - Choose One - Deal $1 damage to all minions; or Give a damaged minion +2/+2.
			cards["EDR_570"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_DAMAGED_TARGET, 0 }
			}, new Power());
			cards["EDR_570A"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(1, EntityType.ALLMINIONS, true)
			});
			cards["EDR_570B"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_DAMAGED_TARGET, 0 }
			}, new Power
			{
				PowerTask = new AddEnchantmentTask("EDR_570e", EntityType.TARGET)
			});
			cards["EDR_570e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2)) });

			// [WON_014] Invigorate - Choose One - Gain an empty Mana Crystal; or Draw a card.
			cards["WON_014"] = new CardDef(new Power());
			cards["WON_014s"] = new CardDef(new Power { PowerTask = new ManaCrystalEmptyTask(1) });
			cards["WON_014s2"] = new CardDef(new Power { PowerTask = new DrawTask(1) });

			// [CATA_496] Cursed Chains - Take control of an enemy minion until the end of their turn. It can't attack this turn.
			// Reading: the minion fights for you through the opponent's next turn and goes back when that turn ends.
			cards["CATA_496"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_ENEMY_TARGET, 0 },
				{ PlayReq.REQ_NUM_MINION_SLOTS, 1 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new ControlTask(EntityType.TARGET),
					new SetGameTagTask(GameTag.EXHAUSTED, 1, EntityType.TARGET),
					new AddEnchantmentTask("CATA_496e", EntityType.TARGET))
			});
			cards["CATA_496e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					Condition = SelfCondition.IsOpTurn,
					SingleTask = ComplexTask.Create(
						new ControlTask(EntityType.TARGET, true),
						RemoveEnchantmentTask.Task)
				}
			});

			// [ETC_069] Crescendo - Take Fatigue damage. Deal that much damage to all enemies.
			cards["ETC_069"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new FuncNumberTask(p => p.Controller.Hero.Fatigue == 0 ? 1 : p.Controller.Hero.Fatigue + 1),
					new CustomTask((g, c, s, t, st) => Generic.DamageCharFunc(c.Hero, c.Hero, st.Number, false)),
					new DamageNumberTask(EntityType.ENEMIES))
			});

			// [GDB_125] Healthstone - Tradeable. Restore all damage your hero has taken this turn.
			cards["GDB_125"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new FuncNumberTask(p => p.Controller.Hero.DamageTakenThisTurn),
					new HealNumberTask(EntityType.HERO))
			});
		}
	}
}
