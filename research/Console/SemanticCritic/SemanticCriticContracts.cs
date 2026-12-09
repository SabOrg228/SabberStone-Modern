// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SabberStoneCoreConsole.Trajectory;

namespace SabberStoneCoreConsole.SemanticCritic
{
	public sealed class SemanticCriticBatchReadResult
	{
		private SemanticCriticBatchReadResult(SemanticCriticBatch batch, string errorCode)
		{
			Batch = batch;
			ErrorCode = errorCode;
		}

		public bool Succeeded => Batch != null;
		public SemanticCriticBatch Batch { get; }
		public string ErrorCode { get; }

		internal static SemanticCriticBatchReadResult Success(SemanticCriticBatch batch) => new SemanticCriticBatchReadResult(batch, null);
		internal static SemanticCriticBatchReadResult Failure(string errorCode) => new SemanticCriticBatchReadResult(null, errorCode);
	}

	public sealed class SemanticCriticBatch
	{
		private readonly IReadOnlyDictionary<string, string> _decisionFingerprints;
		internal SemanticCriticBatch(string repositoryRoot, string completedDirectory, string batchId, string engineCommit, string dataHash, IReadOnlyList<string> deckManifestPaths, IReadOnlyList<SemanticCriticBatchDecision> decisions, IReadOnlyDictionary<string, string> decisionFingerprints)
		{
			RepositoryRoot = repositoryRoot;
			CompletedDirectory = completedDirectory;
			BatchId = batchId;
			EngineCommit = engineCommit;
			DataHash = dataHash;
			DeckManifestPaths = deckManifestPaths;
			Decisions = decisions;
			_decisionFingerprints = decisionFingerprints;
		}

		internal string RepositoryRoot { get; }
		internal string CompletedDirectory { get; }
		public string BatchId { get; }
		public string EngineCommit { get; }
		public string DataHash { get; }
		public IReadOnlyList<string> DeckManifestPaths { get; }
		public IReadOnlyList<SemanticCriticBatchDecision> Decisions { get; }
		internal bool MatchesDecision(SemanticCriticBatchDecision decision, string fingerprint) => decision != null && _decisionFingerprints.TryGetValue(decision.GameId + "\u0000" + decision.DecisionIndex, out string expected) && string.Equals(expected, fingerprint, StringComparison.Ordinal);
	}

	public sealed class SemanticCriticBatchDecision
	{
		public string EngineCommit { get; set; }
		public string RulesetId { get; set; }
		public string DataHash { get; set; }
		public string BatchId { get; set; }
		public string GameId { get; set; }
		public int DecisionIndex { get; set; }
		public long Seed { get; set; }
		public TrajectoryObservation Observation { get; set; }
		public List<TrajectoryAction> LegalActions { get; set; } = new List<TrajectoryAction>();
		public string ChosenActionId { get; set; }
		public TrajectoryLabelProvenance LabelProvenance { get; set; }
		public List<TrajectoryEvent> Events { get; set; } = new List<TrajectoryEvent>();
	}

	public sealed class SemanticCriticSliceBuildResult
	{
		private SemanticCriticSliceBuildResult(SemanticCriticSlice slice, string errorCode)
		{
			Slice = slice;
			ErrorCode = errorCode;
		}

		public bool Succeeded => Slice != null;
		public SemanticCriticSlice Slice { get; }
		public string ErrorCode { get; }

		internal static SemanticCriticSliceBuildResult Success(SemanticCriticSlice slice) => new SemanticCriticSliceBuildResult(slice, null);
		internal static SemanticCriticSliceBuildResult Failure(string errorCode) => new SemanticCriticSliceBuildResult(null, errorCode);
	}

	public sealed class SemanticCriticSlice
	{
		internal SemanticCriticSlice(string inputSha256, string canonicalJson, JObject observationBefore, JObject observationAfter, IReadOnlyList<SemanticCriticAction> legalActions, IReadOnlyList<SemanticCriticCardContext> cardContext, string chosenActionId, string cardDefsSha256)
		{
			InputSha256 = inputSha256;
			CanonicalJson = canonicalJson;
			ObservationBefore = observationBefore;
			ObservationAfter = observationAfter;
			LegalActions = legalActions;
			CardContext = cardContext;
			ChosenActionId = chosenActionId;
			CardDefsSha256 = cardDefsSha256;
		}

		public string SchemaVersion => "sabberstone.semantic-critic-input.v1";
		public string InputSha256 { get; }
		public string CanonicalJson { get; }
		public JObject ObservationBefore { get; }
		public JObject ObservationAfter { get; }
		public IReadOnlyList<SemanticCriticAction> LegalActions { get; }
		public IReadOnlyList<SemanticCriticCardContext> CardContext { get; }
		public string ChosenActionId { get; }
		public string CardDefsSha256 { get; }
	}

