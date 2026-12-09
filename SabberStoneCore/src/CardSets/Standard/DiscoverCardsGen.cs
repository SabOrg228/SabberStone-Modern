// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M66 = SabberStoneCore.CardSets.Standard.RewindCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using P64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Discover and random-grant cards.
	/// </summary>
	internal static class DiscoverCardsGen
	{
		private const int Frost = 3, Holy = 5, Shadow = 6;   // SPELL_SCHOOL tag values (SpellSchoolMetadata)

		private static readonly Dictionary<PlayReq, int> EnemyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static bool IsSpellOf(Card p, int school) => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == school;

		private static bool IsOtherClass(Card p, CardClass own) => p.Class != own && p.Class != CardClass.NEUTRAL;

		private static void Offer(Controller c, IEntity source, Card[] choices, ChoiceAction action, ISimpleTask afterPick = null)
		{
			if (choices.Length > 0)
				Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, action, choices, afterPick);
		}

		/// <summary>Gives <paramref name="count"/> random cards matching <paramref name="filter"/> to the hand.</summary>
		private static ISimpleTask RandomToHand(Func<Card, bool> filter, int count = 1) => new CustomTask((g, c, s, t, st) =>
		{
			for (int i = 0; i < count; i++)
				M66.AddToHand(c, s, M63.RandomCard(g, filter));
		});

		/// <summary>Discover a minion to summon; after the pick <paramref name="repeats"/> more discovers follow.</summary>
		private static void DiscoverSummon(Game g, Controller c, IEntity s, Func<Card, bool> filter, int repeats)
		{
			ISimpleTask next = repeats > 0
				? new CustomTask((g2, c2, s2, t2, st2) => DiscoverSummon(g2, c2, s2, filter, repeats - 1))
				: null;
			Offer(c, s, P64.DiscoverChoices(g, c, filter), ChoiceAction.SUMMON, next);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [REV_947] Muckborn Servant - Taunt. Battlecry: Discover a Paladin card.
			cards["REV_947"] = new CardDef(new Power
			{
				PowerTask = M63.Discover(p => true, only: CardClass.PALADIN)
			});

			// [TLC_334] Relic of Kings - Discover a spell from any class that costs (8) or more. It costs (1).
			cards["TLC_334"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Offer(c, s,
					P64.DiscoverChoices(g, c, p => p.Type == CardType.SPELL && p.Cost >= 8, anyClass: true), ChoiceAction.HAND,
					new CustomTask((g2, c2, s2, t2, st2) => Effects.SetCost(1).ApplyTo(t2))))
			});

			// [TLC_514] Merchant of Legend - Battlecry: Discover a Legendary minion. Shuffle the other two into your deck.
			cards["TLC_514"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Offer(c, s,
					P64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Rarity == Rarity.LEGENDARY), ChoiceAction.HAND,
					new CustomTask((g2, c2, s2, t2, st2) =>
					{
						foreach (int id in c2.Choice.Choices.ToList())
							if (id != t2.Id)
								Generic.ShuffleIntoDeck.Invoke(c2, s2, Entity.FromCard(c2, g2.IdEntityDic[id].Card));
					})))
			});

			// [TOY_374] Spot the Difference - Discover a 3-Cost minion to summon. If your deck has no minions, repeat this.
			cards["TOY_374"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					DiscoverSummon(g, c, s, p => p.Type == CardType.MINION && p.Cost == 3,
						c.DeckZone.Any(p => p.Card.Type == CardType.MINION) ? 0 : 1))
			});

			// [ONY_029] Drakefire Amulet - Tradeable. Discover 2 Dragons. Summon them.
			cards["ONY_029"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					DiscoverSummon(g, c, s, p => p.Type == CardType.MINION && p.IsRace(Race.DRAGON), 1))
			});

			// [YOG_410] Assembly Line - Discover a Mech from another class.
			cards["YOG_410"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					CardClass own = c.HeroClass;
					M63.Discover(p => p.Type == CardType.MINION && p.IsRace(Race.MECHANICAL) && IsOtherClass(p, own), anyClass: true)
						.Process(g, c, s, t, st);
				})
			});
			cards["YOG_410e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
			cards["YOG_410e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) });

			// [YOD_013] Cleric of Scales - Battlecry: If you're holding a Dragon, Discover a spell from your deck.
			cards["YOD_013"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (M63.Holding(c, Race.DRAGON))
						P64.DiscoverFromDeck(g, c, s, p => p.Card.Type == CardType.SPELL, null);
				})
			});

			// [TTN_735] Northern Navigation - Discover a spell from your deck. If it's a Frost spell, Freeze a random enemy minion.
			cards["TTN_735"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					P64.DiscoverFromDeck(g, c, s, p => p.Card.Type == CardType.SPELL, (g2, c2, s2, drawn) =>
					{
						if (drawn.Card[GameTag.SPELL_SCHOOL] != Frost)
							return;
						Minion victim = M74.RandomOf(g2, M74.Row(c2.Opponent).ToList());
						if (victim != null)
							victim.IsFrozen = true;
					}))
			});

			// [SCH_350] Wand Thief - Combo: Discover a Mage spell.
			cards["SCH_350"] = new CardDef(new Power
			{
				ComboTask = M63.Discover(p => p.Type == CardType.SPELL, only: CardClass.MAGE)
			});

			// [BE_220] Entropic Rift - Get two random Shadow Spells.
			cards["BE_220"] = new CardDef(new Power { PowerTask = RandomToHand(p => IsSpellOf(p, Shadow), 2) });

			// [JAIL_125] Cold Snap - Freeze an enemy. Get a random Frost spell.
			cards["JAIL_125"] = new CardDef(EnemyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					((ICharacter)t).IsFrozen = true;
					M66.AddToHand(c, s, M63.RandomCard(g, p => IsSpellOf(p, Frost)));
				})
			});

			// [EDR_999] Gnawing Greenfin - Battlecry: Get a random Murloc.
			cards["EDR_999"] = new CardDef(new Power
			{
				PowerTask = RandomToHand(p => p.Type == CardType.MINION && p.IsRace(Race.MURLOC))
			});

			// [MEND_045] Seeding Dragon - Taunt. Deathrattle: Get a random Dragon. It costs (2) less.
			cards["MEND_045"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable dragon = M66.AddToHand(c, s, M63.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.DRAGON)));
					if (dragon != null)
						Effects.ReduceCost(2).ApplyTo(dragon);
				})
			});

			// [ETC_535] Synthesize - Add a random 1, 2, and 3-Cost Elemental to your hand.
			cards["ETC_535"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int cost = 1; cost <= 3; cost++)
					{
						int n = cost;
						M66.AddToHand(c, s, M63.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.ELEMENTAL) && p.Cost == n));
					}
				})
			});

			// [TLC_814] Twilight Mender - Deathrattle: Get a random Holy and Shadow spell.
			cards["TLC_814"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					M66.AddToHand(c, s, M63.RandomCard(g, p => IsSpellOf(p, Holy)));
					M66.AddToHand(c, s, M63.RandomCard(g, p => IsSpellOf(p, Shadow)));
				})
			});

			// [TTN_925] Kaja'mite Creation - Battlecry: Discover a spell from another class that costs (3) or less.
			cards["TTN_925"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					CardClass own = c.HeroClass;
					M63.Discover(p => p.Type == CardType.SPELL && p.Cost <= 3 && IsOtherClass(p, own), anyClass: true)
						.Process(g, c, s, t, st);
				})
			});

			// [VAC_335] Petty Theft - Get two random 1-Cost spells from other classes.
			cards["VAC_335"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					CardClass own = c.HeroClass;
					RandomToHand(p => p.Type == CardType.SPELL && p.Cost == 1 && IsOtherClass(p, own), 2).Process(g, c, s, t, st);
				})
			});

			// [YOG_524] Shock Hopper - Battlecry: Get a random Overload card.
			cards["YOG_524"] = new CardDef(new Power { PowerTask = RandomToHand(p => p[GameTag.OVERLOAD] > 0) });

			// [LEG_CS3_015] Selective Breeder - Battlecry: Discover a copy of a Beast in your deck.
			cards["LEG_CS3_015"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Card> beasts = c.DeckZone.Where(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.BEAST))
						.Select(p => p.Card).GroupBy(card => card.Id).Select(grp => grp.First()).ToList();
					var offers = new List<Card>();
					while (offers.Count < 3 && beasts.Count > 0)
					{
						int i = g.Random.Next(beasts.Count);
						offers.Add(beasts[i]);
						beasts.RemoveAt(i);
					}
					if (offers.Count == 0)
						return;
					g.OnRandomHappened(true);
					Offer(c, s, offers.ToArray(), ChoiceAction.HAND);
				})
			});
		}
	}
}
