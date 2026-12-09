// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// typed draws and Combo cards. "Draw a minion" is a random pick among the deck minions;
	/// a conditional follow-up looks at the drawn card on the task stack (ConditionTask stops the chain when
	/// nothing was drawn).
	/// </summary>
	internal static class TypedDrawCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TOY_510] Dig for Treasure - Draw a minion. If it's a Pirate, get a Coin.
			cards["TOY_510"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion),
					new ConditionTask(EntityType.STACK, SelfCondition.IsRace(Race.PIRATE)),
					new FlagTask(true, new AddCardTo("GAME_005", EntityType.HAND)))
			});

			// [TOY_352] Fetch! - Draw a minion. If it's a Beast, draw a spell.
			cards["TOY_352"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion),
					new ConditionTask(EntityType.STACK, SelfCondition.IsRace(Race.BEAST)),
					new FlagTask(true, ComplexTask.DrawFromDeck(1, SelfCondition.IsSpell)))
			});

			// [TOY_605] Quality Assurance - Draw 2 Taunt minions.
			cards["TOY_605"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.DrawFromDeck(2, SelfCondition.IsMinion, SelfCondition.HasTaunt)
			});

			// [WON_139] Timeline Accelerator - Battlecry: Draw a Mech. It costs (2) less.
			cards["WON_139"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion, SelfCondition.IsRace(Race.MECHANICAL)),
					new ApplyEffectTask(EntityType.STACK, Effects.ReduceCost(2)))
			});

			// [ETC_418] Instrument Tech - Battlecry: Draw a weapon.
			cards["ETC_418"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsWeapon)
			});

			// Combo cards: PowerTask without Combo, ComboTask (the whole effect) with it. 251952 carries no PlayReq,
			// so targets are declared here.

			// [DMF_515] Swindle - Draw a spell. Combo: And a minion.
			cards["DMF_515"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsSpell),
				ComboTask = ComplexTask.Create(
					ComplexTask.DrawFromDeck(1, SelfCondition.IsSpell),
					ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion))
			});

			// [RLK_573] Ghostly Strike - Deal $1 damage. Combo: Draw a card.
			cards["RLK_573"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = new DamageTask(1, EntityType.TARGET, true),
				ComboTask = ComplexTask.Create(new DamageTask(1, EntityType.TARGET, true), new DrawTask(1))
			});

			// [MIS_903] Dubious Purchase - Draw 3 cards. Combo: Destroy a random enemy minion.
			cards["MIS_903"] = new CardDef(new Power
			{
				PowerTask = new DrawTask(3),
				ComboTask = ComplexTask.Create(
					new DrawTask(3),
					ComplexTask.DestroyRandomTargets(1, EntityType.OP_MINIONS))
			});

			// [JAM_022] Deafen - Silence a minion. Combo: Also deal $2 damage to it.
			cards["JAM_022"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power
				{
					PowerTask = new SilenceTask(EntityType.TARGET),
					ComboTask = ComplexTask.Create(
						new SilenceTask(EntityType.TARGET),
						new DamageTask(2, EntityType.TARGET, true))
				});
		}
	}
}
