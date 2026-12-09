// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneSilverfish.Compatibility;
using SabberStoneSilverfish.Oracle;

namespace SabberStoneSilverfish.Reference
{
	/// <summary>
	/// Adapted Silverfish penalty rules. The instance owns all lookup tables and
	/// never mutates them after construction; SabberStone remains authoritative
	/// for legal actions and state transitions.
	/// </summary>
	public sealed class PenaltyManager
	{
		private const string LifeTapCardId = "CS2_056";
		private const string DaggerMasteryCardId = "CS2_083";

		private readonly ComboBreaker _comboBreaker;
		private readonly Settings _settings;
		private readonly HashSet<string> _silenceDatabase = Set(
			"EX1_332", "EX1_245", "CS2_203", "EX1_048", "KAR_013", "EX1_626", "CFM_696", "CFM_652");

		// Hearthstone build 251952 mappings. The old source comments were stale for several
		// ids: EX1_045 is Ancient Watcher, UNG_844 is Humongous Razorleaf,
		// UNG_087 is Bittertide Hydra, OG_147 is Corrupted Healbot, LOE_107 is
		// Eerie Statue, CFM_900 is Unlicensed Apothecary and ICC_099 is Ticking
		// Abomination. EX1_007 (Acolyte of Pain) and UNG_089 (Gentle Megasaur)
		// are intentionally absent from this beneficial-silence set.
		private readonly HashSet<string> _ownNeedSilenceDatabase = Set(
			"EX1_045", "UNG_844", "CS2_227", "FP1_001", "OG_147", "LOE_107",
			"UNG_087", "GVG_076", "AT_125", "CFM_900", "ICC_099");

		private readonly HashSet<string> _damageTargetDatabase = Set(
			"CS2_029", "CS2_024", "DS1_185", "EX1_539", "CS2_108", "CS2_093", "CS2_037",
			"EX1_238", "EX1_241", "CS2_008", "EX1_154", "CS2_062", "CS2_057", "EX1_622",
			"CS2_235", "CS2_084", "EX1_129", "CS2_075", "EX1_124", "CS2_114", "EX1_400",
			"EX1_603", "EX1_408", "EX1_606");
		private readonly HashSet<string> _healTargetDatabase = Set("CS2_089", "AT_055", "CS2_007", "EX1_349", "EX1_353");
		private readonly HashSet<string> _attackBuffDatabase = Set("CS2_087", "CS2_188", "CS2_092", "CS2_009", "CS2_011", "CS2_046", "CS2_073");
		private readonly HashSet<string> _healthBuffDatabase = Set("CS2_004", "CS2_092", "EX1_362");
		private readonly HashSet<string> _tauntBuffDatabase = Set("CS2_009", "EX1_058", "EX1_093");
		private readonly HashSet<string> _destroyDatabase = Set("CS2_076", "EX1_246", "CS2_022", "EX1_312", "EX1_620", "EX1_591");
		private readonly HashSet<string> _drawDatabase = Set("CS2_023", "EX1_124", "EX1_353");
		private readonly HashSet<string> _discardDatabase = Set("CS2_062", "EX1_308", "EX1_310", "EX1_312");
		private readonly HashSet<string> _areaDamageDatabase = Set("CS2_093", "CS2_196", "EX1_517");
		private readonly HashSet<string> _secretDatabase = Set("EX1_287", "EX1_294", "EX1_289", "EX1_295", "EX1_379", "EX1_130");
		private readonly HashSet<string> _weaponDatabase = Set("CS1_042", "CS2_106", "EX1_409", "AT_065", "GVG_059");
		private readonly HashSet<string> _specialMinions = Set("LOE_077", "EX1_565", "EX1_608", "CS2_235", "EX1_084", "DS1_178", "EX1_559", "EX1_350");
		private readonly HashSet<string> _priorityTargets = Set("EX1_565", "LOE_077", "EX1_608", "EX1_556", "CS2_235");
		private readonly HashSet<string> _usefulNeedKeepDatabase = Set("LOE_077", "EX1_565", "EX1_608", "CS2_235", "EX1_559", "EX1_350");
		private readonly HashSet<string> _summonPositionDatabase = Set("EX1_565");

		public PenaltyManager(Settings settings = null, ComboBreaker comboBreaker = null)
		{
			_settings = settings ?? new Settings();
			_comboBreaker = comboBreaker ?? new ComboBreaker();
		}

