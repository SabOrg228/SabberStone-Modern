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
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Hard queue, family B: Corpses and cards put into the deck. Rules from the card text and replays.
	/// </summary>
	internal static class UnfortunateSoulCardsGen
	{
		/// <summary>Engine tag on a Magnetic minion in the set-aside zone: id of the minion it was Magnetized to.</summary>
		internal const GameTag MagnetizedTo = (GameTag)103002;

		/// <summary>A new card on the bottom of the owner's deck (DeckZone position 0).</summary>
		internal static void PutOnBottom(Controller c, IEntity source, string id)
		{
			if (!c.DeckZone.IsFull)
				Entity.FromCard(c, Cards.FromId(id), null, c.DeckZone, -1, 0, source);
		}

		private static IEnumerable<Minion> MinionsEverywhere(Controller c) =>
			c.HandZone.OfType<Minion>().Concat(c.DeckZone.OfType<Minion>()).Concat(c.BoardZone.Where(m => !(m is Location)));

		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } };

		/// <summary>Airlock Breach: a 5/5 Undead with Taunt and +5 Health for the hero.</summary>
		private static void Breach(Game g, Controller c, IEntity s)
		{
			M85.Summon(g, c, s, Cards.FromId("GDB_113t"));
			M74.Enchant(g, s, c.Hero, "GDB_113e");
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [VAC_427] Corpsicle - Deal $3 damage. Spend 3 Corpses to return this to your hand at the end of your turn.
			// Replays: the Corpses are spent at the cast; VAC_427e on the player gives a new Corpsicle at the end of the turn.
			cards["VAC_427"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.TARGET, true),
					new CustomTask((g, c, s, t, st) =>
					{
						if (c.TrySpendCorpses(3))
							M74.Enchant(g, s, c, "VAC_427e");
					}))
			});
			cards["VAC_427e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					RemoveAfterTriggered = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M64.AddCopy(c, s, Cards.FromId("VAC_427")))
				}
			});

			// [WW_357] Maw and Paw - At the end of your turn, gain 5 Corpses. At the start of your turn, spend 5 Corpses to
			// give your hero +5 Health.
			cards["WW_357"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.TURN_END)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						SingleTask = new CustomTask((g, c, s, t, st) => c.GainCorpses(5))
					},
					new Trigger(TriggerType.TURN_START)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (c.TrySpendCorpses(5))
								M74.Enchant(g, s, c.Hero, "WW_357e");
						})
					})
			});
			cards["WW_357e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(5)) });

			// [GDB_113] Airlock Breach - Summon a 5/5 Undead with Taunt and give your hero +5 Health. Spend 5 Corpses to do
			// it again. Replay: GDB_113t, GDB_113e on the hero (Health 40 -> 45), then the same again (50).
			cards["GDB_113"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Breach(g, c, s);
					if (c.TrySpendCorpses(5))
						Breach(g, c, s);
				})
			});
			cards["GDB_113t"] = new CardDef();
			cards["GDB_113e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(5)) });

			// [LEG_RLK_744] Stitched Giant - Costs (1) less for each Corpse you've spent this game.
			cards["LEG_RLK_744"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.CorpsesSpentThisGame)
			});

			// [WW_809] Bovine Skeleton - Deathrattle: If this has 4 or more Attack, summon a Bovine Skeleton.
			cards["WW_809"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Minion cow && cow.AttackDamage >= 4)
						M85.Summon(g, c, s, Cards.FromId("WW_809"));
				})
			});

			// [WW_043] Sludge on Wheels - Rush. Whenever this takes damage, get a Barrel of Sludge and add one to the bottom
			// of your deck. Replay: WW_044t to the hand, then a WW_044t into the deck.
			cards["WW_043"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						M64.AddCopy(c, s, Cards.FromId("WW_044t"));
						PutOnBottom(c, s, "WW_044t");
					})
				}
			});

			// [WW_041] Disposal Assistant - Battlecry and Deathrattle: Put a Barrel of Sludge on the bottom of your deck.
			ISimpleTask barrelToBottom = new CustomTask((g, c, s, t, st) => PutOnBottom(c, s, "WW_044t"));
			cards["WW_041"] = new CardDef(new Power { PowerTask = barrelToBottom, DeathrattleTask = barrelToBottom });

			// [WW_332] Snake Oil Seller - Deathrattle: Shuffle 2 Tradeable Snake Oils into your opponent's deck.
			cards["WW_332"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("WW_331t", EntityType.OP_DECK, 2) });

			// [TSC_039] Azsharan Scavenger - Battlecry: Put a 'Sunken Scavenger' on the bottom of your deck.
			cards["TSC_039"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => PutOnBottom(c, s, "TSC_039t"))
			});
			// [TSC_039t] Sunken Scavenger - Battlecry: Give your other Murlocs +1/+1 (wherever they are).
			cards["TSC_039t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in MinionsEverywhere(c).Where(m => m != s && m.Card.IsRace(Race.MURLOC)).ToList())
						M74.Enchant(g, s, m, "TSC_039te");
				})
			});
			cards["TSC_039te"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [TSC_927] Azsharan Gardens - Give all minions in your hand +1/+1. Put a 'Sunken Gardens' on the bottom of your deck.
			cards["TSC_927"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in c.HandZone.OfType<Minion>().ToList())
						M74.Enchant(g, s, m, "TSC_927e");
					PutOnBottom(c, s, "TSC_927t");
				})
			});
			// [TSC_927t] Sunken Gardens - Give +1/+1 to all minions in your hand, deck, and battlefield.
			cards["TSC_927t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in MinionsEverywhere(c).ToList())
						M74.Enchant(g, s, m, "TSC_927e");
				})
			});
			cards["TSC_927e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [TLC_518] Interrogation - Shuffle three 3/3 Ninjas with Stealth into your deck that are Summoned When Drawn.
			cards["TLC_518"] = new CardDef(new Power { PowerTask = new AddCardTo("TLC_513t2", EntityType.DECK, 3) });
			// [TLC_513t2] Tortollan Ninja - Summoned When Drawn. Stealth. Same rule as the Illusion of EDR_260.
			cards["TLC_513t2"] = new CardDef(new Power { TopdeckTask = cards["EDR_260t"].Power.TopdeckTask });

			// [TTN_906] X-21 Repairbot - Deathrattle: Return any Mechs Magnetized to this to your hand. The Magnetic minions
			// stay set aside after Magnetizing (MagneticTask); a fresh card of each goes to the hand.
			cards["TTN_906"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable mech in c.SetasideZone.Where(p => p[MagnetizedTo] == s.Id && p.Card.IsRace(Race.MECHANICAL)).ToList())
					{
						mech[MagnetizedTo] = 0;
						M64.AddCopy(c, s, mech.Card);
					}
				})
			});
		}
	}
}
