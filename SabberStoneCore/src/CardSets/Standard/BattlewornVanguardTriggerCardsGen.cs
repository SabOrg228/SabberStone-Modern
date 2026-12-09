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
using M62 = SabberStoneCore.CardSets.Standard.TheUnseenAtlasDrawCardsGen;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M66 = SabberStoneCore.CardSets.Standard.RewindCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Triggers: after attack / after spell / after play / end of turn / on damage.
	/// </summary>
	internal static class BattlewornVanguardTriggerCardsGen
	{
		private const int Fire = 2, Shadow = 6, Fel = 7;   // SPELL_SCHOOL tag values (SpellSchoolMetadata)

		/// <summary>A character that is still on the battlefield and has not been killed by the damage just dealt.</summary>
		private static readonly SelfCondition Survivor =
			new SelfCondition(me => me is ICharacter ch && !ch.IsDead && me.Zone?.Type == Zone.PLAY);

		private static readonly SelfCondition SurvivingMinion =
			new SelfCondition(me => me is Minion m && !(m is Location) && !m.IsDead && m.Zone?.Type == Zone.PLAY);

		private static Trigger AfterHeroAttack(ISimpleTask task) =>
			new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = task };

		private static Trigger AfterSpell(int school, ISimpleTask task) =>
			new Trigger(TriggerType.AFTER_CAST)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				Condition = M62.IsSpellSchool(school),
				SingleTask = task
			};

		private static Trigger WhenAttacks(ISimpleTask task) =>
			new Trigger(TriggerType.ATTACK) { TriggerSource = TriggerSource.SELF, SingleTask = task };

		private static Trigger AfterSpell(ISimpleTask task) =>
			new Trigger(TriggerType.AFTER_CAST) { TriggerSource = TriggerSource.FRIENDLY, SingleTask = task };

		/// <summary>Buffs a random minion in the hand.</summary>
		private static void BuffHandMinion(Game g, Controller c, IEntity source, string enchantment) =>
			M74.Enchant(g, source,
				M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList()), enchantment);

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [AV_118] Battleworn Vanguard - After your hero attacks, summon two 1/1 Felwings.
			cards["AV_118"] = new CardDef(new Power { Trigger = AfterHeroAttack(new SummonTask("BT_922t", 2)) });
			cards["BT_922t"] = new CardDef();

			// [BAR_063] Lushwater Scout - After you summon a Murloc, give it +1 Attack and Rush.
			cards["BAR_063"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
					Condition = SelfCondition.IsRace(Race.MURLOC),
					SingleTask = new AddEnchantmentTask("BAR_063e", EntityType.TARGET)
				}
			});
			cards["BAR_063e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Rush) });

			// [BAR_075] Crossroads Watch Post - Can't attack. Whenever your opponent casts a spell, give your minions +1/+1.
			cards["BAR_075"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion m in M74.Row(c))
							M74.Enchant(g, s, m, "BAR_075e");
					})
				}
			});
			cards["BAR_075e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [BAR_847] Rokara - Rush. After a friendly minion attacks and survives, give it +1/+1.
			cards["BAR_847"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SurvivingMinion,
					SingleTask = new AddEnchantmentTask("BAR_847e", EntityType.TARGET)
				}
			});
			cards["BAR_847e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [BAR_890] Crossroads Gossiper - After a friendly Secret is revealed, gain +2/+2.
			cards["BAR_890"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.SECRET_REVEALED)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new AddEnchantmentTask("BAR_890e", EntityType.SOURCE)
				}
			});
			cards["BAR_890e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [BAR_918] Tamsin Roame - Whenever you cast a Shadow spell that costs (1) or more, add a copy to your hand that costs (0).
			cards["BAR_918"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(me =>
						me is Spell && me.Card[GameTag.SPELL_SCHOOL] == Shadow && ((Playable)me).PlayedCost >= 1),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t == null)
							return;
						IPlayable copy = M66.AddToHand(c, s, t.Card);
						if (copy != null)
							M74.Enchant(g, s, copy, "BAR_918e");
					})
				}
			});
			cards["BAR_918e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) });

			// [BE_152] Sundancer - At the end of your turn, get a 2-Cost Blessing that gives +2/+3.
			cards["BE_152"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new AddCardTo("BE_152t", EntityType.HAND) }
			});
			cards["BE_152t"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power { PowerTask = new AddEnchantmentTask("BE_152e", EntityType.TARGET) });
			cards["BE_152e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3)) });

			// [BE_255] Primordial Wyrm - After you play a minion, gain +1 Health.
			cards["BE_255"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new AddEnchantmentTask("BE_255e", EntityType.SOURCE)
				}
			});
			cards["BE_255e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(1)) });

			// [BT_727] Soulbound Ashtongue - Whenever this minion takes damage, also deal that amount to your hero.
			cards["BT_727"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = ComplexTask.Create(
						new GetEventNumberTask(),
						new DamageNumberTask(EntityType.HERO))
				}
			});

			// [CORE_SW_047] Highlord Fordragon - Divine Shield. After a friendly minion loses Divine Shield, give a minion in your hand +5/+5.
			// The snapshot has no enchantment for it: the +5/+5 is applied as a plain effect.
			cards["CORE_SW_047"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.LOSE_DIVINE_SHIELD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable pick = M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList());
						if (pick == null)
							return;
						foreach (IEffect effect in Effects.AttackHealth_N(5))
							effect.ApplyTo(pick);
					})
				}
			});

			// [CS3_025] Overlord Runthak - Rush. Whenever this attacks, give +1/+1 to all minions in your hand.
			cards["CS3_025"] = new CardDef(new Power
			{
				Trigger = WhenAttacks(new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList())
						M74.Enchant(g, s, p, "CS3_025e");
				}))
			});
			cards["CS3_025e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [DINO_401] The Great Dracorex - Rush. After this attacks an enemy minion, it damages ALL other enemy minions.
			// Each takes the Dracorex's Attack; the attacked minion (dead or alive) is left out, the enemy hero is not touched.
			cards["DINO_401"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					Condition = SurvivingMinion,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var attacker = (Minion)s;
						IPlayable defender = g.CurrentEventData?.EventTarget;
						if (!(defender is Minion))
							return;
						int attack = attacker.AttackDamage;
						foreach (Minion m in M74.Row(c.Opponent).Where(m => m != defender && !m.ToBeDestroyed))
							Generic.DamageCharFunc.Invoke(attacker, m, attack, false);
					})
				}
			});

			// [ETC_324] Jitterbug - Divine Shield. After a friendly character loses Divine Shield, draw a card.
			cards["ETC_324"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.LOSE_DIVINE_SHIELD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new DrawTask()
				}
			});

			// [FIR_904] Felfire Blaze - After you cast a Fel spell, destroy this and deal 2 damage to all enemies.
			cards["FIR_904"] = new CardDef(new Power
			{
				Trigger = AfterSpell(Fel, ComplexTask.Create(
					new DestroyTask(EntityType.SOURCE),
					new DamageTask(2, EntityType.ENEMIES)))
			});

			// [FIR_913] Inferno Herald - After you cast a Fire spell, get a random Elemental and reduce its Cost by (3).
			cards["FIR_913"] = new CardDef(new Power
			{
				Trigger = AfterSpell(Fire, new CustomTask((g, c, s, t, st) =>
				{
					IPlayable got = M66.AddToHand(c, s,
						M63.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.ELEMENTAL)));
					if (got != null)
						Effects.ReduceCost(3).ApplyTo(got);
				}))
			});

			// [JAIL_329] Truth Seeker - After your hero attacks, give your Paladin minions +2/+2.
			cards["JAIL_329"] = new CardDef(new Power
			{
				Trigger = AfterHeroAttack(new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c).Where(m => m.Card.Class == CardClass.PALADIN))
						M74.Enchant(g, s, m, "JAIL_329e");
				}))
			});
			cards["JAIL_329e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [NX2_002] Spectral Trainee - After you cast a spell, deal 1 damage to all enemy minions.
			cards["NX2_002"] = new CardDef(new Power
			{
				Trigger = AfterSpell(new DamageTask(1, EntityType.OP_MINIONS))
			});

			// [ONY_007] Haleh, Matron Protectorate - After you cast a spell, deal 4 damage randomly split among all enemies.
			cards["ONY_007"] = new CardDef(new Power
			{
				Trigger = AfterSpell(new EnqueueTask(4, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)))
			});

			// [RLK_212] Brutal Annihilan - Taunt, Rush. After this minion survives damage, deal that amount to the enemy hero.
			cards["RLK_212"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					Condition = Survivor,
					SingleTask = ComplexTask.Create(
						new GetEventNumberTask(),
						new DamageNumberTask(EntityType.OP_HERO))
				}
			});

			// [RLK_607] Disruptive Spellbreaker - At the end of your turn, your opponent discards a spell.
			cards["RLK_607"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable spell = M74.RandomOf(g,
							c.Opponent.HandZone.Where(p => p.Card.Type == CardType.SPELL).ToList());
						if (spell != null)
							Generic.DiscardBlock.Invoke(c.Opponent, spell);
					})
				}
			});

			// [RLK_609] Sunfury Champion - After you cast a Fire spell, deal 1 damage to all minions.
			cards["RLK_609"] = new CardDef(new Power
			{
				Trigger = AfterSpell(Fire, new DamageTask(1, EntityType.ALLMINIONS))
			});

			// [SCH_126] Disciplinarian Gandling - After you play a minion, destroy it and summon a 4/4 Failed Student.
			cards["SCH_126"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = ComplexTask.Create(
						new DestroyTask(EntityType.EVENT_SOURCE),
						new SummonTask("SCH_126t"))
				}
			});
			cards["SCH_126t"] = new CardDef();

			// [SW_030] Cargo Guard - At the end of your turn, gain 3 Armor.
			cards["SW_030"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new ArmorTask(3) }
			});

			// [SW_431] Park Panther - Rush. Whenever this attacks, give your hero +3 Attack this turn.
			cards["SW_431"] = new CardDef(new Power
			{
				Trigger = WhenAttacks(new AddEnchantmentTask("SW_431e", EntityType.HERO))
			});
			cards["SW_431e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true }
			});

			// [SW_459] Stormwind Piper - After this minion attacks, give your Beasts +1/+1.
			cards["SW_459"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					Condition = SurvivingMinion,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion m in M74.Row(c).Where(m => m.IsRace(Race.BEAST)))
							M74.Enchant(g, s, m, "SW_459e");
					})
				}
			});
			cards["SW_459e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [TSC_827] Vicious Slitherspear - After you cast a spell, gain +1 Attack until your next turn.
			cards["TSC_827"] = new CardDef(new Power
			{
				Trigger = AfterSpell(new AddEnchantmentTask("TSC_827e", EntityType.SOURCE))
			});
			cards["TSC_827e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1)),
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					// "Until your next turn": expires when its controller's next turn starts.
					SingleTask = RemoveEnchantmentTask.Task,
					RemoveAfterTriggered = true
				}
			});

			// [TTN_711] Saronite Tol'vir - Taunt. Whenever this is attacked, draw a card.
			cards["TTN_711"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.ENEMY,
					OwnerCondition = (owner, attacker) => owner.Game.CurrentEventData?.EventTarget == owner,
					SingleTask = new DrawTask()
				}
			});

			// [TTN_725] Tempest Hammer - After your hero attacks, deal 3 damage to the lowest Health enemy.
			cards["TTN_725"] = new CardDef(new Power
			{
				Trigger = AfterHeroAttack(new CustomTask((g, c, s, t, st) =>
					Generic.DamageCharFunc.Invoke((IPlayable)s, TriggersCardsGen.LowestHealthEnemy(g, c), 3, false)))
			});

			// [VAC_930] All Terrain Voidhound - Whenever this attacks, give your hero +5 Attack this turn.
			cards["VAC_930"] = new CardDef(new Power
			{
				Trigger = WhenAttacks(new AddEnchantmentTask("VAC_930e", EntityType.HERO))
			});
			cards["VAC_930e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(5)) { IsOneTurnEffect = true }
			});

			// [WC_025] Whetstone Hatchet - After your hero attacks, give a minion in your hand +1 Attack.
			cards["WC_025"] = new CardDef(new Power
			{
				Trigger = AfterHeroAttack(new CustomTask((g, c, s, t, st) => BuffHandMinion(g, c, s, "WC_025e")))
			});
			cards["WC_025e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [WW_042] Waste Remover - At the end of your turn, destroy the bottom 3 cards of your deck.
			cards["WW_042"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						for (int i = 0; i < 3 && c.DeckZone.Count > 0; i++)
							c.GraveyardZone.Add(CeaselessCardsGen.RecordDestroyedCard(g, c.DeckZone.Remove(0)));
					})
				}
			});
		}
	}
}
