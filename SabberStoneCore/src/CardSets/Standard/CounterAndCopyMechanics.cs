// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Counter of a played minion, cards copied from the opponent, cards acting from the hand and deck.
	/// Observed behavior in recorded games: a countered minion gets CANT_PLAY inside its
	/// PLAY block (mana and play counters already spent) and leaves the board for SETASIDE before its Battlecry; the
	/// "copied from the opponent" mark is server-side (COPIED_FROM_ENTITY_ID is not set by every copier), so the engine
	/// keeps its own.
	/// </summary>
	internal static class CounterAndCopyMechanics
	{
		/// <summary>Engine-only tag on a card copied from the opponent: the id of the original.</summary>
		internal const GameTag CopiedFrom = (GameTag)90140;
		/// <summary>Engine-only tag on a hand-or-deck card: the zone it left last (HAND or DECK), absent otherwise.</summary>
		private const GameTag LeftZone = (GameTag)90141;
		/// <summary>Engine-only tag on a character: the turn it was last counted as damaged on its controller's turn.</summary>
		private const GameTag DamagedTurn = (GameTag)90142;
		/// <summary>Engine-only tags on a player: friendly characters damaged on the own turn, and that turn.</summary>
		private const GameTag DamagedCount = (GameTag)90143;
		private const GameTag DamagedCountTurn = (GameTag)90144;
		/// <summary>Engine-only tag on a player while Shudderwock's Battlecry repeats (SpecificTask.Shudderwock).</summary>
		internal const GameTag ShudderwockRunning = (GameTag)90146;

		private const string Warptooth = "JAIL_421";
		private const string TightLippedWitness = "MAW_032";

		/// <summary>Cards whose Deathrattle also triggers when they are discarded or destroyed in the deck.</summary>
		internal static readonly HashSet<string> DeathrattleInHandOrDeck = new HashSet<string>();

		// ------------------------------------------------------------------
		// Counter
		// ------------------------------------------------------------------

		internal static bool IsCountered(IPlayable p) => p[GameTag.CANT_PLAY] == 1;

		/// <summary>PlayMinion, after the on-play triggers: the countered minion leaves the board without its Battlecry.</summary>
		internal static void RemoveCountered(Controller c, Minion minion)
		{
			minion[GameTag.CANT_PLAY] = 1;
			c.BoardZone.Remove(minion);  // removes its aura (gone from game.Auras at the next aura update) and trigger
			minion.IsExhausted = false;
			c.SetasideZone.Add(minion);
		}

		/// <summary>Trigger.Validate: no Secret triggers (so none is revealed) while a Tight-Lipped Witness is on a board.</summary>
		internal static bool SecretsSealed(Game g) =>
			g.Player1.BoardZone.Any(m => m.Card.Id == TightLippedWitness) ||
			g.Player2.BoardZone.Any(m => m.Card.Id == TightLippedWitness);

		// ------------------------------------------------------------------
		// Copies from the opponent
		// ------------------------------------------------------------------

		internal static bool IsCopiedFromOpponent(IPlayable p) => p != null && p[CopiedFrom] > 0;

		/// <summary>Generic.Copy and the Discovers of the card set: a copy that goes to the other player is marked.</summary>
		internal static void MarkCopy(IPlayable copy, IPlayable original)
		{
			if (original != null && original.Controller != copy.Controller)
				copy[CopiedFrom] = original.Id;
		}

		/// <summary>The original of a copied card while it is still in its owner's hand or deck.</summary>
		internal static IPlayable Original(Game g, IPlayable copy)
		{
			if (!IsCopiedFromOpponent(copy) || !g.IdEntityDic.TryGetValue(copy[CopiedFrom], out IPlayable original))
				return null;
			return original.Zone is HandZone || original.Zone is DeckZone ? original : null;
		}

		/// <summary>Moves a card from its owner's hand or deck to the hand of <paramref name="c"/>.</summary>
		internal static void Steal(Controller c, IPlayable card)
		{
			if (c.HandZone.IsFull || card.Controller == c)
				return;
			card.Zone.Remove(card);
			card.Controller = c;
			card[GameTag.CONTROLLER] = c.PlayerId;
			Generic.AddHandPhase.Invoke(c, card);
		}

		/// <summary>Up to three cards with different card ids, at random (as the Discovers of the deck in ).</summary>
		internal static List<IPlayable> DiscoverPool(Game g, IEnumerable<IPlayable> cards)
		{
			List<List<IPlayable>> groups = cards.GroupBy(p => p.Card.Id).Select(grp => grp.ToList()).ToList();
			var picked = new List<IPlayable>();
			while (picked.Count < 3 && groups.Count > 0)
			{
				int i = g.Random.Next(groups.Count);
				List<IPlayable> grp = groups[i];
				groups.RemoveAt(i);
				picked.Add(grp[g.Random.Next(grp.Count)]);
			}
			if (picked.Count > 0)
				g.OnRandomHappened(true);
			return picked;
		}

		/// <summary>Discover a copy of one of <paramref name="cards"/>; options copied from the opponent carry the mark.</summary>
		internal static void DiscoverCopy(Game g, Controller c, IEntity source, IEnumerable<IPlayable> cards)
		{
			List<IPlayable> pool = DiscoverPool(g, cards);
			if (pool.Count == 0)
				return;
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.HAND,
				pool.Select(p => p.Card).ToArray(), null);
			Choice choice = EmeraldDreamMechanics.LastChoice(c);
			for (int i = 0; i < choice.Choices.Count; i++)
				MarkCopy(g.IdEntityDic[choice.Choices[i]], pool[i]);
		}

		// ------------------------------------------------------------------
		// From the hand and deck
		// ------------------------------------------------------------------

		/// <summary>Zone.Remove: remembers whether a hand-or-deck Deathrattle card left the hand or the deck.</summary>
		internal static void OnRemoved(IPlayable entity, Zone zone)
		{
			if (!DeathrattleInHandOrDeck.Contains(entity.Card.Id))
				return;
			if (zone == Zone.HAND || zone == Zone.DECK)
				entity[LeftZone] = (int)zone;
			else
				entity.NativeTags.Remove(LeftZone);
		}

		/// <summary>GraveyardZone.Add: a card discarded or destroyed in the deck resolves its Deathrattle there.</summary>
		internal static void OnGraveyard(IPlayable entity)
		{
			if (entity[LeftZone] == 0)
				return;
			entity.NativeTags.Remove(LeftZone);
			ISimpleTask deathrattle = entity.Card.Power?.DeathrattleTask;
			if (deathrattle != null)
				entity.Game.TaskQueue.Execute(deathrattle, entity.Controller, entity, null);
		}

		/// <summary>
		/// Character.TakeDamage: friendly characters damaged on the own turn, counted once each while a Warptooth is in
		/// the hand or deck; the fourth one summons every Warptooth from the hand, then the deck.
		/// </summary>
		internal static void OnCharacterDamaged(ICharacter character)
		{
			Game g = character.Game;
			Controller c = character.Controller;
			if (c != g.CurrentPlayer || character[DamagedTurn] == g.Turn || !HasWarptooth(c))
				return;
			character[DamagedTurn] = g.Turn;
			if (c[DamagedCountTurn] != g.Turn)
			{
				c[DamagedCountTurn] = g.Turn;
				c[DamagedCount] = 0;
			}
			if (++c[DamagedCount] == 4)
				g.TaskQueue.Enqueue(SummonWarptooth, c, c.Hero, null);
		}

		private static bool HasWarptooth(Controller c)
		{
			foreach (IPlayable p in c.HandZone)
				if (p.Card.Id == Warptooth)
					return true;
			foreach (IPlayable p in c.DeckZone)
				if (p.Card.Id == Warptooth)
					return true;
			return false;
		}

		private static readonly ISimpleTask SummonWarptooth = new CustomTask((g, c, s, t, st) =>
		{
			List<IPlayable> found = c.HandZone.Where(p => p.Card.Id == Warptooth)
				.Concat(c.DeckZone.Where(p => p.Card.Id == Warptooth)).ToList();
			foreach (IPlayable p in found)
			{
				if (c.BoardZone.IsFull)
					break;
				p.Zone.Remove(p);
				Generic.SummonBlock.Invoke(g, (Minion)p, -1, p);
			}
		});
	}
}
