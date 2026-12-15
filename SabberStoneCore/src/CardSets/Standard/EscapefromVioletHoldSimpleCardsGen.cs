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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;
using M70 = SabberStoneCore.CardSets.Standard.CounterAndCopyMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>the simple compositions of Escape from Violet Hold.</summary>
	internal static class EscapefromVioletHoldSimpleCardsGen
	{
		private static readonly Dictionary<PlayReq, int> Minion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMinion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [JAIL_386] Scramble for Gear - Gain 2 Armor. Shuffle five Gear spells into your deck.
			cards["JAIL_386"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					new ArmorTask(2).Process(g, c, s, t, st);
					for (int i = 0; i < 5; i++)
						if (!c.DeckZone.IsFull)
							Generic.ShuffleIntoDeck.Invoke(c, (IPlayable)s, Entity.FromCard(c, Cards.FromId("JAIL_386t")));
				})
			});
			cards["JAIL_386t"] = new CardDef(new Power { TopdeckTask = new ArmorTask(2) });

			// [JAIL_328] Scarlet Bruiser - Deathrattle: If your deck has no Neutral cards, get a random Paladin card. It costs (2) less.
			cards["JAIL_328"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.DeckZone.Any(p => p.Card.Class == CardClass.NEUTRAL))
						return;
					Card card = M63.RandomCard(g, p => p.Class == CardClass.PALADIN && p.Collectible);
					if (card == null)
						return;
					M63.AddToHand(c, s, card);
					IPlayable added = c.HandZone.LastOrDefault();
					M85.ReduceCost(g, s, added, 2);
				})
			});

			// [JAIL_433] Unshackle Soul - Destroy a minion. Costs (1) if you played a copy of an opponent's card while holding this.
			M69.HoldingCards.Add("JAIL_433");
			cards["JAIL_433"] = new CardDef(Minion, new Power
			{
				Aura = new AdaptiveCostEffect(p =>
					M69.PlayedWhileHeld(p).Any(e => p.Controller.Game.IdEntityDic.TryGetValue(e.SourceId, out IPlayable played) &&
						M70.IsCopiedFromOpponent(played)) ? p.Card.Cost - 1 : 0),
				PowerTask = new DestroyTask(EntityType.TARGET)
			});

			// [JAIL_510] Annihilation - Destroy all minions. Summon any Demons in the bottom 3 cards of your deck.
			cards["JAIL_510"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c).Concat(M74.Row(c.Opponent)).ToList())
						m.Destroy();
					foreach (IPlayable bottom in c.DeckZone.Take(3).Where(p =>
						p.Card.Type == CardType.MINION && p.Card.IsRace(Race.DEMON)).ToList())
					{
						c.DeckZone.Remove(bottom);
						M85.Summon(g, c, s, bottom.Card);
					}
				})
			});

			// [JAIL_035] Vigilant Sentry - Taunt. Battlecry: If your deck has no Neutral cards, summon two Vigilant Sentries.
			cards["JAIL_035"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.DeckZone.Any(p => p.Card.Class == CardClass.NEUTRAL))
						return;
					new SummonTask("JAIL_035", 2).Process(g, c, s, t, st);
				})
			});

			// [JAIL_462] Getaway Hogdriver - Battlecry: Draw 2 cards. If they're both minions, gain Charge.
			cards["JAIL_462"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable first = Generic.Draw(c);
					IPlayable second = Generic.Draw(c);
					if (first != null && second != null && first.Card.Type == CardType.MINION && second.Card.Type == CardType.MINION)
					{
						s[GameTag.CHARGE] = 1;
						((Minion)s).IsExhausted = false;
					}
				})
			});

			// [JAIL_118] V'ama, Looming Death - Battlecry: Destroy all non-Paladin minions.
			cards["JAIL_118"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c).Concat(M74.Row(c.Opponent))
						.Where(m => m.Card.Class != CardClass.PALADIN).ToList())
						m.Destroy();
				})
			});

			// [JAIL_200] Infest the Scullery - Summon two random @-Cost minions. (Improved by your hero attacks this game.)
			cards["JAIL_200"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int cost = 2 + c.NumHeroAttacksThisGame;
					for (int i = 0; i < 2; i++)
						M85.Summon(g, c, s, M85.RandomMinionOfCost(g, cost));
				})
			});

			// [JAIL_703] Gullible Guard - Deathrattle: You can say Sorry this game. (No board effect.)
			cards["JAIL_703"] = new CardDef(new Power { DeathrattleTask = new CustomTask((g, c, s, t, st) => c[(GameTag)91052] = 1) });

			// [JAIL_123] Breakout Architect - Battlecry: Discover a spell that costs (5) or more. It casts twice when played.
			cards["JAIL_123"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.SPELL && p.Cost >= 5);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is IPlayable picked)
								Generic.AddEnchantmentBlock(g2, Cards.FromId("JAIL_123e"), (IPlayable)s2, picked);
						}));
				})
			});
			cards["JAIL_123e"] = new CardDef(new Power());

			// [JAIL_507] Spiteful Chef - Battlecry: Summon a 2-Cost Taunt minion. If you have 10 or more Mana, summon a 6-Cost instead.
			cards["JAIL_507"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int cost = c.BaseMana >= 10 ? 6 : 2;
					M85.Summon(g, c, s, M85.RandomMinionOfCost(g, cost, p => p[GameTag.TAUNT] > 0));
				})
			});

			// [JAIL_379] Spire Security - Battlecry: Reveal a spell in your deck. If it costs (5) or more, deal 5 damage split among enemy minions.
			cards["JAIL_379"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable spell = M74.RandomOf(g, c.DeckZone.Where(p => p.Card.Type == CardType.SPELL).ToList());
					if (spell != null && spell.Card.Cost >= 5)
						new EnqueueTask(5, ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 1)).Process(g, c, s, t, st);
				})
			});

			// [JAIL_311] Scrappy Defender - Taunt. Has +5 Attack if your deck has 25 or more cards.
			cards["JAIL_311"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.SELF, Effects.Attack_N(5))
				{
					Condition = new SelfCondition(p => p.Controller.DeckZone.Count >= 25)
				}
			});

			// [JAIL_806] Hexmarshal - Battlecry: Get a random spell that costs (5) or more. If your deck started with no spells, it costs (5) less.
			cards["JAIL_806"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card card = M63.RandomCard(g, p => p.Type == CardType.SPELL && p.Cost >= 5);
					if (card == null)
						return;
					M63.AddToHand(c, s, card);
					IPlayable added = c.HandZone.LastOrDefault();
					if (!c.StartingDeckHasSpells)
						M85.ReduceCost(g, s, added, 5);
				})
			});

			// [JAIL_387] Release the Beasts - Give minions in your hand +1/+1. Legendary minions get an extra +2/+1.
			cards["JAIL_387"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList())
					{
						M74.Enchant(g, s, p, "JAIL_387e");
						if (p.Card.Rarity == Rarity.LEGENDARY)
							M74.Enchant(g, s, p, "JAIL_387e2");
					}
				})
			});
			cards["JAIL_387e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
			cards["JAIL_387e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });

			// [JAIL_204] Solitary Prisoner - Costs (2) if there are no minions on the battlefield.
			cards["JAIL_204"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p =>
					p.Controller.BoardZone.Count + p.Controller.Opponent.BoardZone.Count == 0 ? p.Card.Cost - 2 : 0)
			});

			// [JAIL_447] Reckless Detective - Rush. Deathrattle: Get Detective's Clothes.
			cards["JAIL_447"] = new CardDef(new Power
			{
				DeathrattleTask = new AddCardTo("JAIL_447t", EntityType.HAND)
			});
			cards["JAIL_447t"] = new CardDef(FriendlyMinion, new Power
			{
				PowerTask = new AddEnchantmentTask("JAIL_447e", EntityType.TARGET)
			});
			cards["JAIL_447e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(4), Effects.Health_N(4), Effects.Rush)
			});
		}
	}
}
