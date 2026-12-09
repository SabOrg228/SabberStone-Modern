// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneBasicAI.Search
{
	public sealed class ActionKey : IEquatable<ActionKey>
	{
		public PlayerTaskType Type { get; set; }
		public int ControllerId { get; set; }
		public int SourceEntityId { get; set; }
		public int TargetEntityId { get; set; }
		public int ChooseOne { get; set; }
		public int ZonePosition { get; set; }
		public bool SkipPrePhase { get; set; }
		public IReadOnlyList<int> ChoiceEntityIds { get; set; } = new List<int>();

		public static ActionKey From(PlayerTask task)
		{
			if (task == null)
				return null;

			int zonePosition = (task is PlayCardTask playCard) ? playCard.ZonePosition : 0;
			IReadOnlyList<int> choiceEntityIds = (task is ChooseTask choose && choose.Choices != null)
				? choose.Choices.OrderBy(c => c).ToList()
				: new List<int>();

			// PlayerTaskType.TRADE is seamlessly supported via Type, ControllerId, SourceEntityId
			return new ActionKey
			{
				Type = task.PlayerTaskType,
				ControllerId = task.Controller?.Id ?? 0,
				SourceEntityId = task.Source?.Id ?? 0,
				TargetEntityId = task.Target?.Id ?? 0,
				ChooseOne = task.ChooseOne,
				ZonePosition = zonePosition,
				SkipPrePhase = task.SkipPrePhase,
				ChoiceEntityIds = choiceEntityIds
			};
		}

		public PlayerTask Resolve(IEnumerable<PlayerTask> currentOptions)
		{
			if (currentOptions == null)
				return null;

			PlayerTask matched = null;
			int count = 0;
			foreach (var opt in currentOptions)
			{
				if (this.Equals(From(opt)))
				{
					matched = opt;
					count++;
					if (count > 1)
						return null; // Ambiguous match
				}
			}
			return count == 1 ? matched : null;
		}

		public string ToActionId()
		{
			string type = Type.ToString().ToUpperInvariant();
			string skipPre = SkipPrePhase ? "true" : "false";
			string choiceIds = (ChoiceEntityIds != null && ChoiceEntityIds.Count > 0)
				? string.Join(",", ChoiceEntityIds.OrderBy(c => c).Select(c => c.ToString(CultureInfo.InvariantCulture)))
				: string.Empty;

			return string.Format(
				CultureInfo.InvariantCulture,
				"v1|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}",
				type,
				ControllerId,
				SourceEntityId,
				TargetEntityId,
				ChooseOne,
				ZonePosition,
				skipPre,
				choiceIds);
		}

		public static ActionKey FromActionId(string actionId)
		{
			if (string.IsNullOrEmpty(actionId))
				return null;

			string[] parts = actionId.Split('|');
			if (parts.Length < 9 || parts[0] != "v1")
				return null;

			if (!Enum.TryParse(parts[1], true, out PlayerTaskType type))
				return null;

			if (!int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int controllerId))
				return null;
			if (!int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int sourceId))
				return null;
			if (!int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int targetId))
				return null;
			if (!int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int chooseOne))
				return null;
			if (!int.TryParse(parts[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int zonePosition))
				return null;
			bool skipPrePhase = string.Equals(parts[7], "true", StringComparison.OrdinalIgnoreCase);

			List<int> choiceEntityIds = new List<int>();
			if (!string.IsNullOrEmpty(parts[8]))
			{
				string[] choiceTokens = parts[8].Split(',');
				foreach (var token in choiceTokens)
				{
					if (!string.IsNullOrEmpty(token))
					{
						if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int choiceId))
							return null;
						choiceEntityIds.Add(choiceId);
					}
				}
				choiceEntityIds.Sort();
			}

			return new ActionKey
			{
				Type = type,
				ControllerId = controllerId,
				SourceEntityId = sourceId,
				TargetEntityId = targetId,
				ChooseOne = chooseOne,
				ZonePosition = zonePosition,
				SkipPrePhase = skipPrePhase,
				ChoiceEntityIds = choiceEntityIds
			};
		}

		public bool Equals(ActionKey other)
		{
			if (ReferenceEquals(null, other)) return false;
			if (ReferenceEquals(this, other)) return true;

			if (Type != other.Type) return false;
			if (ControllerId != other.ControllerId) return false;
			if (SourceEntityId != other.SourceEntityId) return false;
			if (TargetEntityId != other.TargetEntityId) return false;
			if (ChooseOne != other.ChooseOne) return false;
			if (ZonePosition != other.ZonePosition) return false;
			if (SkipPrePhase != other.SkipPrePhase) return false;

			if (ChoiceEntityIds == null && other.ChoiceEntityIds == null) return true;
			if (ChoiceEntityIds == null || other.ChoiceEntityIds == null) return false;
			if (ChoiceEntityIds.Count != other.ChoiceEntityIds.Count) return false;

			for (int i = 0; i < ChoiceEntityIds.Count; i++)
			{
				if (ChoiceEntityIds[i] != other.ChoiceEntityIds[i])
					return false;
			}
			return true;
		}

		public override bool Equals(object obj)
		{
			return Equals(obj as ActionKey);
		}

		public override int GetHashCode()
		{
			unchecked
			{
				int hash = (int)Type;
				hash = (hash * 397) ^ ControllerId;
				hash = (hash * 397) ^ SourceEntityId;
				hash = (hash * 397) ^ TargetEntityId;
				hash = (hash * 397) ^ ChooseOne;
				hash = (hash * 397) ^ ZonePosition;
				hash = (hash * 397) ^ SkipPrePhase.GetHashCode();
				if (ChoiceEntityIds != null)
				{
					for (int i = 0; i < ChoiceEntityIds.Count; i++)
					{
						hash = (hash * 397) ^ ChoiceEntityIds[i];
					}
				}
				return hash;
			}
		}
	}
}
