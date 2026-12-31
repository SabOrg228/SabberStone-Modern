// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using SabberStoneCore.Model;

namespace SabberStoneSilverfish.Compatibility
{
	public enum CardMappingStatus
	{
		Unmapped,
		Verified,
		Compatible,
		Legacy,
		Unsupported,
		GenericOnly
	}

	public sealed class SilverfishCardResolution
	{
		public string CardId { get; set; }
		public CardMappingStatus Status { get; set; }
		public string CanonicalName { get; set; }
		public bool IsSupported { get; set; }
		public string Note { get; set; }
	}

	public static class SilverfishCardResolver
	{
		private static readonly Lazy<IReadOnlyDictionary<string, Card>> LazyCards = new Lazy<IReadOnlyDictionary<string, Card>>(() =>
		{
			var dict = new Dictionary<string, Card>(StringComparer.OrdinalIgnoreCase);
			foreach (var card in Cards.AllIncludingHidden)
			{
				if (card != null && !string.IsNullOrEmpty(card.Id) && !dict.ContainsKey(card.Id))
				{
					dict[card.Id] = card;
				}
			}
			return new ReadOnlyDictionary<string, Card>(dict);
		});

		public static SilverfishCardResolution Resolve(string cardId, string localeName = null)
		{
			if (string.IsNullOrWhiteSpace(cardId))
			{
				return new SilverfishCardResolution
				{
					CardId = string.Empty,
					Status = CardMappingStatus.Unmapped,
					CanonicalName = string.Empty,
					IsSupported = false,
					Note = "empty_card_id"
				};
			}

			string trimmedId = cardId.Trim();

			// Mapping uses exact card_id as primary identity.
			// Locale name does NOT affect card mapping.
			if (LazyCards.Value.TryGetValue(trimmedId, out Card card))
			{
				bool isImplemented = card.Implemented;
				CardMappingStatus status = isImplemented ? CardMappingStatus.Verified : CardMappingStatus.GenericOnly;

				return new SilverfishCardResolution
				{
					CardId = card.Id,
					Status = status,
					CanonicalName = card.Name ?? string.Empty,
					IsSupported = isImplemented,
					Note = isImplemented ? "verified_core_card" : "generic_only_core_card"
				};
			}

			// Unknown card produces unmapped status without throwing
			return new SilverfishCardResolution
			{
				CardId = trimmedId,
				Status = CardMappingStatus.Unmapped,
				CanonicalName = string.Empty,
				IsSupported = false,
				Note = "unmapped_unknown_card"
			};
		}
	}
}
