// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SabberStoneCoreConsole.Trajectory;

namespace SabberStoneCoreConsole.SemanticCritic
{
	public static class SemanticCriticSliceBuilder
	{
		public static SemanticCriticSliceBuildResult Build(string repositoryRoot, SemanticCriticBatch batch, SemanticCriticBatchDecision decision)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(repositoryRoot) || !Directory.Exists(repositoryRoot) || batch == null || decision == null)
					return SemanticCriticSliceBuildResult.Failure("slice_input_invalid");
				if (!string.Equals(Path.GetFullPath(repositoryRoot), batch.RepositoryRoot, StringComparison.OrdinalIgnoreCase))
					return SemanticCriticSliceBuildResult.Failure("slice_repository_mismatch");
				if (!IsWellFormed(decision))
					return SemanticCriticSliceBuildResult.Failure("slice_decision_invalid");
				if (!batch.MatchesDecision(decision, SemanticCriticBatchReader.ComputeDecisionFingerprint(decision)))
					return SemanticCriticSliceBuildResult.Failure("decision_tampered");
				CompletedBatchVerificationResult verification = CompletedBatchVerifier.VerifyCompletedBatch(batch.CompletedDirectory, batch.BatchId, batch.DataHash, batch.EngineCommit);
				if (!verification.Succeeded || !string.Equals(TrajectoryDataFingerprint.Compute(batch.RepositoryRoot, batch.DeckManifestPaths.ToArray()), batch.DataHash, StringComparison.Ordinal))
					return SemanticCriticSliceBuildResult.Failure("source_revalidation_failed");
				if (!MatchesBatch(batch, decision) || decision.Observation == null || decision.Events?.Count != 1 || decision.Events[0]?.Observation == null ||
					decision.LegalActions == null || decision.LabelProvenance == null || string.IsNullOrWhiteSpace(decision.ChosenActionId))
					return SemanticCriticSliceBuildResult.Failure("slice_decision_invalid");

				JObject observationBefore = ToObservation(decision.Observation);
				JObject observationAfter = ToObservation(decision.Events[0].Observation);
				Dictionary<int, string> entities = CollectPublicEntities(decision.Observation, decision.Events[0].Observation);
				if (!HaveUnambiguousActionEntities(decision.LegalActions, entities))
					return SemanticCriticSliceBuildResult.Failure("insufficient_context");

