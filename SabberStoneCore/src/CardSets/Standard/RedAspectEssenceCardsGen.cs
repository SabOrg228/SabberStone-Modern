// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
using MinionPlayFixture = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// hard-tier subsystems. Nozdormu the Eternal (turn timer), Irida Sinseeker (the Void),
	/// Bob the Bartender (Battlegrounds actions), Dragon Soul, Shattered (Essences cast together while adjoining in hand),
	/// Timethief Rafaam (Fabled+ deck of 40 with ten Rafaams). Rules from replays, see the source replays.
	/// State lives in entity tags (engine-only numbers 99001+) so it survives Game.Clone.
	/// </summary>
	internal static class RedAspectEssenceCardsGen
	{
		/// <summary>On a card in SETASIDE: it was sent to the Void by Irida Sinseeker.</summary>
		internal const GameTag InVoid = (GameTag)99001;
		/// <summary>On an Essence in hand: the id of the played Essence it adjoined, cast together with it.</summary>
		private const GameTag CastWith = (GameTag)99002;

		/// <summary>Turn length set by Nozdormu (replay 02.11.2026: TIMEOUT 25 on both players, the card text says 15).</summary>
		internal const int NozdormuTimeout = 25;

		private static readonly HashSet<string> Essences = new HashSet<string>
		{
			"CATA_EVENT_110t2", "CATA_EVENT_110t3", "CATA_EVENT_110t4", "CATA_EVENT_110t5", "CATA_EVENT_110t6",
			"CATA_EVENT_110t7"
		};

		internal static readonly string[] RafaamBundle =
		{
			"TIME_005t1", "TIME_005t2", "TIME_005t3", "TIME_005t4", "TIME_005t5", "TIME_005t6", "TIME_005t7",
			"TIME_005t8", "TIME_005t9"
		};

		private static readonly HashSet<string> Rafaams = new HashSet<string>(RafaamBundle.Prepend("TIME_005"));

		internal static bool IsRafaam(Card card) => card != null && Rafaams.Contains(card.Id);

		private static readonly SelfCondition RafaamCondition = new SelfCondition(p => IsRafaam(p.Card));

		private static bool HoldingRafaam(Controller c) => c.HandZone.Any(p => IsRafaam(p.Card));

		private static int RafaamsPlayed(Controller c) => c.PlayHistory.Count(e => IsRafaam(e.SourceCard));

		private static void ToHand(Controller c, Card card, IEntity creator)
		{
			IPlayable copy = Entity.FromCard(c, card);
			copy[GameTag.DISPLAYED_CREATOR] = creator.Id;
			Generic.AddHandPhase(c, copy);
		}

		private static IEnumerable<Minion> AllMinions(Game g) => g.Player1.BoardZone.Concat(g.Player2.BoardZone).ToList();

		// ------------------------------------------------------------------
		// Engine hooks
		// ------------------------------------------------------------------

		/// <summary>
		/// PlayCard hook, right after the played card left the hand: the Essences that adjoined it (the run of Essences on
		/// both sides, so each cast one casts its own neighbours) are marked to be cast together with it.
		/// Replay 98c2abd0: Red Aspect Essence played, the adjoining Bronze one left the hand and was cast inside its block.
		/// </summary>
		internal static void AfterHandRemoval(Controller c, IPlayable source, int handPosition)
		{
			if (!Essences.Contains(source.Card.Id))
				return;
			for (int i = handPosition - 1; i >= 0 && Essences.Contains(c.HandZone[i].Card.Id); i--)
				c.HandZone[i][CastWith] = source.Id;
			for (int i = handPosition; i < c.HandZone.Count && Essences.Contains(c.HandZone[i].Card.Id); i++)
				c.HandZone[i][CastWith] = source.Id;
		}

		private static ISimpleTask Essence(ISimpleTask effect) => ComplexTask.Create(effect, new CustomTask((g, c, s, t, st) =>
		{
			foreach (IPlayable next in c.HandZone.Where(p => p[CastWith] == s.Id).OrderBy(p => p.ZonePosition).ToList())
			{
				next[CastWith] = 0;
				if (next.Zone != c.HandZone || !Generic.RemoveFromZone(c, next))
					continue;
				ICharacter target = ((Playable)next).GetRandomValidTarget();
				g.TaskQueue.StartEvent();
				Generic.CastSpell.Invoke(c, g, (Spell)next, target, 0);
				g.TaskQueue.EndEvent();
			}
		}));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [CS3_035] Nozdormu the Eternal - Start of Game: If this is in BOTH players' decks, turns are only 15 seconds
			// long. Replays: one Start of Game block puts CS3_035e on both players and sets TIMEOUT 25; without a second
			// copy in the enemy deck (two September games) nothing happens.
			cards["CS3_035"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.START_OF_GAME)
				{
					Condition = new SelfCondition(p => new[] { p.Controller, p.Controller.Opponent }.All(c =>
						c.DeckZone.Concat(c.HandZone).Any(e => e.Card.Id == "CS3_035"))),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (c.TimeOut == NozdormuTimeout && c.Opponent.TimeOut == NozdormuTimeout)
							return;
						foreach (Controller player in new[] { c, c.Opponent })
							Generic.AddEnchantmentBlock(g, Cards.FromId("CS3_035e"), (IPlayable)s, player);
					})
				}
			});
			// [CS3_035e] Nozdormu Time - Turns are 15 seconds long. On the player: Controller.TimeOut.
			cards["CS3_035e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.TIMEOUT, EffectOperator.SET, NozdormuTimeout))
			});

			// [JAIL_719] Irida Sinseeker - Lifesteal. Battlecry: Send your deck to the Void, except 1 card. At the start
			// of your turns, get two cards from the Void. Replay 990380ed: the deck goes to SETASIDE, The Void (JAIL_719e2)
			// on the player; at the start of each own turn two of those cards go to the hand.
			cards["JAIL_719"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> deck = c.DeckZone.ToList();
					if (deck.Count > 1)
					{
						IPlayable keep = deck[g.Random.Next(deck.Count)];
						g.OnRandomHappened(true);
						foreach (IPlayable card in deck.Where(p => p != keep))
						{
							c.DeckZone.Remove(card);
							card[InVoid] = 1;
							c.SetasideZone.Add(card);
						}
					}
					Generic.AddEnchantmentBlock(g, Cards.FromId("JAIL_719e2"), (IPlayable)s, c);
				})
			});
			// [JAIL_719e2] The Void - Get 2 cards from the Void each turn.
			cards["JAIL_719e2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						for (int i = 0; i < 2; i++)
						{
							List<IPlayable> voided = c.SetasideZone.Where(p => p[InVoid] > 0).ToList();
							if (voided.Count == 0)
								return;
							IPlayable card = voided[g.Random.Next(voided.Count)];
							g.OnRandomHappened(voided.Count > 1);
							c.SetasideZone.Remove(card);
							card[InVoid] = 0;
							Generic.AddHandPhase(c, card);
						}
					})
				}
			});

			// [BG31_BOB] Bob the Bartender - Battlecry: Choose an action from the Battlegrounds! Replays: all four actions
			// are offered (BG31_BOBt..t4), the picked one is cast.
			cards["BG31_BOB"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.CAST,
						new[] { "BG31_BOBt", "BG31_BOBt2", "BG31_BOBt3", "BG31_BOBt4" }.Select(Cards.FromId).ToArray(), null))
			});
			// [BG31_BOBt] Freeze the Shop - Freeze all enemy minions.
			cards["BG31_BOBt"] = new CardDef(new Power { PowerTask = ComplexTask.Freeze(EntityType.OP_MINIONS) });
			// [BG31_BOBt2] Recruit a Minion - Put a copy of an enemy minion into your hand. Your opponent gets 3 Coins.
			cards["BG31_BOBt2"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var enemies = c.Opponent.BoardZone.Where(m => !m.Untouchable && !m.ToBeDestroyed).Select(m => m.Id).ToList();
					if (enemies.Count == 0) return;
					Generic.QueueChoice(c, new Choice(c)
					{
						ChoiceType = ChoiceType.GENERAL,
						ChoiceAction = ChoiceAction.KEEP,
						Choices = enemies,
						SourceId = s.Id,
						AfterChooseTask = new CustomTask((game, owner, source, pick, stack) =>
						{
							ToHand(owner, pick.Card, source);
							for (int i = 0; i < 3; i++)
								ToHand(owner.Opponent, Cards.FromId("GAME_005"), source);
						})
					});
				})
			});
			// [BG31_BOBt3] Refresh the Tavern - Discover a 3-Cost minion. Refresh 3 Mana Crystals.
			cards["BG31_BOBt3"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					MinionPlayFixture.Discover(p => p.Type == CardType.MINION && p.Cost == 3),
					new CustomTask((g, c, s, t, st) => c.UsedMana = Math.Max(0, c.UsedMana - 3)))
			});
			// [BG31_BOBt4] Find a Triple - Draw a minion. Get 2 copies of it.
			cards["BG31_BOBt4"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION);
					if (drawn == null)
						return;
					for (int i = 0; i < 2; i++)
						ToHand(c, drawn.Card, s);
				})
			});

			// [CATA_EVENT_110] Dragon Soul, Shattered - Start of Game: Break into 6 Essences. Adjoining Essences are cast
			// together. Replays: the card goes to SETASIDE, one of each Essence is shuffled into the deck.
			cards["CATA_EVENT_110"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.START_OF_GAME)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var dragonSoul = (IPlayable)s;
						dragonSoul.Zone.Remove(dragonSoul);
						c.SetasideZone.Add(dragonSoul);
						foreach (string id in Essences.OrderBy(id => id))
						{
							if (c.DeckZone.IsFull)
								break;
							IPlayable essence = Entity.FromCard(c, Cards.FromId(id));
							essence[GameTag.DISPLAYED_CREATOR] = s.Id;
							c.DeckZone.AddAtRandomPosition(essence);
						}
					})
				}
			});
			var enemyTarget = new Dictionary<PlayReq, int> { [PlayReq.REQ_TARGET_TO_PLAY] = 0, [PlayReq.REQ_ENEMY_TARGET] = 0 };
			// [CATA_EVENT_110t2] Red Aspect Essence - Deal 8 damage to an enemy. Cast every adjoining Aspect Essence.
			cards["CATA_EVENT_110t2"] = new CardDef(enemyTarget, new Power
			{
				PowerTask = Essence(new DamageTask(8, EntityType.TARGET, true))
			});
			// [CATA_EVENT_110t3] Blue Aspect Essence - Draw 3 spells.
			cards["CATA_EVENT_110t3"] = new CardDef(new Power
			{
				PowerTask = Essence(new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3; i++)
						M74.DrawWhere(g, c, p => p.Card.Type == CardType.SPELL);
				}))
			});
			// [CATA_EVENT_110t4] Bronze Aspect Essence - Refresh 8 Mana Crystals.
			cards["CATA_EVENT_110t4"] = new CardDef(new Power
			{
				PowerTask = Essence(new CustomTask((g, c, s, t, st) => c.UsedMana = Math.Max(0, c.UsedMana - 8)))
			});
			// [CATA_EVENT_110t5] Black Aspect Essence - Gain 12 Armor.
			cards["CATA_EVENT_110t5"] = new CardDef(new Power { PowerTask = Essence(new ArmorTask(12)) });
			// [CATA_EVENT_110t6] Green Aspect Essence - Summon an 8/8 Dragon.
			cards["CATA_EVENT_110t6"] = new CardDef(new Power { PowerTask = Essence(new SummonTask("CATA_EVENT_110t6t")) });
			cards["CATA_EVENT_110t6t"] = new CardDef();
			// [CATA_EVENT_110t7] Storm Aspect Essence - Deal 4 damage to all enemy minions.
			cards["CATA_EVENT_110t7"] = new CardDef(new Power
			{
				PowerTask = Essence(new DamageTask(4, EntityType.OP_MINIONS, true))
			});

			AddRafaam(cards);
		}

		private static void AddRafaam(IDictionary<string, CardDef> cards)
		{
			// [TIME_005] Timethief Rafaam - Fabled+. Your deck size is 40, but has 10 Rafaams! Battlecry: If you played the
			// rest, destroy the enemy hero. The deck rule is DeckRules (bundle of TIME_005t1..t9, deck size 40).
			// Replay 0e14690b: the enemy hero gets TO_BE_DESTROYED and the game ends in the death phase.
			cards["TIME_005"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var played = new HashSet<string>(c.PlayHistory.Select(e => e.SourceCard?.Id));
					if (RafaamBundle.All(played.Contains))
						new DestroyTask(EntityType.OP_HERO).Process(g, c, s, t, st);
				})
			});

			// [TIME_005t1] Tiny Rafaam - Battlecry and Deathrattle: Draw a Rafaam.
			ISimpleTask drawRafaam = new CustomTask((g, c, s, t, st) => M74.DrawWhere(g, c, p => IsRafaam(p.Card)));
			cards["TIME_005t1"] = new CardDef(new Power { PowerTask = drawRafaam, DeathrattleTask = drawRafaam });

			// [TIME_005t2] Green Rafaam - Battlecry: Give other Rafaams in your hand and battlefield +2/+2.
			cards["TIME_005t2"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable rafaam in c.HandZone.Concat<IPlayable>(c.BoardZone).Where(p => p != s && IsRafaam(p.Card)).ToList())
						M74.Enchant(g, s, rafaam, "TIME_005t2e");
				})
			});
			cards["TIME_005t2e"] = new CardDef(new Power { Enchant = Enchants.Enchants.GetAutoEnchantFromText("TIME_005t2e") });

			// [TIME_005t3] Explorer Rafaam - Battlecry: Discover a Rafaam from your deck.
			cards["TIME_005t3"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M.DiscoverFromDeck(g, c, s, p => IsRafaam(p.Card), null))
			});

			// [TIME_005t4] Warchief Rafaam - Battlecry: Gain 5 Armor. If you're holding another Rafaam, gain 5 more.
			cards["TIME_005t4"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					new ArmorTask(HoldingRafaam(c) ? 10 : 5).Process(g, c, s, t, st))
			});

			// [TIME_005t5] Mindflayer R'faam - Taunt. Battlecry: If you're holding another Rafaam, summon a copy of this.
			cards["TIME_005t5"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (HoldingRafaam(c))
						new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT).Process(g, c, s, t, st);
				})
			});

			// [TIME_005t6] Calamitous Rafaam - Battlecry: Deal 6 damage to all minions that aren't Rafaam.
			cards["TIME_005t6"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in AllMinions(g).Where(m => !IsRafaam(m.Card)))
						Generic.DamageCharFunc((IPlayable)s, m, 6, false);
				})
			});

			// [TIME_005t7] Giant Rafaam - Rush. Costs (1) less for each Rafaam you've played this game.
			cards["TIME_005t7"] = new CardDef(new Power { Aura = new AdaptiveCostEffect(p => RafaamsPlayed(p.Controller)) });

			// [TIME_005t8] Murloc Rafaam - Battlecry: The next Rafaam you play costs (3) less.
			cards["TIME_005t8"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("TIME_005t8e", EntityType.CONTROLLER) });
			cards["TIME_005t8e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(3))
				{
					Condition = RafaamCondition,
					RemoveTrigger = (TriggerType.PLAY_MINION, RafaamCondition)
				}
			});

			// [TIME_005t9] Archmage Rafaam - Battlecry: Transform all minions that aren't Rafaam into 1/1 Sheep.
			cards["TIME_005t9"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card sheep = Cards.FromId("TIME_005t9t");
					foreach (Minion m in AllMinions(g).Where(m => !IsRafaam(m.Card)))
						Generic.TransformBlock(m.Controller, sheep, m);
				})
			});
			cards["TIME_005t9t"] = new CardDef();
		}
	}
}
