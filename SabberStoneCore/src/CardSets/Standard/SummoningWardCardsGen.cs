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
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Secrets, damage triggers, zone summons.</summary>
	internal static class SummoningWardCardsGen
	{
		private static T PickRandom<T>(Game g, IList<T> items) where T : class =>
			StrangeEnergyMinionsCardsGen.RandomOf(g, items);

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [DEEP_000] Summoning Ward - Secret: When your turn starts, summon a copy of your highest Cost minion.
			// Replays do not show ties; a tie is broken at random.
			cards["DEEP_000"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = ComplexTask.Secret(new CustomTask((g, c, s, t, st) =>
					{
						List<Minion> row = c.BoardZone.GetAll().Where(m => !(m is Location)).ToList();
						if (row.Count == 0)
							return;
						int highest = row.Max(m => m.Cost);
						Minion best = PickRandom(g, row.Where(m => m.Cost == highest).ToList());
						M85.Summon(g, c, s, best.Card);
					}))
				}
			});

			// [REV_516] Vengeful Visage - Secret: After an enemy minion attacks your hero, summon a copy of it to attack the enemy hero.
			cards["REV_516"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.OP_MINIONS,
					Condition = SelfCondition.IsProposedDefender(CardType.HERO),
					SingleTask = ComplexTask.Secret(
						new SummonCopyTask(EntityType.TARGET, addToStack: true),
						new CustomTask((g, c, s, t, st) =>
						{
							if (!(st.Playables?.FirstOrDefault() is Minion copy) || !M85.Alive(copy))
								return;
							EventMetaData outer = g.CurrentEventData;
							try
							{
								Generic.AttackBlock.Invoke(c, copy, c.Opponent.Hero, true, false);
							}
							finally
							{
								g.CurrentEventData = outer;
							}
						}))
				}
			});

			// [TLC_630] Gorishi Wasp - Rush. Whenever this takes damage, get a 1-Cost Gorishi Stinger.
			cards["TLC_630"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) => M85.AddToHand(c, s, Cards.FromId("TLC_630t")))
				}
			});

			// [GDB_901] Ultraviolet Breaker - Battlecry: Deal 3 damage to an enemy minion. Shuffle 3 Asteroids into your deck.
			cards["GDB_901"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion target)
						M85.Hit(s, target, 3, false);
					for (int i = 0; i < 3 && !c.DeckZone.IsFull; i++)
						c.DeckZone.Add(Entity.FromCard(c, Cards.FromId("GDB_430"),
							new EntityData { { GameTag.DISPLAYED_CREATOR, s.Id } }));
					c.DeckZone.Shuffle();
				})
			});

			// [TIME_616] Memoriam Manifest - Summon the highest Cost friendly Undead that died this game.
			cards["TIME_616"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> dead = c.GraveyardZone
						.Where(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.UNDEAD)).ToList();
					if (dead.Count == 0)
						return;
					int highest = dead.Max(p => p.Card.Cost);
					IPlayable pick = PickRandom(g, dead.Where(p => p.Card.Cost == highest).ToList());
					M85.Summon(g, c, s, pick.Card);
				})
			});

			// [CORE_SCH_181] Archwitch Willow - Battlecry: Summon a random Demon from your hand and deck.
			cards["CORE_SCH_181"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable fromHand = PickRandom(g, c.HandZone.Where(p => p is Minion && p.Card.IsRace(Race.DEMON)).ToList());
					if (fromHand != null && !c.BoardZone.IsFull)
						Generic.SummonBlock(g, (Minion)c.HandZone.Remove(fromHand), -1, s);
					IPlayable fromDeck = PickRandom(g, c.DeckZone.Where(p => p is Minion && p.Card.IsRace(Race.DEMON)).ToList());
					if (fromDeck != null && !c.BoardZone.IsFull)
						Generic.SummonBlock(g, (Minion)c.DeckZone.Remove(fromDeck), -1, s);
				})
			});

			// [CORE_REV_023] Demolition Renovator - Tradeable. Battlecry: Destroy an enemy location.
			cards["CORE_REV_023"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_LOCATION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Location location && location.Controller != c)
						location.Destroy();
				})
			});
		}
	}
}
