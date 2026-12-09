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
using SabberStoneCore.Triggers;
using M = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Dark Gift cards and the gifts' enchantments (pool of ten seen in the
	/// replays). The gift itself is applied by <see cref="EmeraldDreamMechanics.ApplyDarkGift"/>.
	/// </summary>
	internal static class DarkGiftCardsGen
	{
		/// <summary>Discover from the format pool (class and neutral cards) with a Dark Gift on every option.</summary>
		private static ISimpleTask DiscoverGifted(Func<Card, bool> filter,
			Action<Game, Controller, IEntity, IPlayable, Choice> afterPick = null) =>
			new CustomTask((g, c, s, t, st) =>
				M.DiscoverWithDarkGift(g, c, s, M.DiscoverChoices(g, c, filter), afterPick));

		private static bool IsMinion(Card p) => p.Type == CardType.MINION;

		private static HashSet<Card> _standard;

		/// <summary>"From the past": collectible cards that are not in Standard.</summary>
		internal static IEnumerable<Card> PastPool()
		{
			_standard ??= new HashSet<Card>(Cards.AllStandard);
			return Cards.AllWild.Where(p => !_standard.Contains(p));
		}

		/// <summary>Nightmare Fuel: up to three distinct minions of the opponent's deck, as copies.</summary>
		private static ISimpleTask DiscoverOpponentDeckMinion(bool gift) => new CustomTask((g, c, s, t, st) =>
		{
			List<Card> pool = c.Opponent.DeckZone.Where(p => p.Card.Type == CardType.MINION)
				.Select(p => p.Card).Distinct().ToList();
			if (pool.Count == 0)
				return;
			var choices = new List<Card>();
			while (choices.Count < 3 && pool.Count > 0)
			{
				int i = g.Random.Next(pool.Count);
				choices.Add(pool[i]);
				pool.RemoveAt(i);
			}
			g.OnRandomHappened(true);
			M.DiscoverWithDarkGift(g, c, s, choices.ToArray(), gift: gift);
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// ---------------- gifts (enchantments EDR_100t*e) ----------------

			// [EDR_100t] Waking Terror - +3 Attack and Lifesteal.
			cards["EDR_100te"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3), Effects.Lifesteal)
			});

			// [EDR_100t1] Well Rested - +2/+2 and Elusive.
			cards["EDR_100t1e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2),
					Effects.CantBeTargetedBySpellsAndHeroPowers, new Effect(GameTag.ELUSIVE, EffectOperator.SET, 1))
			});

			// [EDR_100t2] Short Claws - Costs (2) less, but has -2 Attack.
			cards["EDR_100t2e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(2), Effects.Attack_N(-2))
			});

			// [EDR_100t3] Bundled Up - +4 Health and Taunt.
			cards["EDR_100t3e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Health_N(4), Effects.TauntEff)
			});

			// [EDR_100t5] Living Nightmare - When you play this minion, summon a 2/2 copy of it (checked in PlayCard:
			// an enchantment's AFTER_PLAY_MINION trigger is re-activated on the board after validation).
			cards["EDR_100t5e"] = new CardDef(new Power());
			cards["EDR_100t5e5"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetAttackHealth(2))
			});

			// [EDR_100t6] Sleepwalker - Charge.
			cards["EDR_100t6e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Charge) });

			// [EDR_100t7] Rude Awakening - This minion's Battlecries trigger twice (checked in PlayCard).
			cards["EDR_100t7e"] = new CardDef(new Power());

			// [EDR_100t8] Sweet Dreams - +4/+5. Place this card on top of your deck (moved by ApplyDarkGift).
			cards["EDR_100t8e1"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(4), Effects.Health_N(5))
			});

			// [EDR_100t9] Persisting Horror - Reborn. Is Reborn with full Health and enchantments (checked in Game).
			cards["EDR_100t9e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.REBORN, EffectOperator.SET, 1))
			});

			// [EDR_100t13] Harpy's Talons - Divine Shield, Windfury.
			cards["EDR_100t13e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1), Effects.Windfury)
			});

			// ---------------- cards ----------------

			// [EDR_102] Treacherous Tormentor - Battlecry: Discover a Legendary minion with a Dark Gift.
			cards["EDR_102"] = new CardDef(new Power
			{
				PowerTask = DiscoverGifted(p => IsMinion(p) && p.Rarity == Rarity.LEGENDARY)
			});

			// [EDR_105] Creature of Madness - Battlecry: Discover a 3-Cost minion with a Dark Gift.
			cards["EDR_105"] = new CardDef(new Power
			{
				PowerTask = DiscoverGifted(p => IsMinion(p) && p.Cost == 3)
			});

			// [EDR_456] Darkrider - Battlecry: If you're holding a Dragon, Discover a Dragon with a Dark Gift.
			cards["EDR_456"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!c.HandZone.Any(p => p.Card.IsRace(Race.DRAGON)))
						return;
					M.DiscoverWithDarkGift(g, c, s, M.DiscoverChoices(g, c, p => IsMinion(p) && p.IsRace(Race.DRAGON)));
				})
			});

			// [EDR_488] Avant-Gardening - Discover a Deathrattle minion with a Dark Gift.
			cards["EDR_488"] = new CardDef(new Power
			{
				PowerTask = DiscoverGifted(p => IsMinion(p) && p.Deathrattle)
			});

			// [EDR_528] Nightmare Fuel - Discover a copy of a minion in your opponent's deck.
			// Combo: With a Dark Gift.
			cards["EDR_528"] = new CardDef(new Power
			{
				PowerTask = DiscoverOpponentDeckMinion(false),
				ComboTask = DiscoverOpponentDeckMinion(true)
			});

			// [EDR_811] Rite of Atrocity - Discover an Undead. Spend 2 Corpses to give it a Dark Gift.
			cards["EDR_811"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] choices = M.DiscoverChoices(g, c, p => IsMinion(p) && p.IsRace(Race.UNDEAD));
					if (choices.Length == 0)
						return;
					M.DiscoverWithDarkGift(g, c, s, choices, gift: c.TrySpendCorpses(2));
				})
			});

			// [EDR_856] Nightmare Lord Xavius - Battlecry: Discover a minion from your deck. Give it a Dark Gift.
			cards["EDR_856"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M.DiscoverFromDeck(g, c, s, p => p.Card.Type == CardType.MINION, null, M.WithDarkGift))
			});

			// [EDR_882] Jumpscare! - Discover a Demon that costs (5) or more with a Dark Gift. Shuffle the other
			// two into your deck. (Replays do not show whether the other two keep their gifts: they go without.)
			cards["EDR_882"] = new CardDef(new Power
			{
				PowerTask = DiscoverGifted(p => IsMinion(p) && p.IsRace(Race.DEMON) && p.Cost >= 5,
					(g, c, s, picked, choice) =>
					{
						foreach (int id in choice.Choices)
						{
							if (id == picked.Id)
								continue;
							IPlayable other = Entity.FromCard(c, g.IdEntityDic[id].Card);
							Generic.ShuffleIntoDeck.Invoke(c, s, other);
						}
					})
			});

			// [END_027] Wings of Eternity - Discover a Dragon from the past with a Dark Gift.
			cards["END_027"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M.DiscoverWithDarkGift(g, c, s,
						M.DiscoverChoices(g, c, p => IsMinion(p) && p.IsRace(Race.DRAGON), pool: PastPool())))
			});

			// [FIR_900] Cremate - Discover a minion with a Dark Gift. It costs (2) less.
			cards["FIR_900"] = new CardDef(new Power
			{
				PowerTask = DiscoverGifted(IsMinion, (g, c, s, picked, choice) =>
				{
					if (picked.Zone == c.HandZone)
						Effects.ReduceCost(2).ApplyTo(picked);
				})
			});

			// [FIR_924] Shadowflame Stalker - Battlecry: Discover a Demon with a Dark Gift. Get a copy of it.
			cards["FIR_924"] = new CardDef(new Power
			{
				// The copy gets the same gift: Generic.Copy hand-to-hand keeps only attribute effects of enchantments.
				PowerTask = DiscoverGifted(p => IsMinion(p) && p.IsRace(Race.DEMON), (g, c, s, picked, choice) =>
				{
					IPlayable copy = M.AddCopy(c, s, picked.Card);
					string gift = M.GiftOf(picked);
					if (copy != null && gift != null)
						M.ApplyDarkGift(g, c, s, copy, gift);
				})
			});

			// [FIR_939] Shadowflame Suffusion - Deal $2 damage. Discover a Warrior minion with a Dark Gift.
			// Replays: the damage is targeted (a hero).
			cards["FIR_939"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.TARGET, true),
					new CustomTask((g, c, s, t, st) => M.DiscoverWithDarkGift(g, c, s,
						M.DiscoverChoices(g, c, p => IsMinion(p) && p.Class == CardClass.WARRIOR, anyClass: true))))
			});
		}
	}
}
