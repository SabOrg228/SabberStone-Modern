// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneBasicAI.Policy
{
	public static class PolicyObservationFactory
	{
		public static PolicyObservation Create(Game game, int playerId)
		{
			if (game == null)
				return null;

			Controller controller = game.ControllerById(playerId) ?? game.CurrentPlayer;
			if (controller == null)
				return null;

			Controller opponent = controller.Opponent;

			int? winnerPlayerId = null;
			if (game.State != State.RUNNING)
			{
				bool controllerLost = controller.PlayState == PlayState.LOST;
				bool opponentLost = opponent != null && opponent.PlayState == PlayState.LOST;
				bool controllerWon = controller.PlayState == PlayState.WON;
				bool opponentWon = opponent != null && opponent.PlayState == PlayState.WON;

				if ((controllerWon || opponentLost) && !controllerLost && !opponentWon)
					winnerPlayerId = controller.Id;
				else if ((opponentWon || controllerLost) && !opponentLost && !controllerWon)
					winnerPlayerId = opponent?.Id;
				// If both are LOST (tied) or neither has a decisive win/loss, winnerPlayerId remains null
			}

			PolicyHeroView friendlyHero = null;
			if (controller.Hero != null)
			{
				friendlyHero = new PolicyHeroView
				{
					EntityId = controller.Hero.Id,
					Health = controller.Hero.Health,
					Armor = controller.Hero.Armor,
					Attack = controller.Hero.TotalAttackDamage,
					IsImmune = controller.Hero.IsImmune,
					IsFrozen = controller.Hero.IsFrozen,
					HasWeapon = controller.Hero.Weapon != null,
					WeaponAttack = controller.Hero.Weapon?.AttackDamage ?? 0,
					WeaponDurability = controller.Hero.Weapon?.Durability ?? 0,
					HeroPowerCardId = controller.Hero.HeroPower?.Card?.Id
				};
			}

			PolicyHeroView opponentHero = null;
			if (opponent?.Hero != null)
			{
				opponentHero = new PolicyHeroView
				{
					EntityId = opponent.Hero.Id,
					Health = opponent.Hero.Health,
					Armor = opponent.Hero.Armor,
					Attack = opponent.Hero.TotalAttackDamage,
					IsImmune = opponent.Hero.IsImmune,
					IsFrozen = opponent.Hero.IsFrozen,
					HasWeapon = opponent.Hero.Weapon != null,
					WeaponAttack = opponent.Hero.Weapon?.AttackDamage ?? 0,
					WeaponDurability = opponent.Hero.Weapon?.Durability ?? 0,
					HeroPowerCardId = opponent.Hero.HeroPower?.Card?.Id
				};
			}

			var friendlyBoard = new List<PolicyMinionView>();
			if (controller.BoardZone != null)
			{
				foreach (var m in controller.BoardZone)
				{
					friendlyBoard.Add(new PolicyMinionView
					{
						EntityId = m.Id,
						CardId = m.Card?.Id ?? string.Empty,
						ZonePosition = m.ZonePosition,
						Attack = m.AttackDamage,
						Health = m.Health,
						MaxHealth = m.BaseHealth,
						HasTaunt = m.HasTaunt,
						HasDivineShield = m.HasDivineShield,
						HasStealth = m.HasStealth,
						HasPoisonous = m.Poisonous,
						HasLifesteal = m.HasLifeSteal,
						IsSilenced = m.IsSilenced,
						IsFrozen = m.IsFrozen,
						IsImmune = m.IsImmune,
						CanAttack = m.CanAttack,
						Exhausted = m.IsExhausted
					});
				}
			}

			var opponentBoard = new List<PolicyMinionView>();
			if (opponent?.BoardZone != null)
			{
				foreach (var m in opponent.BoardZone)
				{
					opponentBoard.Add(new PolicyMinionView
					{
						EntityId = m.Id,
						CardId = m.Card?.Id ?? string.Empty,
						ZonePosition = m.ZonePosition,
						Attack = m.AttackDamage,
						Health = m.Health,
						MaxHealth = m.BaseHealth,
						HasTaunt = m.HasTaunt,
						HasDivineShield = m.HasDivineShield,
						HasStealth = m.HasStealth,
						HasPoisonous = m.Poisonous,
						HasLifesteal = m.HasLifeSteal,
						IsSilenced = m.IsSilenced,
						IsFrozen = m.IsFrozen,
						IsImmune = m.IsImmune,
						CanAttack = m.CanAttack,
						Exhausted = m.IsExhausted
					});
				}
			}

			var friendlyHand = new List<PolicyCardView>();
			if (controller.HandZone != null)
			{
				foreach (var p in controller.HandZone)
				{
					friendlyHand.Add(CreateCardView(p));
				}
			}

			PolicyChoiceView choiceView = null;
			if (controller.Choice != null)
			{
				var options = new List<PolicyCardView>();
				if (controller.Choice.Choices != null)
				{
					foreach (int id in controller.Choice.Choices)
					{
						IPlayable option = null;
						if (id >= 0 && game.IdEntityDic.ContainsKey(id))
							game.IdEntityDic.TryGetValue(id, out option);
						if (option != null)
							options.Add(CreateCardView(option));
						else
							options.Add(new PolicyCardView
							{
								EntityId = id,
								CardId = string.Empty,
								Name = string.Empty,
								CardType = CardType.INVALID
							});
					}
				}
				choiceView = new PolicyChoiceView
				{
					ChoiceType = controller.Choice.ChoiceType,
					ChoiceAction = controller.Choice.ChoiceAction,
					SourceEntityId = controller.Choice.SourceId,
					Options = options
				};
			}

			int friendlyDeckCount = controller.DeckZone?.Count ?? 0;
			int opponentHandCount = opponent?.HandZone?.Count ?? 0;
			int opponentDeckCount = opponent?.DeckZone?.Count ?? 0;
			int opponentSecretCount = opponent?.SecretZone?.Count ?? 0;

			return new PolicyObservation
			{
				ActivePlayerId = game.CurrentPlayer?.Id ?? controller.Id,
				PerspectivePlayerId = controller.Id,
				Turn = game.Turn,
				Step = (int)game.Step,
				BaseMana = controller.BaseMana,
				CurrentMana = controller.RemainingMana,
				OverloadOwed = controller.OverloadOwed,
				OverloadLocked = controller.OverloadLocked,
				CardsPlayedThisTurn = controller.NumCardsPlayedThisTurn,
				IsGameOver = game.State != State.RUNNING,
				WinnerPlayerId = winnerPlayerId,
				FriendlyHero = friendlyHero,
				OpponentHero = opponentHero,
				FriendlyBoard = friendlyBoard,
				OpponentBoard = opponentBoard,
				FriendlyHand = friendlyHand,
				FriendlyDeckCount = friendlyDeckCount,
				FriendlySecretCount = controller.SecretZone?.Count ?? 0,
				OpponentHandCount = opponentHandCount,
				OpponentDeckCount = opponentDeckCount,
				OpponentSecretCount = opponentSecretCount,
				HasHiddenDependency = opponentSecretCount > 0,
				HasUnsupportedMechanics = false,
				Choice = choiceView
			};
		}

		private static PolicyCardView CreateCardView(IPlayable p)
		{
			if (p == null)
				return null;

			Card card = p.Card;
			int attack = card?.ATK ?? 0;
			int health = card?.Health ?? 0;
			int durability = 0;
			bool hasTaunt = card?.Taunt ?? false;
			bool hasDivineShield = card?.DivineShield ?? false;
			bool hasLifesteal = card?.LifeSteal ?? false;
			bool hasPoisonous = card?.Poisonous ?? false;
			bool hasStealth = card?.Stealth ?? false;

			if (p is Minion minion)
			{
				attack = minion.AttackDamage;
				health = minion.Health;
				hasTaunt = minion.HasTaunt || hasTaunt;
				hasDivineShield = minion.HasDivineShield || hasDivineShield;
				hasLifesteal = minion.HasLifeSteal || hasLifesteal;
				hasPoisonous = minion.Poisonous || hasPoisonous;
				hasStealth = minion.HasStealth || hasStealth;
			}
			else if (p is Weapon weapon)
			{
				attack = weapon.AttackDamage;
				durability = weapon.Durability;
				health = durability;
			}

			return new PolicyCardView
			{
				EntityId = p.Id,
				CardId = card?.Id ?? string.Empty,
				Name = card?.Name ?? string.Empty,
				Cost = p.Cost,
				CardType = card?.Type ?? CardType.INVALID,
				Attack = attack,
				Health = health,
				Durability = durability,
				HasTaunt = hasTaunt,
				HasDivineShield = hasDivineShield,
				HasLifesteal = hasLifesteal,
				HasPoisonous = hasPoisonous,
				HasStealth = hasStealth,
				HasRush = card?.Rush ?? false,
				HasCharge = card?.Charge ?? false,
				HasWindfury = card?.Windfury ?? false,
				HasDeathrattle = card?.Deathrattle ?? false
			};
		}
	}
}
