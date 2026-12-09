// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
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
using M68 = SabberStoneCore.CardSets.Standard.DeckMechanics;
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>hand, deck and location cards of Escape from Violet Hold.</summary>
	internal static class HandDeckCardsGen
	{
		private static IPlayable Original(TaskStack stack, Controller c, IPlayable picked)
		{
			if (stack?.Playables == null || c.Choice == null)
				return null;
			int index = c.Choice.Choices.IndexOf(picked.Id);
			return index >= 0 && index < stack.Playables.Count ? stack.Playables[index] : null;
		}

		private static void GiveCoins(Game g, Controller c, IEntity source, int amount)
		{
			for (int i = 0; i < amount; i++)
				GoldwingMinionsCardsGen.AddToHand(c, source, Cards.FromId("GAME_005"));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			LocationMechanics.Untargeted("JAIL_887");

			// [JAIL_303] Ancient Augur - Battlecry: Look at 3 cards in your opponent's hand and secretly choose one.
			// Deathrattle: Discard it.
			cards["JAIL_303"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M85.ChooseEnemyHandCard(g, c, s, 3,
					new CustomTask((cg, cc, source, chosen, stack) => ((IPlayable)source)[M85.AugurChosen] = chosen.Id))),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable chosen = c.Opponent.HandZone.FirstOrDefault(p => p.Id == ((IPlayable)s)[M85.AugurChosen]);
					if (chosen != null)
						Generic.DiscardBlock.Invoke(c.Opponent, chosen);
				})
			});

			// [JAIL_516] Scarlet Recruiter - Battlecry: Summon two minions from your deck that cost (2) or less. Give them Rush.
			cards["JAIL_516"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						IPlayable pick = M74.RandomOf(g, c.DeckZone.Where(p =>
							p.Card.Type == CardType.MINION && p.Card.Cost <= 2).ToList());
						if (pick == null)
							return;
						c.DeckZone.Remove(pick);
						Minion summoned = M85.Summon(g, c, s, pick.Card);
						if (summoned != null)
							M74.Enchant(g, s, summoned, "JAIL_516e");
					}
				})
			});
			cards["JAIL_516e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Rush) });

			// [JAIL_448] Karov the Broken - Taunt. Deathrattle: Get three 1/1 copies of random Legendary minions. They cost (1).
			cards["JAIL_448"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					var seen = new HashSet<string>();
					for (int i = 0; i < 3; i++)
					{
						Card card = GoldwingMinionsCardsGen.RandomCard(g, p =>
							p.Type == CardType.MINION && p.Rarity == Rarity.LEGENDARY && !seen.Contains(p.Id));
						if (card == null)
							return;
						seen.Add(card.Id);
						GoldwingMinionsCardsGen.AddToHand(c, s, card);
						M74.Enchant(g, s, c.HandZone.LastOrDefault(), "JAIL_448e");
					}
				})
			});
			cards["JAIL_448e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetCost(1), Effects.SetAttack(1), Effects.SetMaxHealth(1))
			});

			// [JAIL_502] Alarm-o-Matic - At the start of your turn, swap this minion with a random one in your opponent's hand.
			cards["JAIL_502"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var self = (Minion)s;
						if (self.Zone != c.BoardZone || self.ToBeDestroyed)
							return;
						IPlayable inHand = M74.RandomOf(g, c.Opponent.HandZone.Where(p =>
							p.Card.Type == CardType.MINION).ToList());
						if (inHand == null || c.BoardZone.IsFull)
							return;
						c.Opponent.HandZone.Remove(inHand);
						c.BoardZone.Remove(self);
						IPlayable asCard = Entity.FromCard(c.Opponent, self.Card);
						c.Opponent.HandZone.Add(asCard);
						M85.Summon(g, c, self, inHand.Card);
					})
				}
			});

			// [JAIL_986] Frantic Forger - Battlecry: Get a random playable spell. It is Temporary.
			cards["JAIL_986"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card card = GoldwingMinionsCardsGen.RandomCard(g, p =>
						p.Type == CardType.SPELL && p.Cost <= c.RemainingMana);
					M64.AddTemporary(g, c, s, card);
				})
			});

			// [JAIL_852] Togwaggle, Smuggler King - Battlecry: Shuffle both players' hands together.
			cards["JAIL_852"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c.HandZone.ShuffleTogether(c.Opponent.HandZone))
			});

			// [JAIL_861] Noxious Bribe - Discover a Choose One card. It has both effects combined. Give your opponent a plain copy.
			cards["JAIL_861"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, p => p.ChooseOne);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (!(t2 is IPlayable picked))
								return;
							picked[GameTag.CHOOSE_BOTH] = 1;
							GoldwingMinionsCardsGen.AddToHand(c2.Opponent, s2, picked.Card);
						}));
				})
			});
			cards["JAIL_861e"] = new CardDef(new Power());

			// [JAIL_887] Zuramat's Prison - Choose a card to discard to summon a 5/5 Taunt.
			// Deathrattle: Free Zuramat who plays one each turn!
			cards["JAIL_887"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable[] options = c.HandZone.ToArray();
					if (options.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, options, ChoiceType.GENERAL, ChoiceAction.STACK,
						options.Select(p => p.Card).ToArray(), new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (!(t2 is IPlayable picked))
								return;
							IPlayable original = Original(st2, c2, picked);
							if (original == null)
								return;
							Generic.DiscardBlock.Invoke(c2, original);
							Enchantment marker = Enchantment.GetInstance(c2, (IPlayable)s2, c2.Hero, Cards.FromId("JAIL_887t2e"));
							marker.CapturedCard = original.Card;
							M85.Summon(g2, c2, s2, Cards.FromId("JAIL_887t3"));
						}));
				}),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					M85.Summon(g, c, s, Cards.FromId("JAIL_887t2")))
			});
			cards["JAIL_887t2e"] = new CardDef(new Power());
			cards["JAIL_887t2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Enchantment marker = c.Hero.AppliedEnchantments?
							.FirstOrDefault(e => e.Card.Id == "JAIL_887t2e");
						if (marker == null || marker.CapturedCard == null)
							return;
						Card card = marker.CapturedCard;
						marker.Remove();
						if (card.Type == CardType.MINION)
							M85.Summon(g, c, s, card);
						else if (card.Type == CardType.SPELL)
							M69.Recast(g, c, s, card, true);
						else
							GoldwingMinionsCardsGen.AddToHand(c, s, card);
					})
				}
			});

			// [JAIL_474] Jade Guardians - Get two random 8-Cost minions. They cost (1) less for each card you played for 2 Mana this game.
			cards["JAIL_474"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int reduction = c.NumCardsPlayedForTwoMana;
					for (int i = 0; i < 2; i++)
					{
						Card card = M85.RandomMinionOfCost(g, 8);
						if (card == null)
							return;
						GoldwingMinionsCardsGen.AddToHand(c, s, card);
						M85.ReduceCost(g, s, c.HandZone.LastOrDefault(), reduction);
					}
				})
			});

			// [JAIL_734] Hellraiser - Battlecry: Discover a card in your deck. If it's empty, gain +4/+4 instead.
			cards["JAIL_734"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.DeckZone.Count == 0)
					{
						M74.Enchant(g, s, s, "JAIL_734e");
						return;
					}
					M64.DiscoverFromDeck(g, c, s, p => true, null);
				})
			});
			cards["JAIL_734e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(4)) });

			// [JAIL_851] Inspector Murloc Holmes - Battlecry: Investigate a card in the enemy hand.
			// If they play a card with that name next turn, get 3 Coins.
			cards["JAIL_851"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M85.ChooseEnemyHandCard(g, c, s, 4,
					new CustomTask((cg, cc, source, chosen, stack) =>
					{
						Generic.AddEnchantmentBlock(cg, Cards.FromId("JAIL_851e1"), (IPlayable)source, cc.Hero);
						Enchantment marker = cc.Hero.AppliedEnchantments?
							.LastOrDefault(e => e.Card.Id == "JAIL_851e1");
						if (marker == null)
							return;
						marker.CapturedCard = chosen.Card;
						marker[GameTag.TAG_SCRIPT_DATA_NUM_1] = cg.Turn;
					})))
			});
			cards["JAIL_851e1"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.AFTER_PLAY_CARD)
					{
						TriggerSource = TriggerSource.ALL,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							var e = (Enchantment)s;
							if (e.CapturedCard == null || !(t is IPlayable played) || played.Controller != c.Opponent ||
								played.Card.Name != e.CapturedCard.Name || g.Turn != e[GameTag.TAG_SCRIPT_DATA_NUM_1] + 1)
								return;
							e.Remove();
							GiveCoins(g, c, e, 3);
						})
					},
					new Trigger(TriggerType.TURN_END)
					{
						EitherTurn = true,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (g.CurrentPlayer == c.Opponent)
								((Enchantment)s).Remove();
						})
					})
			});
		}
	}
}
