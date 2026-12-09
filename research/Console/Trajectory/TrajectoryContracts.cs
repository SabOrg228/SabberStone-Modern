// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;

namespace SabberStoneCoreConsole.Trajectory
{
	public sealed class TrajectoryRunOptions
	{
		public string RepositoryRoot { get; set; }
		public string DeckAPath { get; set; }
		public string DeckBPath { get; set; }
		public int Batch { get; set; } = 1;
		public long Seed { get; set; } = 42;
		public long PolicySeed { get; set; } = 42;
		public string Policy { get; set; } = "silverfish";
		public string OpponentPolicy { get; set; } = "random";
		public int MaxActions { get; set; } = 2000;
		public int MaxTurns { get; set; } = 100;
		public int MaxGameSeconds { get; set; } = 60;
		public int SearchWidth { get; set; } = 32;
		public int SearchNodes { get; set; } = 5000;
	}

	public sealed class TrajectoryRunResult
	{
		public bool Succeeded { get; set; }
		public string ErrorCode { get; set; }
		public string ErrorMessage { get; set; }
		public string BatchId { get; set; }
		public string DataHash { get; set; }
		public string EngineCommit { get; set; }
		public bool EngineDirty { get; set; }
		public List<TrajectoryDecisionRow> Decisions { get; set; } = new List<TrajectoryDecisionRow>();
		public List<TrajectoryGameRow> Games { get; set; } = new List<TrajectoryGameRow>();
		public string CanonicalTrajectoriesJsonl { get; set; }
		public string CanonicalGamesJsonl { get; set; }
		public string MetricsJson { get; set; }
	}

	public sealed class TrajectoryDecisionRow
	{
		public string SchemaVersion { get; set; } = "sabberstone.trajectory.v1";
		public string Source { get; set; } = "sabberstone-trajectory";
		public string EngineCommit { get; set; }
		public bool EngineDirty { get; set; }
		public string RulesetId { get; set; }
		public string DataHash { get; set; }
		public string BatchId { get; set; }
		public string GameId { get; set; }
		public int DecisionIndex { get; set; }
		public long Seed { get; set; }
		public string PolicyId { get; set; }
		public long PolicySeed { get; set; }
		public TrajectoryProvenance Provenance { get; set; }
		public TrajectoryObservation Observation { get; set; }
		public List<TrajectoryAction> LegalActions { get; set; } = new List<TrajectoryAction>();
		public string ChosenActionId { get; set; }
		public TrajectoryLabelProvenance LabelProvenance { get; set; }
		public List<TrajectoryEvent> Events { get; set; } = new List<TrajectoryEvent>();
		public TrajectoryOutcome Outcome { get; set; }
	}

	public sealed class TrajectoryProvenance
	{
		public string Source { get; set; } = "sabberstone-trajectory";
		public string EngineCommit { get; set; }
		public bool EngineDirty { get; set; }
		public string RulesetId { get; set; }
		public string DataHash { get; set; }
		public Dictionary<string, string> DeckManifestHashes { get; set; } = new Dictionary<string, string>();
		public int MaxActions { get; set; }
		public int MaxTurns { get; set; }
		public int MaxGameSeconds { get; set; }
		public int SearchWidth { get; set; }
		public int SearchNodes { get; set; }
	}

	public sealed class TrajectoryGameRow
	{
		public string SchemaVersion { get; set; } = "sabberstone.trajectory-game.v1";
		public string BatchId { get; set; }
		public string GameId { get; set; }
		public long Seed { get; set; }
		public string DeckAId { get; set; }
		public string DeckBId { get; set; }
		public string Player1PolicyId { get; set; }
		public string Player2PolicyId { get; set; }
		public int Actions { get; set; }
		public int Turns { get; set; }
		public int Decisions { get; set; }
		public TrajectoryOutcome Outcome { get; set; }
		public string ErrorCode { get; set; }
	}

	public sealed class TrajectoryObservation
	{
		public int ActivePlayerId { get; set; }
		public int PerspectivePlayerId { get; set; }
		public int Turn { get; set; }
		public string Step { get; set; }
		public int BaseMana { get; set; }
		public int CurrentMana { get; set; }
		public int OverloadOwed { get; set; }
		public int OverloadLocked { get; set; }
		public int CardsPlayedThisTurn { get; set; }
		public bool IsGameOver { get; set; }
		public int? WinnerPlayerId { get; set; }
		public TrajectoryHero FriendlyHero { get; set; }
		public TrajectoryHero OpponentHero { get; set; }
		public List<TrajectoryCard> FriendlyHand { get; set; } = new List<TrajectoryCard>();
		public List<TrajectoryMinion> FriendlyBoard { get; set; } = new List<TrajectoryMinion>();
		public List<TrajectoryMinion> OpponentBoard { get; set; } = new List<TrajectoryMinion>();
		public int FriendlyDeckCount { get; set; }
		public int FriendlySecretCount { get; set; }
		public int OpponentHandCount { get; set; }
		public int OpponentDeckCount { get; set; }
		public int OpponentSecretCount { get; set; }
	}

	public sealed class TrajectoryHero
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

	public sealed class TrajectoryCard
	{
		public int EntityId { get; set; }
		public string CardId { get; set; }
		public int Cost { get; set; }
		public string CardType { get; set; }
	}

	public sealed class TrajectoryMinion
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

	public sealed class TrajectoryAction
	{
		public int Ordinal { get; set; }
		public string ActionId { get; set; }
		public string Type { get; set; }
		public int ControllerId { get; set; }
		public int SourceEntityId { get; set; }
		public int TargetEntityId { get; set; }
		public int ChooseOne { get; set; }
		public int ZonePosition { get; set; }
		public bool SkipPrePhase { get; set; }
		public List<int> ChoiceEntityIds { get; set; } = new List<int>();
	}

	public sealed class TrajectoryLabelProvenance
	{
		public string LabelSource { get; set; }
		public bool IsOptimal { get; set; }
		public int Score { get; set; }
		public int Penalty { get; set; }
		public int EvaluatedNodes { get; set; }
		public List<string> ReasonCodes { get; set; } = new List<string>();
	}

	public sealed class TrajectoryEvent
	{
		public string Type { get; set; } = "public_state_after_action";
		public TrajectoryObservation Observation { get; set; }
	}

	public sealed class TrajectoryOutcome
	{
		public int? WinnerPlayerId { get; set; }
		public string PerspectiveResult { get; set; }
		public string TerminationReason { get; set; }
		public bool Completed { get; set; }
	}

	public sealed class TrajectoryPublishResult
	{
		public bool Succeeded { get; set; }
		public bool AlreadyExists { get; set; }
		public string ErrorCode { get; set; }
		public string CompletedDirectory { get; set; }
		public string QuarantineDirectory { get; set; }
	}
}
