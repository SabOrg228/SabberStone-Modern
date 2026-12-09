// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ComplexBCardsGen
	{
		private static void SummonCost(Game g, Controller c, IEntity source, int cost)
		{
			if (cost <= 0)
				return;
			M63.Summon(g, c, source, M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == cost));
		}

		private static readonly SelfCondition IsConcoction =
			new SelfCondition(p => p.Card.Id != null && p.Card.Id.StartsWith("RLK_570t"));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// DMF_068: the native attack resolver handles the FORGETFUL reroute.
			cards["DMF_068"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.SELF, new Effect(GameTag.FORGETFUL, EffectOperator.SET, 1))
			});

			// DRG_239 has no printed effect beyond its minion body.
			cards["DRG_239"] = new CardDef();

			// EDR_455: Discover a Dragon that died this game and summon it.
			cards["EDR_455"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, card => card.IsRace(Race.DRAGON),
						anyClass: true, pool: c.MinionCardsThatDied);
					if (offers.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers, null);
				})
			});

			// GIL_655: after any friendly minion attacks, this minion gains +1 Attack.
			cards["GIL_655"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p is Minion),
					SingleTask = new AddEnchantmentTask("GIL_655e", EntityType.SOURCE)
				}
			});

			// RLK_221: Manathirst (5) summons a random 3-Cost minion, upgraded to
			// an 8-Cost minion at 10 Mana Crystals.
			cards["RLK_221"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int cost = c.BaseMana >= 10 ? 8 : c.BaseMana >= 5 ? 3 : 0;
					SummonCost(g, c, s, cost);
				})
			});

			// RLK_570: the next Concoction entering hand costs zero. The existing
			// hand-mixing code keeps basic and mixed Concoctions under the RLK_570t prefix.
			cards["RLK_570"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("RLK_570e4", EntityType.CONTROLLER)
			});
			cards["RLK_570e4"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.SetCost(0))
				{
					Condition = IsConcoction,
					RemoveTrigger = (TriggerType.PLAY_CARD, IsConcoction)
				}
			});
		}
	}
}
