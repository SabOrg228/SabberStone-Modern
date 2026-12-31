// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneSilverfish.Compatibility;

namespace SabberStoneSilverfish.Adapter
{
	public static class SilverfishStateAdapter
	{
		public static SilverfishBoardView Adapt(PolicyObservation observation)
		{
			if (observation == null)
				return null;

			SilverfishHeroView friendlyHero = null;
			if (observation.FriendlyHero != null)
			{
				friendlyHero = new SilverfishHeroView
				{
					EntityId = observation.FriendlyHero.EntityId,
					Health = observation.FriendlyHero.Health,
					Armor = observation.FriendlyHero.Armor,
					Attack = observation.FriendlyHero.Attack,
					IsImmune = observation.FriendlyHero.IsImmune,
					IsFrozen = observation.FriendlyHero.IsFrozen,
					HasWeapon = observation.FriendlyHero.HasWeapon,
					WeaponAttack = observation.FriendlyHero.WeaponAttack,
					WeaponDurability = observation.FriendlyHero.WeaponDurability,
					HeroPowerCardId = observation.FriendlyHero.HeroPowerCardId
				};
			}

			SilverfishHeroView opponentHero = null;
			if (observation.OpponentHero != null)
			{
				opponentHero = new SilverfishHeroView
				{
					EntityId = observation.OpponentHero.EntityId,
					Health = observation.OpponentHero.Health,
					Armor = observation.OpponentHero.Armor,
					Attack = observation.OpponentHero.Attack,
					IsImmune = observation.OpponentHero.IsImmune,
					IsFrozen = observation.OpponentHero.IsFrozen,
					HasWeapon = observation.OpponentHero.HasWeapon,
					WeaponAttack = observation.OpponentHero.WeaponAttack,
					WeaponDurability = observation.OpponentHero.WeaponDurability,
					HeroPowerCardId = observation.OpponentHero.HeroPowerCardId
				};
			}

			var friendlyBoard = new List<SilverfishMinionView>();
			if (observation.FriendlyBoard != null)
			{
				foreach (var m in observation.FriendlyBoard)
				{
					if (m == null)
						continue;

					friendlyBoard.Add(new SilverfishMinionView
					{
						EntityId = m.EntityId,
						CardId = m.CardId,
						ZonePosition = m.ZonePosition,
						Attack = m.Attack,
						Health = m.Health,
						MaxHealth = m.MaxHealth,
						HasTaunt = m.HasTaunt,
						HasDivineShield = m.HasDivineShield,
						HasStealth = m.HasStealth,
						HasPoisonous = m.HasPoisonous,
						HasLifesteal = m.HasLifesteal,
						IsSilenced = m.IsSilenced,
						IsFrozen = m.IsFrozen,
						IsImmune = m.IsImmune,
						CanAttack = m.CanAttack,
						Exhausted = m.Exhausted,
						Resolution = SilverfishCardResolver.Resolve(m.CardId)
					});
				}
			}

			var opponentBoard = new List<SilverfishMinionView>();
			if (observation.OpponentBoard != null)
			{
				foreach (var m in observation.OpponentBoard)
				{
					if (m == null)
						continue;

					opponentBoard.Add(new SilverfishMinionView
					{
						EntityId = m.EntityId,
						CardId = m.CardId,
						ZonePosition = m.ZonePosition,
						Attack = m.Attack,
						Health = m.Health,
						MaxHealth = m.MaxHealth,
						HasTaunt = m.HasTaunt,
						HasDivineShield = m.HasDivineShield,
						HasStealth = m.HasStealth,
						HasPoisonous = m.HasPoisonous,
						HasLifesteal = m.HasLifesteal,
						IsSilenced = m.IsSilenced,
						IsFrozen = m.IsFrozen,
						IsImmune = m.IsImmune,
						CanAttack = m.CanAttack,
						Exhausted = m.Exhausted,
						Resolution = SilverfishCardResolver.Resolve(m.CardId)
					});
				}
			}

			var friendlyHand = new List<SilverfishHandCardView>();
			if (observation.FriendlyHand != null)
			{
				foreach (var h in observation.FriendlyHand)
				{
					if (h == null)
						continue;

					friendlyHand.Add(new SilverfishHandCardView
					{
						EntityId = h.EntityId,
						CardId = h.CardId,
						Name = h.Name,
						Cost = h.Cost,
						CardType = h.CardType,
						Resolution = SilverfishCardResolver.Resolve(h.CardId, h.Name)
					});
				}
			}

			return new SilverfishBoardView
			{
				ActivePlayerId = observation.ActivePlayerId,
				PerspectivePlayerId = observation.PerspectivePlayerId,
				Turn = observation.Turn,
				Step = observation.Step,
				BaseMana = observation.BaseMana,
				CurrentMana = observation.CurrentMana,
				OverloadOwed = observation.OverloadOwed,
				OverloadLocked = observation.OverloadLocked,
				CardsPlayedThisTurn = observation.CardsPlayedThisTurn,
				IsGameOver = observation.IsGameOver,
				WinnerPlayerId = observation.WinnerPlayerId,
				FriendlyHero = friendlyHero,
				OpponentHero = opponentHero,
				FriendlyBoard = friendlyBoard,
				OpponentBoard = opponentBoard,
				FriendlyHand = friendlyHand,
				FriendlyDeckCount = observation.FriendlyDeckCount,
				FriendlySecretCount = observation.FriendlySecretCount,
				OpponentHandCount = observation.OpponentHandCount,
				OpponentDeckCount = observation.OpponentDeckCount,
				OpponentSecretCount = observation.OpponentSecretCount,
				HasUnsupportedMechanics = observation.HasUnsupportedMechanics,
				HasHiddenDependency = observation.HasHiddenDependency
			};
		}

