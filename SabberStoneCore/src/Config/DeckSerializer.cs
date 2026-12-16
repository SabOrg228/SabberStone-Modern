/**
The MIT License(MIT)

Copyright(c) 2016 HearthSim

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.

https://github.com/HearthSim/HearthDb
*/

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SabberStoneCore.Config
{

	public class Deck
	{
		/// <summary>
		/// DbfId of the hero. Required.
		/// This can be a specific hero for a class, i.e. Medivh over Jaina.
		/// </summary>
		public int HeroDbfId { get; set; }

		/// <summary>DBF IDs of the three cards selected for E.T.C.</summary>
		public List<int> Band { get; } = new List<int>();

		/// <summary>
		/// Dictionary of (DbfId, Count) for each card.
		/// Needs to be a total of 30 cards to be accepted by Hearthstone.
		/// </summary>
		public Dictionary<int, int> CardDbfIds { get; set; } = new Dictionary<int, int>();

		/// <summary>
		/// Format of the deck. Required.
		/// </summary>
		public FormatType Format { get; set; }

		/// <summary>
		/// Year of the deck format. Optional.
		/// </summary>
		public ZodiacYear ZodiacYear { get; set; }

		/// <summary>
		/// Name of the deck. Optional.
		/// </summary>
		public string Name { get; set; }

		/// <summary>
		/// Hearthstones internal ID of the deck. Optional.
		/// </summary>
		public long DeckId { get; set; }

		/// <summary>
		/// Gets the card object for the given HeroDbfId
		/// </summary>
		public Card GetHero() => Cards.FromAssetId(HeroDbfId);

		/// <summary>
		/// Converts (DbfId, Count) dictionary to (CardObject, Count).
		/// </summary>
		public Dictionary<Card, int> GetCards() => CardDbfIds
			.Select(x => new { Card = Cards.FromAssetId(x.Key), Count = x.Value })
			.ToDictionary(x => x.Card ?? throw new ArgumentException("Unknown card in deck."), x => x.Count);
	}

	public class DeckSerializer
	{
		/// <summary>
		/// Serializes given deck to Hearthstone importable deck string.
		/// </summary>
		/// <param name="deck">Deck to be serialized</param>
		/// <param name="includeComments">Adds cards, etc, in human readable form</param>
		/// <exception cref="InvalidDeckException"></exception>
		/// <returns>Deck serialized as a Hearthstone deckstring</returns>
		public static string Serialize(Deck deck, bool includeComments)
		{
			string deckString = Serialize(deck);
			if (!includeComments)
				return deckString;

			string hero = TitleCase(deck.GetHero().Class.ToString());
			var sb = new StringBuilder();
			sb.AppendLine("### " + (String.IsNullOrEmpty(deck.Name) ? hero + " Deck" : deck.Name));
			sb.AppendLine("# Class: " + hero);
			sb.AppendLine("# Format: " + TitleCase(deck.Format.ToString().Substring(3)));
			if (deck.ZodiacYear > 0)
				sb.AppendLine("# Year of the " + TitleCase(deck.ZodiacYear.ToString()));
			sb.AppendLine("#");
			foreach (KeyValuePair<Card, int> card in deck.GetCards().OrderBy(x => x.Key.Cost).ThenBy(x => x.Key.Name))
				sb.AppendLine($"# {card.Value}x ({card.Key.Cost}) {card.Key.Name}");
			sb.AppendLine("#");
			sb.AppendLine(deckString);
			sb.AppendLine("#");
			sb.AppendLine("# To use this deck, copy it to your clipboard and create a new deck in Hearthstone");
			return sb.ToString();
		}

		private static string Serialize(Deck deck)
		{
			if (deck == null)
				throw new Exception("Deck can not be null");
			if (deck.HeroDbfId == 0)
				throw new Exception("HeroDbfId can not be zero");
			if (deck.GetHero()?.Type != CardType.HERO)
				throw new Exception("HeroDbfId does not represent a valid hero");
			if (deck.Format != FormatType.FT_WILD && deck.Format != FormatType.FT_STANDARD)
				throw new ArgumentException("Unsupported deck format.");
			if (deck.CardDbfIds.Any(p => p.Key <= 0 || p.Value <= 0 || p.Value > 60))
				throw new ArgumentException("Invalid deck entry.");
			if (deck.CardDbfIds.ContainsKey(EtcId) && deck.Band.Count == 0)
				throw new ArgumentException("Missing E.T.C. sideboard.");

			using (var ms = new MemoryStream())
			{
				void Write(int value)
				{
					if (value == 0)
						ms.WriteByte(0);
					else
					{
						byte[] bytes = VarInt.GetBytes((ulong)value);
						ms.Write(bytes, 0, bytes.Length);
					}
				}

				ms.WriteByte(0);
				Write(1);
				Write((int)deck.Format);
				Write(1);
				Write(deck.HeroDbfId);

				var cards = deck.CardDbfIds.OrderBy(x => x.Key).ToList();
				var singleCopy = cards.Where(x => x.Value == 1).ToList();
				var doubleCopy = cards.Where(x => x.Value == 2).ToList();
				var nCopy = cards.Where(x => x.Value > 2).ToList();

				Write(singleCopy.Count);
				foreach (KeyValuePair<int, int> card in singleCopy)
					Write(card.Key);

				Write(doubleCopy.Count);
				foreach (KeyValuePair<int, int> card in doubleCopy)
					Write(card.Key);

				Write(nCopy.Count);
				foreach (KeyValuePair<int, int> card in nCopy)
				{
					Write(card.Key);
					Write(card.Value);
				}

				if (deck.Band.Count != 0)
				{
					if (!deck.CardDbfIds.ContainsKey(EtcId) || deck.Band.Count != 3 ||
						deck.Band.Distinct().Count() != 3 || deck.Band.Any(id => id <= 0))
						throw new ArgumentException("Invalid E.T.C. sideboard.");
					Write(1);
					Write(deck.Band.Count);
					foreach (int id in deck.Band.OrderBy(id => id))
					{
						Write(id);
						Write(EtcId);
					}
					Write(0);
					Write(0);
				}
				return Convert.ToBase64String(ms.ToArray());
			}
		}

		/// <summary>
		/// Deserializes a given deckstring into a deck object
		/// </summary>
		/// <exception cref="ArgumentException"></exception>
		/// <param name="input">Deckstring to be deserialized</param>
		/// <returns>Deserialized deck object</returns>
		public static Deck Deserialize(string input)
		{
			if (string.IsNullOrWhiteSpace(input))
				throw new ArgumentException("Missing deck code.");
			Deck deck = null;
			IEnumerable<string> lines = input.Split('\n').Select(x => x.Trim());
			string deckName = null;
			string deckId = null;
			foreach (string line in lines)
			{
				if (String.IsNullOrEmpty(line))
					continue;
				if (line.StartsWith("#"))
				{
					if (line.StartsWith("###"))
						deckName = line.Substring(3).Trim();
					if (line.StartsWith("# Deck ID:"))
						deckId = line.Substring(10).Trim();
					continue;
				}
				if (deck != null)
					throw new ArgumentException("Expected one deck code.");
				deck = DeserializeDeckString(line);
			}
			if (deck == null)
				throw new ArgumentException("Missing deck code.");
			deck.Name = deckName;
			deck.DeckId = Int64.TryParse(deckId, out long id) ? id : 0;
			return deck;
		}

		private const int EtcId = 90749;

		private static Deck DeserializeDeckString(string deckString)
		{
			var deck = new Deck();
			byte[] bytes;
			try
			{
				bytes = Convert.FromBase64String(deckString);
			}
			catch (FormatException e)
			{
				throw new ArgumentException("Input is not a valid deck string.", e);
			}
			int offset = 0;
			int Read()
			{
				int value = 0;
				for (int shift = 0; shift <= 28; shift += 7)
				{
					if (offset == bytes.Length)
						throw new ArgumentException("Truncated deck code.");
					byte part = bytes[offset++];
					if (shift == 28 && part > 7)
						throw new ArgumentException("Deck integer overflow.");
					value |= (part & 127) << shift;
					if (part < 128)
						return value;
				}
				throw new ArgumentException("Invalid deck integer.");
			}

			if (Read() != 0 || Read() != 1)
				throw new ArgumentException("Expected deckstring version 1.");
			deck.Format = (FormatType)Read();
			if (deck.Format != FormatType.FT_WILD && deck.Format != FormatType.FT_STANDARD)
				throw new ArgumentException("Unsupported deck format.");
			if (Read() != 1)
				throw new ArgumentException("Expected one hero.");
			deck.HeroDbfId = Read();

			for (int group = 1; group <= 3; group++)
			{
				int entries = Read();
				for (int i = 0; i < entries; i++)
				{
					int id = Read();
					int count = group == 3 ? Read() : group;
					if (id == 0 || count < group || count > 60 || deck.CardDbfIds.ContainsKey(id))
						throw new ArgumentException($"Invalid count or duplicate entry for DBF {id}.");
					deck.CardDbfIds.Add(id, count);
				}
			}
			if (offset < bytes.Length)
			{
				int flag = Read();
				if (flag == 1)
				{
					if (!deck.CardDbfIds.ContainsKey(EtcId) || Read() != 3)
						throw new ArgumentException("Expected three E.T.C. sideboard cards.");
					for (int i = 0; i < 3; i++)
					{
						int id = Read();
						if (Read() != EtcId || id == 0 || deck.Band.Contains(id))
							throw new ArgumentException($"Invalid sideboard owner or duplicate DBF {id}.");
						deck.Band.Add(id);
					}
					if (Read() != 0 || Read() != 0)
						throw new ArgumentException("Sideboard cards must be distinct.");
				}
				else if (flag != 0)
					throw new ArgumentException("Invalid sideboard flag.");
			}
			if (offset != bytes.Length)
				throw new ArgumentException("Trailing data in deck code.");
			if (deck.CardDbfIds.ContainsKey(EtcId) && deck.Band.Count != 3)
				throw new ArgumentException("Missing E.T.C. sideboard.");
			return deck;
		}

		private static string TitleCase(string str)
		{
			if (String.IsNullOrEmpty(str))
				return String.Empty;
			if (str.Length == 1)
				return str.ToUpperInvariant();
			return str.Substring(0, 1).ToUpperInvariant() + str.Substring(1, str.Length - 1).ToLowerInvariant();
		}
	}

	internal static class VarInt
	{
		public static byte[] GetBytes(ulong value)
		{
			using (var ms = new MemoryStream())
			{
				while (value != 0)
				{
					ulong b = value & 0x7f;
					value >>= 7;
					if (value != 0)
						b |= 0x80;
					ms.WriteByte((byte)b);
				}
				return ms.ToArray();
			}
		}
	}
}
