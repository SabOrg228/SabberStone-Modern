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
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;
using M86 = SabberStoneCore.CardSets.Standard.CataclysmMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Corpse, Kindred, buff, discard and forced-attack effects.</summary>
	internal static class TheLostCityCardsGen
	{
		private static int Kindred(Controller c, IEntity source) => M64.KindredCount(c, ((IPlayable)source).Card);

		private static bool IsBeast(IPlayable p) => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.BEAST);

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TLC_434] Paleomancy - Discover an Undead. Spend 5 Corpses to keep all 3 instead.
			cards["TLC_434"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.IsRace(Race.UNDEAD));
					if (offers.Length == 0)
						return;
					if (c.TrySpendCorpses(5))
						foreach (Card offer in offers)
							M85.AddToHand(c, s, offer);
					else
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
				})
			});

			// [DINO_416] Hollow Direhorn - Rush. After a friendly minion dies, spend 3 Corpses to gain Reborn.
			cards["DINO_416"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Minion horn && horn.Zone == c.BoardZone && c.TrySpendCorpses(3))
							horn[GameTag.REBORN] = 1;
					})
				}
			});

			// [FIR_961] Ashleaf Pixie - Battlecry: If you're holding a spell that costs (5) or more, gain Divine Shield and Lifesteal.
			cards["FIR_961"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion pixie) || !c.HandZone.Any(p => p.Card.Type == CardType.SPELL && p.Cost >= 5))
						return;
					pixie.HasDivineShield = true;
					pixie.HasLifeSteal = true;
				})
			});

			// [TLC_230] TREEEES!!! - Choose a minion. Summon four 2/2 Treants that attack it.
			// Replays: all four Treants appear first, then they attack one after another.
			cards["TLC_230"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					var treants = new List<Minion>();
					for (int i = 0; i < 4; i++)
					{
						Minion treant = M85.Summon(g, c, s, Cards.FromId("TLC_230t"));
						if (treant != null)
							treants.Add(treant);
					}
					EventMetaData outer = g.CurrentEventData;
					try
					{
						foreach (Minion treant in treants)
						{
							if (!M85.Alive(target) || !M85.Alive(treant) || treant.Zone != c.BoardZone)
								continue;
							Generic.AttackBlock.Invoke(c, treant, target, true, false);
							c.NumOptionsPlayedThisTurn--;
						}
					}
					finally
					{
						g.CurrentEventData = outer;
					}
				})
			});
			cards["TLC_230t"] = new CardDef();

			// [TLC_366] Pterrorwing Ravager - Rush. Kindred: Costs (2) less.
			cards["TLC_366"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => M64.KindredActive(p.Controller, p.Card) ? 2 : 0)
			});

			// [TLC_429] Steamfin Thief - Kindred: Summon two 1/1 Murlocs with Rush.
			cards["TLC_429"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int count = Kindred(c, s);
					if (count == 0)
						return;
					for (int repeat = 0; repeat < count; repeat++)
						for (int i = 0; i < 2; i++)
							M85.Summon(g, c, s, Cards.FromId("TLC_429t"));
				})
			});
			cards["TLC_429t"] = new CardDef();

			// [TLC_822] Dinositter - At the end of your turn, reduce the Cost of a random Beast in your hand by (1).
			cards["TLC_822"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						List<IPlayable> beasts = c.HandZone.Where(IsBeast).ToList();
						if (beasts.Count == 0)
							return;
						g.OnRandomHappened(beasts.Count > 1);
						M85.ReduceCost(g, s, beasts[g.Random.Next(beasts.Count)], 1);
					})
				}
			});

			// [TLC_828] Supreme Dinomancy - Give +2/+2 to all Beasts in your hand, deck, and battlefield.
			cards["TLC_828"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IEnumerable<IPlayable> targets = c.HandZone.Cast<IPlayable>()
						.Concat(c.DeckZone).Concat(c.BoardZone.Where(m => !(m is Location)));
					foreach (IPlayable p in targets.Where(IsBeast).ToList())
						Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_828e"), (IPlayable)s, p);
				})
			});
			cards["TLC_828e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [CATA_208] Selfless Protector - Taunt. Takes one extra damage from all sources.
			// The extra point is added in AstralAutomatonCardsGen.ModifyDamage (the effect needs the damage pipeline, not a trigger);
			// a CardDef with an empty Power object is not Implemented (CardContainer) and cannot be played; CardDef() can
			// (test SelflessProtector_CanBePlayedFromHand pins it).
			cards["CATA_208"] = new CardDef();

			// [CATA_215] Daze - Return an enemy minion to its owner's hand. They can't play it next turn.
			cards["CATA_215"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion m))
						return;
					new ReturnHandTask(EntityType.TARGET).Process(g, c, s, m);
					if (m.Zone == m.Controller.HandZone)
						m[M64.DistractedUntilTurn] = g.Turn + 1;
				})
			});

			// [CATA_483] Unstable Spellcaster - Spell Damage +1. Battlecry: If you dealt damage with a spell this turn, summon a copy of this.
			cards["CATA_483"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (M86.SpellDamageThisTurn(c) > 0)
						new SummonCopyTask(EntityType.SOURCE).Process(g, c, s, t);
				})
			});

			// [CATA_494] Maloriak - After you discard a minion, summon a copy of it.
			cards["CATA_494"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DISCARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is IPlayable discarded && discarded.Card.Type == CardType.MINION)
							M85.Summon(g, c, s, discarded.Card);
					})
				}
			});

			// [CORE_WW_329] Detonation Juggernaut - Taunt. Battlecry: Give Taunt minions in your hand +2/+2.
			cards["CORE_WW_329"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.HandZone.Where(p => p is Minion m && m.HasTaunt).ToList())
						Generic.AddEnchantmentBlock(g, Cards.FromId("WW_329e"), (IPlayable)s, p);
				})
			});
			cards["WW_329e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
		}
	}
}