		public static SilverfishActionView AdaptAction(ActionKey actionKey, PolicyObservation currentObservation)
		{
			if (actionKey == null)
				return null;

			string sourceCardId = null;
			string sourceName = null;
			bool isHeroSource = false;
			bool isMinionSource = false;
			bool isHandSource = false;

			if (currentObservation != null)
			{
				if (currentObservation.FriendlyHand != null)
				{
					foreach (var card in currentObservation.FriendlyHand)
					{
						if (card != null && card.EntityId == actionKey.SourceEntityId)
						{
							sourceCardId = card.CardId;
							sourceName = card.Name;
							isHandSource = true;
							break;
						}
					}
				}

				if (sourceCardId == null && currentObservation.FriendlyBoard != null)
				{
					foreach (var minion in currentObservation.FriendlyBoard)
					{
						if (minion != null && minion.EntityId == actionKey.SourceEntityId)
						{
							sourceCardId = minion.CardId;
							isMinionSource = true;
							break;
						}
					}
				}

				if (actionKey.Type == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.HERO_POWER && currentObservation.FriendlyHero != null)
				{
					sourceCardId = currentObservation.FriendlyHero.HeroPowerCardId;
					isHeroSource = !string.IsNullOrEmpty(sourceCardId);
				}

				if (currentObservation.FriendlyHero != null && actionKey.SourceEntityId == currentObservation.FriendlyHero.EntityId)
				{
					isHeroSource = true;
				}
			}

			bool isValid = true;
			switch (actionKey.Type)
			{
				case SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.PLAY_CARD:
					isValid = isHandSource && !string.IsNullOrEmpty(sourceCardId);
					break;
				case SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.MINION_ATTACK:
					isValid = isMinionSource && !string.IsNullOrEmpty(sourceCardId);
					break;
				case SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.HERO_ATTACK:
					isValid = isHeroSource;
					break;
				case SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.HERO_POWER:
					isValid = isHeroSource || actionKey.SourceEntityId > 0;
					break;
				case SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.END_TURN:
				case SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.CONCEDE:
					isValid = true;
					break;
				case SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.CHOOSE:
					isValid = true;
					if (currentObservation?.Choice?.Options != null &&
					    actionKey.ChoiceEntityIds != null &&
					    actionKey.ChoiceEntityIds.Count == 1)
					{
						int chosenId = actionKey.ChoiceEntityIds[0];
						foreach (var option in currentObservation.Choice.Options)
						{
							if (option != null && option.EntityId == chosenId)
							{
								sourceCardId = option.CardId;
								sourceName = option.Name;
								break;
							}
						}
					}
					break;
				default:
					isValid = true;
					break;
			}

			return new SilverfishActionView
			{
				ActionKey = actionKey,
				Type = actionKey.Type,
				ControllerId = actionKey.ControllerId,
				SourceEntityId = actionKey.SourceEntityId,
				TargetEntityId = actionKey.TargetEntityId,
				ZonePosition = actionKey.ZonePosition,
				ActionId = actionKey.ToActionId(),
				SourceCardResolution = !string.IsNullOrEmpty(sourceCardId) ? SilverfishCardResolver.Resolve(sourceCardId, sourceName) : null,
				IsValid = isValid
			};
		}
	}
}
