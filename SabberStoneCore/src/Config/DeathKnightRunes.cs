// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;

namespace SabberStoneCore.Config
{
	/// <summary>Starting-deck rune requirements; generated cards have no deckbuilding restriction.</summary>
	internal static class DeathKnightRunes
	{
		internal static (int Blood, int Frost, int Unholy) Required(IEnumerable<Card> deck)
		{
			int blood = 0, frost = 0, unholy = 0;
			if (deck != null)
				foreach (Card card in deck)
				{
					blood = Math.Max(blood, card[GameTag.COST_BLOOD]);
					frost = Math.Max(frost, card[GameTag.COST_FROST]);
					unholy = Math.Max(unholy, card[GameTag.COST_UNHOLY]);
				}
			return (blood, frost, unholy);
		}

		internal static bool CanAdd((int Blood, int Frost, int Unholy) required, Card card)
		{
			return Math.Max(required.Blood, card[GameTag.COST_BLOOD]) +
				Math.Max(required.Frost, card[GameTag.COST_FROST]) +
				Math.Max(required.Unholy, card[GameTag.COST_UNHOLY]) <= 3;
		}

		internal static void ValidateGameConfig(GameConfig config)
		{
			Validate(config.Player1HeroCard?.Class ?? config.Player1HeroClass, config.Player1Deck, "Player1Deck");
			Validate(config.Player2HeroCard?.Class ?? config.Player2HeroClass, config.Player2Deck, "Player2Deck");
		}

		private static void Validate(CardClass heroClass, IEnumerable<Card> deck, string parameter)
		{
			if (heroClass != CardClass.DEATHKNIGHT)
				return;
			var required = Required(deck);
			if (required.Blood + required.Frost + required.Unholy > 3)
				throw new ArgumentException($"Death Knight requires more than 3 rune slots: Blood={required.Blood}, Frost={required.Frost}, Unholy={required.Unholy}.", parameter);
		}
	}
}
