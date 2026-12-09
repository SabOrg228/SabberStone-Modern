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
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M71 = SabberStoneCore.CardSets.Standard.CoreMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Hard queue, family D: combat, damage and death effects. Rules from the card text and replays.
	/// </summary>
	internal static class IllidariInitiateCardsGen
	{
		/// <summary>Minion tag: id of the Expendable Performers enchantment (DMF_224e) that summoned it.</summary>
		private const GameTag PerformerOf = (GameTag)103005;

		private static readonly Dictionary<PlayReq, int> EnemyMinionIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static List<ICharacter> Enemies(Controller c) =>
			c.Opponent.BoardZone.Where(m => !(m is Location) && !m.Untouchable && M85.Alive(m)).Cast<ICharacter>()
				.Concat(M85.Alive(c.Opponent.Hero) ? new ICharacter[] { c.Opponent.Hero } : new ICharacter[0]).ToList();

		/// <summary>Night Elf Huntress: one pick per damage, the picked ones are excluded from the next pick.</summary>
		private static void HuntressPick(Controller c, IEntity source, int left, int[] picked)
		{
			if (left <= 0)
				return;
			List<IPlayable> candidates = Enemies(c).Where(e => !picked.Contains(e.Id)).Cast<IPlayable>().ToList();
			if (candidates.Count == 0)
				return;
			M71.ChooseEntities(c, source, candidates, new CustomTask((g, c2, s2, t2, st2) =>
			{
				if (!(t2 is ICharacter target))
					return;
				Generic.DamageCharFunc((IPlayable)s2, target, 3, false);
				HuntressPick(c2, s2, left - 1, picked.Concat(new[] { target.Id }).ToArray());
			}));
		}

		private static bool IsSilverHandRecruit(IPlayable p) => p.Card.Name == "Silver Hand Recruit" && p.Card.Type == CardType.MINION;

		private static void SummonPerformers(Game g, Controller c, IEntity source, int mark)
		{
			for (int i = 0; i < 7 && !c.BoardZone.IsFull; i++)
			{
				Minion m = M85.Summon(g, c, source, Cards.FromId("BT_036t"));
				if (m != null && mark > 0)
					m[PerformerOf] = mark;
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [VAC_936] Octo-masseuse - Deals octuple damage to minions. Applied in AstralAutomatonCardsGen.ModifyDamage.
			cards["VAC_936"] = new CardDef();

			// [DED_503] Shadowblade Slinger - Battlecry: If you've taken damage this turn, deal that much to an enemy
			// minion. "This turn": damage on the opponent's turn is subtracted (DamageOnOpponentTurn).
			cards["DED_503"] = new CardDef(EnemyMinionIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int taken = c.Hero.DamageTakenThisTurn - c[BananaCardsGen.DamageOnOpponentTurn];
					if (taken > 0 && t is Minion target)
						Generic.DamageCharFunc((IPlayable)s, target, taken, false);
				})
			});

			// [AV_130] Legionnaire - Deathrattle: Give all minions in your hand +2/+2.
			cards["AV_130"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.HandZone.Where(p => p is Minion).ToArray())
						M74.Enchant(g, s, p, "AV_130e");
				})
			});
			cards["AV_130e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [YOD_026] Fiendish Servant - Deathrattle: Give this minion's Attack to a random friendly minion.
			// Replay: Yod_026e with TAG_SCRIPT_DATA_NUM_1 = the Attack.
			cards["YOD_026"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					int attack = ((Minion)s).AttackDamage;
					List<Minion> friends = c.BoardZone.Where(m => !(m is Location) && M85.Alive(m)).ToList();
					if (attack > 0 && friends.Count > 0)
						M74.Enchant(g, s, M74.RandomOf(g, friends), "Yod_026e", attack);
				})
			});
			cards["Yod_026e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true } });

			// [EDR_842] Defiled Spear - After your hero attacks an enemy, deal your hero's Attack damage to another
			// random enemy.
			cards["EDR_842"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var attacked = g.CurrentEventData?.EventTarget as ICharacter;
						List<ICharacter> others = Enemies(c).Where(e => e != attacked).ToList();
						if (others.Count == 0 || c.Hero.AttackDamage <= 0)
							return;
						Generic.DamageCharFunc((IPlayable)s, M74.RandomOf(g, others), c.Hero.AttackDamage, false);
					})
				}
			});

			// [REV_955] Stewart the Steward - Deathrattle: Give the next Silver Hand Recruit you summon +3/+3 and this
			// Deathrattle. Replay: REV_955e on the player; the Recruit gets REV_955e2, whose Deathrattle repeats it.
			cards["REV_955"] = new CardDef(new Power
			{
				DeathrattleTask = new AddEnchantmentTask("REV_955e", EntityType.CONTROLLER)
			});
			cards["REV_955e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(IsSilverHandRecruit),
					RemoveAfterTriggered = true,
					SingleTask = new AddEnchantmentTask("REV_955e2", EntityType.TARGET)
				}
			});
			cards["REV_955e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(3)),
				DeathrattleTask = new AddEnchantmentTask("REV_955e", EntityType.CONTROLLER)
			});

			// [RLK_572] Potionmaster Putricide - After a minion dies, add a Concoction to your hand. A random basic
			// Concoction; a second one mixes with it in the hand (replays: the added card is hidden, then mixed).
			cards["RLK_572"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.ALL_MINIONS_EXCEPT_SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						string[] pool = FacelessLackeyCardsGen.BasicConcoctions;
						g.OnRandomHappened(true);
						M64.AddCopy(c, s, Cards.FromId(pool[g.Random.Next(pool.Length)]));
					})
				}
			});

			// [TID_713] Bubbler - After this minion takes exactly one damage, destroy it.
			cards["TID_713"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData?.EventNumber == 1 && s is Minion bubbler)
							bubbler.Destroy();
					})
				}
			});

			// [TOY_101] Night Elf Huntress - Battlecry: Deal 3 damage to three different enemies. (You pick the targets!)
			// Replays: no play target; each pick is dealt 3 at once.
			cards["TOY_101"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => HuntressPick(c, s, 3, new int[0]))
			});

			// [TSC_638] Piranha Swarmer - Rush. After you summon a Piranha Swarmer, gain +1 Attack (all five copies of
			// the card share the text).
			var swarmer = new Trigger(TriggerType.AFTER_SUMMON)
			{
				TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
				Condition = new SelfCondition(p => p.Card.Name == "Piranha Swarmer"),
				SingleTask = new AddEnchantmentTask("TSC_638e", EntityType.SOURCE)
			};
			foreach (string id in new[] { "TSC_638", "TSC_638t", "TSC_638t2", "TSC_638t3", "TSC_638t4" })
				cards[id] = new CardDef(new Power { Trigger = swarmer });
			cards["TSC_638e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [AV_102] Popsicooler - Deathrattle: Freeze two random enemy minions.
			cards["AV_102"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> pool = M85.EnemyMinions(c).Where(m => !(m is Location) && M85.Alive(m)).ToList();
					for (int i = 0; i < 2 && pool.Count > 0; i++)
					{
						Minion victim = M74.RandomOf(g, pool);
						pool.Remove(victim);
						victim.IsFrozen = true;
					}
				})
			});

			// [AV_269] Flanking Maneuver - Summon a 4/2 Demon with Rush. If it dies this turn, summon another.
			// AV_269e (one turn) on the Demon carries the second summon; the second Demon has none.
			cards["AV_269"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion demon = M85.Summon(g, c, s, Cards.FromId("AV_269t"));
					if (demon != null)
						M74.Enchant(g, s, demon, "AV_269e");
				})
			});
			cards["AV_269t"] = new CardDef();
			cards["AV_269e"] = new CardDef(new Power
			{
				Enchant = new Enchant { IsOneTurnEffect = true },
				DeathrattleTask = new CustomTask((g, c, s, t, st) => M85.Summon(g, c, s, Cards.FromId("AV_269t")))
			});

			// [BT_351] Battlefiend - After your hero attacks, gain +1 Attack.
			cards["BT_351"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new AddEnchantmentTask("BT_351e", EntityType.SOURCE)
				}
			});
			cards["BT_351e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [DMF_224] Expendable Performers - Summon seven 1/1 Illidari with Rush. If they all die this turn, summon
			// seven more. Replay: DMF_224e (one turn) on the player, then seven BT_036t.
			cards["DMF_224"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M74.Enchant(g, s, c, "DMF_224e");
					Enchantment watch = c.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "DMF_224e");
					SummonPerformers(g, c, s, watch?.Id ?? 0);
				})
			});
			cards["DMF_224e"] = new CardDef(new Power
			{
				Enchant = new Enchant { IsOneTurnEffect = true },
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment watch) || watch[GameTag.TAG_SCRIPT_DATA_NUM_2] != 0 ||
						    !(t is Minion dead) || dead[PerformerOf] != watch.Id)
							return;
						if (c.BoardZone.Any(m => m[PerformerOf] == watch.Id && M85.Alive(m)))
							return;
						watch[GameTag.TAG_SCRIPT_DATA_NUM_2] = 1;
						SummonPerformers(g, c, watch, 0);
						watch.Remove();
					})
				}
			});

			// [TIME_871] Heir of Hereafter - Taunt. Battlecry: Gain +2/+2 for each damaged minion (both sides).
			cards["TIME_871"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int damaged = c.BoardZone.Concat(c.Opponent.BoardZone)
						.Count(m => !(m is Location) && m.Damage > 0 && M85.Alive(m));
					if (damaged > 0)
						M74.Enchant(g, s, s, "TIME_871e", 2 * damaged);
				})
			});
			cards["TIME_871e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true }
			});

			// [BT_011] Libram of Justice - Equip a 1/4 weapon. Change the Health of all enemy minions to 1.
			cards["BT_011"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new WeaponTask("BT_011t"),
					new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion m in M85.EnemyMinions(c).Where(m => !(m is Location) && M85.Alive(m)).ToArray())
						{
							m.Damage = 0;
							M74.Enchant(g, s, m, "BT_011e");
						}
					}))
			});
			cards["BT_011t"] = new CardDef();
			cards["BT_011e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(1)) });

			// [TSC_923] Bioluminescence - Give your minions Spell Damage +1.
			cards["TSC_923"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("TSC_923e", EntityType.MINIONS)
			});
			cards["TSC_923e"] = new CardDef(new Power
			{
				Enchant = new Enchant(GameTag.SPELLPOWER, EffectOperator.ADD, 1)
			});
		}
	}
}
