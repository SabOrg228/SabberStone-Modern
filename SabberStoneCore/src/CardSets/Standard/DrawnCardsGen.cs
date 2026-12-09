// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Amitut, Keeper of Amitus. Each Holy spell in
	/// the deck gets one shuffled copy carrying the Cast When Drawn marker.
	/// </summary>
	internal static class DrawnCardsGen
	{
		private const string Amitut = "BE_143";
		private const string CastWhenDrawnMarker = "BE_143t2e";
		private const int HolySchool = 5;

		private static bool IsHolySpell(IPlayable card) =>
			card.Card.Type == CardType.SPELL && card.Card[GameTag.SPELL_SCHOOL] == HolySchool;

		private static void ShuffleHolyCopies(Game g, Controller c, IPlayable source)
		{
			// Snapshot the original deck first: each original Holy spell contributes
			// exactly one copy, while copies added below must not recursively qualify.
			IPlayable[] holySpells = c.DeckZone.Where(IsHolySpell).ToArray();
			foreach (IPlayable holy in holySpells)
			{
				if (c.DeckZone.IsFull)
					break;

				IPlayable copy = Entity.FromCard(c, holy.Card, new EntityData
				{
					{ GameTag.CREATOR, source.Id },
					{ GameTag.DISPLAYED_CREATOR, source.Id }
				});
				if (!Generic.ShuffleIntoDeck.Invoke(c, source, copy))
					continue;

				// The marker captures the copied card's definition.  Its DRAW trigger
				// is attached to this individual deck entity, not to every Holy spell.
				Generic.AddEnchantmentBlock(g, Cards.FromId(CastWhenDrawnMarker), source, copy,
					entityId: copy.Id);
			}
		}

		private static void CastWhenDrawn(Game g, Controller c, IEntity source, IPlayable target)
		{
			if (source is not Enchantment marker)
				return;

			Card card = marker.CapturedCard ?? (target?.Card.Type == CardType.SPELL ? target.Card : null);
			if (card == null)
				return;

			// Draw.cs has already put the entity in hand when DRAW triggers run.
			// Hide that physical copy, then cast a fresh copy just as the server
			// does for BE_143t2e.  M69.Recast supplies random legal targets and a
			// random Choose One branch for spells that need them.
			marker.Remove();
			if (target != null && target.Zone == c.HandZone)
				c.SetasideZone.Add(c.HandZone.Remove(target));

			M69.Recast(g, c, marker, card, preferEnemyTargets: false);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [BE_143] Amitut, Keeper of Amitus - Taunt. Battlecry: For each Holy
			// spell in your deck, shuffle in a copy with Cast When Drawn.
			cards[Amitut] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable source)
						ShuffleHolyCopies(g, c, source);
				})
			});

			// [BE_143t2e] Amitut's Blessing - server marker consumed when the
			// attached Holy spell is drawn.
			cards[CastWhenDrawnMarker] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerActivation = TriggerActivation.PLAY,
					TriggerSource = TriggerSource.ENCHANTMENT_TARGET,
					RemoveAfterTriggered = true,
					SingleTask = new CustomTask((g, c, s, t, st) => CastWhenDrawn(g, c, s, t))
				}
			});
		}
	}
}
