// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneBasicAI.Policy
{
	public sealed class PolicyDecision
	{
		public PlayerTask Action { get; set; }
		public string ActionId { get; set; }
		public string PolicyId { get; set; }
		public int Score { get; set; }
		public int StateScore { get; set; }
		public int Penalty { get; set; }
		public int EvaluatedNodes { get; set; }
		public string TerminationReason { get; set; }
		public IReadOnlyList<string> ReasonCodes { get; set; }
		public string Error { get; set; }

		public static string FormatActionId(PlayerTask task)
		{
			if (task == null)
				return string.Empty;

			string type = task.PlayerTaskType.ToString().ToUpperInvariant();
			int controllerId = task.Controller?.Id ?? 0;
			int sourceId = task.Source?.Id ?? 0;
			int targetId = task.Target?.Id ?? 0;
			int chooseOne = task.ChooseOne;
			int zonePosition = (task is PlayCardTask playCard) ? playCard.ZonePosition : 0;
			string skipPrePhase = task.SkipPrePhase ? "true" : "false";

			string choiceIds = string.Empty;
			if (task is ChooseTask choose && choose.Choices != null && choose.Choices.Count > 0)
			{
				choiceIds = string.Join(",", choose.Choices.OrderBy(c => c).Select(c => c.ToString(CultureInfo.InvariantCulture)));
			}

			return string.Format(
				CultureInfo.InvariantCulture,
				"v1|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}",
				type,
				controllerId,
				sourceId,
				targetId,
				chooseOne,
				zonePosition,
				skipPrePhase,
				choiceIds);
		}
	}
}