		public PenaltyResult Evaluate(SilverfishBoardView beforeBoard, SilverfishActionView action, SilverfishBoardView afterBoard)
		{
			if (beforeBoard == null || action == null)
				return PenaltyResult.GenericFallback("generic_fallback", "null_context");

			var reasons = new List<string>();
			int penalty;
			switch (action.Type)
			{
				case PlayerTaskType.MINION_ATTACK:
					penalty = EvaluateMinionAttack(beforeBoard, action, reasons);
					break;
				case PlayerTaskType.HERO_ATTACK:
					penalty = EvaluateHeroAttack(beforeBoard, action, reasons);
					break;
				case PlayerTaskType.PLAY_CARD:
					penalty = EvaluatePlayCard(beforeBoard, action, reasons);
					break;
				case PlayerTaskType.HERO_POWER:
					penalty = EvaluateHeroPower(beforeBoard, action, reasons);
					break;
				case PlayerTaskType.END_TURN:
					penalty = EvaluateEndTurn(beforeBoard, reasons);
					break;
				default:
					penalty = 0;
					break;
			}

			return PenaltyResult.FromPenalty(penalty, reasons);
		}

		private int EvaluateMinionAttack(SilverfishBoardView board, SilverfishActionView action, List<string> reasons)
		{
			int penalty = 0;
			SilverfishMinionView source = board.FriendlyBoard?.FirstOrDefault(m => m != null && m.EntityId == action.SourceEntityId);
			SilverfishMinionView target = board.OpponentBoard?.FirstOrDefault(m => m != null && m.EntityId == action.TargetEntityId)
				?? board.FriendlyBoard?.FirstOrDefault(m => m != null && m.EntityId == action.TargetEntityId);
			string sourceId = source?.CardId ?? action.SourceCardResolution?.CardId ?? string.Empty;
			string targetId = target?.CardId ?? string.Empty;

			// Reference getAttackWithMininonPenality, pinned source lines 121-131.
			if (EqualsId(sourceId, "EX1_116") && EqualsId(targetId, "EX1_116t"))
			{
				reasons.Add("leeroy_attacking_whelp");
				return 500;
			}
			if (EqualsId(sourceId, "CS2_059"))
			{
				penalty += 50;
				reasons.Add("blood_imp_attack");
			}

			// Reference lines 143-168: preserve valuable/special minions when the
			// trade kills the attacker and leaves the target alive.
			if (source != null && target != null && _specialMinions.Contains(sourceId) &&
				target.Health > source.Attack && source.Health <= target.Attack &&
				!source.HasDivineShield && !source.IsImmune)
			{
				penalty += 30;
				reasons.Add("special_minion_suicide");
			}

			if (source != null && target != null && _usefulNeedKeepDatabase.Contains(sourceId) &&
				target.Health > source.Attack && target.Attack > 0 && !source.HasDivineShield)
			{
				penalty += 1;
				reasons.Add("valuable_minion_trade");
			}

			return penalty;
		}

		private int EvaluateHeroAttack(SilverfishBoardView board, SilverfishActionView action, List<string> reasons)
		{
			if (board.OpponentHero == null || action.TargetEntityId != board.OpponentHero.EntityId)
				return 0;

			SilverfishHeroView friendlyHero = board.FriendlyHero;
			if (friendlyHero == null || !friendlyHero.HasWeapon || board.OpponentHero.Health <= _settings.EnfaceHealth)
				return 0;

			// Reference getAttackWithHeroPenality, pinned source lines 170-269.
			reasons.Add("weapon_face_attack_above_hp_threshold");
			return 500;
		}

