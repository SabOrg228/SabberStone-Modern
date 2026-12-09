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
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Librams. "Reduce the Cost of your Librams by (1) this game" is an enchantment on the controller
	/// with a hand aura (one per effect, so they stack); Libram of Clarity / Divinity check the cost they were played for.
	/// </summary>
	internal static class LibramCardsGen
	{
		/// <summary>Librams have no tag of their own in 251952; every Libram is named "Libram of …".</summary>
		internal static readonly SelfCondition IsLibram =
			new SelfCondition(me => me.Card.Name != null && me.Card.Name.StartsWith("Libram of "));

		private static readonly SelfCondition PlayedForZero =
			new SelfCondition(me => me is Playable p && p.PlayedManaCost == 0);

		private static CardDef LibramDiscount() => new CardDef(new Power
		{
			Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Condition = IsLibram }
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [BT_020] Aldor Attendant - Battlecry: Reduce the Cost of your Librams by (1) this game.
			cards["BT_020"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("BT_020e", EntityType.CONTROLLER)
			});
			cards["BT_020e"] = LibramDiscount();

			// [GDB_726] Interstellar Starslicer - Battlecry and Deathrattle: Reduce the Cost of your Librams by (1) this game.
			cards["GDB_726"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("GDB_726e", EntityType.CONTROLLER),
				DeathrattleTask = new AddEnchantmentTask("GDB_726e", EntityType.CONTROLLER)
			});
			cards["GDB_726e"] = LibramDiscount();

			// [GDB_137] Libram of Clarity - Draw 2 minions. If this costs (0), give them +2/+1.
			cards["GDB_137"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool free = PlayedForZero.Eval((IPlayable)s);
					for (int i = 0; i < 2; i++)
					{
						List<IPlayable> minions = c.DeckZone.Where(p => p is Minion).ToList();
						if (minions.Count == 0)
							return;
						IPlayable pick = minions[g.Random.Next(minions.Count)];
						g.OnRandomHappened(minions.Count > 1);
						IPlayable drawn = Generic.Draw(c, pick);
						if (free && drawn != null && drawn.Zone == c.HandZone)
							Generic.AddEnchantmentBlock(g, Cards.FromId("GDB_137e1"), (IPlayable)s, drawn);
					}
				})
			});
			cards["GDB_137e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });

			// [GDB_138] Libram of Divinity - Give a minion +3/+3. If this costs (0), return this to your hand at the end of your turn.
			cards["GDB_138"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("GDB_138e", EntityType.TARGET),
					new ConditionTask(EntityType.SOURCE, PlayedForZero),
					new FlagTask(true, new AddEnchantmentTask("GDB_138e2", EntityType.CONTROLLER)))
			});
			cards["GDB_138e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });
			cards["GDB_138e2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = ComplexTask.Create(
						new AddCardTo("GDB_138", EntityType.HAND),
						RemoveEnchantmentTask.Task)
				}
			});
		}
	}
}
