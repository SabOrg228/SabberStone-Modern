// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneSilverfish.Adapter;
using SabberStoneSilverfish.Compatibility;
using SabberStoneSilverfish.Oracle;
using SabberStoneSilverfish.Reference;
using Xunit;

namespace SabberStoneCoreTest.AI
{
	/// <summary>
	/// Parity fixtures for the seven migration packages.
	/// Reference provenance: ChuckHearthstone/SilverFish commit
	/// 0d77f5e3d493fdce4d7ecfcd7c7cbb3e36635f84. The source line comments point to
	/// the corresponding method in that pinned source; SabberStone remains the
	/// authority for legal actions and transitions.
	/// </summary>
	public sealed class SilverfishParityMigrationTest
	{
		private static SilverfishBoardView Board(
			IEnumerable<SilverfishMinionView> friendly = null,
			IEnumerable<SilverfishMinionView> opponent = null,
			IEnumerable<SilverfishHandCardView> hand = null)
		{
			return new SilverfishBoardView
			{
				ActivePlayerId = 1,
				PerspectivePlayerId = 1,
				Turn = 4,
				Step = 1,
				BaseMana = 10,
				CurrentMana = 10,
				FriendlyHero = new SilverfishHeroView { EntityId = 1, Health = 30, Armor = 0 },
				OpponentHero = new SilverfishHeroView { EntityId = 2, Health = 30, Armor = 0 },
				FriendlyBoard = (friendly ?? new SilverfishMinionView[0]).ToList(),
				OpponentBoard = (opponent ?? new SilverfishMinionView[0]).ToList(),
				FriendlyHand = (hand ?? new SilverfishHandCardView[0]).ToList()
			};
		}

		private static SilverfishActionView Action(
			PlayerTaskType type,
			string cardId = null,
			int source = 0,
			int target = 0,
			int zonePosition = 0)
		{
			var key = new ActionKey
			{
				Type = type,
				ControllerId = 1,
				SourceEntityId = source,
				TargetEntityId = target,
				ZonePosition = zonePosition
			};
			return new SilverfishActionView
			{
				ActionKey = key,
				Type = type,
				ControllerId = 1,
				SourceEntityId = source,
				TargetEntityId = target,
				ActionId = key.ToActionId(),
				SourceCardResolution = cardId == null ? null : SilverfishCardResolver.Resolve(cardId),
				ZonePosition = zonePosition,
				IsValid = true
			};
		}

		private static PenaltyResult Evaluate(SilverfishBoardView board, SilverfishActionView action)
		{
			return new SilverfishPenaltyOracle().EvaluateAction(board, action, board);
		}

		[Fact]
		public void AttackOrderingAndTradePenaltyMatchesReferenceFixture()
		{
			// Reference PenaltyManager.getAttackWithMininonPenality, pinned source
			// lines 121-168: special/valuable attackers are penalized when a trade
			// loses the attacker without removing the target.
			var board = Board(
				friendly: new[] { new SilverfishMinionView
				{
					EntityId = 10, CardId = "LOE_077", Attack = 2, Health = 1, MaxHealth = 1,
					CanAttack = true
				} },
				opponent: new[] { new SilverfishMinionView
				{
					EntityId = 20, CardId = "CS2_173", Attack = 3, Health = 6, MaxHealth = 6
				} });

			var result = Evaluate(board, Action(PlayerTaskType.MINION_ATTACK, source: 10, target: 20));

			Assert.Equal(31, result.Value);
			Assert.Contains("special_minion_suicide", result.ReasonCodes);
			Assert.Contains("valuable_minion_trade", result.ReasonCodes);
			Assert.False(result.UsedGenericFallback);
		}

