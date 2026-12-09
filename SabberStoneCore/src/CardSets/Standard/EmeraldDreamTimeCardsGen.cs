// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// subsystem G: turns and time.
	/// Choose Thrice: three choices queued one after another (Generic.QueueChoice), each cast on pick (replay of
	/// EDR_209: the picked option is cast inside the battlecry, then the next pair is offered).
	/// Skip your next turn: the opponent's turn counts as two (Game.MainNext, the extra-turn mechanism).
	/// Lunar cycle: a controller enchantment counts down at the start of its owner's turns (replay: played on turn 18,
	/// Moon Cycle 3→2→1 on turns 20/22, Full Moon on 24).
	/// "Send N turns into the future": the minions wait in SETASIDE, tagged with the enchantment that holds them, and
	/// come back at the start of the owner's second turn (replay of RLK_919: played on 27, back on 31, exhausted, at the
	/// right end of their owners' boards).
	/// </summary>
	internal static class EmeraldDreamTimeCardsGen
	{
		/// <summary>Endtime Murozond: the player skips the next turn.</summary>
		internal const GameTag SkipNextTurn = (GameTag)91301;
		/// <summary>Entity id of the time-travel enchantment that holds this card (SETASIDE).</summary>
		internal const GameTag TravellingWith = (GameTag)91302;

		/// <summary>Hook (Game.MainNext) when <paramref name="ending"/> passes the turn to <paramref name="next"/>.</summary>
		internal static void OnTurnPassed(Controller ending, Controller next)
		{
			if (ending[SkipNextTurn] <= 0)
				return;
			ending[SkipNextTurn] = 0;
			next.NumTurnsLeft = 2;
		}

		private static void SendAway(Game g, Controller owner, IPlayable card, Enchantment holder)
		{
			Generic.RemoveFromZone(owner, card);
			card[TravellingWith] = holder.Id;
			owner.SetasideZone.Add(card);
		}

		private static void Return(Game g, Controller c, Enchantment holder, bool toHand, string returnEnchantment)
		{
			foreach (Controller owner in new[] { c, c.Opponent })
				foreach (IPlayable card in owner.SetasideZone.Where(p => p[TravellingWith] == holder.Id).ToList())
				{
					owner.SetasideZone.Remove(card);
					card[TravellingWith] = 0;
					if (toHand)
					{
						if (owner.HandZone.IsFull)
							continue;
						Generic.AddHandPhase.Invoke(owner, card);
						if (returnEnchantment != null && card.Zone == owner.HandZone)
							Generic.AddEnchantmentBlock(g, Cards.FromId(returnEnchantment), (IPlayable)holder.Creator ?? card, card);
					}
					else
					{
						if (owner.BoardZone.IsFull || !(card is Minion m))
							continue;
						owner.BoardZone.Add(m);
						m.IsExhausted = true;
					}
				}
		}

		/// <summary>Holder enchantment on the controller: counts the owner's turns and brings the cards back on the second.</summary>
		private static CardDef TimeTravel(bool toHand, string returnEnchantment) => new CardDef(new Power
		{
			Trigger = new Trigger(TriggerType.TURN_START)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					var holder = (Enchantment)s;
					if (++holder[GameTag.TAG_SCRIPT_DATA_NUM_2] < 2)
						return;
					Return(g, c, holder, toHand, returnEnchantment);
					holder.Remove();
				})
			}
		});

		private static Enchantment NewHolder(Game g, Controller c, IEntity source, string id)
		{
			Generic.AddEnchantmentBlock(g, Cards.FromId(id), (IPlayable)source, c);
			return c.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == id);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [EDR_209] Forest Lord Cenarius - Choose Thrice - Give your other minions +1/+3; or Summon a 5/5 Ancient with Taunt.
			cards["EDR_209"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3; i++)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.CAST,
							new[] { Cards.FromId("EDR_209a"), Cards.FromId("EDR_209b") }, null);
				})
			});
			// [EDR_209a] Growth of Dreams - Give your other minions +1/+3 ("other" than Cenarius, the creator).
			cards["EDR_209a"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int cenarius = ((IPlayable)s)[GameTag.CREATOR];
					foreach (Minion m in M74.Row(c).Where(m => m.Id != cenarius).ToList())
						Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_209e2"), (IPlayable)s, m);
				})
			});
			cards["EDR_209e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(3)) });
			// [EDR_209b] Ancients of the Dream - Summon a 5/5 Ancient with Taunt.
			cards["EDR_209b"] = new CardDef(new Power { PowerTask = new SummonTask("EDR_209t5", SummonSide.SPELL) });
			cards["EDR_209t5"] = new CardDef();

			// [END_037] Endtime Murozond - Battlecry: Fill your board with random Dragons. Fully heal your hero. Skip your next turn.
			cards["END_037"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					while (!c.BoardZone.IsFull)
					{
						Card dragon = GoldwingMinionsCardsGen.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.DRAGON));
						if (dragon == null || M85.Summon(g, c, s, dragon) == null)
							break;
					}
					if (c.Hero.Damage > 0)
						c.Hero.TakeHeal((IPlayable)s, c.Hero.Damage);
					c[SkipNextTurn] = 1;
				})
			});

			// [EDR_895] Aviana, Elune's Chosen - Battlecry: Start a three turn lunar cycle. When the Full Moon rises, your
			// cards cost (1) this game.
			cards["EDR_895"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_895t"), (IPlayable)s, c, 3))
			});
			// [EDR_895t] Moon Cycle - counts 3 → 0 at the start of its owner's turns, then the Full Moon rises.
			cards["EDR_895t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var cycle = (Enchantment)s;
						if (--cycle[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0)
							return;
						Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_895e"), (IPlayable)cycle.Creator ?? c.Hero, c);
						cycle.Remove();
					})
				}
			});
			// [EDR_895e] Full Moon - Your cards cost (1).
			cards["EDR_895e"] = new CardDef(new Power { Aura = new Aura(AuraType.HAND, Effects.SetCost(1)) });

			// [RLK_919] Anachronos - Battlecry: Send all other minions 2 turns into the future.
			cards["RLK_919"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> others = M74.Row(c).Concat(M74.Row(c.Opponent))
						.Where(m => m != s && !m.Untouchable && !m.ToBeDestroyed).ToList();
					Enchantment holder = NewHolder(g, c, s, "RLK_919e");
					if (holder == null)
						return;
					foreach (Minion m in others)
						SendAway(g, m.Controller, m, holder);
				})
			});
			cards["RLK_919e"] = TimeTravel(false, null);

			// [TIME_EVENT_998] Runi, Temporal Guardian - Battlecry: Send all minions in your hand 2 turns into the future.
			// They return with +5/+5.
			cards["TIME_EVENT_998"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> minions = c.HandZone.Where(p => p is Minion).ToList();
					Enchantment holder = NewHolder(g, c, s, "TIME_EVENT_998e1");
					if (holder == null)
						return;
					foreach (IPlayable m in minions)
						SendAway(g, c, m, holder);
				})
			});
			cards["TIME_EVENT_998e1"] = TimeTravel(true, "TIME_EVENT_998e2");
			cards["TIME_EVENT_998e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(5), Effects.Health_N(5)) });
		}
	}
}