	public sealed class SemanticCriticAction
	{
		internal SemanticCriticAction(TrajectoryAction source)
		{
			Ordinal = source.Ordinal;
			ActionId = source.ActionId;
			Type = source.Type;
			ControllerId = source.ControllerId;
			SourceEntityId = source.SourceEntityId;
			TargetEntityId = source.TargetEntityId;
			ChooseOne = source.ChooseOne;
			ZonePosition = source.ZonePosition;
			SkipPrePhase = source.SkipPrePhase;
			ChoiceEntityIds = source.ChoiceEntityIds == null ? Array.Empty<int>() : source.ChoiceEntityIds.ToArray();
		}

		public int Ordinal { get; }
		public string ActionId { get; }
		public string Type { get; }
		public int ControllerId { get; }
		public int SourceEntityId { get; }
		public int TargetEntityId { get; }
		public int ChooseOne { get; }
		public int ZonePosition { get; }
		public bool SkipPrePhase { get; }
		public IReadOnlyList<int> ChoiceEntityIds { get; }
	}

	public sealed class SemanticCriticCardContext
	{
		internal SemanticCriticCardContext(string cardId, string cardClass, string type, JObject stats, string text)
		{
			CardId = cardId;
			CardClass = cardClass;
			Type = type;
			Stats = stats;
			Text = text;
		}

		public string CardId { get; }
		public string CardClass { get; }
		public string Type { get; }
		public JObject Stats { get; }
		public string Text { get; }
	}

	public sealed class SemanticCriticResponseIdentity
	{
		public SemanticCriticResponseIdentity(string batchId, string gameId, int decisionIndex, string inputSha256)
		{
			BatchId = batchId;
			GameId = gameId;
			DecisionIndex = decisionIndex;
			InputSha256 = inputSha256;
		}

		public string BatchId { get; }
		public string GameId { get; }
		public int DecisionIndex { get; }
		public string InputSha256 { get; }
	}

	public sealed class SemanticCriticResponse
	{
		internal SemanticCriticResponse(string verdict, IReadOnlyList<string> reasonCodes, double confidence, string rationale)
		{
			Verdict = verdict;
			ReasonCodes = reasonCodes;
			Confidence = confidence;
			Rationale = rationale;
		}

		public string Verdict { get; }
		public IReadOnlyList<string> ReasonCodes { get; }
		public double Confidence { get; }
		public string Rationale { get; }
	}

	public sealed class SemanticCriticResponseValidationResult
	{
		private SemanticCriticResponseValidationResult(SemanticCriticResponse response, string errorCode)
		{
			Response = response;
			ErrorCode = errorCode;
		}

		public bool Succeeded => Response != null;
		public SemanticCriticResponse Response { get; }
		public string ErrorCode { get; }

		internal static SemanticCriticResponseValidationResult Success(SemanticCriticResponse response)
		{
			return new SemanticCriticResponseValidationResult(response, null);
		}

		internal static SemanticCriticResponseValidationResult Failure(string errorCode)
		{
			return new SemanticCriticResponseValidationResult(null, errorCode);
		}
	}

	public sealed class SemanticCriticProfileLoadResult
	{
		private SemanticCriticProfileLoadResult(SemanticCriticProfile profile, string errorCode)
		{
			Profile = profile;
			ErrorCode = errorCode;
		}

		public bool Succeeded => Profile != null;
		public SemanticCriticProfile Profile { get; }
		public string ErrorCode { get; }

		internal static SemanticCriticProfileLoadResult Success(SemanticCriticProfile profile)
		{
			return new SemanticCriticProfileLoadResult(profile, null);
		}

		internal static SemanticCriticProfileLoadResult Failure(string errorCode)
		{
			return new SemanticCriticProfileLoadResult(null, errorCode);
		}
	}

	public sealed class SemanticCriticProfile
	{
		private static readonly HashSet<string> RequiredProperties = new HashSet<string>(StringComparer.Ordinal)
		{
			"schema_version", "endpoint", "model_path", "model_sha256", "runtime_path", "runtime_sha256", "runtime_version", "runtime_build_info",
			"prompt_path", "prompt_sha256", "response_schema_path", "response_schema_sha256", "server_context",
			"request_input_max", "request_output_max", "gpu_layers", "total_layers", "cache_type_k", "cache_type_v",
			"parallel", "temperature", "stream", "connect_timeout_seconds", "request_timeout_seconds", "chat_template_sha256"
		};

