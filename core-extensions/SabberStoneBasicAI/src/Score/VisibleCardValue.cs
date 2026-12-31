// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using SabberStoneBasicAI.Policy;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;

namespace SabberStoneBasicAI.Score
{
	/// <summary>
	/// Visible-only value of one card in the friendly hand or in a choice offer.
	/// It uses only public card data and the player's own visible state.
	/// </summary>
	public static class VisibleCardValue
	{
		public static int Calculate(PolicyCardView card, PolicyObservation context)
		{
			if (card == null)
				return 0;

			CardType type = card.CardType;
			int attack = card.Attack;
			int health = card.Health;
			int durability = card.Durability;
			int cost = card.Cost < 0 ? 0 : card.Cost;

			if (type == CardType.INVALID && !string.IsNullOrEmpty(card.CardId))
			{
				try
				{
					Card definition = Cards.FromId(card.CardId);
					if (definition != null)
					{
						type = definition.Type;
						if (attack == 0 && health == 0)
						{
							attack = definition.ATK;
							health = definition.Health;
						}
					}
				}
				catch
				{
					// Unknown card ids stay on the generic path.
				}
			}

			int value;
			switch (type)
			{
				case CardType.MINION:
					value = Math.Max(1, attack * 2 + health);
					if (card.HasTaunt) value += 2;
					if (card.HasDivineShield) value += 3;
					if (card.HasLifesteal) value += 2;
					if (card.HasPoisonous) value += 4;
					if (card.HasStealth) value += 1;
					if (card.HasRush) value += 1;
					if (card.HasCharge) value += 2;
					if (card.HasWindfury) value += 3;
					if (card.HasDeathrattle) value += 1;
					break;
				case CardType.WEAPON:
					value = Math.Max(1, attack * 2 + Math.Max(0, durability) * 2 + 4);
					break;
				case CardType.SPELL:
					value = 4 + cost * 3;
					break;
				case CardType.HERO_POWER:
					value = 4 + cost * 2;
					break;
				case CardType.HERO:
					value = 4 + cost * 3;
					break;
				case CardType.LOCATION:
					value = 4 + cost * 2 + Math.Max(0, durability);
					break;
				default:
					value = Math.Max(1, attack * 2 + health + cost);
					break;
			}

			if (context != null)
			{
				if (type == CardType.MINION && context.FriendlyBoard != null && context.FriendlyBoard.Count >= 7)
					value = Math.Max(1, value / 2);

				if (type == CardType.MINION || type == CardType.SPELL || type == CardType.WEAPON || type == CardType.LOCATION)
				{
					int mana = Math.Max(0, context.CurrentMana);
					if (cost > mana)
					{
						int over = cost - mana;
						value = Math.Max(1, value - Math.Min(value / 4, over * 2));
					}
				}

				if (card.HasTaunt && context.FriendlyHero != null && context.FriendlyHero.Health <= 12)
					value += 2;
				if (card.HasLifesteal && context.FriendlyHero != null && context.FriendlyHero.Health <= 20)
					value += 2;
			}

			return value;
		}
	}
}
