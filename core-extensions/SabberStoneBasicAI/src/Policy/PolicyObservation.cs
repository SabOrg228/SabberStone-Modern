// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;

namespace SabberStoneBasicAI.Policy
{
	public sealed class PolicyObservation
	{
		public int ActivePlayerId { get; set; }
		public int PerspectivePlayerId { get; set; }
		public int Turn { get; set; }
		public int Step { get; set; }
		public int BaseMana { get; set; }
		public int CurrentMana { get; set; }
		public int OverloadOwed { get; set; }
		public int OverloadLocked { get; set; }
		public int CardsPlayedThisTurn { get; set; }
		public bool IsGameOver { get; set; }
		public int? WinnerPlayerId { get; set; }

		public PolicyHeroView FriendlyHero { get; set; }
		public PolicyHeroView OpponentHero { get; set; }

		public IReadOnlyList<PolicyCardView> FriendlyHand { get; set; }
		public IReadOnlyList<PolicyMinionView> FriendlyBoard { get; set; }
		public IReadOnlyList<PolicyMinionView> OpponentBoard { get; set; }

		public int FriendlyDeckCount { get; set; }
		public int FriendlySecretCount { get; set; }
		public int OpponentHandCount { get; set; }
		public int OpponentDeckCount { get; set; }
		public int OpponentSecretCount { get; set; }

		public bool HasUnsupportedMechanics { get; set; }
		public bool HasHiddenDependency { get; set; }
		public PolicyChoiceView Choice { get; set; }
	}

	public sealed class PolicyChoiceView
	{
		public ChoiceType ChoiceType { get; set; }
		public ChoiceAction ChoiceAction { get; set; }
		public int SourceEntityId { get; set; }
		public IReadOnlyList<PolicyCardView> Options { get; set; }
	}

	public sealed class PolicyHeroView
	{
		public int EntityId { get; set; }
		public int Health { get; set; }
		public int Armor { get; set; }
		public int Attack { get; set; }
		public bool IsImmune { get; set; }
		public bool IsFrozen { get; set; }
		public bool HasWeapon { get; set; }
		public int WeaponAttack { get; set; }
		public int WeaponDurability { get; set; }
		public string HeroPowerCardId { get; set; }
	}

	public sealed class PolicyCardView
	{
		public int EntityId { get; set; }
		public string CardId { get; set; }
		public string Name { get; set; }
		public int Cost { get; set; }
		public CardType CardType { get; set; }
		public int Attack { get; set; }
		public int Health { get; set; }
		public int Durability { get; set; }
		public bool HasTaunt { get; set; }
		public bool HasDivineShield { get; set; }
		public bool HasLifesteal { get; set; }
		public bool HasPoisonous { get; set; }
		public bool HasStealth { get; set; }
		public bool HasRush { get; set; }
		public bool HasCharge { get; set; }
		public bool HasWindfury { get; set; }
		public bool HasDeathrattle { get; set; }
	}

	public sealed class PolicyMinionView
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
	}
}
