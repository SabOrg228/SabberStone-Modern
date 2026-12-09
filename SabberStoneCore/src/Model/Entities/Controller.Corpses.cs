// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using SabberStoneCore.Enums;

namespace SabberStoneCore.Model.Entities
{
	public partial class Controller
	{
		/// <summary>
		/// The number of corpses currently available to this controller.
		/// </summary>
		public int Corpses => this[GameTag.CORPSES];

		/// <summary>
		/// The number of corpses this controller has spent during the game.
		/// </summary>
		public int CorpsesSpentThisGame => this[GameTag.CORPSES_SPENT_THIS_GAME];

		/// <summary>
		/// Adds corpses to the controller's available resource pool.
		/// </summary>
		/// <param name="amount">The number of corpses to add.</param>
		public void GainCorpses(int amount)
		{
			ValidateCorpseAmount(amount);
			if (amount == 0)
				return;

			// Falric's aura is represented by the card's active board presence. The
			// card worker supplies the battlecry/draw behaviour separately.
			int falricCount = BoardZone.GetAll(m => m.Card.Id == "CORE_EDR_003" &&
				!m.IsSilenced && !m.ToBeDestroyed).Length;
			int multiplier = 1 << falricCount;
			int gained = checked(amount * multiplier);
			this[GameTag.CORPSES] = checked(Corpses + gained);
			CardSets.Standard.LesserSpinelSpellstoneCardsGen.OnCorpsesGained(this, gained);
		}

		/// <summary>
		/// Spends corpses when the requested amount is available in full.
		/// </summary>
		/// <param name="amount">The number of corpses to spend.</param>
		/// <returns><see langword="true"/> when the amount was spent.</returns>
		public bool TrySpendCorpses(int amount)
		{
			ValidateCorpseAmount(amount);
			if (amount > Corpses)
				return false;
			if (amount == 0)
				return true;

			SpendCorpses(amount);
			return true;
		}

		/// <summary>
		/// Spends as many corpses as possible up to the requested amount.
		/// </summary>
		/// <param name="amount">The maximum number of corpses to spend.</param>
		/// <returns>The number of corpses spent.</returns>
		public int SpendUpToCorpses(int amount)
		{
			ValidateCorpseAmount(amount);
			int spent = Math.Min(Corpses, amount);
			if (spent != 0)
				SpendCorpses(spent);
			return spent;
		}

		private void SpendCorpses(int amount)
		{
			this[GameTag.CORPSES] = Corpses - amount;
			this[GameTag.CORPSES_SPENT_THIS_GAME] = checked(CorpsesSpentThisGame + amount);
			// Reanimate the Terror (TLC_433) counts the Corpses spent.
			CardSets.Standard.TomeTranslatorCardsGen.OnCorpsesSpent(this, amount);
			CardSets.Standard.BattleOfTheBandsCardsGen.OnCorpsesSpent(this, amount);
		}

		private static void ValidateCorpseAmount(int amount)
		{
			if (amount < 0)
				throw new ArgumentOutOfRangeException(nameof(amount), amount, "Corpse amounts cannot be negative.");
		}
	}
}
