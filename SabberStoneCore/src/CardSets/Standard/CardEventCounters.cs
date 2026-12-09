// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Player tags track damage taken and health changes during the player's own turns.
	/// A counter for an effect that applies while holding a card resets when that card enters the hand again.
	/// These behaviors follow recorded games.
	/// </summary>
	internal static class CardEventCounters
	{
		internal const int NatureSpellSchool = 4;

		/// <summary>Engine-only tags on the controller.</summary>
		internal const GameTag DamageOnOwnTurns = (GameTag)90128;
		internal const GameTag HealthChangesOnOwnTurns = (GameTag)90129;
		internal const GameTag ArmorChangedTurn = (GameTag)90130;
		internal const GameTag StealthedAttacks = (GameTag)90131;
		internal const GameTag TreantsSummoned = (GameTag)90132;
		internal const GameTag DragonsSummoned = (GameTag)90133;

		/// <summary>Engine-only tags on a card: the lengths of the play history and the counters when it entered the hand,
		/// and the mana spent while it was held, frozen (+1) when it is played. The play history is written when a play
		/// starts, as the server counts: the spell that returns a card to the hand does not count for it (Shadowstep and
		/// TSC_212 in the replays).</summary>
		internal const GameTag HeldPlayMark = (GameTag)90134;
		internal const GameTag HeldManaMark = (GameTag)90135;
		internal const GameTag HeldStealthMark = (GameTag)90136;
		internal const GameTag HeldManaFrozen = (GameTag)90137;

		/// <summary>Cards with a "while holding this" counter (filled by the card set's generator); only they get the marks.</summary>
		internal static readonly HashSet<string> HoldingCards = new HashSet<string>();

		// ------------------------------------------------------------------
		// Engine hooks
		// ------------------------------------------------------------------

		/// <summary>Character.TakeDamage: damage taken by a hero (armor included) and whether its Health changed.</summary>
		internal static void OnHeroDamaged(Hero hero, int damage, int healthLost)
		{
			Controller c = hero.Controller;
			if (c != c.Game.CurrentPlayer)
				return;
			c[DamageOnOwnTurns] += damage;
			if (healthLost > 0)
			{
				c[AngstyRhapsodyCardsGen.HealthChangedTurn] = c.Game.Turn;
				c[HealthChangesOnOwnTurns]++;
				LightOfTheNewMoonCardsGen.OnRipperHealthChange(hero);
			}
		}

		/// <summary>Character.TakeHeal and a Health cost paid: the hero's Health changed.</summary>
		internal static void OnHeroHealthChanged(Hero hero)
		{
			Controller c = hero.Controller;
			if (c == c.Game.CurrentPlayer)
			{
				c[AngstyRhapsodyCardsGen.HealthChangedTurn] = c.Game.Turn;
				c[HealthChangesOnOwnTurns]++;
				LightOfTheNewMoonCardsGen.OnRipperHealthChange(hero);
			}
		}

		/// <summary>Character.Armor and a played hero card: the armor of a hero changed.</summary>
		internal static void OnArmorChanged(Controller c) => c[ArmorChangedTurn] = c.Game.Turn;

		internal static bool ArmorChangedThisTurn(Controller c) =>
			c[ArmorChangedTurn] > 0 && c[ArmorChangedTurn] == c.Game.Turn;

		/// <summary>Attack: a Stealthed minion attacked (before Stealth is lost).</summary>
		internal static void OnStealthedAttack(Minion minion) => minion.Controller[StealthedAttacks]++;

		/// <summary>Summon: counters of summoned Treants and Dragons.</summary>
		internal static void OnSummoned(Minion minion)
		{
			if (minion.Card.Name == "Treant")
				minion.Controller[TreantsSummoned]++;
			if (minion.IsRace(Race.DRAGON))
				minion.Controller[DragonsSummoned]++;
		}

		/// <summary>HandZone.Add: a card held anew starts its "while holding this" counters.</summary>
		internal static void OnEnterHand(IPlayable card)
		{
			if (!HoldingCards.Contains(card.Card.Id))
				return;
			Controller c = card.Controller;
			Set(card, HeldPlayMark, c.PlayHistory.Count);
			Set(card, HeldManaMark, c.TotalManaSpentThisGame);
			Set(card, HeldStealthMark, c[StealthedAttacks]);
			Set(card, HeldManaFrozen, 0);
		}

		/// <summary>Zero removes the tag, so cards that never saw a counter keep their tag set (and hash) unchanged.</summary>
		private static void Set(IPlayable card, GameTag tag, int value)
		{
			if (value != 0)
				card[tag] = value;
			else
				card.NativeTags.Remove(tag);
		}

		/// <summary>PlayCard, before the cost is paid: the card's own cost is not mana spent while holding it.</summary>
		internal static void BeforePay(IPlayable card)
		{
			if (card.Zone is HandZone && HoldingCards.Contains(card.Card.Id))
				card[HeldManaFrozen] = ManaWhileHeld(card) + 1;
		}

		// ------------------------------------------------------------------
		// "While holding this"
		// ------------------------------------------------------------------

		/// <summary>Cards played while <paramref name="card"/> was held, in order (its own play excluded).</summary>
		internal static IEnumerable<PlayHistoryEntry> PlayedWhileHeld(IPlayable card) =>
			card.Controller.PlayHistory.Skip(card[HeldPlayMark]).Where(e => e.SourceId != card.Id);

		internal static List<Card> SpellsWhileHeld(IPlayable card) =>
			PlayedWhileHeld(card).Where(e => e.SourceCard.Type == CardType.SPELL).Select(e => e.SourceCard).ToList();

		internal static bool PlayedWhileHeld(IPlayable card, System.Func<Card, bool> filter) =>
			PlayedWhileHeld(card).Any(e => filter(e.SourceCard));

		internal static int ManaWhileHeld(IPlayable card) =>
			card[HeldManaFrozen] > 0
				? card[HeldManaFrozen] - 1
				: card.Controller.TotalManaSpentThisGame - card[HeldManaMark];

		internal static bool StealthedAttackWhileHeld(IPlayable card) =>
			card.Controller[StealthedAttacks] > card[HeldStealthMark];

		// ------------------------------------------------------------------
		// Memory of plays
		// ------------------------------------------------------------------

		internal static bool IsSi7(Card card) => card.Name != null && card.Name.Contains("SI:7");

		/// <summary>SI:7 cards played this game, the source itself excluded.</summary>
		internal static int Si7Played(IPlayable source) =>
			source.Controller.PlayHistory.Count(e => e.SourceId != source.Id && IsSi7(e.SourceCard));

		/// <summary>Spells cast (played from hand) this game, in order.</summary>
		internal static List<Card> SpellsCast(Controller c) =>
			c.PlayHistory.Where(e => e.SourceCard.Type == CardType.SPELL).Select(e => e.SourceCard).ToList();

		/// <summary>Cards that did not start the game in the deck (created later, given by the opponent, the Coin).</summary>
		internal static bool DidNotStartInDeck(IPlayable card) => !card.Controller.StartingDeckIds.Contains(card.Id);

		/// <summary>Card ids of the cards the controller's deck started with.</summary>
		internal static HashSet<string> StartingDeckCardIds(Controller c)
		{
			var ids = new HashSet<string>();
			foreach (int id in c.StartingDeckIds)
				if (c.Game.IdEntityDic.TryGetValue(id, out IPlayable p))
					ids.Add(p.Card.Id);
			return ids;
		}

		// ------------------------------------------------------------------
		// Repeat a Battlecry, recast a spell
		// ------------------------------------------------------------------

		/// <summary>
		/// Runs the Battlecry of <paramref name="card"/> for <paramref name="source"/>: the server shows a SETASIDE copy
		/// (CREATOR = the repeater) and runs the power with the repeater as its source; the target is random, a Choose One
		/// option random; a choice it leaves is the player's (unlike Shudderwock's many repeats).
		/// </summary>
		internal static void RepeatBattlecry(Game g, Controller c, IPlayable source, Card card)
		{
			var copy = (Playable)Entity.FromCard(c, card, new EntityData { { GameTag.CREATOR, source.Id } }, c.SetasideZone);
			ICharacter target = copy.GetRandomValidTarget();
			if (card.MustHaveTargetToPlay && target == null)
				return;
			int chooseOne = copy.ChooseOne ? g.Random.Next(1, 3) : 0;
			g.OnRandomHappened(true);
			copy.ActivateTask(PowerActivation.POWER, target, chooseOne, source);
		}

		/// <summary>Casts a copy of <paramref name="card"/> at a random target (CastRandomSpellTask with a given spell).</summary>
		internal static void Recast(Game g, Controller c, IEntity source, Card card, bool preferEnemyTargets)
		{
			var spell = (Spell)Entity.FromCard(c, card, new EntityData { { GameTag.CREATOR, source.Id } });
			new CastRandomSpellTask(preferEnemyTargets: preferEnemyTargets).Process(g, c, source, spell);
		}

		/// <summary>A random collectible minion of the format with exactly this cost (null when none).</summary>
		internal static Card RandomMinionOfCost(Game g, int cost)
		{
			List<Card> pool = Cards.FormatTypeCards(g.FormatType)
				.Where(x => x.Type == CardType.MINION && x.Collectible && x.Cost == cost && x.Implemented && !x.HideStat)
				.ToList();
			if (pool.Count == 0)
				return null;
			g.OnRandomHappened(true);
			return pool[g.Random.Next(pool.Count)];
		}
	}
}
