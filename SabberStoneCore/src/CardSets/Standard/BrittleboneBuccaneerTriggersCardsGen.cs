// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M66 = SabberStoneCore.CardSets.Standard.RewindCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class BrittleboneBuccaneerTriggersCardsGen
	{
		private const int Holy = 5;     // SPELL_SCHOOL tag values (SpellSchoolMetadata)
		private const int Shadow = 6;

		/// <summary>A random spell of the given school into the hand; null when the hand is full.</summary>
		private static IPlayable GetSpell(Game g, Controller c, IEntity source, int school) =>
			M66.AddToHand(c, source, M63.RandomCard(g, p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == school));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [VAC_436] Brittlebone Buccaneer - Whenever you play a Deathrattle minion, give it Reborn.
			cards["VAC_436"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsDeathrattleMinion,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion m)
							m[GameTag.REBORN] = 1;
					})
				}
			});

			// [VAC_927] Adrenaline Fiend - After a friendly Pirate attacks, give your hero +1 Attack this turn.
			// AFTER_ATTACK with TriggerSource.FRIENDLY listens to the global after-attack event (added in ).
			cards["VAC_927"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsRace(Race.PIRATE),
					SingleTask = new AddEnchantmentTask("VAC_927e", EntityType.HERO)
				}
			});
			cards["VAC_927e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) { IsOneTurnEffect = true } });

			// [CAP_005] Mathias Shaw - Whenever a friendly Stealthed minion attacks, reduce the Cost of a random card in your hand by (3).
			cards["CAP_005"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(me => me is Minion m && m.HasStealth),
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M74.Enchant(g, s, M74.RandomOf(g, c.HandZone.ToList()), "CAP_005e4"))
				}
			});
			cards["CAP_005e4"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(3)) });

			// [CATA_469] Chromatic Broodmother - Whenever this attacks, refresh Mana Crystals equal to this minion's Attack.
			cards["CATA_469"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Minion m)
							c.UsedMana = Math.Max(0, c.UsedMana - m.AttackDamage);
					})
				}
			});

			// [CATA_474] Spearheart Sentry - At the end of your turn, get a random Holy spell. Reduce its Cost by (3).
			cards["CATA_474"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable got = GetSpell(g, c, s, Holy);
						if (got != null)
							Effects.ReduceCost(3).ApplyTo(got);
					})
				}
			});

			// [DMF_053] Blood of G'huun - Taunt. At the end of your turn, summon a 5/5 copy of a minion in your deck.
			cards["DMF_053"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable pick = M74.RandomOf(g, c.DeckZone.Where(p => p.Card.Type == CardType.MINION).ToList());
						if (pick == null || c.BoardZone.IsFull)
							return;
						Minion[] before = c.BoardZone.ToArray();
						M63.Summon(g, c, s, pick.Card);
						M74.Enchant(g, s, c.BoardZone.FirstOrDefault(m => !before.Contains(m)), "DMF_053e");
					})
				}
			});
			cards["DMF_053e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(5)) });

			// [EDR_470] Barkshield Sentinel - Taunt. After you use your Hero Power, gain +2 Health.
			cards["EDR_470"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.INSPIRE)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new AddEnchantmentTask("EDR_470e", EntityType.SOURCE)
				}
			});
			cards["EDR_470e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) });

			// [EDR_816] Monstrous Mosquito - At the end of your turn, give your other minions +1 Attack.
			cards["EDR_816"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new AddEnchantmentTask("EDR_816e", EntityType.MINIONS_NOSOURCE)
				}
			});
			cards["EDR_816e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [EDR_971] Critter Caretaker - At the end of your turn, restore 3 Health to both heroes.
			cards["EDR_971"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new HealTask(3, EntityType.HEROES) }
			});

			// [END_029] Voodoo Totem - At the end of your turn, get a random Shadow spell.
			cards["END_029"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) => GetSpell(g, c, s, Shadow))
				}
			});

			// [JAIL_802] Gallagio Goon - After you play a Battlecry minion, give it +1/+1.
			cards["JAIL_802"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsBattlecryMinion,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion m && m.Zone?.Type == Zone.PLAY)
							M74.Enchant(g, s, m, "JAIL_802e");
					})
				}
			});
			cards["JAIL_802e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [JAM_010] Jukebox Totem - At the end of your turn, summon a 1/1 Silver Hand Recruit.
			// The replays show several art variants (CS2_101t4/t7/t8); the plain recruit stands for all of them.
			cards["JAM_010"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new SummonTask("CS2_101t") }
			});

			// [TIME_428] Yesterloc - At the end of your turn, give your other minions +1 Health.
			cards["TIME_428"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new AddEnchantmentTask("TIME_428e", EntityType.MINIONS_NOSOURCE)
				}
			});
			cards["TIME_428e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(1)) });

			// [MIS_308] Explodineer - At the end of your turn, shuffle a Bomb into your opponent's deck.
			cards["MIS_308"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new AddCardTo("BOT_511t", EntityType.OP_DECK) }
			});

			// [BE_349] Eyemaul - After your hero attacks, summon two 2/2 Elementals with Rush.
			cards["BE_349"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new SummonTask("BE_349t", 2)
				}
			});
			cards["BE_349t"] = new CardDef();

			// [REV_509] Magnifying Glaive - After your hero attacks, draw until you have 3 cards.
			cards["REV_509"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						for (int missing = 3 - c.HandZone.Count; missing > 0; missing--)
							Generic.Draw(c);
					})
				}
			});

			// [JAM_011] Horn of the Windlord - Windfury. Whenever your hero attacks a minion, set its stats to 3/3.
			cards["JAM_011"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData?.EventTarget is Minion m)
							M74.Enchant(g, s, m, "JAM_011e");
					})
				}
			});
			cards["JAM_011e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(3)) });

			// [TTN_713] Angry Helhound - Rush. Has +4 Attack on your turn.
			cards["TTN_713"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.SELF, Effects.Attack_N(4)) { Condition = SelfCondition.IsMyTurn, Restless = true }
			});

			// [TTN_812] Victorious Vrykul - After this attacks, get a 2/3 Val'kyr that costs (1).
			cards["TTN_812"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new AddCardTo("TTN_812t", EntityType.HAND)
				}
			});
			cards["TTN_812t"] = new CardDef();

			// [END_022] Time-Twisted Seer - Has Spell Damage +2 while damaged.
			// A minion's AuraEffects carry no SPELLPOWER, and Minion.SpellPower reads the entity's own tag, so the
			// adaptive effect writes that tag itself on every aura update and adds nothing through the aura.
			// As Spellzerker (TRL_312): an enrage aura with a Spell Damage +2 enchantment.
			cards["END_022"] = new CardDef(new Power
			{
				Aura = new EnrageEffect(AuraType.SELF, "END_022e")
			});
			cards["END_022e"] = new CardDef(new Power
			{
				Enchant = new Enchant(GameTag.SPELLPOWER, EffectOperator.ADD, 2)
			});

			// [BAR_917] Barrens Scavenger - Taunt. Costs (1) while your deck has 10 or fewer cards.
			cards["BAR_917"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => 1, EffectOperator.SET,
					new SelfCondition(me => me.Controller.DeckZone.Count <= 10))
			});

			// [RLK_970] Hawkstrider Rancher - Whenever you play a minion, give it +1/+1 and "Deathrattle: Summon a 1/1 Hawkstrider."
			cards["RLK_970"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new AddEnchantmentTask("RLK_970e", EntityType.TARGET)
				}
			});
			cards["RLK_970e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1)),
				DeathrattleTask = new SummonTask("RLK_970t", SummonSide.DEATHRATTLE)
			});
			cards["RLK_970t"] = new CardDef();
		}
	}
}
