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
using M68 = SabberStoneCore.CardSets.Standard.DeckMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Deck, draw and hand-cost cards, Starship pieces, Discover-and-summon.</summary>
	internal static class RivendareWarriderCardsGen
	{
		private static readonly string[] Horsemen = { "NX2_034", "NX2_034t", "NX2_034t1", "NX2_034t2" };

		private static readonly Dictionary<int, System.Func<Card, bool>> OtherClassSpellsByCost =
			new Dictionary<int, System.Func<Card, bool>>();

		/// <summary>One stable Func per cost: CastRandomSpellTask caches its pool by the Func instance.</summary>
		private static System.Func<Card, bool> OtherClassSpells(int cost)
		{
			lock (OtherClassSpellsByCost)
			{
				if (!OtherClassSpellsByCost.TryGetValue(cost, out System.Func<Card, bool> filter))
					OtherClassSpellsByCost[cost] = filter = card => card.Type == CardType.SPELL && !card.IsQuest &&
						card.Cost == cost && card.Class != CardClass.ROGUE && card.Class != CardClass.NEUTRAL;
				return filter;
			}
		}

		private static ISimpleTask HorsemanDeathrattle() => new CustomTask((g, c, s, t, st) =>
		{
			HashSet<string> dead = new HashSet<string>(c.GraveyardZone.Select(p => p.Card.Id));
			if (Horsemen.All(dead.Contains))
				c.Opponent.Hero.Destroy();
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TSC_919] Azsharan Sentinel - Taunt. Deathrattle: Put a 'Sunken Sentinel' on the bottom of your deck.
			cards["TSC_919"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!c.DeckZone.IsFull)
						Entity.FromCard(c, Cards.FromId("TSC_919t"), null, c.DeckZone, -1, 0, s);
				})
			});
			cards["TSC_919t"] = new CardDef();

			// [MAW_016] Order in the Court - Reorder your deck from highest Cost to lowest Cost. Draw a card.
			cards["MAW_016"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M68.Reorder(c, c.DeckZone.OrderBy(p => p.Cost).ToList());
					Generic.Draw(c);
				})
			});

			// [ONY_028] Mi'da, Pure Light - Divine Shield, Lifesteal. Deathrattle: Shuffle a Fragment into your deck that
			// resummons Mi'da when drawn.
			cards["ONY_028"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("ONY_028t", EntityType.DECK) });
			cards["ONY_028t"] = new CardDef(new Power { TopdeckTask = new SummonTask("ONY_028") });

			// [NX2_034] Rivendare, Warrider - Deathrattle: Shuffle the other 3 Horsemen into your deck.
			// The other Horsemen: Deathrattle: If you had all four Horsemen die this game, destroy the enemy hero.
			cards["NX2_034"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (string id in Horsemen.Skip(1))
						new AddCardTo(id, EntityType.DECK).Process(g, c, s, t, st);
				})
			});
			foreach (string id in Horsemen.Skip(1))
				cards[id] = new CardDef(new Power { DeathrattleTask = HorsemanDeathrattle() });

			// [RLK_593] Lor'themar Theron - Battlecry: Double the stats of all minions in your deck.
			cards["RLK_593"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.DeckZone.Where(d => d.Card.Type == CardType.MINION).ToList())
						M74.Enchant(g, s, p, "RLK_593e");
				})
			});
			cards["RLK_593e"] = new CardDef(new Power
			{
				Enchant = new Enchant(ATK.Effect(EffectOperator.MUL, 2), Health.Effect(EffectOperator.MUL, 2))
			});

			// [NX2_001] Tear Reality - Add 2 random Mage spells from the past to your hand. They cost (2) less.
			cards["NX2_001"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Card> pool = DarkGiftCardsGen.PastPool()
						.Where(p => p.Type == CardType.SPELL && p.Implemented && Cards.IsClassCard(p, CardClass.MAGE)).ToList();
					for (int i = 0; i < 2 && pool.Count > 0; i++)
					{
						Card pick = pool[g.Random.Next(pool.Count)];
						int before = c.HandZone.Count;
						M85.AddToHand(c, s, pick);
						if (c.HandZone.Count > before)
							M85.ReduceCost(g, s, c.HandZone.Last(), 2);
					}
				})
			});

			// [GDB_474] Warp Drive - Draw 2 cards. If you're building a Starship, they cost (2) less.
			cards["GDB_474"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool building = StarshipMechanics.Construction(c) != null;
					for (int i = 0; i < 2; i++)
					{
						IPlayable drawn = Generic.Draw(c);
						if (building && drawn?.Zone is HandZone)
							M85.ReduceCost(g, s, drawn, 2);
					}
				})
			});

			// [GDB_112] Soulbound Spire - Deathrattle: Summon a minion with Cost equal to this minion's Attack (up to 10).
			// Starship Piece: the launched ship carries the same Deathrattle (GDB_112e).
			ISimpleTask spire = new CustomTask((g, c, s, t, st) =>
			{
				if (!(s is Minion dying))
					return;
				int cost = System.Math.Min(10, System.Math.Max(0, dying.AttackDamage));
				M85.Summon(g, c, s, M85.RandomMinionOfCost(g, cost));
			});
			cards["GDB_112"] = new CardDef(new Power { DeathrattleTask = spire });
			cards["GDB_112e"] = new CardDef(new Power { DeathrattleTask = spire });

			// [TIME_102] Circadiamancer - Battlecry: Add a random 8-Cost minion to your hand. At the start of your turns,
			// reduce its Cost by (1).
			cards["TIME_102"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card pick = M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 8);
					int before = c.HandZone.Count;
					M85.AddToHand(c, s, pick);
					if (c.HandZone.Count > before)
						M74.Enchant(g, s, c.HandZone.Last(), "TIME_102e");
				})
			});
			cards["TIME_102e"] = cards["CATA_566e"];

			// [TIME_049] Dangerous Variant - At the start of your turn, transform into a random 5-Cost minion.
			cards["TIME_049"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion variant) || variant.Zone?.Type != Zone.PLAY)
							return;
						Card replacement = M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 5);
						if (replacement != null)
							Generic.ChangeEntityBlock(c, variant, replacement, true);
					})
				}
			});

			// [TTN_039] Watcher of the Sun - Battlecry: Get a random Holy spell. Forge: Also restore 6 Health to your hero.
			cards["TTN_039"] = new CardDef(new Power { PowerTask = HolySpell(false) });
			cards["TTN_039t"] = new CardDef(new Power { PowerTask = HolySpell(true) });

			// [CATA_786] Chaos Supplicant - After you cast a spell, cast a random spell of the same Cost from another class.
			cards["CATA_786"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t == null || !(s is Minion supplicant) || supplicant.Zone?.Type != Zone.PLAY)
							return;
						// CastRandomSpellTask casts its target argument when it is a spell, so none is passed.
						new CastRandomSpellTask(OtherClassSpells(t.Card.Cost)).Process(g, c, s, null, st);
					})
				}
			});

			// [CORE_AV_107] Glaciate - Discover an 8-Cost minion. Summon and Freeze it.
			cards["CORE_AV_107"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Cost == 8);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is Minion summoned && summoned.Zone is BoardZone)
								summoned.IsFrozen = true;
						}));
				})
			});

			// [DINO_409] Techysaurus - Taunt. Costs (1) less for each card you've played this game that didn't start in your deck.
			cards["DINO_409"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p =>
					p.Controller.PlayHistory.Count(e => !p.Controller.StartingDeckIds.Contains(e.SourceId)))
			});
		}

		private static ISimpleTask HolySpell(bool restore) => new CustomTask((g, c, s, t, st) =>
		{
			Card spell = M63.RandomCard(g, p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == TheUnseenAtlasDrawCardsGen.HolySpellSchool);
			M85.AddToHand(c, s, spell);
			if (restore)
				new HealTask(6, EntityType.HERO).Process(g, c, s, t, st);
		});
	}
}
