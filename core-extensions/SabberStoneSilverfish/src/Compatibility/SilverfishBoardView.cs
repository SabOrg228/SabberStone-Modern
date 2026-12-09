// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using SabberStoneCore.Enums;

namespace SabberStoneSilverfish.Compatibility
{
	public sealed class SilverfishBoardView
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

		public SilverfishHeroView FriendlyHero { get; set; }
		public SilverfishHeroView OpponentHero { get; set; }

		public IReadOnlyList<SilverfishHandCardView> FriendlyHand { get; set; }
		public IReadOnlyList<SilverfishMinionView> FriendlyBoard { get; set; }
		public IReadOnlyList<SilverfishMinionView> OpponentBoard { get; set; }

		public int FriendlyDeckCount { get; set; }
		public int FriendlySecretCount { get; set; }
		public int OpponentHandCount { get; set; }
		public int OpponentDeckCount { get; set; }
		public int OpponentSecretCount { get; set; }

		public bool HasUnsupportedMechanics { get; set; }
		public bool HasHiddenDependency { get; set; }
	}

	public sealed class SilverfishHeroView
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

	public sealed class SilverfishHandCardView
	{
		public int EntityId { get; set; }
		public string CardId { get; set; }
		public string Name { get; set; }
		public int Cost { get; set; }
		public CardType CardType { get; set; }
		public SilverfishCardResolution Resolution { get; set; }
	}
}
