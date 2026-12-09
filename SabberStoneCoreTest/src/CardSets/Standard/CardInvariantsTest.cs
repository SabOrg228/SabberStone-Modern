// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Loader;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Invariants over every registered card, so a forgotten hand-kept table fails at Red (Medivh and Lo'Gosh were
	/// registered without their Fabled bundles).
	/// </summary>
	public class CardInvariantsTest
	{
		private static Card[] Registered(GameTag keyword) =>
			Cards.All.Where(c => c.Implemented && c.Collectible && c[keyword] > 0).ToArray();

		[Fact]
		public void EveryRegisteredFabledCard_HasItsBundle()
		{
			Card[] fabled = Registered(GameTag.FABLED);
			Assert.Contains(fabled, c => c.Id == "TIME_890");   // the filter sees the Fabled tag at all
			string[] missing = fabled.Where(c => !DeckRules.Bundle(c).Any()).Select(c => c.Id).OrderBy(id => id).ToArray();
			Assert.True(missing.Length == 0, "Fabled without a DeckRules.Bundles entry: " + string.Join(", ", missing));
		}

		[Fact]
		public void EveryRegisteredColossal_HasItsAppendages()
		{
			Card[] colossal = Registered(GameTag.COLOSSAL);
			Assert.Contains(colossal, c => c.Id == "CATA_153");
			string[] missing = colossal.Where(c => c.ColossalAppendages.Count == 0).Select(c => c.Id).OrderBy(id => id).ToArray();
			Assert.True(missing.Length == 0, "Colossal without appendages: " + string.Join(", ", missing));
		}

		[Fact]
		public void EveryEngineHookCard_IsRegisteredWithoutPower()
		{
			// A hook card must be registered (otherwise the hook is dead code) and must not carry a Power:
			// An empty Power can mask an engine hook. Keep hook cards registered without a Power.
			Assert.Contains("CATA_208", EngineHookCards.Locations.Keys);
			string[] wrong = EngineHookCards.Locations.Keys
				.Where(id => !Cards.All.Any(c => c.Id == id && c.Implemented && c.Power == null))
				.OrderBy(id => id).ToArray();
			Assert.True(wrong.Length == 0, "EngineHookCards entry not registered or with a Power: " + string.Join(", ", wrong));
		}
	}
}