		[Fact]
		public void ManaCoinAndHeroPowerUseIdentityBeforeApplyingOverdrawPenalty()
		{
			// Reference PenaltyManager.getPlayCardPenality/getHeroPowerPenality,
			// pinned source lines 286-323 and the old local adapter defect: only
			// CS2_056 (Life Tap) may produce life_tap_overdraw.
			var hand = Enumerable.Range(1, 10).Select(i => new SilverfishHandCardView
			{
				EntityId = 100 + i,
				CardId = "CS1_042",
				Cost = 1
			}).ToList();
			var board = Board(hand: hand);
			board.FriendlyHero.HeroPowerCardId = "CS2_056";

			var lifeTap = Evaluate(board, Action(PlayerTaskType.HERO_POWER));
			Assert.Contains("life_tap_overdraw", lifeTap.ReasonCodes);
			Assert.Equal(500, lifeTap.Value);

			board.FriendlyHero.HeroPowerCardId = "CS2_034";
			var fireblast = Evaluate(board, Action(PlayerTaskType.HERO_POWER));
			Assert.DoesNotContain("life_tap_overdraw", fireblast.ReasonCodes);
			Assert.Equal(0, fireblast.Value);
		}

		[Fact]
		public void DamageHealSilenceAndBuffRulesUsePinnedCardIds()
		{
			// Reference getSilencePenality/getDamagePenality/getHealPenality and
			// getAttackBuffPenality, pinned source lines 472-541, 543-620 and
			// 327-417. EX1_007 and UNG_089 are intentionally not copied from the
			// stale legacy comments: Hearthstone build 251952 identifies them as Acolyte of
			// Pain and Gentle Megasaur.
			var beneficialSilence = Board(friendly: new[] { new SilverfishMinionView
			{
				EntityId = 11, CardId = "EX1_045", Attack = 4, Health = 5, MaxHealth = 5
			} });
			var silence = Evaluate(beneficialSilence,
				Action(PlayerTaskType.PLAY_CARD, "EX1_332", source: 90, target: 11));
			Assert.Equal(-5, silence.Value);
			Assert.Contains("silence_beneficial_target", silence.ReasonCodes);

			var acolyte = Board(friendly: new[] { new SilverfishMinionView
			{
				EntityId = 12, CardId = "EX1_007", Attack = 1, Health = 4, MaxHealth = 4
			} });
			var staleCandidate = Evaluate(acolyte,
				Action(PlayerTaskType.PLAY_CARD, "EX1_332", source: 90, target: 12));
			Assert.DoesNotContain("silence_beneficial_target", staleCandidate.ReasonCodes);
			Assert.Contains("friendly_silence_positive_minion", staleCandidate.ReasonCodes);

			var damage = Evaluate(Board(friendly: new[] { new SilverfishMinionView { EntityId = 13 } }),
				Action(PlayerTaskType.PLAY_CARD, "CS2_029", source: 91, target: 13));
			Assert.Contains("damaging_spell_friendly_target", damage.ReasonCodes);

			var heal = Board(friendly: new[] { new SilverfishMinionView
			{
				EntityId = 14, Health = 5, MaxHealth = 5
			} });
			var fullHeal = Evaluate(heal,
				Action(PlayerTaskType.PLAY_CARD, "CS2_089", source: 92, target: 14));
			Assert.Contains("heal_full_hp_target", fullHeal.ReasonCodes);

			var buffEnemy = Evaluate(Board(opponent: new[] { new SilverfishMinionView { EntityId = 15 } }),
				Action(PlayerTaskType.PLAY_CARD, "CS2_087", source: 93, target: 15));
			Assert.Contains("buff_enemy_target", buffEnemy.ReasonCodes);
		}

