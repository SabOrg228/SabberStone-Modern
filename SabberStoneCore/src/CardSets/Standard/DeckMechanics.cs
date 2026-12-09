// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
	/// bottom and order of the deck. The top of the deck is its last index, the bottom index 0.
	/// Observed behavior in recorded games: deck cards are shown as SETASIDE copies
	/// linked to the original (LINKED_ENTITY), the pick acts on the original; a choice made by a start-of-turn trigger
	/// is answered before the turn's draw (<see cref="TurnStartChoicePending"/>).
	/// </summary>
	internal static class DeckMechanics
	{
		/// <summary>Engine-only tag on the game: a start-of-turn trigger left a choice, the turn waits for it.</summary>
		internal const GameTag TurnStartChoicePending = (GameTag)90120;

		/// <summary>Engine-only tags of Kil'jaeden's portal on the controller: deck size kept, and the +N/+N of a draw.</summary>
		internal const GameTag PortalSize = (GameTag)90121;
		internal const GameTag PortalBuff = (GameTag)90122;

		/// <summary>Engine-only tag on a deck card created by the portal.</summary>
		internal const GameTag PortalDemon = (GameTag)90123;

		// ------------------------------------------------------------------
		// Deck cards shown as copies
		// ------------------------------------------------------------------

		/// <summary>
		/// Shows <paramref name="originals"/> (deck cards) as SETASIDE copies, followed by <paramref name="extra"/> cards
		/// without an original. <paramref name="onPick"/> gets the picked original (null for an extra card), the picked
		/// copy and the originals of the other options still in the deck.
		/// </summary>
		internal static void ShowDeckCards(Game g, Controller c, IEntity source, IList<IPlayable> originals,
			Action<Game, Controller, IEntity, IPlayable, IPlayable, List<IPlayable>> onPick, params Card[] extra)
		{
			if (originals.Count + extra.Length == 0)
				return;
			Card[] cards = originals.Select(p => p.Card).Concat(extra).ToArray();
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, cards,
				new CustomTask((g2, c2, s2, t2, st2) =>
				{
					// ChoicePick skips the "discovered this turn" mark for STACK choices.
					if (s2 is IPlayable src && src.Card[GameTag.DISCOVER] > 0)
						{ c2[(GameTag)90023] = g2.Turn; QuestCardsGen.OnDiscover(g2, c2); }
					var others = new List<IPlayable>();
					IPlayable picked = null;
					foreach (int id in c2.Choice.Choices)
					{
						IPlayable original = Original(g2, c2, g2.IdEntityDic[id]);
						if (id == t2.Id)
							picked = original;
						else if (original != null)
							others.Add(original);
					}
					onPick(g2, c2, s2, picked, t2, others);
					if (s2 is IPlayable discoverSource && discoverSource.Card[GameTag.DISCOVER] > 0 && picked?.Zone is HandZone)
						MovementOfEnvyCardsGen.OnDiscovered(g2, c2, picked);
				}));
			Choice choice = EmeraldDreamMechanics.LastChoice(c);
			for (int i = 0; i < originals.Count; i++)
				g.IdEntityDic[choice.Choices[i]][GameTag.LINKED_ENTITY] = originals[i].Id;
		}

		/// <summary>The deck card behind an option copy; null when it is gone from the deck.</summary>
		private static IPlayable Original(Game g, Controller c, IPlayable copy) =>
			copy[GameTag.LINKED_ENTITY] > 0 && g.IdEntityDic.TryGetValue(copy[GameTag.LINKED_ENTITY], out IPlayable p) &&
			p.Zone == c.DeckZone ? p : null;

		/// <summary>Up to three deck cards with different card ids, at random (the Discover of TLC_451, EDR_856).</summary>
		internal static List<IPlayable> DiscoverOptions(Game g, Controller c, Func<IPlayable, bool> filter = null)
		{
			List<List<IPlayable>> groups = c.DeckZone.Where(p => filter == null || filter(p))
				.GroupBy(p => p.Card.Id).Select(grp => grp.ToList()).ToList();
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

		internal static void PutOnBottom(Controller c, IPlayable card)
		{
			if (card.Zone != c.DeckZone)
				return;
			c.DeckZone.Remove(card);
			c.DeckZone.Add(card, 0);
		}

		internal static void PutOnTop(Controller c, IPlayable card)
		{
			if (card.Zone != null)
				card.Zone.Remove(card);
			c.DeckZone.Add(card);
		}

		internal static void Destroy(Controller c, IPlayable card)
		{
			if (card.Zone != c.DeckZone)
				return;
			IPlayable destroyed = c.DeckZone.Remove(card);
			c.GraveyardZone.Add(CeaselessCardsGen.RecordDestroyedCard(c.Game, destroyed));
		}

		/// <summary>Rewrites the deck in the given order (index 0 = bottom) without moving cards between zones.</summary>
		internal static void Reorder(Controller c, IList<IPlayable> bottomToTop)
		{
			for (int i = 0; i < bottomToTop.Count; i++)
				c.DeckZone.SetEntity(i, bottomToTop[i]);
		}

		// ------------------------------------------------------------------
		// A choice from a start-of-turn trigger (SCH_259: the server waits in MAIN_START_TRIGGERS)
		// ------------------------------------------------------------------

		/// <summary>Called by <see cref="Game.MainStartTriggers"/>: true when the turn has to wait for a choice.</summary>
		internal static bool WaitForTurnStartChoice(Game g)
		{
			if (g.CurrentPlayer.Choice?.ChoiceType != ChoiceType.GENERAL)
				return false;
			g[TurnStartChoicePending] = 1;
			return true;
		}

		/// <summary>Called after a pick: the last start-of-turn choice resumes the turn (the draw, MAIN_ACTION).</summary>
		internal static void AfterPick(Game g, Controller c)
		{
			if (g[TurnStartChoicePending] == 0 || c.Choice != null)
				return;
			g[TurnStartChoicePending] = 0;
			g.NextStep = Step.MAIN_START;
		}

		// ------------------------------------------------------------------
		// Kil'jaeden's portal (GDB_145): replays show the deck moved aside, as many hidden Demons put in, every card that
		// leaves the deck replaced by a new one, and the drawn Demon getting Legion's Power (GDB_145e2) whose +N grows
		// by 2 at the end of each of its owner's turns (GDB_145e TAG_SCRIPT_DATA_NUM_2 = 2, 4, ...).
		// The pool is every Demon of the game's format.
		// ------------------------------------------------------------------

		internal static void OpenPortal(Game g, Controller c)
		{
			int size = Math.Max(1, c.DeckZone.Count);
			while (c.DeckZone.Count > 0)
				c.SetasideZone.Add(c.DeckZone.Remove(c.DeckZone.TopCard));
			c[PortalSize] = size;
			TopUpPortal(c);
		}

		private static Card[] DemonPool(Game g) =>
			GoldwingMinionsCardsGen.FormatPool(g)
				.Where(card => card.Type == CardType.MINION && card.IsRace(Race.DEMON) && card.Implemented).ToArray();

		/// <summary>Keeps the portal deck at its size; called before and after every draw.</summary>
		internal static void TopUpPortal(Controller c)
		{
			int size = c[PortalSize];
			if (size == 0 || c.DeckZone.Count >= size)
				return;
			Game g = c.Game;
			Card[] pool = DemonPool(g);
			if (pool.Length == 0)
				return;
			while (c.DeckZone.Count < size && !c.DeckZone.IsFull)
			{
				IPlayable demon = Entity.FromCard(c, pool[g.Random.Next(pool.Length)]);
				demon[PortalDemon] = 1;
				c.DeckZone.AddAtRandomPosition(demon);
			}
			g.OnRandomHappened(true);
		}

		/// <summary>A portal Demon just drawn: Legion's Power with the current +N/+N.</summary>
		internal static void OnDrawn(Controller c, IPlayable card)
		{
			if (card[PortalDemon] == 1 && c[PortalBuff] > 0)
				Generic.AddEnchantmentBlock(c.Game, Cards.FromId("GDB_145e2"), c.Hero, card, c[PortalBuff], c[PortalBuff]);
			TopUpPortal(c);
		}

		/// <summary>Called by <see cref="Game.MainEnd"/> for the player ending the turn.</summary>
		internal static void OnTurnEnd(Controller c)
		{
			if (c[PortalSize] > 0)
				c[PortalBuff] += 2;
		}
	}
}
