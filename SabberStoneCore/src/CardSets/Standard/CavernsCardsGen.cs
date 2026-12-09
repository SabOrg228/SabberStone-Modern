// SPDX-License-Identifier: AGPL-3.0-or-later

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
using BoardEffects = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class CavernsCardsGen
	{
		private const int PerpetualFlameCastLimit = 50;

		private static readonly string[] Adventurers =
		{
			"WC_034t", "WC_034t2", "WC_034t3", "WC_034t4",
			"WC_034t5", "WC_034t6", "WC_034t7", "WC_034t8"
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["WC_003"] = Sigil("WC_003t");
			cards["WC_003t"] = new CardDef();
			cards["VAC_925"] = Sigil("VAC_926t");

			cards["WC_013"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable spell = BoardEffects.DrawWhere(g, c, p => p is Spell);
					if (spell?.Zone == c.HandZone && spell.Card[GameTag.SPELL_SCHOOL] == 5)
						BoardEffects.Enchant(g, s, spell, "WC_013e");
				})
			});
			cards["WC_013e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) });
			cards["WC_014"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in BoardEffects.Row(c).Concat(BoardEffects.Row(c.Opponent)))
						if (minion.AttackDamage % 2 != 0 && !minion.Untouchable)
							minion.ToBeDestroyed = true;
				})
			});
			cards["WC_020"] = new CardDef(new Power { PowerTask = new CustomTask(PerpetualFlame) });
			cards["WC_024"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero.Weapon != null)
						BoardEffects.Enchant(g, s, s, "WC_024e");
				})
			});
			cards["WC_024e"] = Buff(1);
			cards["WC_029"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => ServiceAceCardsGen.EquipRandomWeapon(g, c, s))
			});
			cards["WC_034"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 5 && !c.BoardZone.IsFull; i++)
					{
						g.OnRandomHappened(true);
						new SummonTask(Adventurers[g.Random.Next(Adventurers.Length)]).Process(g, c, s, null, st);
					}
				})
			});
			cards["WC_036"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.SPELL_CAST_RESOLVED)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new Conditions.SelfCondition(p => p.Card[GameTag.SPELL_SCHOOL] == 4),
					SingleTask = new SummonTask("WC_036t1")
				}
			});
			cards["WC_036t1"] = new CardDef();

			cards["VAC_327"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("VAC_327e", EntityType.TARGET),
					ComplexTask.Freeze(EntityType.TARGET))
			});
			cards["VAC_327e"] = Buff(3);
			cards["VAC_934"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(10, EntityType.SOURCE)
			});
			cards["VAC_915"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } },
				new Power
				{
					PowerTask = ComplexTask.Create(
						new DamageTask(4, EntityType.TARGET, true),
						new CustomTask((g, c, s, t, st) =>
							BoardEffects.Enchant(g, s, BoardEffects.RandomOf(g, BoardEffects.Row(c)
								.Where(m => !m.ToBeDestroyed && !m.Untouchable).ToArray()), "VAC_915e")))
				});
			cards["VAC_915e"] = Buff(4);
		}

		private static CardDef Buff(int amount) =>
			new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(amount)) });

		private static CardDef Sigil(string tokenId) => new CardDef(new Power
		{
			Trigger = new Trigger(TriggerType.TURN_START)
			{
				SingleTask = new SummonTask(tokenId, 2),
				RemoveAfterTriggered = true
			}
		});

		internal static bool IsPerpetualFlameRecast(Spell spell) =>
			spell.Card.Id == "WC_020" && spell[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0;

		private static void PerpetualFlame(Game game, Controller controller, IEntity source,
			IPlayable ignored, TaskStack stack)
		{
			Minion target = BoardEffects.RandomOf(game, BoardEffects.Row(controller.Opponent)
				.Where(m => !m.ToBeDestroyed && !m.Untouchable).ToArray());
			if (target == null)
				return;

			Generic.DamageCharFunc.Invoke((IPlayable)source, target, 3, true);
			if (!target.ToBeDestroyed)
				return;

			game.DeathProcessingAndAuraUpdate();
			int casts = source[GameTag.TAG_SCRIPT_DATA_NUM_1] + 1;
			if (casts >= PerpetualFlameCastLimit || controller.Hero.IsDead || controller.Opponent.Hero.IsDead)
				return;

			var next = (Spell)Entity.FromCard(controller, source.Card);
			next[GameTag.TAG_SCRIPT_DATA_NUM_1] = casts;
			next[GameTag.LIFESTEAL] = source[GameTag.LIFESTEAL];
			next[EmeraldDreamMechanics.OwnSpellDamage] = source[EmeraldDreamMechanics.OwnSpellDamage];
			Generic.CastSpell(controller, game, next, null, 0);
		}
	}
}
