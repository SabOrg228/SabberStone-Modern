// SPDX-License-Identifier: AGPL-3.0-or-later

namespace SabberStoneSilverfish.Reference
{
	/// <summary>
	/// Immutable settings for one heuristic oracle.
	/// </summary>
	public sealed class Settings
	{
		public int EnfaceHealth { get; }
		public int WeaponOnlyAttackMobsUntilEnfaceHealth { get; }

		public Settings(int enfaceHealth = 15, int weaponOnlyAttackMobsUntilEnfaceHealth = 5)
		{
			EnfaceHealth = enfaceHealth;
			WeaponOnlyAttackMobsUntilEnfaceHealth = weaponOnlyAttackMobsUntilEnfaceHealth;
		}
	}
}