		private int EvaluatePlayCard(SilverfishBoardView board, SilverfishActionView action, List<string> reasons)
		{
			int penalty = 0;
			string cardId = action.SourceCardResolution?.CardId ?? board.FriendlyHand?.FirstOrDefault(c => c != null && c.EntityId == action.SourceEntityId)?.CardId ?? string.Empty;
			SilverfishMinionView target = board.FriendlyBoard?.FirstOrDefault(m => m != null && m.EntityId == action.TargetEntityId)
				?? board.OpponentBoard?.FirstOrDefault(m => m != null && m.EntityId == action.TargetEntityId);
			bool friendlyTarget = board.FriendlyBoard?.Any(m => m != null && m.EntityId == action.TargetEntityId) == true;
			bool opponentTarget = board.OpponentBoard?.Any(m => m != null && m.EntityId == action.TargetEntityId) == true;

			// Reference getSilencePenality, pinned source lines 472-541.
			if (_silenceDatabase.Contains(cardId))
			{
				if (friendlyTarget && target != null)
				{
					if (_ownNeedSilenceDatabase.Contains(target.CardId))
					{
						penalty -= 5;
						reasons.Add("silence_beneficial_target");
					}
					else
					{
						penalty += 500;
						reasons.Add("friendly_silence_positive_minion");
					}
				}
				else if (opponentTarget && target != null && target.HasTaunt)
				{
					reasons.Add("silence_enemy_taunt");
				}
			}

			// Reference getDamagePenality, pinned source lines 543-620.
			if (_damageTargetDatabase.Contains(cardId) && friendlyTarget)
			{
				penalty += 500;
				reasons.Add("damaging_spell_friendly_target");
			}

			if ((_attackBuffDatabase.Contains(cardId) || _healthBuffDatabase.Contains(cardId) || _tauntBuffDatabase.Contains(cardId)) && opponentTarget)
			{
				penalty += 500;
				reasons.Add("buff_enemy_target");
			}

			// Reference getHealPenality: healing a full target wastes the effect.
			if (_healTargetDatabase.Contains(cardId) && target != null && target.Health >= target.MaxHealth)
			{
				penalty += 20;
				reasons.Add("heal_full_hp_target");
			}

			if (EqualsId(cardId, "GAME_005"))
			{
				int manaWithCoin = board.CurrentMana + 1;
				bool hasFollowup = board.FriendlyHand?.Any(c => c != null && c.EntityId != action.SourceEntityId &&
					c.Cost > board.CurrentMana && c.Cost <= manaWithCoin) == true;
				if (!hasFollowup)
				{
					penalty += 50;
					reasons.Add("coin_without_followup");
				}
			}

			// Reference getDestroyOwnPenality/getDestroyPenality, pinned source
			// lines 286-323 and the corresponding destroy helpers.
			if (_destroyDatabase.Contains(cardId))
			{
				if (friendlyTarget)
				{
					penalty += 500;
					reasons.Add("destroy_friendly_target");
				}
				else if (opponentTarget && target != null && _priorityTargets.Contains(target.CardId))
				{
					penalty -= 5;
					reasons.Add("priority_target_destroyed");
				}
			}

			// Reference getCardDrawPenality. Hand identity is available only for the
			// policy seat, so this check cannot leak opponent cards.
			if (_drawDatabase.Contains(cardId) && (board.FriendlyHand?.Count ?? 0) >= 10)
			{
				penalty += 500;
				reasons.Add("draw_overflow");
			}

			// Reference getCardDiscardPenality: do not discard a high-value card or
			// a known combo keeper merely because the old source had a generic rule.
			if (_discardDatabase.Contains(cardId) && board.FriendlyHand != null &&
				board.FriendlyHand.Any(c => c != null && c.EntityId != action.SourceEntityId &&
					(c.Cost >= 5 || _usefulNeedKeepDatabase.Contains(c.CardId))))
			{
				penalty += 50;
				reasons.Add("discard_high_value_card");
			}

			if (_weaponDatabase.Contains(cardId) && board.FriendlyHero != null && board.FriendlyHero.HasWeapon)
			{
				penalty += 500;
				reasons.Add("weapon_replacement");
			}

			if (_secretDatabase.Contains(cardId) && board.FriendlySecretCount >= 5)
			{
				penalty += 500;
				reasons.Add("secret_at_capacity");
			}

			if (_areaDamageDatabase.Contains(cardId) && (board.OpponentBoard?.Count ?? 0) == 0)
			{
				penalty += 300;
				reasons.Add("aoe_without_enemy_minion");
			}

			if (_summonPositionDatabase.Contains(cardId) && action.ZonePosition > 0 && board.FriendlyBoard != null)
			{
				bool hasLeft = board.FriendlyBoard.Any(m => m != null && m.ZonePosition == action.ZonePosition - 1);
				bool hasRight = board.FriendlyBoard.Any(m => m != null && m.ZonePosition == action.ZonePosition + 1);
				if (hasLeft && hasRight)
				{
					penalty -= 5;
					reasons.Add("summon_position_synergy");
				}
			}

			penalty += _comboBreaker.GetPenaltyForDestroyingCombo(cardId, board);
			return penalty;
		}

		private int EvaluateHeroPower(SilverfishBoardView board, SilverfishActionView action, List<string> reasons)
		{
			string powerId = board.FriendlyHero?.HeroPowerCardId ?? action.SourceCardResolution?.CardId;
			if (EqualsId(powerId, LifeTapCardId) && (board.FriendlyHand?.Count ?? 0) >= 10)
			{
				reasons.Add("life_tap_overdraw");
				return 500;
			}
			if (EqualsId(powerId, DaggerMasteryCardId) && board.FriendlyHero != null && board.FriendlyHero.HasWeapon)
			{
				reasons.Add("hero_power_weapon_replacement");
				return 500;
			}
			return 0;
		}

		private int EvaluateEndTurn(SilverfishBoardView board, List<string> reasons)
		{
			int penalty = 0;
			int readyMinions = board.FriendlyBoard?.Count(m => m != null && m.CanAttack && m.Attack > 0 && !m.IsFrozen) ?? 0;
			if (readyMinions > 0)
			{
				penalty += readyMinions * 10;
				reasons.Add("end_turn_with_ready_attackers");
			}
			if (board.CurrentMana > 0 && board.FriendlyHand?.Any(c => c != null && c.Cost <= board.CurrentMana) == true)
			{
				penalty += board.CurrentMana;
				reasons.Add("end_turn_unspent_mana");
			}
			return penalty;
		}

		private static bool EqualsId(string left, string right)
		{
			return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
		}

		private static HashSet<string> Set(params string[] values)
		{
			return new HashSet<string>(values, StringComparer.OrdinalIgnoreCase);
		}
	}
}