		private SemanticCriticProfile(JObject value)
		{
			Endpoint = value["endpoint"].Value<string>();
			ModelPath = value["model_path"].Value<string>();
			ModelSha256 = value["model_sha256"].Value<string>();
			RuntimePath = value["runtime_path"].Value<string>();
			RuntimeSha256 = value["runtime_sha256"].Value<string>();
			RuntimeVersion = value["runtime_version"].Value<string>();
			RuntimeBuildInfo = value["runtime_build_info"].Value<string>();
			PromptPath = value["prompt_path"].Value<string>();
			PromptSha256 = value["prompt_sha256"].Value<string>();
			ResponseSchemaPath = value["response_schema_path"].Value<string>();
			ResponseSchemaSha256 = value["response_schema_sha256"].Value<string>();
			ChatTemplateSha256 = value["chat_template_sha256"]?.Value<string>();
			ServerContext = value["server_context"].Value<int>();
			RequestInputMax = value["request_input_max"].Value<int>();
			RequestOutputMax = value["request_output_max"].Value<int>();
			Temperature = value["temperature"].Value<double>();
			ConnectTimeoutSeconds = value["connect_timeout_seconds"].Value<int>();
			RequestTimeoutSeconds = value["request_timeout_seconds"].Value<int>();
		}

		public string Endpoint { get; }
		public string ModelPath { get; }
		public string ModelSha256 { get; }
		public string RuntimePath { get; }
		public string RuntimeSha256 { get; }
		public string RuntimeVersion { get; }
		public string RuntimeBuildInfo { get; }
		public string PromptPath { get; }
		public string PromptSha256 { get; }
		public string ResponseSchemaPath { get; }
		public string ResponseSchemaSha256 { get; }
		public string ChatTemplateSha256 { get; }
		public int ServerContext { get; }
		public int RequestInputMax { get; }
		public int RequestOutputMax { get; }
		public double Temperature { get; }
		public int ConnectTimeoutSeconds { get; }
		public int RequestTimeoutSeconds { get; }

