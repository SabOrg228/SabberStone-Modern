// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using MinionPlayFixture = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Herald. The observed behavior are taken from the replays :
	/// the soldier is chosen by the controller's class, its level (x1/x2/x4) by the count before the increment,
	/// its "when summoned" effect resolves at once, the count (player tag 4327) grows at the end of the card's effect.
	/// </summary>
	internal static class HeraldMechanics
	{
		/// <summary>Soldier by the controller's Herald class (<see cref="HeraldClass"/>).</summary>
		private static readonly Dictionary<CardClass, string> Soldiers = new Dictionary<CardClass, string>
		{
			{ CardClass.DEATHKNIGHT, "CATA_780t" }, { CardClass.ROGUE, "CATA_158t" }, { CardClass.SHAMAN, "CATA_565t" },
			{ CardClass.WARLOCK, "CATA_725t" }, { CardClass.WARRIOR, "CATA_580t" }, { CardClass.DEMONHUNTER, "CATA_525t" }
		};

		internal static int Heralds(Controller c) => c[GameTag.HERALD_COLOSSAL_AMOUNT];

		/// <summary>
		/// The class whose soldier the controller summons (player tag 4534). Replays: a Herald class hero uses its own;
		/// otherwise the server takes it from the deck (Hunter with Maniacal Follower: Rogue, Mage with Obsessive
		/// Technician: Death Knight, Paladin with Ragnaros: Warrior) or, with no such card in the deck, from the first
		/// Herald card that comes in (Druid copying Cataclysmic War Axe: Warrior). A multi-class card with nothing in the
		/// deck gave Warrior (one replay, Priest with Envoy of the End) - an assumption beyond that.
		/// </summary>
		internal static CardClass HeraldClass(Controller c, IEntity source)
		{
			if (Soldiers.ContainsKey(c.HeroClass))
				return c.HeroClass;
			if (c[GameTag.HERALD_COLOSSAL_CLASS] != 0)
				return (CardClass)c[GameTag.HERALD_COLOSSAL_CLASS];
			CardClass found = CardClass.INVALID;
			foreach (Card card in c.DeckCards)
				if (Soldiers.ContainsKey(card.Class) && (card[GameTag.HERALD] == 1 || card[GameTag.COLOSSAL] == 1))
				{
					found = card.Class;
					break;
				}
			if (found == CardClass.INVALID)
				found = source is IPlayable p && Soldiers.ContainsKey(p.Card.Class) ? p.Card.Class : CardClass.WARRIOR;
			c[GameTag.HERALD_COLOSSAL_CLASS] = (int)found;
			return found;
		}

		/// <summary>0-1 Heralds before: x1, 2-3: x2, 4-5 (and beyond: the replays never went further): x4.</summary>
		internal static int Level(int heraldsBefore) => heraldsBefore >= 4 ? 4 : heraldsBefore >= 2 ? 2 : 1;

		/// <summary>From a minion (battlecry): right of it; from a deathrattle: where it died; otherwise: the right end.</summary>
		private static int Position(IEntity source, Controller c)
		{
			if (!(source is Minion m) || m is Location)
				return -1;
			int position = m.Zone?.Type == Zone.PLAY ? m.ZonePosition + 1 : m.LastBoardPosition;
			return position > c.BoardZone.Count ? c.BoardZone.Count : position;
		}

		/// <summary>Summons the soldier of the controller's class; null when there is none or the board is full.</summary>
		internal static Minion Summon(Game g, Controller c, IEntity source)
		{
			if (!Soldiers.TryGetValue(HeraldClass(c, source), out string id) || c.BoardZone.IsFull)
				return null;
			Card card = Cards.FromId(id);
			int level = Level(Heralds(c));
			var soldier = (Minion)Entity.FromCard(c, card, new EntityData
			{
				{ GameTag.ZONE, (int)Zone.PLAY },
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			soldier.AttackDamage = card.ATK * level;
			soldier.BaseHealth = card.Health * level;
			soldier[GameTag.TAG_SCRIPT_DATA_NUM_1] = card[GameTag.TAG_SCRIPT_DATA_NUM_1] * level;
			Generic.SummonBlock.Invoke(g, soldier, Position(source, c), source);
			if (soldier.Zone != c.BoardZone)
				return null;
			WhenSummoned(g, c, soldier);
			return soldier;
		}

		/// <summary>
		/// The soldiers' "when summoned" effects: a minion's own SUMMON trigger is suppressed (Trigger.Validate),
		/// so Herald runs them.
		/// </summary>
		private static void WhenSummoned(Game g, Controller c, Minion soldier)
		{
			int n = soldier[GameTag.TAG_SCRIPT_DATA_NUM_1];
			switch (soldier.Card.Id)
			{
				case "CATA_158t":  // Sinestra: a random spell from another class that costs (N) less
				{
					Card spell = MinionPlayFixture.RandomCard(g, p => p.Type == CardType.SPELL && p.Class != c.HeroClass &&
						p.Class != CardClass.NEUTRAL && p.Class != CardClass.INVALID);
					IPlayable entity = AddToHand(c, soldier, spell);
					if (entity != null)
						Effects.ReduceCost(n).ApplyTo(entity);
					break;
				}
				case "CATA_525t":  // Azshara: the hero gets +N Attack this turn
					Generic.AddEnchantmentBlock(g, Cards.FromId("CATA_151te"), soldier, c.Hero, n);
					break;
				case "CATA_780t":  // Onyxia: a random N-Cost minion that costs Health this turn
				{
					Card minion = MinionPlayFixture.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == n);
					IPlayable entity = AddToHand(c, soldier, minion);
					if (entity != null)
						new Effect(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1).ApplyTo(entity, true);
					break;
				}
			}
		}

		private static IPlayable AddToHand(Controller c, IEntity source, Card card)
		{
			if (card == null || c.HandZone.IsFull)
				return null;
			IPlayable entity = Entity.FromCard(c, card);
			entity[GameTag.DISPLAYED_CREATOR] = source.Id;
			Generic.AddHandPhase.Invoke(c, entity);
			return entity;
		}

		internal static void Count(Controller c) => c[GameTag.HERALD_COLOSSAL_AMOUNT] = Heralds(c) + 1;

		/// <summary>The soldier's summon (with its effect), nothing else.</summary>
		internal static ISimpleTask SoldierTask => new CustomTask((g, c, s, t, st) => Summon(g, c, s));

		/// <summary>The increment that ends the effect of the card.</summary>
		internal static ISimpleTask CountingTask => new CustomTask((g, c, s, t, st) => Count(c));

		/// <summary>Herald; <paramref name="between"/> are the card's own effects after the soldier and before the count.</summary>
		internal static ISimpleTask Herald(params ISimpleTask[] between)
		{
			var tasks = new List<ISimpleTask> { SoldierTask };
			tasks.AddRange(between);
			tasks.Add(CountingTask);
			return ComplexTask.Create(tasks.ToArray());
		}
	}
}
