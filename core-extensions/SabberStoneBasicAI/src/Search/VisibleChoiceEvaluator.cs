// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Score;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;

namespace SabberStoneBasicAI.Search
{
	public sealed class ChoiceEvaluation
	{
		public int Value { get; set; }
		public bool UsedFallback { get; set; }
		public IReadOnlyList<string> ReasonCodes { get; set; } = new string[0];
		public string Error { get; set; }
	}

	/// <summary>
	/// Scores one CHOOSE pick from visible information only: the friendly hand
	/// composition before and after the pick, hero power change, and the selected
	/// offer entity. Hidden deck order and opponent cards are never read.
	/// </summary>
	public static class VisibleChoiceEvaluator
	{
		public const string EvaluatedCode = "choice_evaluated";
		public const string FallbackCode = "choice_fallback";

		public static ChoiceEvaluation Evaluate(PolicyObservation before, ActionKey action, PolicyObservation after)
		{
			if (before == null || after == null || action == null)
				return Fallback(0, "choice_context_missing");

			try
			{
				int value = 0;
				int handBefore = SumHandValue(before.FriendlyHand, before);
				int handAfter = SumHandValue(after.FriendlyHand, before);
				int handDelta = handAfter - handBefore;
				value += handDelta;

				bool heroPowerChanged = !string.Equals(
					before.FriendlyHero?.HeroPowerCardId,
					after.FriendlyHero?.HeroPowerCardId,
					StringComparison.Ordinal);
				if (heroPowerChanged)
					value += HeroPowerValue(after.FriendlyHero?.HeroPowerCardId, after) -
					         HeroPowerValue(before.FriendlyHero?.HeroPowerCardId, before);

				PolicyCardView option = FindOption(before.Choice, action);
				if (option == null)
					return Fallback(value, "choice_option_missing");

				if (string.IsNullOrEmpty(option.CardId) &&
				    option.CardType == CardType.INVALID &&
				    option.Attack == 0 && option.Health == 0 && option.Cost == 0)
				{
					return Fallback(value, "choice_option_unmapped");
				}

				ChoiceAction choiceAction = before.Choice?.ChoiceAction ?? ChoiceAction.INVALID;
				int optionValue = VisibleCardValue.Calculate(option, before);
				int stateDelta = VisibleStateScore.Calculate(after) - VisibleStateScore.Calculate(before);
				bool chainedChoice = after.Choice != null;

				switch (choiceAction)
				{
					case ChoiceAction.DREDGE:
						// The picked card becomes the known next draw.
						value += optionValue;
						break;
					case ChoiceAction.STACK:
					case ChoiceAction.KEEP:
						// Deferred or chained picks may not change the visible state yet.
						if (handDelta == 0 && stateDelta == 0)
							value += optionValue;
						break;
					case ChoiceAction.HEROPOWER:
						if (heroPowerChanged)
							value += optionValue;
						break;
					default:
						if (chainedChoice && handDelta == 0 && stateDelta == 0)
							value += optionValue;
						break;
				}

				return new ChoiceEvaluation
				{
					Value = value,
					UsedFallback = false,
					ReasonCodes = new[] { EvaluatedCode }
				};
			}
			catch (Exception ex)
			{
				return new ChoiceEvaluation
				{
					Value = 0,
					UsedFallback = true,
					ReasonCodes = new[] { FallbackCode, "choice_evaluation_error" },
					Error = ex.GetType().Name + ": " + ex.Message
				};
			}
		}

		private static ChoiceEvaluation Fallback(int value, string reason)
		{
			return new ChoiceEvaluation
			{
				Value = value,
				UsedFallback = true,
				ReasonCodes = new[] { FallbackCode, reason }
			};
		}

		private static PolicyCardView FindOption(PolicyChoiceView choice, ActionKey action)
		{
			if (choice?.Options == null || action?.ChoiceEntityIds == null || action.ChoiceEntityIds.Count != 1)
				return null;

			int selectedId = action.ChoiceEntityIds[0];
			for (int i = 0; i < choice.Options.Count; i++)
			{
				PolicyCardView option = choice.Options[i];
				if (option != null && option.EntityId == selectedId)
					return option;
			}
			return null;
		}

		private static int SumHandValue(IReadOnlyList<PolicyCardView> hand, PolicyObservation context)
		{
			if (hand == null)
				return 0;

			int sum = 0;
			for (int i = 0; i < hand.Count; i++)
				sum += VisibleCardValue.Calculate(hand[i], context);
			return sum;
		}

		private static int HeroPowerValue(string cardId, PolicyObservation context)
		{
			if (string.IsNullOrEmpty(cardId))
				return 0;

			try
			{
				Card card = Cards.FromId(cardId);
				if (card == null)
					return 0;

				return VisibleCardValue.Calculate(new PolicyCardView
				{
					CardId = card.Id,
					Name = card.Name,
					Cost = card.Cost,
					CardType = card.Type,
					Attack = card.ATK,
					Health = card.Health
				}, context);
			}
			catch
			{
				return 0;
			}
		}
	}
}
