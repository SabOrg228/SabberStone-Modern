// Hearthstone game data © Blizzard Entertainment. All rights reserved.
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU Affero General Public License for more details.
//
using System.Collections.Generic;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	public static class ScholomanceCardsGen
	{
		internal static Card[] GetCardMetadata()
		{
			return new[]
			{
				CreateCard("SCH_120", 59619,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_120", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_120", "CARDTEXT", "XML255+strip-x+newline-space")),
					new Tag(GameTag.HEALTH, 6),
					new Tag(GameTag.ATK, 2),
					new Tag(GameTag.COST, 4),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.TAUNT, 1),
					new Tag(GameTag.CLASS, (int)CardClass.PRIEST),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.EPIC),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.SPELLBURST, 1)),
				CreateCard("SCH_231", 58972,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_231", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_231", "CARDTEXT", "XML255+underscore-nbsp+collapse-ws")),
					new Tag(GameTag.HEALTH, 2),
					new Tag(GameTag.ATK, 1),
					new Tag(GameTag.COST, 1),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.COMMON),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.SPELLBURST, 1)),
				CreateCard("SCH_232", 58973,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_232", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_232", "CARDTEXT", "XML255")),
					new Tag(GameTag.HEALTH, 6),
					new Tag(GameTag.ATK, 3),
					new Tag(GameTag.COST, 4),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.COMMON),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.SPELLBURST, 1)),
				CreateCard("SCH_236", 58977,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_236", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_236", "CARDTEXT", "XML255")),
					new Tag(GameTag.HEALTH, 3),
					new Tag(GameTag.ATK, 2),
					new Tag(GameTag.COST, 2),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.CLASS, (int)CardClass.SHAMAN),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.RARE),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.SPELLBURST, 1)),
				CreateCard("SCH_239", 58980,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_239", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_239", "CARDTEXT", "XML255")),
					new Tag(GameTag.HEALTH, 5),
					new Tag(GameTag.ATK, 3),
					new Tag(GameTag.COST, 4),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.CLASS, (int)CardClass.HUNTER),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.EPIC),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.SPELLBURST, 1)),
				CreateCard("SCH_241", 59000,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_241", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, "<b>Spellburst:</b> Deal 4 damage randomly split among all enemy minions."),
					new Tag(GameTag.HEALTH, 4),
					new Tag(GameTag.ATK, 3),
					new Tag(GameTag.COST, 3),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.CLASS, (int)CardClass.MAGE),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.COMMON),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.SPELLBURST, 1)),
				CreateCard("SCH_313", 59036,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_313", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_313", "CARDTEXT", "XML255")),
					new Tag(GameTag.HEALTH, 5),
					new Tag(GameTag.ATK, 2),
					new Tag(GameTag.COST, 4),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.COMMON),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.SPELLBURST, 1)),
				CreateCard("SCH_532", 59594,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_532", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_532", "CARDTEXT", "XML255+newline-space")),
					new Tag(GameTag.HEALTH, 2),
					new Tag(GameTag.ATK, 4),
					new Tag(GameTag.COST, 3),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.DIVINE_SHIELD, 1),
					new Tag(GameTag.CLASS, (int)CardClass.PALADIN),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.RARE),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.SPELLBURST, 1)),
				CreateCard("SCH_614", 59555,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_614", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_614", "CARDTEXT", "XML255")),
					new Tag(GameTag.HEALTH, 4),
					new Tag(GameTag.ATK, 5),
					new Tag(GameTag.COST, 6),
					new Tag(GameTag.ELITE, 1),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.CLASS, (int)CardClass.DRUID),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.LEGENDARY),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.SPELLBURST, 1)),
				CreateCard("SCH_242", 59001,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_242", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_242", "CARDTEXT", "XML255")),
					new Tag(GameTag.HEALTH, 1),
					new Tag(GameTag.ATK, 1),
					new Tag(GameTag.COST, 2),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.CLASS, (int)CardClass.DRUID),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.COMMON),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.SPELLBURST, 1)),
				CreateCard("SCH_243", 59002,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_243", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, "<b>Spellburst:</b> Summon two 1/3 Mana Wyrms."),
					new Tag(GameTag.HEALTH, 5),
					new Tag(GameTag.ATK, 3),
					new Tag(GameTag.COST, 4),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.CLASS, (int)CardClass.MAGE),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.RARE),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.SPELLBURST, 1)),
				CreateCard("SCH_248", 59039,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_248", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, "<b>Battlecry:</b> Deal 1 damage to a minion. <b>Spellburst:</b> Return this to your hand."),
					new Tag(GameTag.HEALTH, 1),
					new Tag(GameTag.ATK, 1),
					new Tag(GameTag.COST, 1),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
					new Tag(GameTag.RARITY, (int)Rarity.COMMON),
					new Tag(GameTag.COLLECTIBLE, 1),
					new Tag(GameTag.BATTLECRY, 1),
					new Tag(GameTag.SPELLBURST, 1)),
				CreateCard("SCH_231e", 58982,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_231e", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_231e", "CARDTEXT", "XML255")),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)),
				CreateCard("SCH_232e", 58983,
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("SCH_232e", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("SCH_232e", "CARDTEXT", "XML255")),
					new Tag(GameTag.CARD_SET, 1443),
					new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
					new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT))
			};
		}

		private static Card CreateCard(string id, int dbfId, params Tag[] tags)
		{
			return new Card(id, dbfId, tags, new Dictionary<PlayReq, int>(),
				System.Array.Empty<string>(), System.Array.Empty<Tag>());
		}

		private static Trigger Spellburst(ISimpleTask effect)
		{
			return new Trigger(TriggerType.CAST_SPELL)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				RemoveAfterTriggered = true,
				SingleTask = ComplexTask.Create(
					effect,
					new SetGameTagTask(GameTag.SPELLBURST, 0, EntityType.SOURCE))
			};
		}

		public static void AddAll(Dictionary<string, CardDef> cards)
		{
			cards.Add("SCH_120", new CardDef(new Power
			{
				Trigger = Spellburst(ComplexTask.Create(
					new IncludeTask(EntityType.OP_MINIONS),
					new FilterStackTask(SelfCondition.IsTagValue(GameTag.ATK, 2, RelaSign.LEQ)),
					new RandomTask(1, EntityType.STACK),
					new ControlTask(EntityType.STACK)))
			}));

			cards.Add("SCH_236", new CardDef(new Power
			{
				Trigger = Spellburst(ComplexTask.Create(new CopyTask(EntityType.TARGET, Zone.HAND)))
			}));

			cards.Add("SCH_242", new CardDef(new Power
			{
				Trigger = Spellburst(ComplexTask.Create(new SummonTask("SCH_242")))
			}));

			cards.Add("SCH_243", new CardDef(new Power
			{
				Trigger = Spellburst(ComplexTask.Create(new SummonTask("NEW1_012", 2)))
			}));

			cards.Add("SCH_248", new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new DamageTask(1, EntityType.TARGET),
				Trigger = Spellburst(new ReturnHandTask(EntityType.SOURCE))
			}));

			cards.Add("SCH_239", new CardDef(new Power
			{
				Trigger = Spellburst(ComplexTask.DestroyRandomTargets(1, EntityType.OP_MINIONS))
			}));

			cards.Add("SCH_241", new CardDef(new Power
			{
				Trigger = Spellburst(new EnqueueTask(4,
					ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 1), true))
			}));

			cards.Add("SCH_231", new CardDef(new Power
			{
				Trigger = Spellburst(new AddEnchantmentTask("SCH_231e", EntityType.SOURCE))
			}));

			cards.Add("SCH_232", new CardDef(new Power
			{
				Trigger = Spellburst(new AddEnchantmentTask("SCH_232e", EntityType.SOURCE))
			}));

			cards.Add("SCH_313", new CardDef(new Power
			{
				Trigger = Spellburst(new DamageTask(2, EntityType.ALLMINIONS_NOSOURCE))
			}));

			cards.Add("SCH_532", new CardDef(new Power
			{
				Trigger = Spellburst(new SetGameTagTask(GameTag.DIVINE_SHIELD, 1, EntityType.SOURCE))
			}));

			cards.Add("SCH_614", new CardDef(new Power
			{
				Trigger = Spellburst(new SetControllerGameTagTask(GameTag.RESOURCES_USED, 0))
			}));

			cards.Add("SCH_231e", new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2))
			}));

			cards.Add("SCH_232e", new CardDef(new Power
			{
				Enchant = new Enchant(
					Effects.Attack_N(1),
					Effects.TauntEff)
			}));
		}
	}
}
