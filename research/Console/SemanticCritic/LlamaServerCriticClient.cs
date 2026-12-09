// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SabberStoneCoreConsole.SemanticCritic
{
	public sealed class SemanticCriticClientResult
	{
		private SemanticCriticClientResult(
			SemanticCriticResponse response,
			string errorCode,
			int? inputTokens = null,
			int? outputTokens = null,
			double? completionLatencyMilliseconds = null,
			double? outputTokensPerSecond = null)
		{
			Response = response;
			ErrorCode = errorCode;
			InputTokens = inputTokens;
			OutputTokens = outputTokens;
			CompletionLatencyMilliseconds = completionLatencyMilliseconds;
			OutputTokensPerSecond = outputTokensPerSecond;
		}

		public bool Succeeded => Response != null;
		public SemanticCriticResponse Response { get; }
		public string ErrorCode { get; }
		public int? InputTokens { get; }
		public int? OutputTokens { get; }
		public double? CompletionLatencyMilliseconds { get; }
		public double? OutputTokensPerSecond { get; }

		internal static SemanticCriticClientResult Success(
			SemanticCriticResponse response,
			int inputTokens,
			int outputTokens,
			double completionLatencyMilliseconds,
			double outputTokensPerSecond) =>
			new SemanticCriticClientResult(response, null, inputTokens, outputTokens, completionLatencyMilliseconds, outputTokensPerSecond);
		internal static SemanticCriticClientResult Failure(string errorCode) => new SemanticCriticClientResult(null, errorCode);
	}

	public sealed class LlamaServerCriticClient : IDisposable
	{
		private const int MaxResponseCharacters = 16384;
		private const int MaxResponseBytes = 65536;
		private const string TransportContract = "apply-template:user-message,enable_thinking=false->completion:stream=false,n_predict=profile.request_output_max,temperature=profile.temperature,grammar=response-grammar:v1";
		private const string IdentityPromptTemplate = "\n\nRequired response identity; copy these values exactly:\nbatch_id={batch_id}\ngame_id={game_id}\ndecision_index={decision_index}\ninput_sha256={input_sha256}\n\nInput:\n";
		private const string ResponseGrammar = """
root ::= obj
obj ::= "{" ws fs tb
tb ::= "," ws fb tg
tg ::= "," ws fg td
td ::= "," ws fd th
th ::= "," ws fh tv
tv ::= "," ws vr tc
tc ::= "," ws fc ta
ta ::= "," ws fa ws "}"
fs ::= "\"schema_version\"" ws ":" ws "\"sabberstone.semantic-critic-response.v1\""
fb ::= "\"batch_id\"" ws ":" ws str
fg ::= "\"game_id\"" ws ":" ws str
fd ::= "\"decision_index\"" ws ":" ws integer
fh ::= "\"input_sha256\"" ws ":" ws "\"" hash64 "\""
vr ::= svr | nvr | ivr
svr ::= "\"verdict\"" ws ":" ws "\"suspicious\"" ws "," ws rk ws "[" ws srl ws "]"
nvr ::= "\"verdict\"" ws ":" ws "\"not_suspicious\"" ws "," ws rk ws "[" ws "]"
ivr ::= "\"verdict\"" ws ":" ws "\"inconclusive\"" ws "," ws rk ws "[" ws "\"INSUFFICIENT_CONTEXT\"" ws "]"
rk ::= "\"reason_codes\"" ws ":"
fc ::= "\"confidence\"" ws ":" ws number
fa ::= "\"rationale\"" ws ":" ws rat
str ::= "\"" ([^"\\\x7F\x00-\x1F] | "\\" (["\\bfnrt] | "u" [0-9a-fA-F]{4}))* "\"" ws
rat ::= "\"" [^"\\\x7F\x00-\x1F]{1,240} "\"" ws
integer ::= [0-9]+
number ::= ("-"? ([0-9] | [1-9] [0-9]{0,15})) ("." [0-9]+)? ([eE] [-+]? [0-9] [1-9]{0,15})? ws
hash64 ::= hash16 hash16 hash16 hash16
hash16 ::= hex hex hex hex hex hex hex hex hex hex hex hex hex hex hex hex
hex ::= [0-9a-f]
r1 ::= "\"OBSERVATION_ACTION_MISMATCH\""
r2 ::= "\"EFFECT_DIRECTION_MISMATCH\""
r3 ::= "\"MISSED_IMMEDIATE_PUBLIC_LETHAL\""
r4 ::= "\"UNEXPLAINED_SELF_TARGET\""
r5 ::= "\"UNEXPLAINED_TARGET_CHOICE\""
srl ::= one | two | three
one ::= r1 | r2 | r3 | r4 | r5
two ::= r1 comma r2 | r1 comma r3 | r1 comma r4 | r1 comma r5 | r2 comma r3 | r2 comma r4 | r2 comma r5 | r3 comma r4 | r3 comma r5 | r4 comma r5
three ::= r1 comma r2 comma r3 | r1 comma r2 comma r4 | r1 comma r2 comma r5 | r1 comma r3 comma r4 | r1 comma r3 comma r5 | r1 comma r4 comma r5 | r2 comma r3 comma r4 | r2 comma r3 comma r5 | r2 comma r4 comma r5 | r3 comma r4 comma r5
comma ::= ws "," ws
ws ::= | " " | "\n" [ \t]{0,20}
""";
		private readonly SemanticCriticProfile _profile;
		private readonly HttpClient _client;
		internal static string GenerationContractSha256 => HashText(TransportContract + "\n" + IdentityPromptTemplate + "\n" + ResponseGrammar);

		public LlamaServerCriticClient(SemanticCriticProfile profile, HttpMessageHandler handler = null)
		{
			_profile = profile ?? throw new ArgumentNullException(nameof(profile));
			_client = handler == null
				? new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(profile.ConnectTimeoutSeconds) }, true)
				: new HttpClient(handler, true);
			_client.BaseAddress = new Uri(profile.Endpoint, UriKind.Absolute);
			_client.Timeout = Timeout.InfiniteTimeSpan;
		}

		public async Task<SemanticCriticClientResult> CritiqueAsync(SemanticCriticSlice slice, CancellationToken cancellationToken)
		{
			if (cancellationToken.IsCancellationRequested)
				return SemanticCriticClientResult.Failure("request_cancelled");
			if (slice == null || string.IsNullOrWhiteSpace(slice.CanonicalJson))
				return SemanticCriticClientResult.Failure("client_input_invalid");
			using var requestTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			requestTimeout.CancelAfter(TimeSpan.FromSeconds(_profile.RequestTimeoutSeconds));
			bool preflight = true;
			try
			{
				if (!IsSha256(_profile.ChatTemplateSha256))
					return SemanticCriticClientResult.Failure("profile_template_hash_missing");
				if (!ProfileFilesMatch())
					return SemanticCriticClientResult.Failure("profile_provenance_hash_mismatch");
				if (!await IsHealthyAsync(requestTimeout.Token).ConfigureAwait(false))
					return SemanticCriticClientResult.Failure("preflight_health_invalid");
				string propsError = await ValidatePropsAsync(requestTimeout.Token).ConfigureAwait(false);
				if (propsError != null)
					return SemanticCriticClientResult.Failure(propsError);
				preflight = false;

				string renderedPrompt = RenderPrompt(slice);
				string formattedPrompt = await ApplyTemplateAsync(renderedPrompt, requestTimeout.Token).ConfigureAwait(false);
				if (formattedPrompt == null)
					return SemanticCriticClientResult.Failure("apply_template_invalid_envelope");
				int tokenCount = await TokenCountAsync(formattedPrompt, requestTimeout.Token).ConfigureAwait(false);
				if (tokenCount < 1)
					return SemanticCriticClientResult.Failure("tokenize_invalid");
				if ((long)tokenCount + _profile.RequestOutputMax > _profile.ServerContext)
					return SemanticCriticClientResult.Failure("combined_token_overflow");
				if (tokenCount > _profile.RequestInputMax)
					return SemanticCriticClientResult.Failure("input_token_overflow");

				CompletionResult completion = await CompletionAsync(formattedPrompt, requestTimeout.Token).ConfigureAwait(false);
				if (completion == null)
					return SemanticCriticClientResult.Failure("completion_invalid_envelope");
				SemanticCriticResponseValidationResult validation = SemanticCriticResponseValidator.Validate(completion.Content, ReadIdentity(slice));
				return validation.Succeeded
					? SemanticCriticClientResult.Success(validation.Response, tokenCount, completion.OutputTokens, completion.LatencyMilliseconds, completion.OutputTokensPerSecond)
					: SemanticCriticClientResult.Failure(validation.ErrorCode);
			}
			catch (HttpStatusException exception)
			{
				return SemanticCriticClientResult.Failure(exception.ErrorCode);
			}
			catch (TaskCanceledException)
			{
				return SemanticCriticClientResult.Failure(cancellationToken.IsCancellationRequested ? "request_cancelled" : (preflight ? "preflight_http_timeout" : "http_timeout"));
			}
			catch (HttpRequestException)
			{
				return SemanticCriticClientResult.Failure(preflight ? "preflight_http_request_failed" : "http_request_failed");
			}
			catch (IOException)
			{
				return SemanticCriticClientResult.Failure("profile_provenance_read_failed");
			}
			catch (UnauthorizedAccessException)
			{
				return SemanticCriticClientResult.Failure("profile_provenance_read_failed");
			}
			catch (DecoderFallbackException)
			{
				return SemanticCriticClientResult.Failure("profile_prompt_read_failed");
			}
			catch (JsonException)
			{
				return SemanticCriticClientResult.Failure(preflight ? "preflight_json_invalid" : "client_json_invalid");
			}
		}

		public void Dispose() => _client.Dispose();

		private async Task<bool> IsHealthyAsync(CancellationToken cancellationToken)
		{
			JObject health = await GetObjectAsync("/health", "preflight_http_status", cancellationToken).ConfigureAwait(false);
			return health?["status"]?.Type == JTokenType.String && string.Equals(health["status"].Value<string>(), "ok", StringComparison.Ordinal);
		}

		private async Task<string> ValidatePropsAsync(CancellationToken cancellationToken)
		{
			JObject props = await GetObjectAsync("/props", "preflight_http_status", cancellationToken).ConfigureAwait(false);
			if (!StringEquals(props, "model_path", _profile.ModelPath))
				return "preflight_model_mismatch";
			if (!StringEquals(props, "build_info", _profile.RuntimeBuildInfo))
				return "preflight_runtime_mismatch";
			if (props?["chat_template"]?.Type != JTokenType.String || !string.Equals(HashText(props["chat_template"].Value<string>()), _profile.ChatTemplateSha256, StringComparison.Ordinal))
				return "preflight_template_mismatch";
			return null;
		}

		private async Task<int> TokenCountAsync(string renderedPrompt, CancellationToken cancellationToken)
		{
			var request = new JObject
			{
				["content"] = renderedPrompt,
				["add_special"] = true
			};
			JObject response = await PostObjectAsync("/tokenize", request, "tokenize_http_status", cancellationToken).ConfigureAwait(false);
			return response?["tokens"] is JArray tokens ? tokens.Count : 0;
		}

		private async Task<string> ApplyTemplateAsync(string renderedPrompt, CancellationToken cancellationToken)
		{
			var request = new JObject
			{
				["messages"] = new JArray(new JObject { ["role"] = "user", ["content"] = renderedPrompt }),
				["chat_template_kwargs"] = new JObject { ["enable_thinking"] = false }
			};
			JObject envelope = await PostObjectAsync("/apply-template", request, "apply_template_http_status", cancellationToken).ConfigureAwait(false);
			string prompt = envelope?["prompt"]?.Type == JTokenType.String ? envelope["prompt"].Value<string>() : null;
			return string.IsNullOrWhiteSpace(prompt) ? null : prompt;
		}

		private async Task<CompletionResult> CompletionAsync(string renderedPrompt, CancellationToken cancellationToken)
		{
			var request = new JObject
			{
				["stream"] = false,
				["n_predict"] = _profile.RequestOutputMax,
				["temperature"] = _profile.Temperature,
				["prompt"] = renderedPrompt,
				["grammar"] = ResponseGrammar
			};
			var stopwatch = Stopwatch.StartNew();
			JObject envelope = await PostObjectAsync("/completion", request, "completion_http_status", cancellationToken).ConfigureAwait(false);
			stopwatch.Stop();
			if (envelope?["content"]?.Type != JTokenType.String || envelope["stop"]?.Type != JTokenType.Boolean ||
				envelope["stop_type"]?.Type != JTokenType.String || envelope["truncated"]?.Type != JTokenType.Boolean)
				return null;
			if (envelope["truncated"].Value<bool>())
				throw new HttpStatusException("completion_truncated");
			string stopType = envelope["stop_type"].Value<string>();
			if (!envelope["stop"].Value<bool>() ||
				(!string.Equals(stopType, "eos", StringComparison.Ordinal) && !string.Equals(stopType, "word", StringComparison.Ordinal)))
				throw new HttpStatusException("completion_stop_invalid");
			string content = envelope["content"].Value<string>();
			if (string.IsNullOrWhiteSpace(content) || content.Length > MaxResponseCharacters || envelope["tokens_predicted"]?.Type != JTokenType.Integer ||
				!(envelope["timings"] is JObject timings) ||
				(timings["predicted_per_second"]?.Type != JTokenType.Integer && timings["predicted_per_second"]?.Type != JTokenType.Float))
				return null;
			int outputTokens = envelope["tokens_predicted"].Value<int>();
			double outputTokensPerSecond = timings["predicted_per_second"].Value<double>();
			if (outputTokens < 1 || outputTokens > _profile.RequestOutputMax || double.IsNaN(outputTokensPerSecond) ||
				double.IsInfinity(outputTokensPerSecond) || outputTokensPerSecond <= 0)
				return null;
			return new CompletionResult(content, outputTokens, stopwatch.Elapsed.TotalMilliseconds, outputTokensPerSecond);
		}

		private sealed class CompletionResult
		{
			public CompletionResult(string content, int outputTokens, double latencyMilliseconds, double outputTokensPerSecond)
			{
				Content = content;
				OutputTokens = outputTokens;
				LatencyMilliseconds = latencyMilliseconds;
				OutputTokensPerSecond = outputTokensPerSecond;
			}

			public string Content { get; }
			public int OutputTokens { get; }
			public double LatencyMilliseconds { get; }
			public double OutputTokensPerSecond { get; }
		}

		private async Task<JObject> GetObjectAsync(string path, string statusError, CancellationToken cancellationToken)
		{
			using HttpResponseMessage response = await _client.GetAsync(path, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
			if (response.StatusCode != HttpStatusCode.OK)
				throw new HttpStatusException(statusError);
			return JObject.Parse(await ReadBoundedBodyAsync(response.Content, cancellationToken).ConfigureAwait(false), new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
		}

		private async Task<JObject> PostObjectAsync(string path, JObject value, string statusError, CancellationToken cancellationToken)
		{
			using var content = new StringContent(value.ToString(Formatting.None), Encoding.UTF8, "application/json");
			using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = content };
			using HttpResponseMessage response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
			if (response.StatusCode != HttpStatusCode.OK)
				throw new HttpStatusException(statusError);
			return JObject.Parse(await ReadBoundedBodyAsync(response.Content, cancellationToken).ConfigureAwait(false), new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
		}

		private string RenderPrompt(SemanticCriticSlice slice)
		{
			SemanticCriticResponseIdentity identity = ReadIdentity(slice);
			return File.ReadAllText(_profile.PromptPath, new UTF8Encoding(false, true)) +
				IdentityPromptTemplate
					.Replace("{batch_id}", identity.BatchId, StringComparison.Ordinal)
					.Replace("{game_id}", identity.GameId, StringComparison.Ordinal)
					.Replace("{decision_index}", identity.DecisionIndex.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
					.Replace("{input_sha256}", identity.InputSha256, StringComparison.Ordinal) +
				slice.CanonicalJson;
		}

		private bool ProfileFilesMatch()
		{
			return HashFileMatches(_profile.ModelPath, _profile.ModelSha256) &&
				HashFileMatches(_profile.RuntimePath, _profile.RuntimeSha256) &&
				HashFileMatches(_profile.PromptPath, _profile.PromptSha256) &&
				HashFileMatches(_profile.ResponseSchemaPath, _profile.ResponseSchemaSha256);
		}

		private static bool HashFileMatches(string path, string expectedHash)
		{
			if (!File.Exists(path))
				return false;
			using FileStream stream = File.OpenRead(path);
			return string.Equals(Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(), expectedHash, StringComparison.Ordinal);
		}

		private static bool IsSha256(string value) => value?.Length == 64 && value.All(character =>
			(character >= '0' && character <= '9') || (character >= 'a' && character <= 'f')) == true;

		private static string HashText(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

		private static async Task<string> ReadBoundedBodyAsync(HttpContent content, CancellationToken cancellationToken)
		{
			if (content.Headers.ContentLength > MaxResponseBytes)
				throw new HttpStatusException("http_response_too_large");
			using Stream stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
			using var buffer = new MemoryStream();
			var chunk = new byte[4096];
			int read;
			while ((read = await stream.ReadAsync(chunk, 0, chunk.Length, cancellationToken).ConfigureAwait(false)) > 0)
			{
				if (buffer.Length + read > MaxResponseBytes)
					throw new HttpStatusException("http_response_too_large");
				buffer.Write(chunk, 0, read);
			}
			return new UTF8Encoding(false, true).GetString(buffer.ToArray());
		}

		private static SemanticCriticResponseIdentity ReadIdentity(SemanticCriticSlice slice)
		{
			JObject input = JObject.Parse(slice.CanonicalJson);
			return new SemanticCriticResponseIdentity(
				input["batch_id"]?.Value<string>(),
				input["game_id"]?.Value<string>(),
				input["decision_index"]?.Value<int>() ?? -1,
				slice.InputSha256);
		}

		private static bool StringEquals(JObject value, string property, string expected)
		{
			return value?[property]?.Type == JTokenType.String && string.Equals(value[property].Value<string>(), expected, StringComparison.Ordinal);
		}

		private sealed class HttpStatusException : Exception
		{
			public HttpStatusException(string errorCode) => ErrorCode = errorCode;
			public string ErrorCode { get; }
		}
	}
}
