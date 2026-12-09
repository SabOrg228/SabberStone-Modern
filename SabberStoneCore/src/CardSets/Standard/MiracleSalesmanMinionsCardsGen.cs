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
	/// Minions with battlecries, deathrattles and triggers (Miracle Salesman,
	/// Zergling, Elwynn Boar, Cannonmaster, Hozen Roughhouser, Security Automaton, Myrmidon, INFERNAL!, Thunderbringer,
	/// Crystal Tender, Bubblebot, Priestess Valishj, Ship's Chirurgeon, Sacrificial Summoner, Lord Barov).
	/// </summary>
	internal static class MiracleSalesmanMinionsCardsGen
	{
		private static readonly SelfCondition IsNotLocation = new SelfCondition(me => !(me is Location));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [WW_331] Miracle Salesman - Deathrattle: Get a Tradeable Snake Oil.
			cards["WW_331"] = new CardDef(new Power
			{
				DeathrattleTask = new AddCardTo("WW_331t", EntityType.HAND)
			});

			// [WW_331t] Snake Oil - Tradeable. Deal $0 damage. replay: cast on the enemy hero (any character).
			cards["WW_331t"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = new DamageTask(0, EntityType.TARGET, true)
			});

			// [SC_010] Zergling - Battlecry: Summon a 1/1 Zergling.
			cards["SC_010"] = new CardDef(new Power
			{
				PowerTask = new SummonTask("SC_010", SummonSide.RIGHT)
			});

			// [SW_075] Elwynn Boar - Deathrattle: If you had 10 Elwynn Boars die this game, equip a 15/3 Sword of a Thousand Truths.
			cards["SW_075"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.GraveyardZone.Count(p => p.Card.Id == "SW_075" && SelfCondition.IsDead.Eval(p)) >= 10)
						new WeaponTask("SW_075t").Process(g, c, s, t, st);
				})
			});

			// [SW_075t] Sword of a Thousand Truths - After your hero attacks, destroy your opponent's Mana Crystals.
			cards["SW_075t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						c.Opponent.BaseMana = 0;
						c.Opponent.UsedMana = 0;
					})
				}
			});

			// [CAP_107] Cannonmaster - Battlecry: Get a 1/1 Cannoneer that deals 1 damage to a random enemy at end of turn.
			cards["CAP_107"] = new CardDef(new Power
			{
				PowerTask = new AddCardTo("CAP_107t", EntityType.HAND)
			});
			cards["CAP_107t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					// Captain Crowley (CAP_106) adds a shot per copy.
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						for (int i = DeathwardenCardsGen.CannoneerShots(c); i > 0; i--)
							ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1).Process(g, c, s, t, st);
					})
				}
			});

			// [VAC_938] Hozen Roughhouser - Whenever another friendly Pirate attacks, give it +1/+1.
			cards["VAC_938"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
					Condition = SelfCondition.IsRace(Race.PIRATE),
					SingleTask = new AddEnchantmentTask("VAC_938e", EntityType.TARGET)
				}
			});
			cards["VAC_938e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [TSC_928] Security Automaton - After you summon a Mech, gain +1/+1.
			cards["TSC_928"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsRace(Race.MECHANICAL),
					SingleTask = new AddEnchantmentTask("TSC_928e", EntityType.SOURCE)
				}
			});
			cards["TSC_928e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [TID_098] Myrmidon - After you cast a spell on this minion, draw a card.
			cards["TID_098"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY_SPELL_CASTED_ON_THE_OWNER,
					SingleTask = new DrawTask(1)
				}
			});

			// [MIS_703] INFERNAL! - Taunt. Battlecry: Set your hero's remaining Health to 15.
			// Health SET on a hero changes Damage, not the maximum (GenericEffect Health.Apply).
			cards["MIS_703"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("MIS_703e", EntityType.HERO)
			});
			cards["MIS_703e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(15)) });

			// [WW_440] Thunderbringer - Taunt. Deathrattle: Summon an Elemental and Beast from your deck.
			// Two independent recruits: a missing Elemental does not cancel the Beast.
			cards["WW_440"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					new RecruitTask(1, SelfCondition.IsRace(Race.ELEMENTAL)).Process(g, c, s, t, st);
					new RecruitTask(1, SelfCondition.IsRace(Race.BEAST)).Process(g, c, s, t, st);
				})
			});

			// [TLC_255] Crystal Tender - Tradeable. Battlecry: Gain empty Mana Crystals until both players have the same Mana.
			cards["TLC_255"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int diff = c.Opponent.BaseMana - c.BaseMana;
					if (diff > 0)
						Generic.ChangeManaCrystal.Invoke(c, diff, false);
				})
			});

			// [TSC_059] Bubblebot - Battlecry: Give your other Mechs Divine Shield and Taunt.
			cards["TSC_059"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new IncludeTask(EntityType.MINIONS_NOSOURCE),
					new FilterStackTask(SelfCondition.IsRace(Race.MECHANICAL)),
					new SetGameTagTask(GameTag.DIVINE_SHIELD, 1, EntityType.STACK),
					new SetGameTagTask(GameTag.TAUNT, 1, EntityType.STACK))
			});

			// [TSC_828] Priestess Valishj - Battlecry: Refresh an empty Mana Crystal for each spell you've cast this turn.
			// Counted from the play history (spells played from hand this turn).
			cards["TSC_828"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int turn = g.Turn;
					int spells = c.PlayHistory.Count(e => e.Turn == turn && e.SourceCard.Type == CardType.SPELL);
					c.UsedMana = System.Math.Max(0, c.UsedMana - spells);
				})
			});

			// [WON_065] Ship's Chirurgeon - After you summon a minion, give it +1 Health.
			cards["WON_065"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new AddEnchantmentTask("WON_065e", EntityType.TARGET)
				}
			});
			cards["WON_065e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(1)) });

			// [AV_312] Sacrificial Summoner - Battlecry: Destroy a friendly minion. Summon a minion from your deck that costs (1) more.
			// Replays: the victim dies (DEATHS block) before the summon.
			cards["AV_312"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion victim))
						return;
					int cost = victim.Cost + 1;
					new DestroyTask(EntityType.TARGET, true).Process(g, c, s, t, st);
					new RecruitTask(1, new SelfCondition(me => me.Cost == cost)).Process(g, c, s, t, st);
				})
			});

			// [SCH_526] Lord Barov - Battlecry: Set the Health of all other minions to 1. Deathrattle: Deal 1 damage to all minions.
			cards["SCH_526"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new IncludeTask(EntityType.ALLMINIONS_NOSOURCE),
					new FilterStackTask(IsNotLocation),
					new AddEnchantmentTask("SCH_526e", EntityType.STACK)),
				DeathrattleTask = new DamageTask(1, EntityType.ALLMINIONS)
			});
			cards["SCH_526e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(1)) });
		}
	}
}
