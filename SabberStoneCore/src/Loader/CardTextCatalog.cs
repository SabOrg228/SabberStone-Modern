// SPDX-License-Identifier: AGPL-3.0-or-later
// Hearthstone game data © Blizzard Entertainment. All rights reserved.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml.Linq;

namespace SabberStoneCore.Loader
{
	internal static class CardTextCatalog
	{
		private const string ResourceName = "SabberStoneCore.Resources.CardText.xml";
		private static readonly Lazy<Dictionary<Tuple<string, string, string>, string>> Entries =
			new Lazy<Dictionary<Tuple<string, string, string>, string>>(Load);

		internal static string Get(string cardId, string field, string variant)
		{
			var key = Tuple.Create(cardId, field, variant);
			if (Entries.Value.TryGetValue(key, out string value))
				return value;

			throw new InvalidOperationException(
				$"Card text is missing for {cardId}/{field}/{variant}. Run the public data setup script.");
		}

		private static Dictionary<Tuple<string, string, string>, string> Load()
		{
			using (Stream stream = typeof(CardTextCatalog).GetTypeInfo().Assembly.GetManifestResourceStream(ResourceName))
			{
				if (stream == null)
					throw new InvalidOperationException(
						$"Embedded card text resource {ResourceName} is missing. Run the public data setup script.");

				XDocument document = XDocument.Load(stream, LoadOptions.PreserveWhitespace);
				XElement root = document.Root;
				if (root == null || root.Name != "CardTexts" || (string)root.Attribute("schemaVersion") != "1")
					throw new InvalidDataException("Embedded card text resource has an unsupported schema.");

				var entries = new Dictionary<Tuple<string, string, string>, string>();
				foreach (XElement entry in root.Elements("Entry"))
				{
					string cardId = (string)entry.Attribute("id");
					string field = (string)entry.Attribute("field");
					string variant = (string)entry.Attribute("variant");
					if (string.IsNullOrEmpty(cardId) || string.IsNullOrEmpty(field) || string.IsNullOrEmpty(variant))
						throw new InvalidDataException("Embedded card text entry has an incomplete key.");

					var key = Tuple.Create(cardId, field, variant);
					if (entries.ContainsKey(key))
						throw new InvalidDataException(
							$"Embedded card text resource contains a duplicate key: {cardId}/{field}/{variant}.");
					entries.Add(key, entry.Value);
				}

				return entries;
			}
		}
	}
}
