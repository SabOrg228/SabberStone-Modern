// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Discover variants and the free hero power.</summary>
	internal static class NeonInnovationCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TIME_016] Neon Innovation - Discover a Paladin Mech from the past. Give it +5/+5.
			cards["TIME_016"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c,
						p => p.Type == CardType.MINION && p.IsRace(Race.MECHANICAL) && Cards.IsClassCard(p, CardClass.PALADIN),
						anyClass: true, pool: DarkGiftCardsGen.PastPool());
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is IPlayable picked && picked.Zone is HandZone)
								Generic.AddEnchantmentBlock(g2, Cards.FromId("TIME_016e"), (IPlayable)s2, picked);
						}));
				})
			});
			cards["TIME_016e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(5)) });

			// [EDR_847] Dreambound Disciple - Battlecry and Deathrattle: Your next Hero Power costs (0).
			ISimpleTask freeHeroPower = new AddEnchantmentTask("EDR_847e", EntityType.CONTROLLER);
			cards["EDR_847"] = new CardDef(new Power { PowerTask = freeHeroPower, DeathrattleTask = freeHeroPower });
			cards["EDR_847e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0))
				{
					RemoveTrigger = (TriggerType.INSPIRE, new SelfCondition(p => true))
				}
			});

			// [DINO_415] Story of Umbra - Discover a Deathrattle minion that costs (5) or more. Summon it and trigger its Deathrattle.
			cards["DINO_415"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Deathrattle && p.Cost >= 5);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is Minion summoned && summoned.Zone is BoardZone)
								summoned.ActivateTask(PowerActivation.DEATHRATTLE);
						}));
				})
			});
		}
	}
}
