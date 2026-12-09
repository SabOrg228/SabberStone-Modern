// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Effects for the frozen Core, Path of Arthas and Lich King Death Knight scope.</summary>
	public static partial class DeathKnightCardsGen
	{
		public static void AddAll(IDictionary<string, CardDef> cards)
		{
			AddSpells(cards);
			AddMinions(cards);
			AddAdvanced(cards);
			cards.Add("RLK_008t", new CardDef());
			cards.Add("RLK_057t", new CardDef());
			cards.Add("RLK_061t", new CardDef());
			cards.Add("RLK_063t", new CardDef());
			cards.Add("RLK_118t3", new CardDef());
			cards.Add("RLK_506t", new CardDef());
			cards.Add("NX2_036t", new CardDef());
			// The two discover reprints remain unregistered with their originals.
			cards.Add("CORE_RLK_062", cards["RLK_062"]);
			cards.Add("CORE_RLK_063", cards["RLK_063"]);
			cards.Add("CORE_RLK_083", cards["RLK_083"]);
			cards.Add("CORE_RLK_086", cards["RLK_086"]);
			cards.Add("CORE_RLK_087", cards["RLK_087"]);
			cards.Add("CORE_RLK_118", cards["RLK_118"]);
			cards.Add("CORE_RLK_121", cards["RLK_121"]);
			cards.Add("CORE_RLK_505", cards["RLK_505"]);
			cards.Add("CORE_RLK_506", cards["RLK_506"]);
			cards.Add("CORE_RLK_706", cards["RLK_706"]);
			cards.Add("CORE_RLK_712", cards["RLK_712"]);
			cards.Add("CORE_RLK_745", cards["RLK_745"]);
		}

		static partial void AddSpells(IDictionary<string, CardDef> cards);
		static partial void AddMinions(IDictionary<string, CardDef> cards);
		static partial void AddAdvanced(IDictionary<string, CardDef> cards);
	}
}
