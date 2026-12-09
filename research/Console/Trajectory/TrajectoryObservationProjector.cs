// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneBasicAI.Policy;

namespace SabberStoneCoreConsole.Trajectory
{
	public static class TrajectoryObservationProjector
	{
		public static TrajectoryObservation Project(PolicyObservation source)
		{
			if (source == null)
				return null;

			return new TrajectoryObservation
			{
				ActivePlayerId = source.ActivePlayerId,
				PerspectivePlayerId = source.PerspectivePlayerId,
				Turn = source.Turn,
				Step = source.Step.ToString(),
				BaseMana = source.BaseMana,
				CurrentMana = source.CurrentMana,
				OverloadOwed = source.OverloadOwed,
				OverloadLocked = source.OverloadLocked,
				CardsPlayedThisTurn = source.CardsPlayedThisTurn,
				IsGameOver = source.IsGameOver,
				WinnerPlayerId = source.WinnerPlayerId,
				FriendlyHero = ProjectHero(source.FriendlyHero),
				OpponentHero = ProjectHero(source.OpponentHero),
				FriendlyHand = source.FriendlyHand?.Select(card => new TrajectoryCard
				{
					EntityId = card.EntityId,
					CardId = card.CardId,
					Cost = card.Cost,
					CardType = card.CardType.ToString()
				}).ToList() ?? new System.Collections.Generic.List<TrajectoryCard>(),
				FriendlyBoard = source.FriendlyBoard?.Select(ProjectMinion).ToList() ?? new System.Collections.Generic.List<TrajectoryMinion>(),
				OpponentBoard = source.OpponentBoard?.Select(ProjectMinion).ToList() ?? new System.Collections.Generic.List<TrajectoryMinion>(),
				FriendlyDeckCount = source.FriendlyDeckCount,
				FriendlySecretCount = source.FriendlySecretCount,
				OpponentHandCount = source.OpponentHandCount,
				OpponentDeckCount = source.OpponentDeckCount,
				OpponentSecretCount = source.OpponentSecretCount
			};
		}

		private static TrajectoryHero ProjectHero(PolicyHeroView hero)
		{
			if (hero == null)
				return null;
			return new TrajectoryHero
			{
				EntityId = hero.EntityId, Health = hero.Health, Armor = hero.Armor, Attack = hero.Attack,
				IsImmune = hero.IsImmune, IsFrozen = hero.IsFrozen, HasWeapon = hero.HasWeapon,
				WeaponAttack = hero.WeaponAttack, WeaponDurability = hero.WeaponDurability,
				HeroPowerCardId = hero.HeroPowerCardId
			};
		}

		private static TrajectoryMinion ProjectMinion(PolicyMinionView minion)
		{
			return new TrajectoryMinion
			{
				EntityId = minion.EntityId, CardId = minion.CardId, ZonePosition = minion.ZonePosition,
				Attack = minion.Attack, Health = minion.Health, MaxHealth = minion.MaxHealth,
				HasTaunt = minion.HasTaunt, HasDivineShield = minion.HasDivineShield, HasStealth = minion.HasStealth,
				HasPoisonous = minion.HasPoisonous, HasLifesteal = minion.HasLifesteal, IsSilenced = minion.IsSilenced,
				IsFrozen = minion.IsFrozen, IsImmune = minion.IsImmune, CanAttack = minion.CanAttack, Exhausted = minion.Exhausted
			};
		}
	}
}