		[Fact]
		public void DestroyDiscardDrawAndWeaponRulesHaveExplicitApplicability()
		{
			// Reference getDestroyPenality/getCardDiscardPenality/
			// getCardDrawPenality/getAttackWithHeroPenality, pinned source lines
			// 286-323, 170-285 and the corresponding helper methods.
			var enemy = Board(opponent: new[] { new SilverfishMinionView
			{
				EntityId = 21, CardId = "EX1_565", Attack = 3, Health = 3, MaxHealth = 3
			} });
			var destroy = Evaluate(enemy,
				Action(PlayerTaskType.PLAY_CARD, "CS2_076", source: 94, target: 21));
			Assert.Contains("priority_target_destroyed", destroy.ReasonCodes);
			Assert.True(destroy.Value < 0);

			var discard = Evaluate(Board(hand: new[]
			{
				new SilverfishHandCardView { EntityId = 101, CardId = "EX1_116", Cost = 5 },
				new SilverfishHandCardView { EntityId = 102, CardId = "CS2_062", Cost = 1 }
			}), Action(PlayerTaskType.PLAY_CARD, "CS2_062", source: 102));
			Assert.Contains("discard_high_value_card", discard.ReasonCodes);

			var draw = Evaluate(Board(hand: Enumerable.Range(1, 10).Select(i => new SilverfishHandCardView
			{
				EntityId = 110 + i, CardId = "CS1_042", Cost = 1
			})), Action(PlayerTaskType.PLAY_CARD, "CS2_023", source: 103));
			Assert.Contains("draw_overflow", draw.ReasonCodes);

			var weaponBoard = Board();
			weaponBoard.FriendlyHero.HasWeapon = true;
			weaponBoard.FriendlyHero.WeaponAttack = 3;
			weaponBoard.FriendlyHero.WeaponDurability = 1;
			var weapon = Evaluate(weaponBoard,
				Action(PlayerTaskType.PLAY_CARD, "CS1_042", source: 104));
			Assert.Contains("weapon_replacement", weapon.ReasonCodes);
		}

		[Fact]
		public void SecretsAoeAndSummonPositionRulesRespectNativeState()
		{
			// Reference playSecretPenality, getDamagePenality and summon/position
			// branches in getPlayCardPenality, pinned source lines 286-323 and
			// 543-620. Secret identity is public only for the friendly secret count.
			var secretBoard = Board();
			secretBoard.FriendlySecretCount = 5;
			var secret = Evaluate(secretBoard,
				Action(PlayerTaskType.PLAY_CARD, "EX1_287", source: 105));
			Assert.Contains("secret_at_capacity", secret.ReasonCodes);

			var emptyAoe = Evaluate(Board(),
				Action(PlayerTaskType.PLAY_CARD, "CS2_093", source: 106));
			Assert.Contains("aoe_without_enemy_minion", emptyAoe.ReasonCodes);

			var summonBoard = Board(friendly: new[]
			{
				new SilverfishMinionView { EntityId = 31, CardId = "CS2_173", ZonePosition = 0 },
				new SilverfishMinionView { EntityId = 32, CardId = "CS2_173", ZonePosition = 2 }
			});
			var positioned = Evaluate(summonBoard,
				Action(PlayerTaskType.PLAY_CARD, "EX1_565", source: 107, zonePosition: 1));
			Assert.Contains("summon_position_synergy", positioned.ReasonCodes);
		}

		[Fact]
		public void ComboBreakerMatchesPinnedComboReferenceWithoutSingletonState()
		{
			// Reference ComboBreaker.getPenalityForDestroyingCombo, pinned source
			// lines 459-484. The adapted rule has an instance-owned immutable table.
			var combo = new ComboBreaker();
			var board = Board(friendly: new[] { new SilverfishMinionView { EntityId = 41 } });
			Assert.Equal(200, combo.GetPenaltyForDestroyingCombo("CS2_011", board));

			board.FriendlyBoard = new[]
			{
				new SilverfishMinionView { EntityId = 41 },
				new SilverfishMinionView { EntityId = 42 }
			};
			Assert.Equal(0, combo.GetPenaltyForDestroyingCombo("CS2_011", board));
		}

		[Fact]
		public void CardSpecificLegacyRuleKeepsLeeroyWhelpPenaltyAndClassification()
		{
			// Reference getAttackWithMininonPenality, pinned source lines 121-131.
			var board = Board(
				friendly: new[] { new SilverfishMinionView { EntityId = 51, CardId = "EX1_116", Attack = 6, Health = 2 } },
				opponent: new[] { new SilverfishMinionView { EntityId = 52, CardId = "EX1_116t", Attack = 1, Health = 1 } });
			var result = Evaluate(board,
				Action(PlayerTaskType.MINION_ATTACK, source: 51, target: 52));

			Assert.Equal(500, result.Value);
			Assert.Contains("leeroy_attacking_whelp", result.ReasonCodes);
			Assert.False(result.UsedGenericFallback);
		}
}
}