				var actions = decision.LegalActions.Select(action => new SemanticCriticAction(action)).ToList();
				IReadOnlyList<SemanticCriticCardContext> cardContext = LoadVisibleCardContext(repositoryRoot, CollectVisibleCardIds(decision.Observation, decision.Events[0].Observation));
				string cardDefsSha256 = HashFile(Path.Combine(repositoryRoot, "SabberStoneCore", "resources", "Data", "CardDefs.xml"));
				JObject payload = new JObject
				{
					["schema_version"] = "sabberstone.semantic-critic-input.v1",
					["engine_commit"] = decision.EngineCommit,
					["ruleset_id"] = decision.RulesetId,
					["data_hash"] = decision.DataHash,
					["batch_id"] = decision.BatchId,
					["game_id"] = decision.GameId,
					["decision_index"] = decision.DecisionIndex,
					["observation_before"] = observationBefore,
					["legal_actions"] = new JArray(actions.Select(ToAction)),
					["chosen_action_id"] = decision.ChosenActionId,
					["label_provenance"] = ToLabelProvenance(decision.LabelProvenance),
					["observation_after"] = observationAfter,
					["card_context"] = new JArray(cardContext.Select(ToCardContext)),
					["card_defs_sha256"] = cardDefsSha256
				};
				string inputSha256 = ToHex(SHA256.HashData(Encoding.UTF8.GetBytes(payload.ToString(Formatting.None))));
				payload.Add("input_sha256", inputSha256);
				return SemanticCriticSliceBuildResult.Success(new SemanticCriticSlice(
					inputSha256, payload.ToString(Formatting.None), observationBefore, observationAfter, actions, cardContext, decision.ChosenActionId, cardDefsSha256));
			}
			catch (IOException)
			{
				return SemanticCriticSliceBuildResult.Failure("card_context_read_failed");
			}
			catch (UnauthorizedAccessException)
			{
				return SemanticCriticSliceBuildResult.Failure("card_context_read_failed");
			}
			catch (JsonException)
			{
				return SemanticCriticSliceBuildResult.Failure("card_context_invalid");
			}
			catch (InvalidOperationException)
			{
				return SemanticCriticSliceBuildResult.Failure("insufficient_context");
			}
		}

		private static bool MatchesBatch(SemanticCriticBatch batch, SemanticCriticBatchDecision decision)
		{
			return string.Equals(batch.BatchId, decision.BatchId, StringComparison.Ordinal) && string.Equals(batch.EngineCommit, decision.EngineCommit, StringComparison.Ordinal) &&
				string.Equals(batch.DataHash, decision.DataHash, StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(decision.RulesetId) && !string.IsNullOrWhiteSpace(decision.GameId);
		}

		private static bool IsWellFormed(SemanticCriticBatchDecision decision)
		{
			return decision.Observation?.FriendlyHand?.All(card => card != null) != false && decision.Observation?.FriendlyBoard?.All(minion => minion != null) != false &&
				decision.Observation?.OpponentBoard?.All(minion => minion != null) != false && decision.Events?.All(item => item?.Observation != null &&
					item.Observation.FriendlyHand?.All(card => card != null) != false && item.Observation.FriendlyBoard?.All(minion => minion != null) != false && item.Observation.OpponentBoard?.All(minion => minion != null) != false) != false &&
				decision.LegalActions?.All(action => action != null) != false;
		}

		private static Dictionary<int, string> CollectPublicEntities(params TrajectoryObservation[] observations)
		{
			var entities = new Dictionary<int, string>();
			foreach (TrajectoryObservation observation in observations)
			{
				AddHero(entities, observation.FriendlyHero);
				AddHero(entities, observation.OpponentHero);
				foreach (TrajectoryCard card in observation.FriendlyHand ?? new List<TrajectoryCard>()) AddCard(entities, card.EntityId, card.CardId);
				foreach (TrajectoryMinion minion in observation.FriendlyBoard ?? new List<TrajectoryMinion>()) AddCard(entities, minion.EntityId, minion.CardId);
				foreach (TrajectoryMinion minion in observation.OpponentBoard ?? new List<TrajectoryMinion>()) AddCard(entities, minion.EntityId, minion.CardId);
			}
			return entities;
		}

		private static IEnumerable<string> CollectVisibleCardIds(params TrajectoryObservation[] observations)
		{
			return observations.SelectMany(observation =>
				(observation.FriendlyHand ?? new List<TrajectoryCard>()).Select(card => card.CardId)
					.Concat((observation.FriendlyBoard ?? new List<TrajectoryMinion>()).Select(minion => minion.CardId))
					.Concat((observation.OpponentBoard ?? new List<TrajectoryMinion>()).Select(minion => minion.CardId)));
		}

		private static void AddHero(IDictionary<int, string> entities, TrajectoryHero hero)
		{
			if (hero != null && hero.EntityId > 0 && !string.IsNullOrWhiteSpace(hero.HeroPowerCardId))
				AddCard(entities, hero.EntityId, hero.HeroPowerCardId);
		}

		private static void AddCard(IDictionary<int, string> entities, int entityId, string cardId)
		{
			if (entityId <= 0 || string.IsNullOrWhiteSpace(cardId))
				return;
			if (entities.TryGetValue(entityId, out string existing) && !string.Equals(existing, cardId, StringComparison.Ordinal))
				throw new InvalidOperationException("ambiguous_public_entity");
			entities[entityId] = cardId;
		}

		private static bool HaveUnambiguousActionEntities(IEnumerable<TrajectoryAction> actions, IReadOnlyDictionary<int, string> entities)
		{
			foreach (TrajectoryAction action in actions)
			{
				if (action == null || string.IsNullOrWhiteSpace(action.ActionId) || (action.SourceEntityId > 0 && !entities.ContainsKey(action.SourceEntityId)) ||
					(action.TargetEntityId > 0 && !entities.ContainsKey(action.TargetEntityId)) || (action.ChoiceEntityIds?.Any(id => id > 0 && !entities.ContainsKey(id)) ?? false))
					return false;
			}
			return true;
		}

		private static IReadOnlyList<SemanticCriticCardContext> LoadVisibleCardContext(string root, IEnumerable<string> cardIds)
		{
			var requested = new HashSet<string>(cardIds.Where(value => !string.IsNullOrWhiteSpace(value)), StringComparer.Ordinal);
			string catalog = Path.Combine(root, "data", "card-catalog", "251952", "cards.normalized.jsonl");
			var context = new Dictionary<string, SemanticCriticCardContext>(StringComparer.Ordinal);
			foreach (string line in File.ReadLines(catalog))
			{
				JObject source = JObject.Parse(line);
				string cardId = source["card_id"]?.Value<string>();
				if (!requested.Contains(cardId))
					continue;
				context[cardId] = new SemanticCriticCardContext(
					cardId,
					source["card_class"]?.Value<string>(),
					source["type"]?.Value<string>(),
					CopyStats(source["stats"] as JObject),
					source["localized"]?["text"]?["enUS"]?.Value<string>());
			}
			if (context.Count != requested.Count)
				throw new InvalidOperationException("visible_card_context_missing");
			return context.Values.OrderBy(card => card.CardId, StringComparer.Ordinal).ToList();
		}

		private static JObject ToObservation(TrajectoryObservation observation)
		{
			return new JObject
			{
				["active_player_id"] = observation.ActivePlayerId,
				["perspective_player_id"] = observation.PerspectivePlayerId,
				["turn"] = observation.Turn,
				["step"] = observation.Step,
				["base_mana"] = observation.BaseMana,
				["current_mana"] = observation.CurrentMana,
				["overload_owed"] = observation.OverloadOwed,
				["overload_locked"] = observation.OverloadLocked,
				["cards_played_this_turn"] = observation.CardsPlayedThisTurn,
				["is_game_over"] = observation.IsGameOver,
				["winner_player_id"] = observation.WinnerPlayerId == null ? JValue.CreateNull() : new JValue(observation.WinnerPlayerId.Value),
				["friendly_hero"] = ToHero(observation.FriendlyHero),
				["opponent_hero"] = ToHero(observation.OpponentHero),
				["friendly_hand"] = new JArray((observation.FriendlyHand ?? new List<TrajectoryCard>()).Select(ToCard)),
				["friendly_board"] = new JArray((observation.FriendlyBoard ?? new List<TrajectoryMinion>()).Select(ToMinion)),
				["opponent_board"] = new JArray((observation.OpponentBoard ?? new List<TrajectoryMinion>()).Select(ToMinion)),
				["friendly_deck_count"] = observation.FriendlyDeckCount,
				["friendly_secret_count"] = observation.FriendlySecretCount,
				["opponent_hand_count"] = observation.OpponentHandCount,
				["opponent_deck_count"] = observation.OpponentDeckCount,
				["opponent_secret_count"] = observation.OpponentSecretCount
			};
		}

		private static JObject ToHero(TrajectoryHero value) => new JObject { ["entity_id"] = value?.EntityId, ["health"] = value?.Health, ["armor"] = value?.Armor, ["attack"] = value?.Attack, ["is_immune"] = value?.IsImmune, ["is_frozen"] = value?.IsFrozen, ["has_weapon"] = value?.HasWeapon, ["weapon_attack"] = value?.WeaponAttack, ["weapon_durability"] = value?.WeaponDurability, ["hero_power_card_id"] = value?.HeroPowerCardId };

		private static JObject ToCard(TrajectoryCard value) => new JObject { ["entity_id"] = value.EntityId, ["card_id"] = value.CardId, ["cost"] = value.Cost, ["card_type"] = value.CardType };

		private static JObject ToMinion(TrajectoryMinion value) => new JObject { ["entity_id"] = value.EntityId, ["card_id"] = value.CardId, ["zone_position"] = value.ZonePosition, ["attack"] = value.Attack, ["health"] = value.Health, ["max_health"] = value.MaxHealth, ["has_taunt"] = value.HasTaunt, ["has_divine_shield"] = value.HasDivineShield, ["has_stealth"] = value.HasStealth, ["has_poisonous"] = value.HasPoisonous, ["has_lifesteal"] = value.HasLifesteal, ["is_silenced"] = value.IsSilenced, ["is_frozen"] = value.IsFrozen, ["is_immune"] = value.IsImmune, ["can_attack"] = value.CanAttack, ["exhausted"] = value.Exhausted };

		private static JObject ToAction(SemanticCriticAction value) => new JObject { ["ordinal"] = value.Ordinal, ["action_id"] = value.ActionId, ["type"] = value.Type, ["controller_id"] = value.ControllerId, ["source_entity_id"] = value.SourceEntityId, ["target_entity_id"] = value.TargetEntityId, ["choose_one"] = value.ChooseOne, ["zone_position"] = value.ZonePosition, ["skip_pre_phase"] = value.SkipPrePhase, ["choice_entity_ids"] = new JArray(value.ChoiceEntityIds) };

		private static JObject ToLabelProvenance(TrajectoryLabelProvenance value) => new JObject { ["label_source"] = value.LabelSource, ["is_optimal"] = value.IsOptimal, ["score"] = value.Score, ["penalty"] = value.Penalty, ["evaluated_nodes"] = value.EvaluatedNodes, ["reason_codes"] = new JArray(value.ReasonCodes ?? new List<string>()) };

		private static JObject ToCardContext(SemanticCriticCardContext value) => new JObject { ["card_id"] = value.CardId, ["card_class"] = value.CardClass, ["type"] = value.Type, ["stats"] = value.Stats, ["text"] = value.Text == null ? JValue.CreateNull() : new JValue(value.Text) };

		private static JObject CopyStats(JObject source)
		{
			return new JObject { ["cost"] = source?["cost"] ?? JValue.CreateNull(), ["attack"] = source?["attack"] ?? JValue.CreateNull(), ["health"] = source?["health"] ?? JValue.CreateNull() };
		}

		private static string HashFile(string path)
		{
			using (FileStream stream = File.OpenRead(path))
				return ToHex(SHA256.HashData(stream));
		}

		private static string ToHex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
	}
}