		public static SemanticCriticProfileLoadResult Load(string profilePath)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(profilePath) || !File.Exists(profilePath))
					return SemanticCriticProfileLoadResult.Failure("profile_missing");
				JObject value = ParseProfile(ReadStrictUtf8(profilePath));
				var actualProperties = new HashSet<string>(value.Properties().Select(property => property.Name), StringComparer.Ordinal);
				if (actualProperties.Except(RequiredProperties).Any())
					return SemanticCriticProfileLoadResult.Failure("profile_unknown_field");
				if (!RequiredProperties.All(property => value[property] != null))
					return SemanticCriticProfileLoadResult.Failure("profile_missing_field");
				if (!IsString(value, "schema_version"))
					return SemanticCriticProfileLoadResult.Failure("profile_schema_version_mismatch");
				string schemaVersion = value["schema_version"].Value<string>();
				if (!string.Equals(schemaVersion, "sabberstone.semantic-critic-profile.v1", StringComparison.Ordinal) &&
					!string.Equals(schemaVersion, "sabberstone.semantic-critic-profile.v2", StringComparison.Ordinal))
					return SemanticCriticProfileLoadResult.Failure("profile_schema_version_mismatch");
				if (!IsString(value, "endpoint") || !IsLoopbackEndpoint(value["endpoint"].Value<string>()))
					return SemanticCriticProfileLoadResult.Failure("profile_endpoint_not_loopback");
				if (!IsAbsolutePath(value, "model_path") || !IsAbsolutePath(value, "runtime_path") || !IsAbsolutePath(value, "prompt_path") || !IsAbsolutePath(value, "response_schema_path"))
					return SemanticCriticProfileLoadResult.Failure("profile_path_not_absolute");
				if (!new[] { "model_sha256", "runtime_sha256", "prompt_sha256", "response_schema_sha256", "chat_template_sha256" }.All(property => IsSha256(value[property])))
					return SemanticCriticProfileLoadResult.Failure("profile_hash_mismatch");
				if (!IsString(value, "runtime_version") || string.IsNullOrWhiteSpace(value["runtime_version"].Value<string>()))
					return SemanticCriticProfileLoadResult.Failure("profile_runtime_version_missing");
				if (!IsString(value, "runtime_build_info"))
					return SemanticCriticProfileLoadResult.Failure("profile_runtime_build_info_missing");
				if (string.Equals(schemaVersion, "sabberstone.semantic-critic-profile.v1", StringComparison.Ordinal) ? !MatchesR0(value) : !MatchesComparator(value))
					return SemanticCriticProfileLoadResult.Failure("profile_r0_setting_mismatch");
				if (!HashMatches(value["prompt_path"].Value<string>(), value["prompt_sha256"].Value<string>()) ||
					!HashMatches(value["response_schema_path"].Value<string>(), value["response_schema_sha256"].Value<string>()))
					return SemanticCriticProfileLoadResult.Failure("profile_hash_mismatch");
				return SemanticCriticProfileLoadResult.Success(new SemanticCriticProfile(value));
			}
			catch (JsonException)
			{
				return SemanticCriticProfileLoadResult.Failure("profile_invalid_json");
			}
			catch (DecoderFallbackException)
			{
				return SemanticCriticProfileLoadResult.Failure("profile_invalid_utf8");
			}
			catch (IOException)
			{
				return SemanticCriticProfileLoadResult.Failure("profile_read_failed");
			}
			catch (UnauthorizedAccessException)
			{
				return SemanticCriticProfileLoadResult.Failure("profile_read_failed");
			}
		}

		private static JObject ParseProfile(string text)
		{
			return JObject.Parse(text, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
		}

		private static string ReadStrictUtf8(string path)
		{
			using (var stream = File.OpenRead(path))
			using (var reader = new StreamReader(stream, new UTF8Encoding(false, true), true))
				return reader.ReadToEnd();
		}

		private static bool IsString(JObject value, string property)
		{
			return value[property]?.Type == JTokenType.String && !string.IsNullOrWhiteSpace(value[property].Value<string>());
		}

		private static bool IsAbsolutePath(JObject value, string property)
		{
			return IsString(value, property) && Path.IsPathFullyQualified(value[property].Value<string>());
		}

		private static bool IsSha256(JToken value)
		{
			string hash = value?.Type == JTokenType.String ? value.Value<string>() : null;
			return hash?.Length == 64 && hash.All(character =>
				(character >= '0' && character <= '9') || (character >= 'a' && character <= 'f')) == true;
		}

		private static bool IsLoopbackEndpoint(string endpoint)
		{
			if (!Uri.TryCreate(endpoint, UriKind.Absolute, out Uri uri) || uri.Scheme != Uri.UriSchemeHttp || uri.Port != 18081 || uri.AbsolutePath != "/")
				return false;
			return IPAddress.TryParse(uri.Host, out IPAddress address) && IPAddress.IsLoopback(address);
		}

		private static bool HashMatches(string path, string expectedHash)
		{
			if (!File.Exists(path))
				return false;
			using (FileStream stream = File.OpenRead(path))
				return string.Equals(Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(), expectedHash, StringComparison.Ordinal);
		}

		private static bool MatchesR0(JObject value)
		{
			return IsInteger(value, "server_context", 16384) && IsInteger(value, "request_input_max", 8192) &&
				IsInteger(value, "request_output_max", 384) && IsInteger(value, "gpu_layers", 16) && IsInteger(value, "total_layers", 24) &&
				IsStringValue(value, "cache_type_k", "q4_0") && IsStringValue(value, "cache_type_v", "q4_0") &&
				IsInteger(value, "parallel", 1) && IsNumber(value, "temperature", 0) && IsBoolean(value, "stream", false) &&
				IsInteger(value, "connect_timeout_seconds", 3) && IsInteger(value, "request_timeout_seconds", 30);
		}

		private static bool MatchesComparator(JObject value)
		{
			return IsInteger(value, "server_context", 16384) && IsInteger(value, "request_input_max", 8192) &&
				IsIntegerInRange(value, "request_output_max", 384, 512) && IsIntegerInRange(value, "gpu_layers", 0, 999) &&
				IsIntegerInRange(value, "total_layers", 1, 256) && IsStringValue(value, "cache_type_k", "q4_0") &&
				IsStringValue(value, "cache_type_v", "q4_0") && IsInteger(value, "parallel", 1) &&
				IsNumber(value, "temperature", 0) && IsBoolean(value, "stream", false) &&
				IsInteger(value, "connect_timeout_seconds", 3) && IsInteger(value, "request_timeout_seconds", 30);
		}

		private static bool IsInteger(JObject value, string property, int expected)
		{
			return value[property]?.Type == JTokenType.Integer && value[property].Value<int>() == expected;
		}

		private static bool IsIntegerInRange(JObject value, string property, int minimum, int maximum)
		{
			return value[property]?.Type == JTokenType.Integer && value[property].Value<int>() >= minimum && value[property].Value<int>() <= maximum;
		}

		private static bool IsNumber(JObject value, string property, double expected)
		{
			return (value[property]?.Type == JTokenType.Integer || value[property]?.Type == JTokenType.Float) && value[property].Value<double>() == expected;
		}

		private static bool IsBoolean(JObject value, string property, bool expected)
		{
			return value[property]?.Type == JTokenType.Boolean && value[property].Value<bool>() == expected;
		}

		private static bool IsStringValue(JObject value, string property, string expected)
		{
			return IsString(value, property) && string.Equals(value[property].Value<string>(), expected, StringComparison.Ordinal);
		}
	}
}
