// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
	/// Behaviour definitions for the keyword continuation cohort.
	/// The snapshot metadata is deliberately kept separate from these definitions;
	/// this class supplies the public game effects which the metadata cannot express.
	/// </summary>
	public static class CombatKeywordContinuationCardsGen
	{
		public static void AddAll(IDictionary<string, CardDef> cards)
		{
			AddOverload(cards);
			AddTradeable(cards);
			AddNative(cards);
			AddLegacyCorrections(cards);
		}

		private static void AddOverload(IDictionary<string, CardDef> cards)
		{
			// Keyword-only minions, weapons and spells retain the native metadata behaviour.
			foreach (string id in new[]
			{
				"CORE_AT_052", "CORE_EX1_250", "CS3_007", "MIS_306",
				"VAN_EX1_243", "VAN_EX1_247", "VAN_EX1_250", "VAN_EX1_567",
				"SW_033", "WW_382"
			})
				cards[id] = new CardDef();

			cards["JAM_013"] = Targeted(new Power
			{
				PowerTask = ComplexTask.Create(
					new ApplyEffectTask(EntityType.TARGET, Effects.Attack_N(3), Effects.Health_N(3)),
					new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion m in c.BoardZone.Concat(c.Opponent.BoardZone).Where(m => !m.Untouchable && !ReferenceEquals(m, t)))
							Generic.DamageCharFunc.Invoke((IPlayable)s, m, 1, true);
					})
				)
			}, friendly: true, targetToPlay: true);

			cards["END_028"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in c.BoardZone.Concat(c.Opponent.BoardZone).ToArray())
						if (m.AttackDamage <= 4 && !m.IsDead && !m.Untouchable)
							m.Destroy();
				})
			});

			cards["ETC_362"] = Targeted(new Power
			{
				PowerTask = new TransformTask("EX1_298", EntityType.TARGET)
			}, targetToPlay: true);

			cards["RLK_909"] = Targeted(new Power
			{
				PowerTask = new AddEnchantmentTask("RLK_909e", EntityType.TARGET)
			}, targetToPlay: true);
			cards["RLK_909e"] = new CardDef(new Power
			{
				DeathrattleTask = new SummonTask("RLK_909t", 2)
			});
			cards["RLK_909t"] = new CardDef();

			cards["SCH_615"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new SummonTask("CS2_050"),
					new SummonTask("CS2_051"),
					new SummonTask("CS2_052"),
					new SummonTask("NEW1_009"))
			});

			cards["SCH_427"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c.UsedMana = Math.Max(0, c.UsedMana - 2))
			});

			cards["TID_005"] = new CardDef(new Power
			{
				PowerTask = new SummonTask("TID_005t", 2)
			});
			cards["TID_005t"] = new CardDef();

			cards["TLC_227"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3; i++)
					{
						ICharacter[] living = c.Opponent.BoardZone.Cast<ICharacter>()
							.Concat(new[] { c.Opponent.Hero })
							.Where(ch => !ch.IsDead && !(ch is Minion m && m.Untouchable))
							.ToArray();
						if (living.Length == 0) break;
						int lowestHealth = living.Min(ch => ch.Health);
						ICharacter[] ties = living.Where(ch => ch.Health == lowestHealth).ToArray();
						ICharacter target = ties[g.Random.Next(ties.Length)];
						new DamageTask(2, EntityType.STACK, true).Process(g, c, s, t,
							new TaskStack { Playables = new List<IPlayable> { target } });
					}
				})
			});

			cards["TTN_722"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new CustomTask((g, c, s, t, st) => Effects.Attack_N(3).ApplyTo(c.Hero, true)),
					new SummonTask("TTN_833t"))
			});
			cards["TTN_833t"] = new CardDef();

			cards["VAN_EX1_248"] = new CardDef(new Power
			{
				PowerTask = new SummonTask("EX1_tk11", 2)
			});

			cards["VAN_EX1_259"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in c.Opponent.BoardZone.Where(m => !m.IsDead && !m.Untouchable).ToArray())
					{
						int amount = 2 + g.Random.Next(2);
						new DamageTask(amount, EntityType.STACK, true).Process(g, c, s, t,
							new TaskStack { Playables = new List<IPlayable> { m } });
					}
				})
			});

			cards["YOD_041"] = new CardDef(new Power
			{
				PowerTask = new SummonTask("YOD_041t", 3)
			});
			cards["YOD_041t"] = new CardDef();

			cards["YOP_022"] = Targeted(new Power
			{
				PowerTask = new ApplyEffectTask(EntityType.TARGET, Effects.Attack_N(3), Effects.Health_N(3))
			}, friendly: true);

			cards["SW_095"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable[] overload = c.DeckZone.Where(p => p.Card.HasOverload).ToArray();
					if (overload.Length == 0) return;
					Generic.Draw(c, overload[g.Random.Next(overload.Length)]);
				})
			});

			cards["TTN_833"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable[] overload = c.HandZone.Where(p => p.Card.HasOverload).ToArray();
						if (overload.Length > 0)
							Effects.ReduceCost(1).ApplyTo(overload[g.Random.Next(overload.Length)]);
					})
				}
			});

			cards["REV_517"] = Targeted(new Power
			{
				PowerTask = new EnqueueTask(3, new SummonCopyTask(EntityType.TARGET))
			}, friendly: true, targetToPlay: true);

			cards["ONY_011"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 10 + c.CurrentSpellPower; i++)
					{
						ICharacter[] living = c.Opponent.BoardZone.Cast<ICharacter>()
							.Where(ch => !ch.IsDead && !(ch is Minion m && m.Untouchable)).ToArray();
						if (living.Length == 0) break;
						ICharacter target = living[g.Random.Next(living.Length)];
						new DamageTask(1, EntityType.STACK).Process(g, c, s, t,
							new TaskStack { Playables = new List<IPlayable> { target } });
					}
				})
			});

			cards["TOY_500"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 10 + c.CurrentSpellPower; i++)
					{
						ICharacter[] living = c.BoardZone.Cast<ICharacter>()
							.Concat(c.Opponent.BoardZone.Cast<ICharacter>())
							.Where(ch => !ch.IsDead && !(ch is Minion m && m.Untouchable)).ToArray();
						if (living.Length == 0) break;
						ICharacter target = living[g.Random.Next(living.Length)];
						new DamageTask(1, EntityType.STACK).Process(g, c, s, t,
							new TaskStack { Playables = new List<IPlayable> { target } });
					}
				})
			});

			// SW_026 is an aura-like trigger: after a friendly overload card is played,
			// summon one Spirit Wolf, subject to the ordinary board cap.
			cards["SW_026"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Playable played && played.Card.HasOverload)
							new SummonTask("EX1_tk11").Process(g, c, s, t, st);
					})
				}
			});
		}

		private static void AddTradeable(IDictionary<string, CardDef> cards)
		{
			cards["CORE_EX1_002"] = Targeted(new Power
			{
				PowerTask = new DestroyTask(EntityType.TARGET)
			}, enemy: true, taunt: true);
			cards["CORE_EX1_005"] = Targeted(new Power
			{
				PowerTask = new DestroyTask(EntityType.TARGET)
			}, minAttack: 7);
			cards["CORE_SW_066"] = SilenceTarget();
			cards["CORE_SW_072"] = new CardDef(new Power { PowerTask = new DestroyTask(EntityType.OP_WEAPON) });
			cards["CORE_SW_429"] = new CardDef(new Power { PowerTask = new SummonTask("SW_429t", 2) });

			cards["SW_055"] = new CardDef();
			cards["SW_061"] = new CardDef();
			cards["SW_066"] = SilenceTarget();
			cards["SW_072"] = new CardDef(new Power { PowerTask = new DestroyTask(EntityType.OP_WEAPON) });
			cards["SW_086"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in c.BoardZone.Where(m => m.IsRace(Race.DEMON)))
					{
						Effects.Attack_N(2).ApplyTo(m);
						Effects.Health_N(2).ApplyTo(m);
					}
				})
			});
			cards["SW_094"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c.Hero.Armor += 8)
			});
			cards["SW_107"] = new CardDef(new Power { PowerTask = new DamageTask(3, EntityType.ALLMINIONS, true) });
			cards["SW_307"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion source)) return;
					int count = c.BoardZone.Count(m => m != source);
					Effects.Attack_N(count).ApplyTo(source);
					Effects.Health_N(count).ApplyTo(source);
				})
			});
			cards["SW_412"] = Targeted(new Power
			{
				PowerTask = new DamageTask(3, EntityType.TARGET, true)
			}, minion: false, targetToPlay: true, undamaged: true);
			cards["SW_429"] = new CardDef(new Power { PowerTask = new SummonTask("SW_429t", 2) });
			cards["SW_441"] = new CardDef(new Power { PowerTask = new SilenceTask(EntityType.OP_MINIONS) });
			cards["SW_463"] = new CardDef(new Power { DeathrattleTask = new SummonTask("SW_463t", 2) });
			cards["CATA_203"] = Targeted(new Power
			{
				PowerTask = new DestroyTask(EntityType.TARGET)
			}, targetToPlay: true, legendary: true);
			cards["ONY_025"] = Targeted(new Power
			{
				PowerTask = new ApplyEffectTask(EntityType.TARGET,
					Effects.Attack_N(2), Effects.Health_N(1), Effects.Rush)
			}, targetToPlay: true);
			cards["ONY_027"] = Targeted(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t == null) return;
					int count = c.Opponent.BoardZone.Count + 1;
					Effects.Attack_N(count).ApplyTo(t);
					Effects.Health_N(count).ApplyTo(t);
				})
			}, friendly: true, targetToPlay: true);

			cards["SW_429t"] = new CardDef();
			cards["SW_463t"] = new CardDef();
		}

		private static CardDef SilenceTarget()
		{
			return Targeted(new Power { PowerTask = new SilenceTask(EntityType.TARGET) });
		}

		private static void AddNative(IDictionary<string, CardDef> cards)
		{
			foreach (string id in new[]
			{
				"BT_423", "BT_921", "CORE_BT_921", "CORE_DRG_079", "DMF_190",
				"END_031", "ETC_357", "LEG_CS3_037", "VAN_NEW1_010"
			})
				cards[id] = new CardDef();
		}

		private static void AddLegacyCorrections(IDictionary<string, CardDef> cards)
		{
			// The stock UNG_834 definition stops after the damage and token summon.
			// Feeding Time also adapts every summoned token.  Keep the three token
			// entities on the task stack so one public Adapt choice applies to all of
			// them, matching the card text and preserving the existing token CardDef.
			cards["UNG_834"] = Targeted(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.TARGET, true),
					// Reaching the board limit ends only the summons. Adapt any tokens already summoned.
					ComplexTask.Create(new SummonTask(SummonSide.DEFAULT, Cards.FromId("UNG_834t1"), addToStack: true, amount: 3)),
					new AdaptTask(EntityType.STACK))
			}, targetToPlay: true);
		}

		private static CardDef Targeted(Power power, bool minion = true, bool enemy = false,
			bool friendly = false, bool targetToPlay = false, int? minAttack = null,
			int? maxAttack = null, bool taunt = false, bool undamaged = false, bool legendary = false)
		{
			var req = new Dictionary<PlayReq, int>();
			req[targetToPlay ? PlayReq.REQ_TARGET_TO_PLAY : PlayReq.REQ_TARGET_IF_AVAILABLE] = 0;
			if (minion) req[PlayReq.REQ_MINION_TARGET] = 0;
			if (enemy) req[PlayReq.REQ_ENEMY_TARGET] = 0;
			if (friendly) req[PlayReq.REQ_FRIENDLY_TARGET] = 0;
			if (minAttack.HasValue) req[PlayReq.REQ_TARGET_MIN_ATTACK] = minAttack.Value;
			if (maxAttack.HasValue) req[PlayReq.REQ_TARGET_MAX_ATTACK] = maxAttack.Value;
			if (taunt) req[PlayReq.REQ_MUST_TARGET_TAUNTER] = 0;
			if (undamaged) req[PlayReq.REQ_UNDAMAGED_TARGET] = 0;
			if (legendary) req[PlayReq.REQ_LEGENDARY_TARGET] = 0;
			return new CardDef(req, power);
		}
	}
}
