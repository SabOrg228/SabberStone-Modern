// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneBasicAI.Search;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneSilverfish.Compatibility
{
	public sealed class SilverfishActionView
	{
		public ActionKey ActionKey { get; set; }
		public PlayerTaskType Type { get; set; }
		public int ControllerId { get; set; }
		public int SourceEntityId { get; set; }
		public int TargetEntityId { get; set; }
		public int ZonePosition { get; set; }
		public string ActionId { get; set; }
		public SilverfishCardResolution SourceCardResolution { get; set; }
		public bool IsValid { get; set; }
	}
}
