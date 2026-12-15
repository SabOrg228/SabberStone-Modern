#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
// SabberStone is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
#endregion

#if NOSPAN
using SabberStoneCore.Model.Zones;
#else
using System;
#endif
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Auras;
using SabberStoneCore.Enchants;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;



// ReSharper disable RedundantEmptyObjectOrCollectionInitializer

namespace SabberStoneCore.CardSets
{
	public class HofCardsGen
	{
		private static void Druid(IDictionary<string, CardDef> cards)
		{
			// ----------------------------------------- MINION - DRUID
			// [GIL_130] Gloom Stag - COST:5 [ATK:2/HP:6]
			// - Race: beast, Set: gilneas, Rarity: epic
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - TAUNT = 1
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("GIL_130", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.HasNoEvenCostInDeck),
					new FlagTask(true, new AddEnchantmentTask("GIL_130e", EntityType.SOURCE)))
			}));

			// ------------------------------------------ SPELL - DRUID
			// [EX1_161] Naturalize - COST:1
			// - Fac: neutral, Set: expert1, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_TARGET_TO_PLAY = 0
			// - REQ_MINION_TARGET = 0
			// --------------------------------------------------------
			cards.Add("EX1_161", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_TARGET_TO_PLAY,0},{PlayReq.REQ_MINION_TARGET,0}}, new Power
			{
				PowerTask = ComplexTask.Create(
					new DestroyTask(EntityType.TARGET),
					new EnqueueTask(2, new DrawOpTask()))
			}));

		}
		private static void Mage(IDictionary<string, CardDef> cards)
		{
			// ------------------------------------------ MINION - MAGE
			// [GIL_838] Black Cat - COST:3 [ATK:3/HP:3]
			// - Race: beast, Set: gilneas, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - SPELLPOWER = 1
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("GIL_838", new CardDef(new Power
			{
				// TODO Test: Black Cat_GIL_838
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.HasNoEvenCostInDeck),
					new FlagTask(true, new DrawTask()))
			}));

			// ------------------------------------------- SPELL - MAGE
			// [CS2_031] Ice Lance - COST:1
			// - Fac: neutral, Set: hof, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - FREEZE = 1
			// ------------------------------------st--------------------
			// PlayReq:
			// - REQ_TARGET_TO_PLAY = 0
			// --------------------------------------------------------
			cards.Add("CS2_031", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_TARGET_TO_PLAY,0}}, new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.TARGET, SelfCondition.IsFrozen),
					ComplexTask.True(new DamageTask(4, EntityType.TARGET, true)),
					ComplexTask.False(ComplexTask.Freeze(EntityType.TARGET)))
			}));

			// ------------------------------------------- SPELL - MAGE
			// [EX1_295] Ice Block - COST:3
			// - Fac: neutral, Set: expert1, Rarity: epic
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - SECRET = 1
			// --------------------------------------------------------
			// RefTag:
			// - IMMUNE = 1
			// --------------------------------------------------------
			cards.Add("EX1_295", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PREDAMAGE)
				{
					TriggerSource = TriggerSource.HERO,
					Condition = SelfCondition.IsHeroLethalPreDamaged,
					FastExecution = true,
					SingleTask = ComplexTask.Secret(
						new AddEnchantmentTask("EX1_295o", EntityType.HERO))
				}
			}));

		}

		private static void MageNonCollect(IDictionary<string, CardDef> cards)
		{
			// ------------------------------------- ENCHANTMENT - MAGE
			// [EX1_295o] Ice Block (*) - COST:0
			// - Set: expert1,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - TAG_ONE_TURN_EFFECT = 1
			// --------------------------------------------------------
			cards.Add("EX1_295o", new CardDef(new Power
			{
				Enchant = Enchants.Enchants.GetAutoEnchantFromText("EX1_295o"),
			}));

		}

		private static void Paladin(IDictionary<string, CardDef> cards)
		{
			// ---------------------------------------- SPELL - PALADIN
			// [EX1_349] Divine Favor - COST:3
			// - Fac: neutral, Set: expert1, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("EX1_349", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new FuncNumberTask(p =>
					{
						Controller controller = p.Controller;
						int diffHands = controller.Opponent.HandZone.Count - controller.HandZone.Count;
						return diffHands > 0 ? diffHands : 0;
					}),
					new DrawNumberTask())
			}));
		}

		private static void Priest(IDictionary<string, CardDef> cards)
		{
			// ---------------------------------------- MINION - PRIEST
			// [GIL_837] Glitter Moth - COST:5 [ATK:4/HP:4]
			// - Race: beast, Set: gilneas, Rarity: epic
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("GIL_837", new CardDef(new Power
			{
				// TODO Test: Glitter Moth_GIL_837
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.HasNoEvenCostInDeck),
					new FlagTask(true, new AddEnchantmentTask("GIL_837e", EntityType.MINIONS_NOSOURCE)))
			}));
			// ----------------------------------------- SPELL - PRIEST
			// [DS1_233] Mind Blast - COST:2
			// - Fac: neutral, Set: core, Rarity: free
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("DS1_233", new CardDef(new Power
			{
				PowerTask = new DamageTask(5, EntityType.OP_HERO, true)
			}));
		}

		private static void Rogue(IDictionary<string, CardDef> cards)
		{
			// ------------------------------------------ SPELL - ROGUE
			// [EX1_128] Conceal - COST:1
			// - Fac: neutral, Set: hof, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// RefTag:
			// - STEALTH = 1
			// --------------------------------------------------------
			cards.Add("EX1_128", new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("EX1_128e", EntityType.MINIONS)
			}));

			// ------------------------------------------ SPELL - ROGUE
			// [NEW1_004] Vanish - COST:6
			// - Set: core, Rarity: free
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("NEW1_004", new CardDef(new Power
			{
				PowerTask = new ReturnHandTask(EntityType.ALLMINIONS)
			}));
		}

		private static void RogueNonCollect(IDictionary<string, CardDef> cards)
		{
			// ------------------------------------ ENCHANTMENT - ROGUE
			// [EX1_128e] Concealed (*) - COST:0
			// - Set: hof,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("EX1_128e", new CardDef(Power.OneTurnStealthEnchantmentPower));

		}

		private static void Shaman(IDictionary<string, CardDef> cards)
		{
			// ---------------------------------------- MINION - SHAMAN
			// [GIL_530] Murkspark Eel - COST:2 [ATK:2/HP:3]
			// - Race: beast, Set: gilneas, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_DRAG_TO_PLAY = 0
			// --------------------------------------------------------
			cards.Add("GIL_530", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_TARGET_IF_AVAILABLE,0}}, new Power
			{
				// TODO Test: Murkspark Eel_GIL_530
				// play requirement?
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.HasNoOddCostInDeck),
					new FlagTask(true, new DamageTask(2, EntityType.TARGET)))
			}) { TargetingAvailability = (c, card) => c.DeckZone.All(p => p.Card.Cost % 2 == 0) });

		}

		private static void Warlock(IDictionary<string, CardDef> cards)
		{
			// --------------------------------------- MINION - WARLOCK
			// [EX1_310] Doomguard - COST:5 [ATK:5/HP:7]
			// - Race: demon, Fac: neutral, Set: expert1, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - CHARGE = 1
			// - BATTLECRY = 1
			// - 890 = 2
			// --------------------------------------------------------
			cards.Add("EX1_310", new CardDef(new Power
			{
				PowerTask = ComplexTask.DiscardRandomCard(2)
			}));
			// ---------------------------------------- SPELL - WARLOCK
			// [EX1_316] Power Overwhelming - COST:1
			// - Fac: neutral, Set: hof, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_TARGET_TO_PLAY = 0
			// - REQ_MINION_TARGET = 0
			// - REQ_FRIENDLY_TARGET = 0
			// --------------------------------------------------------
			cards.Add("EX1_316", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_TARGET_TO_PLAY,0},{PlayReq.REQ_MINION_TARGET,0},{PlayReq.REQ_FRIENDLY_TARGET,0}}, new Power
			{
				PowerTask = new AddEnchantmentTask("EX1_316e", EntityType.TARGET)
			}));

		}

		private static void WarlockNonCollect(IDictionary<string, CardDef> cards)
		{
			// ---------------------------------- ENCHANTMENT - WARLOCK
			// [EX1_316e] Power Overwhelming (*) - COST:0
			// - Fac: neutral, Set: hof,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("EX1_316e", new CardDef(new Power
			{
				Enchant = Enchants.Enchants.GetAutoEnchantFromText("EX1_316e"),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					SingleTask = new DestroyTask(EntityType.TARGET)
				}
			}));

		}

		private static void Neutral(IDictionary<string, CardDef> cards)
		{
			// --------------------------------------- MINION - NEUTRAL
			// [EX1_016] Sylvanas Windrunner - COST:6 [ATK:5/HP:5]
			// - Set: hof, Rarity: legendary
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - ELITE = 1
			// - DEATHRATTLE = 1
			// --------------------------------------------------------
			cards.Add("EX1_016", new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new RandomTask(1, EntityType.OP_MINIONS),
					new ControlTask(EntityType.STACK))
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [EX1_050] Coldlight Oracle - COST:3 [ATK:2/HP:2]
			// - Race: murloc, Fac: neutral, Set: expert1, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("EX1_050", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new EnqueueTask(2, new DrawTask()),
					new EnqueueTask(2, new DrawOpTask()))
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [EX1_062] Old Murk-Eye - COST:4 [ATK:2/HP:4]
			// - Race: murloc, Fac: neutral, Set: hof, Rarity: legendary
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - ELITE = 1
			// - CHARGE = 1
			// --------------------------------------------------------
			cards.Add("EX1_062", new CardDef(new Power
			{
				Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p =>
				{
					int count = 0;
					ReadOnlySpan<Minion> span = p.Controller.BoardZone.GetSpan();
					for (int i = 0; i < span.Length; i++)
						if (span[i] != p && !span[i].Untouchable && span[i].IsRace(Race.MURLOC))
							count++;
					span = p.Controller.Opponent.BoardZone.GetSpan();
					for (int i = 0; i < span.Length; i++)
						if (!span[i].Untouchable && span[i].IsRace(Race.MURLOC))
							count++;
					return count;
				})
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [EX1_112] Gelbin Mekkatorque - COST:6 [ATK:6/HP:6]
			// - Fac: alliance, Set: hof, Rarity: legendary
			// --------------------------------------------------------
			// --------------------------------------------------------
			// Entourage: Mekka1, Mekka2, Mekka3, Mekka4
			// --------------------------------------------------------
			// GameTag:
			// - ELITE = 1
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("EX1_112", new CardDef(new[] {"Mekka1","Mekka2","Mekka3","Mekka4"}, new Power
			{
				// TODO [EX1_112] Gelbin Mekkatorque && Test: Gelbin Mekkatorque_EX1_112
				//PowerTask = null,
				//Trigger = null,
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [EX1_284] Azure Drake - COST:5 [ATK:4/HP:4]
			// - Race: dragon, Fac: neutral, Set: hof, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - SPELLPOWER = 1
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("EX1_284", new CardDef(new Power
			{
				PowerTask = new DrawTask()
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [EX1_298] Ragnaros the Firelord - COST:8 [ATK:8/HP:8]
			// - Race: elemental, Fac: neutral, Set: hof, Rarity: legendary
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - ELITE = 1
			// - CANT_ATTACK = 1
			// --------------------------------------------------------
			cards.Add("EX1_298", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 8)
				}
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [EX1_620] Molten Giant - COST:25 [ATK:8/HP:8]
			// - Set: expert1, Rarity: epic
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("EX1_620", new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.Hero.Damage)
			}));
			// --------------------------------------- MINION - NEUTRAL
			// [GIL_692] Genn Greymane - COST:6 [ATK:6/HP:5]
			// - Set: gilneas, Rarity: legendary
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - ELITE = 1
			// - COLLECTIONMANAGER_FILTER_MANA_EVEN = 1
			// - START_OF_GAME = 1
			// --------------------------------------------------------
			cards.Add("GIL_692", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.START_OF_GAME)
				{
					TriggerActivation = TriggerActivation.DECK,
					Condition = new SelfCondition(p => p.Controller.DeckZone.NoOddCostCards),
					SingleTask = new AddEnchantmentTask("GIL_692e", EntityType.HERO_POWER),
					RemoveAfterTriggered = true
				}
			}));


			// --------------------------------------- MINION - NEUTRAL
			// [GIL_826] Baku the Mooneater - COST:9 [ATK:7/HP:8]
			// - Race: beast, Set: gilneas, Rarity: legendary
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - ELITE = 1
			// - COLLECTIONMANAGER_FILTER_MANA_ODD = 1
			// - START_OF_GAME = 1
			// --------------------------------------------------------
			cards.Add("GIL_826", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.START_OF_GAME)
				{
					TriggerActivation = TriggerActivation.DECK,
					Condition = new SelfCondition(p => p.Controller.DeckZone.NoEvenCostCards),
					SingleTask = SpecificTask.JusticarTrueheart,
					RemoveAfterTriggered = true
				}
			}));


			// --------------------------------------- MINION - NEUTRAL
			// [NEW1_016] Captain's Parrot - COST:2 [ATK:1/HP:1]
			// - Race: beast, Set: hof, Rarity: epic
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// --------------------------------------------------------
			// [NEW1_016] -> LegacyStubsCardsGen

			// --------------------------------------- MINION - NEUTRAL
			// [PRO_001] Elite Tauren Chieftain - COST:5 [ATK:5/HP:5]
			// - Set: hof, Rarity: legendary
			// --------------------------------------------------------
			// --------------------------------------------------------
			// Entourage: PRO_001a, PRO_001b, PRO_001c
			// --------------------------------------------------------
			// GameTag:
			// - ELITE = 1
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("PRO_001", new CardDef(new[] {"PRO_001a","PRO_001b","PRO_001c"}, new Power
			{
				// TODO [PRO_001] Elite Tauren Chieftain && Test: Elite Tauren Chieftain_PRO_001
				//PowerTask = null,
				//Trigger = null,
			}));

		}

		private static void NeutralNonCollect(IDictionary<string, CardDef> cards)
		{
			// ---------------------------------- ENCHANTMENT - NEUTRAL
			// [EX1_507e] Mrgglaargl! (*) - COST:0
			// - Set: expert1,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("EX1_507e", new CardDef(new Power
			{
				Enchant = Enchants.Enchants.GetAutoEnchantFromText("EX1_507e")
			}));


			// ---------------------------------- ENCHANTMENT - NEUTRAL
			// [Mekka3e] Emboldened! (*) - COST:0
			// - Set: hof,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("Mekka3e", new CardDef(new Power
			{
				// TODO [Mekka3e] Emboldened! && Test: Emboldened!_Mekka3e
				//PowerTask = null,
				//Trigger = null,
			}));

			// ---------------------------------- ENCHANTMENT - NEUTRAL
			// [Mekka4e] Transformed (*) - COST:0
			// - Set: hof,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - MORPH = 1
			// --------------------------------------------------------
			cards.Add("Mekka4e", new CardDef(new Power
			{
				// TODO [Mekka4e] Transformed && Test: Transformed_Mekka4e
				//PowerTask = null,
				//Trigger = null,
			}));

			// ---------------------------------- ENCHANTMENT - NEUTRAL
			// [NEW1_027e] Yarrr! (*) - COST:0
			// - Set: expert1,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("NEW1_027e", new CardDef(new Power
			{
				Enchant = Enchants.Enchants.GetAutoEnchantFromText("NEW1_027e")
			}));


			// --------------------------------------- MINION - NEUTRAL
			// [Mekka1] Homing Chicken (*) - COST:1 [ATK:0/HP:1]
			// - Race: mechanical, Fac: alliance, Set: hof, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("Mekka1", new CardDef(new Power
			{
				// TODO [Mekka1] Homing Chicken && Test: Homing Chicken_Mekka1
				//PowerTask = null,
				//Trigger = null,
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [Mekka2] Repair Bot (*) - COST:1 [ATK:0/HP:3]
			// - Race: mechanical, Fac: alliance, Set: hof, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("Mekka2", new CardDef(new Power
			{
				// TODO [Mekka2] Repair Bot && Test: Repair Bot_Mekka2
				//PowerTask = null,
				//Trigger = null,
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [Mekka3] Emboldener 3000 (*) - COST:1 [ATK:0/HP:4]
			// - Race: mechanical, Fac: alliance, Set: hof, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("Mekka3", new CardDef(new Power
			{
				// TODO [Mekka3] Emboldener 3000 && Test: Emboldener 3000_Mekka3
				InfoCardId = "Mekka3e",
				//PowerTask = null,
				//Trigger = null,
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [Mekka4] Poultryizer (*) - COST:1 [ATK:0/HP:3]
			// - Race: mechanical, Fac: alliance, Set: hof, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("Mekka4", new CardDef(new Power
			{
				// TODO [Mekka4] Poultryizer && Test: Poultryizer_Mekka4
				InfoCardId = "Mekka4e",
				//PowerTask = null,
				//Trigger = null,
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [Mekka4t] Chicken (*) - COST:0 [ATK:1/HP:1]
			// - Race: beast, Set: hof,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("Mekka4t", new CardDef(new Power
			{
				// TODO [Mekka4t] Chicken && Test: Chicken_Mekka4t
				//PowerTask = null,
				//Trigger = null,
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [PRO_001at] Murloc (*) - COST:0 [ATK:1/HP:1]
			// - Race: murloc, Set: hof,
			// --------------------------------------------------------
			cards.Add("PRO_001at", new CardDef(new Power
			{
				// TODO [PRO_001at] Murloc && Test: Murloc_PRO_001at
				//PowerTask = null,
				//Trigger = null,
			}));

			// ---------------------------------------- SPELL - NEUTRAL
			// [PRO_001a] I Am Murloc (*) - COST:4
			// - Set: hof,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_NUM_MINION_SLOTS = 1
			// --------------------------------------------------------
			cards.Add("PRO_001a", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_NUM_MINION_SLOTS,1}}, new Power
			{
				// TODO [PRO_001a] I Am Murloc && Test: I Am Murloc_PRO_001a
				//PowerTask = null,
				//Trigger = null,
			}));

			// ---------------------------------------- SPELL - NEUTRAL
			// [PRO_001b] Rogues Do It... (*) - COST:4
			// - Set: hof,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_TARGET_TO_PLAY = 0
			// --------------------------------------------------------
			cards.Add("PRO_001b", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_TARGET_TO_PLAY,0}}, new Power
			{
				// TODO [PRO_001b] Rogues Do It... && Test: Rogues Do It..._PRO_001b
				//PowerTask = null,
				//Trigger = null,
			}));

			// ---------------------------------------- SPELL - NEUTRAL
			// [PRO_001c] Power of the Horde (*) - COST:4
			// - Set: hof,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// Entourage: CS2_121, EX1_021, EX1_023, EX1_110, EX1_390, CS2_179
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_NUM_MINION_SLOTS = 1
			// --------------------------------------------------------
			cards.Add("PRO_001c", new CardDef(new[] {"CS2_121","EX1_021","EX1_023","EX1_110","EX1_390","CS2_179"}, new Dictionary<PlayReq, int>() {{PlayReq.REQ_NUM_MINION_SLOTS,1}}, new Power
			{
				// TODO [PRO_001c] Power of the Horde && Test: Power of the Horde_PRO_001c
				//PowerTask = null,
				//Trigger = null,
			}));

		}

		public static void AddAll(Dictionary<string, CardDef> cards)
		{
			Druid(cards);
			Mage(cards);
			MageNonCollect(cards);
			Paladin(cards);
			Priest(cards);
			Rogue(cards);
			RogueNonCollect(cards);
			Shaman(cards);
			Warlock(cards);
			WarlockNonCollect(cards);
			Neutral(cards);
			NeutralNonCollect(cards);
		}
	}
}
