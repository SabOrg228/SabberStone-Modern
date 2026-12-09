// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>the Death Knight / Corpses cards of Escape from Violet Hold.</summary>
	internal static class EscapefromVioletHoldDeathKnightCardsGen
	{
		private static readonly Dictionary<PlayReq, int> Minion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [JAIL_451] Blood Clone - Discover a 5-Cost minion. Spend 5 Corpses to summon a copy of it.
			cards["JAIL_451"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Cost == 5);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (!(t2 is IPlayable picked) || !c2.TrySpendCorpses(5))
								return;
							M85.Summon(g2, c2, s2, picked.Card);
						}));
				})
			});

			// [JAIL_441] Drink Blood - Lifesteal. Deal 3 damage to a minion. Refresh your Hero Power.
			cards["JAIL_441"] = new CardDef(Minion, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.TARGET, true),
					new CustomTask((g, c, s, t, st) => c.Hero.HeroPower.IsExhausted = false))
			});

			// [JAIL_450] Corpse Cannon - After your hero attacks, summon a 1/1 Frail Ghoul.
			cards["JAIL_450"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new SummonTask("HERO_11bpt")
				}
			});

			// [JAIL_440] Tower of Ghouls - After this minion takes damage, summon two 1/1 Frail Ghouls.
			cards["JAIL_440"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new SummonTask("HERO_11bpt", 2)
				}
			});
		}
	}
}
