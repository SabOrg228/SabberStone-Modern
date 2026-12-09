// SPDX-License-Identifier: AGPL-3.0-or-later

// Template metadata from the pinned build 255130 card data.
// Hearthstone game data © Blizzard Entertainment. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;

namespace SabberStoneCore.CardSets.Standard
{
	internal sealed class AssembleTemplate
	{
		internal AssembleTemplate(Card card, string rawText, CardClass[] classes)
		{
			Card = card;
			Classes = classes;
			string text = rawText ?? string.Empty;
			int separator = text.IndexOf('&');
			if (separator <= 0 || separator >= text.Length - 1)
				throw new InvalidOperationException($"Assemble source {card.Id} does not have two non-empty halves.");
			FirstHalf = text.Substring(0, separator);
			SecondHalf = text.Substring(separator + 1);
		}

		internal Card Card { get; }
		internal IReadOnlyList<CardClass> Classes { get; }
		internal string FirstHalf { get; }
		internal string SecondHalf { get; }
	}

	/// <summary>
	/// Source templates for the Assemble sampler. Only the assembled card can enter play.
	/// </summary>
	internal static class AssembleTemplates
	{
		private const string ResourceName = "SabberStoneCore.Resources.AssembleTemplates.tsv";
		private static readonly IReadOnlyList<AssembleTemplate> Templates = Load();
		private static readonly Card[] Cards = Templates.Select(x => x.Card).ToArray();
		private static readonly IReadOnlyDictionary<string, AssembleTemplate> ById =
			Templates.ToDictionary(x => x.Card.Id, StringComparer.Ordinal);

		internal static IEnumerable<Card> All => Templates.Select(x => x.Card);
		internal static IEnumerable<AssembleTemplate> AllTemplates => Templates;
		internal static Card[] GetCards() => Cards;

		internal static bool HasClass(Card card, CardClass cardClass)
		{
			if (card == null)
				return false;
			return ById.TryGetValue(card.Id, out var template)
				? template.Classes.Contains(cardClass)
				: card.Class == cardClass;
		}

		internal static string First(Card card)
		{
			AssembleTemplate template = card == null ? null : FromId(card.Id);
			return template != null ? template.FirstHalf : Split(NormalizeText(card), first: true);
		}

		internal static string Second(Card card)
		{
			AssembleTemplate template = card == null ? null : FromId(card.Id);
			return template != null ? template.SecondHalf : Split(NormalizeText(card), first: false);
		}

		internal static AssembleTemplate FromId(string cardId)
		{
			AssembleTemplate template;
			return ById.TryGetValue(cardId, out template) ? template : null;
		}

		private static IReadOnlyList<AssembleTemplate> Load()
		{
			using var stream = typeof(AssembleTemplates).Assembly.GetManifestResourceStream(ResourceName);
			if (stream == null)
				throw new InvalidOperationException("Missing Assemble templates. Run setup_public_data.py before building.");
			using var reader = new StreamReader(stream, Encoding.UTF8);

			var result = new List<AssembleTemplate>();
			string line;
			while ((line = reader.ReadLine()) != null)
			{
				string[] fields = line.Split('\t');
				if (fields.Length != 10)
					throw new InvalidOperationException("Malformed Assemble template row.");

				string id = Decode(fields[0]);
				int assetId = int.Parse(fields[1]);
				string name = Decode(fields[2]);
				string text = Decode(fields[3]);
				var tags = new List<Tag>();
				tags.Add(new Tag(GameTag.CARDNAME, name));
				tags.Add(new Tag(GameTag.CARDTEXT, text));
				AddIntegerTags(tags, fields[4]);

				var playRequirements = new Dictionary<PlayReq, int>();
				AddRequirements(playRequirements, fields[6]);
				var entourage = fields[7].Length == 0
					? new string[0]
					: fields[7].Split(',').Select(Decode).ToArray();

				var refTags = new List<Tag>();
				AddReferenceTags(refTags, fields[5]);
				Card card = new Card(id, assetId, tags.ToArray(), playRequirements, entourage, refTags.ToArray());
				foreach (string race in fields[9].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
					card.AddRace(ParseRace(race));
				card.Text = text;
				result.Add(new AssembleTemplate(card, text, fields[8].Split(',').Select(ParseClass).ToArray()));
			}

			if (result.Count != 299)
				throw new InvalidOperationException($"Expected 299 Assemble templates, got {result.Count}.");
			return result.AsReadOnly();
		}

		private static CardClass ParseClass(string value)
		{
			return (CardClass)Enum.Parse(typeof(CardClass), value, ignoreCase: true);
		}

		private static Race ParseRace(string value)
		{
			return (Race)Enum.Parse(typeof(Race), value, ignoreCase: true);
		}

		private static void AddIntegerTags(ICollection<Tag> target, string encoded)
		{
			if (encoded.Length == 0)
				return;
			foreach (string pair in encoded.Split(','))
			{
				string[] parts = pair.Split('=');
				if (parts.Length != 2)
					throw new InvalidOperationException("Malformed Assemble tag.");
				target.Add(new Tag((GameTag)int.Parse(parts[0]), int.Parse(parts[1])));
			}
		}

		private static void AddReferenceTags(ICollection<Tag> target, string encoded)
		{
			if (encoded.Length == 0)
				return;
			foreach (string pair in encoded.Split(','))
			{
				string[] parts = pair.Split('=');
				if (parts.Length != 2)
					throw new InvalidOperationException("Malformed Assemble reference tag.");
				target.Add(new Tag((GameTag)int.Parse(parts[0]), int.Parse(parts[1])));
			}
		}

		private static void AddRequirements(IDictionary<PlayReq, int> target, string encoded)
		{
			if (encoded.Length == 0)
				return;
			foreach (string pair in encoded.Split(','))
			{
				string[] parts = pair.Split('=');
				if (parts.Length != 2)
					throw new InvalidOperationException("Malformed Assemble play requirement.");
				target[(PlayReq)int.Parse(parts[0])] = int.Parse(parts[1]);
			}
		}

		private static string Decode(string value)
		{
			return Encoding.UTF8.GetString(Convert.FromBase64String(value));
		}

		private static string NormalizeText(Card card)
		{
			return card == null ? string.Empty : (card.Text ?? string.Empty).Replace(" @spelldmg", string.Empty);
		}

		private static string Split(string text, bool first)
		{
			int separator = text.IndexOf('&');
			if (separator <= 0 || separator >= text.Length - 1)
				throw new InvalidOperationException("Assemble source does not have two non-empty halves.");
			return first ? text.Substring(0, separator) : text.Substring(separator + 1);
		}
	}
}
