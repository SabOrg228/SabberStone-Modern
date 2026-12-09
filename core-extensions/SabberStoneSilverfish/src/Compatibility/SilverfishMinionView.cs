// SPDX-License-Identifier: AGPL-3.0-or-later

namespace SabberStoneSilverfish.Compatibility
{
	public sealed class SilverfishMinionView
	{
		public int EntityId { get; set; }
		public string CardId { get; set; }
		public int ZonePosition { get; set; }
		public int Attack { get; set; }
		public int Health { get; set; }
		public int MaxHealth { get; set; }
		public bool HasTaunt { get; set; }
		public bool HasDivineShield { get; set; }
		public bool HasStealth { get; set; }
		public bool HasPoisonous { get; set; }
		public bool HasLifesteal { get; set; }
		public bool IsSilenced { get; set; }
		public bool IsFrozen { get; set; }
		public bool IsImmune { get; set; }
		public bool CanAttack { get; set; }
		public bool Exhausted { get; set; }
		public SilverfishCardResolution Resolution { get; set; }
	}
}
