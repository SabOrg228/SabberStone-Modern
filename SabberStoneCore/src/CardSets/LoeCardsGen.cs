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
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Auras;
using SabberStoneCore.Enchants;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enums;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;

// ReSharper disable RedundantEmptyObjectOrCollectionInitializer

namespace SabberStoneCore.CardSets
{
	public class LoeCardsGen
	{
		private static void Druid(IDictionary<string, CardDef> cards)
		{
			// ----------------------------------------- MINION - DRUID
			// [LOE_050] Mounted Raptor - COST:3 [ATK:3/HP:2]
			// - Race: beast, Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - DEATHRATTLE = 1
			// --------------------------------------------------------
			cards.Add("LOE_050", new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.SummonRandomMinion(GameTag.COST, 1)
			}));

			// ----------------------------------------- MINION - DRUID
			// [LOE_051] Jungle Moonkin - COST:4 [ATK:4/HP:4]
			// - Race: beast, Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - SPELLPOWER = 2
			// --------------------------------------------------------
			cards.Add("LOE_051", new CardDef(new Power
			{
				Aura = new Aura(AuraType.OPPONENT, new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 2))
			}));

			// ------------------------------------------ SPELL - DRUID
			// [LOE_115] Raven Idol - COST:1
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - DISCOVER = 1
			// - CHOOSE_ONE = 1
			// - USE_DISCOVER_VISUALS = 1
			// --------------------------------------------------------
			cards.Add("LOE_115",
				//CHOOSE_ONE
				new CardDef());

		}

		private static void DruidNonCollect(IDictionary<string, CardDef> cards)
		{
			// ------------------------------------------ SPELL - DRUID
			// [LOE_115a] Break Free (*) - COST:1
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - DISCOVER = 1
			// - USE_DISCOVER_VISUALS = 1
			// --------------------------------------------------------
			cards.Add("LOE_115a", new CardDef(new Power
			{
				PowerTask = new DiscoverTask(DiscoverType.MINION),
			}));

			// ------------------------------------------ SPELL - DRUID
			// [LOE_115b] Awakened (*) - COST:1
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - DISCOVER = 1
			// - USE_DISCOVER_VISUALS = 1
			// --------------------------------------------------------
			cards.Add("LOE_115b", new CardDef(new Power
			{
				PowerTask = new DiscoverTask(DiscoverType.SPELL),
			}));

		}

		private static void Hunter(IDictionary<string, CardDef> cards)
		{
			// ---------------------------------------- MINION - HUNTER
			// [LOE_020] Desert Camel - COST:3 [ATK:2/HP:4]
			// - Race: beast, Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("LOE_020", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.IsNotBoardFull),
					new FlagTask(true, ComplexTask.Create(
						new IncludeTask(EntityType.DECK),
						new FilterStackTask(SelfCondition.IsTagValue(GameTag.COST, 1), SelfCondition.IsMinion),
						new RandomTask(1, EntityType.STACK),
						new RemoveFromDeck(EntityType.STACK),
						new SummonTask())),
					new ConditionTask(EntityType.SOURCE, SelfCondition.IsOpNotBoardFull),
					new FlagTask(true, ComplexTask.Create(
						new IncludeTask(EntityType.OP_DECK),
						new FilterStackTask(SelfCondition.IsTagValue(GameTag.COST, 1), SelfCondition.IsMinion),
						new RandomTask(1, EntityType.STACK),
						new RemoveFromDeck(EntityType.STACK),
						new SummonOpTask())))
			}));

			// ----------------------------------------- SPELL - HUNTER
			// [LOE_021] Dart Trap - COST:2
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - SECRET = 1
			// --------------------------------------------------------
			cards.Add("LOE_021", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.INSPIRE)
				{
					EitherTurn = true,
					SingleTask = ComplexTask.Secret(ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 5, true))
				}
			}));

			// ----------------------------------------- SPELL - HUNTER
			// [LOE_105] Explorer's Hat - COST:2
			// - Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_TARGET_TO_PLAY = 0
			// - REQ_MINION_TARGET = 0
			// --------------------------------------------------------
			// RefTag:
			// - DEATHRATTLE = 1
			// --------------------------------------------------------
			cards.Add("LOE_105", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_TARGET_TO_PLAY,0},{PlayReq.REQ_MINION_TARGET,0}}, new Power
			{
				PowerTask = new AddEnchantmentTask("LOE_105e", EntityType.TARGET)
			}));

		}

		private static void HunterNonCollect(IDictionary<string, CardDef> cards)
		{
			// ----------------------------------- ENCHANTMENT - HUNTER
			// [LOE_105e] Explorer's Hat (*) - COST:0
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_105e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1)),
				DeathrattleTask = new AddCardTo("LOE_105", EntityType.HAND)
			}));

		}

		private static void Mage(IDictionary<string, CardDef> cards)
		{
			// ------------------------------------------ MINION - MAGE
			// [LOE_003] Ethereal Conjurer - COST:5 [ATK:6/HP:3]
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// - DISCOVER = 1
			// - USE_DISCOVER_VISUALS = 1
			// --------------------------------------------------------
			cards.Add("LOE_003", new CardDef(new Power
			{
				PowerTask = new DiscoverTask(DiscoverType.SPELL)
			}));

			// ------------------------------------------ MINION - MAGE
			// [LOE_119] Animated Armor - COST:4 [ATK:4/HP:4]
			// - Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			// [LOE_119] -> LegacyStubsCardsGen

			// ------------------------------------------- SPELL - MAGE
			// [LOE_002] Forgotten Torch - COST:3
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_TARGET_TO_PLAY = 0
			// --------------------------------------------------------
			cards.Add("LOE_002", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_TARGET_TO_PLAY,0}}, new Power
			{
				PowerTask = ComplexTask.Create(
						new DamageTask(3, EntityType.TARGET, true),
						new AddCardTo("LOE_002t", EntityType.DECK)),
			}));

		}

		private static void MageNonCollect(IDictionary<string, CardDef> cards)
		{
			// ------------------------------------------- SPELL - MAGE
			// [LOE_002t] Roaring Torch (*) - COST:3
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_TARGET_TO_PLAY = 0
			// --------------------------------------------------------
			cards.Add("LOE_002t", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_TARGET_TO_PLAY,0}}, new Power
			{
				PowerTask = new DamageTask(6, EntityType.TARGET, true),
			}));

		}

		private static void Paladin(IDictionary<string, CardDef> cards)
		{
			// --------------------------------------- MINION - PALADIN
			// [LOE_017] Keeper of Uldaman - COST:4 [ATK:3/HP:4]
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_TARGET_IF_AVAILABLE = 0
			// - REQ_MINION_TARGET = 0
			// --------------------------------------------------------
			cards.Add("LOE_017", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_TARGET_IF_AVAILABLE,0},{PlayReq.REQ_MINION_TARGET,0}}, new Power
			{
				PowerTask = new AddEnchantmentTask("LOE_017e", EntityType.TARGET)
			}));

			// ---------------------------------------- SPELL - PALADIN
			// [LOE_026] Anyfin Can Happen - COST:10
			// - Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_026", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
						new IncludeTask(EntityType.GRAVEYARD),
						new FilterStackTask(SelfCondition.IsMinion, SelfCondition.IsRace(Race.MURLOC)),
						new RandomTask(7, EntityType.STACK),
						//new CopyTask(EntityType.STACK, 1),
						new SummonCopyTask(EntityType.STACK))
			}));

			// ---------------------------------------- SPELL - PALADIN
			// [LOE_027] Sacred Trial - COST:1
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - SECRET = 1
			// --------------------------------------------------------
			cards.Add("LOE_027", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					SingleTask = ComplexTask.Create(
						new ConditionTask(EntityType.SOURCE, SelfCondition.IsOpBoardCount(4, RelaSign.GEQ)),
						new FlagTask(true, ComplexTask.Secret(new DestroyTask(EntityType.TARGET))))
				}
			}));

		}

		private static void PaladinNonCollect(IDictionary<string, CardDef> cards)
		{
			// ---------------------------------- ENCHANTMENT - PALADIN
			// [LOE_017e] Watched (*) - COST:0
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_017e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetAttackHealth(3))
			}));

		}

		private static void Priest(IDictionary<string, CardDef> cards)
		{
			// ---------------------------------------- MINION - PRIEST
			// [LOE_006] Museum Curator - COST:2 [ATK:1/HP:2]
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// - DISCOVER = 1
			// - USE_DISCOVER_VISUALS = 1
			// --------------------------------------------------------
			// RefTag:
			// - DEATHRATTLE = 1
			// --------------------------------------------------------
			cards.Add("LOE_006", new CardDef(new Power
			{
				PowerTask = new DiscoverTask(
					DiscoverType.DEATHRATTLE,
					new ApplyEffectTask(EntityType.TARGET, Effects.ReduceCost(1)))
			}));

			// ----------------------------------------- SPELL - PRIEST
			// [LOE_104] Entomb - COST:6
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_TARGET_TO_PLAY = 0
			// - REQ_MINION_TARGET = 0
			// - REQ_ENEMY_TARGET = 0
			// --------------------------------------------------------
			cards.Add("LOE_104", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_TARGET_TO_PLAY,0},{PlayReq.REQ_MINION_TARGET,0},{PlayReq.REQ_ENEMY_TARGET,0}}, new Power
			{
				PowerTask = new MoveToDeck(EntityType.TARGET)
			}));

			// ----------------------------------------- SPELL - PRIEST
			// [LOE_111] Excavated Evil - COST:5
			// - Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_111", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
						new DamageTask(3, EntityType.ALLMINIONS, true),
						new AddCardTo("LOE_111", EntityType.OP_DECK)),
			}));

		}

		private static void Rogue(IDictionary<string, CardDef> cards)
		{
			// ----------------------------------------- MINION - ROGUE
			// [LOE_010] Pit Snake - COST:1 [ATK:2/HP:1]
			// - Race: beast, Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - POISONOUS = 1
			// --------------------------------------------------------
			cards.Add("LOE_010", new CardDef());

			// ----------------------------------------- MINION - ROGUE
			// [LOE_012] Tomb Pillager - COST:4 [ATK:5/HP:4]
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - DEATHRATTLE = 1
			// --------------------------------------------------------
			cards.Add("LOE_012", new CardDef(new Power
			{
				DeathrattleTask = new AddCardTo("GAME_005", EntityType.HAND),
			}));

			// ----------------------------------------- MINION - ROGUE
			// [LOE_019] Unearthed Raptor - COST:3 [ATK:3/HP:4]
			// - Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_TARGET_IF_AVAILABLE = 0
			// - REQ_FRIENDLY_TARGET = 0
			// - REQ_TARGET_WITH_DEATHRATTLE = 0
			// --------------------------------------------------------
			// RefTag:
			// - DEATHRATTLE = 1
			// --------------------------------------------------------
			cards.Add("LOE_019", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_TARGET_IF_AVAILABLE,0},{PlayReq.REQ_FRIENDLY_TARGET,0},{PlayReq.REQ_TARGET_WITH_DEATHRATTLE,0}}, new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (target == null || !target.HasDeathrattle) return;
					IPlayable raptor = (IPlayable)source;
					Card wrapper = Cards.FromId("LOE_019e");
					if (target is Minion minion && !minion.IsSilenced && target.Power?.DeathrattleTask != null)
					{
						Enchantment copy = Enchantment.GetInstance(controller, raptor, raptor, wrapper);
						copy.CapturedDeathrattleCard = target.Card;
						copy.CapturedCard = target.Card;
					}
					if (target.AppliedEnchantments == null) return;
					foreach (Enchantment original in target.AppliedEnchantments.ToArray())
					{
						if (original.Power?.DeathrattleTask == null) continue;
						Enchantment copy = Enchantment.GetInstance(controller, raptor, raptor, wrapper,
							original.ScriptTag1, original.ScriptTag2);
						copy.CapturedDeathrattleCard = ActivateCapturedDeathrattleTask.GetDeathrattleCard(original);
						copy.CapturedCard = original.CapturedCard ?? target.Card;
					}
				})
			}));

		}

		private static void RogueNonCollect(IDictionary<string, CardDef> cards)
		{
			// ------------------------------------ ENCHANTMENT - ROGUE
			// [LOE_019e] Unearthed Raptor (*) - COST:0
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_019e", new CardDef(new Power
			{
				//DeathrattleTask = ComplexTask.Create(
				//	new IncludeTask(EntityType.SOURCE),
				//	new IncludeTask(EntityType.TARGET, null, true),
				//	new FuncPlayablesTask(p =>
				//	{
				//		p[0].Game.IdEntityDic[p[1][GameTag.TAG_SCRIPT_DATA_NUM_1]].ActivateTask(PowerActivation.DEATHRATTLE, null, 0, p[0]);
				//		return null;
				//	}))
				DeathrattleTask = ActivateCapturedDeathrattleTask.Task
			}));

		}

		private static void Shaman(IDictionary<string, CardDef> cards)
		{
			// ---------------------------------------- MINION - SHAMAN
			// [LOE_016] Rumbling Elemental - COST:4 [ATK:2/HP:6]
			// - Race: elemental, Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// RefTag:
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("LOE_016", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsBattlecryMinion,
					SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 2)
				}
			}));

			// ---------------------------------------- MINION - SHAMAN
			// [LOE_018] Tunnel Trogg - COST:1 [ATK:1/HP:3]
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// RefTag:
			// - OVERLOAD = 1
			// --------------------------------------------------------
			cards.Add("LOE_018", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PLAY_CARD)
				{
					Condition = SelfCondition.IsOverloadCard,
					SingleTask = ComplexTask.Create(
						new GetGameTagTask(GameTag.OVERLOAD, EntityType.TARGET),
						new AddEnchantmentTask("LOE_018e", EntityType.SOURCE, true))
				}
			}));

			// ----------------------------------------- SPELL - SHAMAN
			// [LOE_113] Everyfin is Awesome - COST:7
			// - Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_113", new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.BoardZone.GetAll(q => q.IsRace(Race.MURLOC)).Length),
				PowerTask = new AddEnchantmentTask("LOE_113e", EntityType.ALLMINIONS)
			}));

		}

		private static void ShamanNonCollect(IDictionary<string, CardDef> cards)
		{
			// ----------------------------------- ENCHANTMENT - SHAMAN
			// [LOE_018e] Trogg No Stupid (*) - COST:0
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_018e", new CardDef(new Power
			{
				// TODO: revise this
				Enchant = Enchants.Enchants.AddAttackScriptTag
			}));

		}

		private static void Warlock(IDictionary<string, CardDef> cards)
		{
			// --------------------------------------- MINION - WARLOCK
			// [LOE_023] Dark Peddler - COST:2 [ATK:2/HP:2]
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// - DISCOVER = 1
			// - USE_DISCOVER_VISUALS = 1
			// --------------------------------------------------------
			// [LOE_023] -> LegacyStubsCardsGen

			// --------------------------------------- MINION - WARLOCK
			// [LOE_116] Reliquary Seeker - COST:1 [ATK:1/HP:1]
			// - Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("LOE_116", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.IsBoardFull),
					new FlagTask(true, new AddEnchantmentTask("LOE_009e", EntityType.SOURCE)))
			}));

			// ---------------------------------------- SPELL - WARLOCK
			// [LOE_007] Curse of Rafaam - COST:2
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_007", new CardDef(new Power
			{
				PowerTask = new AddCardTo("LOE_007t", EntityType.OP_HAND)
			}));

		}

		private static void WarlockNonCollect(IDictionary<string, CardDef> cards)
		{
			// ---------------------------------- ENCHANTMENT - WARLOCK
			// [LOE_009e] Sinister Power (*) - COST:0
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_009e", new CardDef(new Power
			{
				Enchant = Enchants.Enchants.GetAutoEnchantFromText("LOE_009e")
			}));

			// ---------------------------------------- SPELL - WARLOCK
			// [LOE_007t] Cursed! (*) - COST:2
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - ImmuneToSpellpower = 1
			// - EVIL_GLOW = 1
			// --------------------------------------------------------
			cards.Add("LOE_007t", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerActivation = TriggerActivation.HAND,
					SingleTask = new DamageTask(2, EntityType.HERO)
				}
			}));

		}

		private static void Warrior(IDictionary<string, CardDef> cards)
		{
			// --------------------------------------- MINION - WARRIOR
			// [LOE_009] Obsidian Destroyer - COST:7 [ATK:7/HP:7]
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// RefTag:
			// - TAUNT = 1
			// --------------------------------------------------------
			// [LOE_009] -> LegacyStubsCardsGen

			// --------------------------------------- MINION - WARRIOR
			// [LOE_022] Fierce Monkey - COST:3 [ATK:3/HP:4]
			// - Race: beast, Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - TAUNT = 1
			// --------------------------------------------------------
			cards.Add("LOE_022", new CardDef());

			// --------------------------------------- WEAPON - WARRIOR
			// [LOE_118] Cursed Blade - COST:1 [ATK:2/HP:0]
			// - Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - DURABILITY = 3
			// --------------------------------------------------------
			cards.Add("LOE_118", new CardDef(new Power
			{
				// TODO [LOE_118] Cursed Blade && Test: Cursed Blade_LOE_118
				InfoCardId = "LOE_118e",
				//PowerTask = null,
				//Trigger = null,
			}));

		}

		private static void WarriorNonCollect(IDictionary<string, CardDef> cards)
		{
			// ---------------------------------- ENCHANTMENT - WARRIOR
			// [LOE_118e] Cursed Blade (*) - COST:0
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_118e", new CardDef(new Power
			{
				// TODO [LOE_118e] Cursed Blade && Test: Cursed Blade_LOE_118e
				//PowerTask = null,
				//Trigger = null,
			}));

			// --------------------------------------- MINION - WARRIOR
			// [LOE_009t] Scarab (*) - COST:1 [ATK:1/HP:1]
			// - Race: beast, Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - TAUNT = 1
			// --------------------------------------------------------
			cards.Add("LOE_009t", new CardDef(new Power
			{
				// TODO [LOE_009t] Scarab && Test: Scarab_LOE_009t
				//PowerTask = null,
				//Trigger = null,
			}));

		}

		private static void Neutral(IDictionary<string, CardDef> cards)
		{
			// [LOEA10_3] Murloc Tinyfin - COST:0 [ATK:1/HP:1] (vanilla minion)
			cards.Add("LOEA10_3", new CardDef());

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_011] Reno Jackson - COST:6 [ATK:4/HP:6]
			// - Set: loe, Rarity: legendary
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - ELITE = 1
			// - BATTLECRY = 1
			// - AFFECTED_BY_HEALING_DOES_DAMAGE = 1
			// --------------------------------------------------------
			cards.Add("LOE_011", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.IsNoDupeInDeck),
					new FlagTask(true, new HealFullTask(EntityType.HERO)))
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_029] Jeweled Scarab - COST:2 [ATK:1/HP:1]
			// - Race: beast, Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// - DISCOVER = 1
			// - USE_DISCOVER_VISUALS = 1
			// --------------------------------------------------------
			// [LOE_029] -> LegacyStubsCardsGen

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_038] Naga Sea Witch - COST:8 [ATK:5/HP:5]
			// - Set: loe, Rarity: epic
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - AURA = 1
			// --------------------------------------------------------
			cards.Add("LOE_038", new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.SetCost(5))
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_039] Gorillabot A-3 - COST:4 [ATK:3/HP:4]
			// - Race: mechanical, Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// - DISCOVER = 1
			// - USE_DISCOVER_VISUALS = 1
			// --------------------------------------------------------
			cards.Add("LOE_039", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, new SelfCondition(p => p.Controller.BoardZone.Any(q => q != p && q.IsRace(Race.MECHANICAL)))),
					new FlagTask(true, new DiscoverTask(DiscoverType.MECHANICAL)))
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_046] Huge Toad - COST:2 [ATK:3/HP:2]
			// - Race: beast, Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - DEATHRATTLE = 1
			// --------------------------------------------------------
			// [LOE_046] -> LegacyStubsCardsGen

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_047] Tomb Spider - COST:4 [ATK:3/HP:3]
			// - Race: beast, Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// - DISCOVER = 1
			// - USE_DISCOVER_VISUALS = 1
			// --------------------------------------------------------
			// [LOE_047] -> LegacyStubsCardsGen

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_053] Djinni of Zephyrs - COST:5 [ATK:4/HP:6]
			// - Race: elemental, Set: loe, Rarity: epic
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - 1059 = 1
			// --------------------------------------------------------
			// [LOE_053] -> LegacyStubsCardsGen

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_061] Anubisath Sentinel - COST:5 [ATK:4/HP:4]
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - DEATHRATTLE = 1
			// --------------------------------------------------------
			cards.Add("LOE_061", new CardDef(new Power
			{
				// TODO [LOE_061] Anubisath Sentinel && Test: Anubisath Sentinel_LOE_061
				InfoCardId = "LOE_061e",
				//PowerTask = null,
				//Trigger = null,
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_073] Fossilized Devilsaur - COST:8 [ATK:8/HP:8]
			// - Set: loe, Rarity: common
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// --------------------------------------------------------
			// RefTag:
			// - TAUNT = 1
			// --------------------------------------------------------
			cards.Add("LOE_073", new CardDef(new Power
			{
				// TODO [LOE_073] Fossilized Devilsaur && Test: Fossilized Devilsaur_LOE_073
				InfoCardId = "LOE_073e",
				//PowerTask = null,
				//Trigger = null,
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_076] Sir Finley Mrrgglton - COST:1 [ATK:1/HP:3]
			// - Race: murloc, Set: loe, Rarity: legendary
			// --------------------------------------------------------
			// --------------------------------------------------------
			// Entourage: DS1h_292, CS2_056, CS2_101, CS1h_001, CS2_049, CS2_102, CS2_083b, CS2_034, CS2_017
			// --------------------------------------------------------
			// GameTag:
			// - ELITE = 1
			// - BATTLECRY = 1
			// - DISCOVER = 1
			// - USE_DISCOVER_VISUALS = 1
			// --------------------------------------------------------
			cards.Add("LOE_076", new CardDef(new[] {"DS1h_292","CS2_056","CS2_101","CS1h_001","CS2_049","CS2_102","CS2_083b","CS2_034","CS2_017"}, new Power
			{
				PowerTask = new DiscoverTask(DiscoverType.BASIC_HEROPOWERS)
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_077] Brann Bronzebeard - COST:3 [ATK:2/HP:4]
			// - Set: loe, Rarity: legendary
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - ELITE = 1
			// - AURA = 1
			// - 1429 = 58400
			// - TECH_LEVEL = 5
			// - IS_BACON_POOL_MINION = 1
			// --------------------------------------------------------
			// RefTag:
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("LOE_077", new CardDef(new Power
			{
				Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.EXTRA_BATTLECRIES_BASE, EffectOperator.SET, 1))
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_079] Elise Starseeker - COST:4 [ATK:3/HP:5]
			// - Set: loe, Rarity: legendary
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - ELITE = 1
			// - BATTLECRY = 1
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_FRIENDLY_TARGET = 0
			// - REQ_MINION_TARGET = 0
			// --------------------------------------------------------
			cards.Add("LOE_079", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_FRIENDLY_TARGET,0},{PlayReq.REQ_MINION_TARGET,0}}, new Power
			{
				PowerTask = new AddCardTo("LOE_019t", EntityType.DECK)
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_086] Summoning Stone - COST:5 [ATK:0/HP:6]
			// - Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_086", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = ComplexTask.Create(
						new GetGameTagTask(GameTag.TAG_LAST_KNOWN_COST_IN_HAND, EntityType.TARGET),
						new RandomMinionNumberTask(GameTag.COST),
						new SummonTask())
				}
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_089] Wobbling Runts - COST:6 [ATK:2/HP:6]
			// - Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - DEATHRATTLE = 1
			// --------------------------------------------------------
			cards.Add("LOE_089", new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
							new SummonTask("LOE_089t", SummonSide.DEATHRATTLE),
							new SummonTask("LOE_089t2", SummonSide.DEATHRATTLE),
							new SummonTask("LOE_089t3", SummonSide.DEATHRATTLE))
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_092] Arch-Thief Rafaam - COST:9 [ATK:7/HP:8]
			// - Set: loe, Rarity: legendary
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - ELITE = 1
			// - BATTLECRY = 1
			// - DISCOVER = 1
			// - USE_DISCOVER_VISUALS = 1
			// --------------------------------------------------------
			// [LOE_092] -> LegacyStubsCardsGen

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_107] Eerie Statue - COST:4 [ATK:7/HP:7]
			// - Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_107", new CardDef(new Power
			{
				// TODO [LOE_107] Eerie Statue && Test: Eerie Statue_LOE_107
				//PowerTask = null,
				//Trigger = null,
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_110] Ancient Shade - COST:4 [ATK:7/HP:4]
			// - Set: loe, Rarity: rare
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("LOE_110", new CardDef(new Power
			{
				PowerTask = new AddCardTo("LOE_110t", EntityType.DECK)
			}));

		}

		private static void NeutralNonCollect(IDictionary<string, CardDef> cards)
		{
			// ---------------------------------- ENCHANTMENT - NEUTRAL
			// [LOE_030e] Hollow (*) - COST:0
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_030e", new CardDef(new Power
			{
				// TODO [LOE_030e] Hollow && Test: Hollow_LOE_030e
				//PowerTask = null,
				//Trigger = null,
			}));

			// ---------------------------------- ENCHANTMENT - NEUTRAL
			// [LOE_038e] Seawitching (*) - COST:0
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_038e", new CardDef(new Power
			{
				// TODO [LOE_038e] Seawitching && Test: Seawitching_LOE_038e
				//Enchant = Enchants.Enchants.GetAutoEnchantFromText("LOE_038e")
			}));

			// ---------------------------------- ENCHANTMENT - NEUTRAL
			// [LOE_061e] Power of the Titans (*) - COST:0
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_061e", new CardDef(new Power
			{
				Enchant = Enchants.Enchants.GetAutoEnchantFromText("LOE_061e")
			}));

			// ---------------------------------- ENCHANTMENT - NEUTRAL
			// [LOE_073e] Fossilized (*) - COST:0
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_073e", new CardDef(new Power
			{
				Enchant = Enchants.Enchants.GetAutoEnchantFromText("LOE_073e")
			}));

			// ---------------------------------- ENCHANTMENT - NEUTRAL
			// [LOE_077e] Bronzebeard Battlecry (*) - COST:0
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_077e", new CardDef(new Power
			{
				// TODO [LOE_077e] Bronzebeard Battlecry && Test: Bronzebeard Battlecry_LOE_077e
				//Enchant = Enchants.Enchants.GetAutoEnchantFromText("LOE_077e")
			}));

			// ---------------------------------- ENCHANTMENT - NEUTRAL
			// [LOE_113e] Mrglllraawrrrglrur! (*) - COST:0
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_113e", new CardDef(new Power
			{
				Enchant = Enchants.Enchants.GetAutoEnchantFromText("LOE_113e")
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_016t] Rock (*) - COST:1 [ATK:0/HP:6]
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - TAUNT = 1
			// --------------------------------------------------------
			cards.Add("LOE_016t", new CardDef());

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_019t2] Golden Monkey (*) - COST:4 [ATK:6/HP:6]
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - TAUNT = 1
			// - BATTLECRY = 1
			// --------------------------------------------------------
			cards.Add("LOE_019t2", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ChangeEntityTask(EntityType.HAND, CardType.MINION, CardClass.INVALID, Rarity.LEGENDARY),
					new ChangeEntityTask(EntityType.DECK, CardType.MINION, CardClass.INVALID, Rarity.LEGENDARY))
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_024t] Rolling Boulder (*) - COST:4 [ATK:0/HP:4]
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_024t", new CardDef(new Power
			{
				// TODO [LOE_024t] Rolling Boulder && Test: Rolling Boulder_LOE_024t
				//PowerTask = null,
				//Trigger = null,
			}));

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_089t] Rascally Runt (*) - COST:2 [ATK:2/HP:2]
			// - Set: loe,
			// --------------------------------------------------------
			cards.Add("LOE_089t", new CardDef());

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_089t2] Wily Runt (*) - COST:2 [ATK:2/HP:2]
			// - Set: loe,
			// --------------------------------------------------------
			cards.Add("LOE_089t2", new CardDef());

			// --------------------------------------- MINION - NEUTRAL
			// [LOE_089t3] Grumbly Runt (*) - COST:2 [ATK:2/HP:2]
			// - Set: loe,
			// --------------------------------------------------------
			cards.Add("LOE_089t3", new CardDef());

			// ---------------------------------------- SPELL - NEUTRAL
			// [LOE_008] Eye of Hakkar (*) - COST:1
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// PlayReq:
			// - REQ_MINION_TARGET = 0
			// --------------------------------------------------------
			cards.Add("LOE_008", new CardDef(new Dictionary<PlayReq, int>() {{PlayReq.REQ_MINION_TARGET,0}}, new Power
			{
				// TODO [LOE_008] Eye of Hakkar && Test: Eye of Hakkar_LOE_008
				//PowerTask = null,
				//Trigger = null,
			}));

			// ---------------------------------------- SPELL - NEUTRAL
			// [LOE_008H] Eye of Hakkar (*) - COST:1
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_008H", new CardDef(new Power
			{
				// TODO [LOE_008H] Eye of Hakkar && Test: Eye of Hakkar_LOE_008H
				//PowerTask = null,
				//Trigger = null,
			}));

			// ---------------------------------------- SPELL - NEUTRAL
			// [LOE_019t] Map to the Golden Monkey (*) - COST:2
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			cards.Add("LOE_019t", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new AddCardTo("LOE_019t2", EntityType.DECK),
					new DrawTask())
			}));

			// ---------------------------------------- SPELL - NEUTRAL
			// [LOE_110t] Ancient Curse (*) - COST:4
			// - Set: loe,
			// --------------------------------------------------------
			// --------------------------------------------------------
			// GameTag:
			// - ImmuneToSpellpower = 1
			// - TOPDECK = 1
			// --------------------------------------------------------
			// RefTag:
			// - CASTSWHENDRAWN = 1
			// --------------------------------------------------------
			cards.Add("LOE_110t", new CardDef(new Power
			{
				TopdeckTask = ComplexTask.Create(
					new DamageTask(7, EntityType.HERO),
					new DrawTask()),
				PowerTask = ComplexTask.Create(
					new DamageTask(7, EntityType.HERO),
					new DrawTask())
			}));

		}

		public static void AddAll(Dictionary<string, CardDef> cards)
		{
			Druid(cards);
			DruidNonCollect(cards);
			Hunter(cards);
			HunterNonCollect(cards);
			Mage(cards);
			MageNonCollect(cards);
			Paladin(cards);
			PaladinNonCollect(cards);
			Priest(cards);
			Rogue(cards);
			RogueNonCollect(cards);
			Shaman(cards);
			ShamanNonCollect(cards);
			Warlock(cards);
			WarlockNonCollect(cards);
			Warrior(cards);
			WarriorNonCollect(cards);
			Neutral(cards);
			NeutralNonCollect(cards);
		}
	}
}
