// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using SabberStoneCore.Model;

namespace SabberStoneBasicAI.Policy
{
	public sealed class RandomPolicy : IActionPolicy
	{
		private readonly Random _rnd;

		public string PolicyId { get; }

		public RandomPolicy(long seed, string policyId = "random_v1")
		{
			_rnd = new Random((int)seed);
			PolicyId = string.IsNullOrEmpty(policyId) ? "random_v1" : policyId;
		}

		public PolicyDecision Decide(Game game)
		{
			if (game == null)
				throw new ArgumentNullException(nameof(game));

			var options = game.CurrentPlayer?.Options();
			if (options == null || options.Count == 0)
			{
				return new PolicyDecision
				{
					PolicyId = PolicyId,
					Action = null,
					ActionId = string.Empty,
					TerminationReason = "empty_options",
					ReasonCodes = new[] { "empty_options" },
					Error = "No legal actions available"
				};
			}

			int index = _rnd.Next(options.Count);
			var chosen = options[index];

			return new PolicyDecision
			{
				PolicyId = PolicyId,
				Action = chosen,
				ActionId = PolicyDecision.FormatActionId(chosen),
				EvaluatedNodes = 1,
				TerminationReason = "chosen",
				ReasonCodes = new[] { "random_choice" }
			};
		}
	}
}
