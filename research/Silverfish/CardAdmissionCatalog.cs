// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SabberStoneSilverfish.Admission
{
	/// <summary>
	/// A benchmark deck and the records needed to verify its card registrations and dependencies.
	/// </summary>
	public sealed class BenchmarkDeckManifest
	{
		[JsonProperty("schema_version")]
		public int SchemaVersion { get; set; }

		[JsonProperty("ruleset_id")]
		public string RulesetId { get; set; }

		[JsonProperty("card_build")]
		public string CardBuild { get; set; }

		[JsonProperty("coverage_ruleset_id")]
		public string CoverageRulesetId { get; set; }

		[JsonProperty("deck_id")]
		public string DeckId { get; set; }

		[JsonProperty("hero_class")]
		public string HeroClass { get; set; }

		[JsonProperty("card_ids")]
		public List<string> CardIds { get; set; } = new List<string>();

		[JsonProperty("expected_coverage_status")]
		public List<string> ExpectedCoverageStatus { get; set; } = new List<string>();

		[JsonProperty("required_dependency_closure")]
		public List<string> RequiredDependencyClosure { get; set; } = new List<string>();

		[JsonProperty("required_evidence_ids")]
		public List<string> RequiredEvidenceIds { get; set; } = new List<string>();

		[JsonProperty("coverage_checkpoint")]
		public CoverageCheckpointReference CoverageCheckpoint { get; set; }

		[JsonProperty("admission_scope")]
		public AdmissionScopeReference AdmissionScope { get; set; }
	}

	public sealed class CoverageCheckpointReference
	{
		[JsonProperty("path")] public string Path { get; set; }
		[JsonProperty("sha256")] public string Sha256 { get; set; }
	}

	public sealed class AdmissionScopeReference
	{
		[JsonProperty("scope_path")] public string ScopePath { get; set; }
		[JsonProperty("scope_sha256")] public string ScopeSha256 { get; set; }
		[JsonProperty("decisions_path")] public string DecisionsPath { get; set; }
		[JsonProperty("decisions_sha256")] public string DecisionsSha256 { get; set; }
	}

	public sealed class CardAdmissionEntry
	{
		public string CardId { get; set; }
		public int Occurrences { get; set; }
		public bool Admitted { get; set; }
		public string Status { get; set; }
		public string CoverageStatus { get; set; }
		public List<string> Dependencies { get; set; } = new List<string>();
		public List<string> Reasons { get; set; } = new List<string>();
	}

	public sealed class DependencyCheck
	{
		public string RootCardId { get; set; }
		public string DependencyCardId { get; set; }
		public bool Closed { get; set; }
		public string Reason { get; set; }
	}

	public sealed class AdmissionReport
	{
		public bool Trusted { get; set; }
		public List<string> FailureReasons { get; set; } = new List<string>();		public List<CardAdmissionEntry> CardChecks { get; set; } = new List<CardAdmissionEntry>();
		public List<DependencyCheck> DependencyChecks { get; set; } = new List<DependencyCheck>();
		public List<string> CheckedCardIds { get; set; } = new List<string>();
		public List<string> VerifiedEvidenceIds { get; set; } = new List<string>();
		public List<string> MissingEvidenceIds { get; set; } = new List<string>();
	}

	/// <summary>
	/// Checks the cards, dependencies and test records required by a benchmark deck before a game starts.
	/// </summary>
	public static class CardAdmissionCatalog
	{
		// The engine handles these mechanics directly, so they need no entry in the effect registry.
		private static readonly IReadOnlyCollection<string> EngineNativeMechanics =
			new[] { "TAUNT", "CHARGE", "WINDFURY", "DIVINE_SHIELD", "TRIGGER_VISUAL" };

		private static readonly IReadOnlyCollection<string> AcceptedMechanicStatuses =
			new[] { "supported", "partial" };

		public static string FindRepositoryRoot(string startDirectory = null)
		{
			string dir = string.IsNullOrEmpty(startDirectory) ? AppContext.BaseDirectory : startDirectory;
			for (var d = new DirectoryInfo(dir); d != null; d = d.Parent)
			{
				if (Directory.Exists(Path.Combine(d.FullName, "data", "card-catalog")) &&
					Directory.Exists(Path.Combine(d.FullName, "reports", "coverage")))
					return d.FullName;
			}
			return null;
		}

		public static BenchmarkDeckManifest LoadManifest(string manifestPath)
		{
			return JsonConvert.DeserializeObject<BenchmarkDeckManifest>(File.ReadAllText(manifestPath));
		}

		public static AdmissionReport AdmitBasicPaladin(string repositoryRoot = null)
		{
			repositoryRoot = repositoryRoot ?? FindRepositoryRoot();
			if (string.IsNullOrEmpty(repositoryRoot))
				return Failed("repository_root_not_found");

			string manifestPath = Path.Combine(repositoryRoot, "data", "benchmarks", "silverfish", "basic-paladin-v1.json");
			if (!File.Exists(manifestPath))
				return Failed("benchmark_manifest_not_found: " + manifestPath);

			return Admit(LoadManifest(manifestPath), repositoryRoot);
		}

		public static AdmissionReport Admit(BenchmarkDeckManifest manifest, string repositoryRoot)
		{
			if (manifest == null)
				return Failed("manifest_null");
			if (string.IsNullOrEmpty(repositoryRoot))
				return Failed("repository_root_not_found");
			if (manifest.SchemaVersion != 2)
				return Failed("unsupported_schema_version:" + manifest.SchemaVersion);
			if (string.IsNullOrEmpty(manifest.RulesetId))
				return Failed("manifest_missing_ruleset_id");
			if (string.IsNullOrEmpty(manifest.CardBuild))
				return Failed("manifest_missing_card_build");
			if (!string.Equals(manifest.RulesetId, "hearthstonejson-" + manifest.CardBuild, StringComparison.Ordinal))
				return Failed("manifest_ruleset_id_mismatch:" + manifest.RulesetId);

			try
			{
				return AdmitInternal(manifest, repositoryRoot);
			}
			catch (Exception ex)
			{
				return Failed(ex.GetType().Name + ": " + ex.Message);
			}
		}

		private static AdmissionReport AdmitInternal(BenchmarkDeckManifest manifest, string repositoryRoot)
		{
			var report = new AdmissionReport();

			bool hasVersionedCheckpoint = manifest.CoverageCheckpoint != null;
			bool hasAdmissionScope = manifest.AdmissionScope != null;
			if (hasVersionedCheckpoint != hasAdmissionScope)
				return Failed("versioned_admission_reference_incomplete");

			string catalogPath;
			string coveragePath;
			string closurePath;
			string dependencyRegistryPath;
			string mechanicsPath;
			VersionedAdmissionEvidence versionedEvidence = null;
			if (hasVersionedCheckpoint)
			{
				versionedEvidence = LoadVersionedAdmissionEvidence(manifest, repositoryRoot);
				catalogPath = versionedEvidence.CatalogPath;
				coveragePath = versionedEvidence.CoveragePath;
				closurePath = versionedEvidence.ClosurePath;
				dependencyRegistryPath = versionedEvidence.DependencyRegistryPath;
				mechanicsPath = versionedEvidence.MechanicsPath;
			}
			else
			{
				string coverageRoot = Path.Combine(repositoryRoot, "reports", "coverage", manifest.CardBuild);
				catalogPath = Path.Combine(repositoryRoot, "data", "card-catalog", manifest.CardBuild, "cards.normalized.jsonl");
				coveragePath = Path.Combine(coverageRoot, "coverage_registry.jsonl");
				closurePath = Path.Combine(coverageRoot, "dependency_closure.jsonl");
				dependencyRegistryPath = Path.Combine(coverageRoot, "dependency_registry.jsonl");
				mechanicsPath = Path.Combine(coverageRoot, "mechanics_registry.json");
			}
			string evidencePath = Path.Combine(repositoryRoot, "reports", "evidence", "evidence.md");

			foreach (var required in new[] { catalogPath, coveragePath, closurePath, dependencyRegistryPath, mechanicsPath, evidencePath })
			{
				if (!File.Exists(required))
					report.FailureReasons.Add("artifact_missing: " + required);
			}
			if (report.FailureReasons.Count > 0)
				return report;

			var catalog = ReadJsonl<CatalogEntry>(catalogPath)
				.Where(e => e != null && !string.IsNullOrEmpty(e.CardId))
				.GroupBy(e => e.CardId).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
			var coverage = ReadJsonl<CoverageEntry>(coveragePath)
				.Where(e => e != null && !string.IsNullOrEmpty(e.CardId))
				.GroupBy(e => e.CardId).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
			var closure = ReadJsonl<ClosureEntry>(closurePath)
				.Where(e => e != null && !string.IsNullOrEmpty(e.RootCardId))
				.GroupBy(e => e.RootCardId).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
			var randomDiscoverSources = new HashSet<string>(
				ReadJsonl<DependencyEntry>(dependencyRegistryPath)
					.Where(e => e != null && e.DependencyKind == "random_or_discover_pool_reference")
					.Select(e => e.SourceCardId),
				StringComparer.Ordinal);

			var mechanics = JsonConvert.DeserializeObject<MechanicsRegistry>(File.ReadAllText(mechanicsPath))
				?.Items?.Where(i => i != null && !string.IsNullOrEmpty(i.Mechanic))
				.GroupBy(i => i.Mechanic).ToDictionary(g => g.Key, g => g.First().Status, StringComparer.Ordinal)
				?? new Dictionary<string, string>(StringComparer.Ordinal);

			string evidenceText = File.ReadAllText(evidencePath);

			var occurrenceCounts = manifest.CardIds.GroupBy(id => id, StringComparer.Ordinal)
				.ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);

			foreach (var pair in occurrenceCounts)
			{
				string cardId = pair.Key;
				var entry = new CardAdmissionEntry
				{
					CardId = cardId,
					Occurrences = pair.Value,
					Status = "quarantined"
				};
				report.CheckedCardIds.Add(cardId);

				bool hasCatalog = catalog.TryGetValue(cardId, out var cat);
				bool hasCoverage = coverage.TryGetValue(cardId, out var cov);
				bool hasClosure = closure.TryGetValue(cardId, out var clo);

				if (!hasCatalog)
					entry.Reasons.Add("not_in_card_catalog");
				if (!hasCoverage)
					entry.Reasons.Add("not_in_coverage_registry");
				if (!hasClosure)
					entry.Reasons.Add("no_dependency_closure_entry");

				if (hasCoverage)
					entry.CoverageStatus = cov.CoverageStatus;

				if (versionedEvidence != null)
				{
					ScopeRootDecision scopedDecision;
					bool cardIsInScope = versionedEvidence.ScopeCardIds.Contains(cardId);
					bool hasDecision = versionedEvidence.RootDecisions.TryGetValue(cardId, out scopedDecision);
					if (!cardIsInScope)
						entry.Reasons.Add("root_outside_frozen_scope");
					if (!hasDecision || !scopedDecision.Tested)
						entry.Reasons.Add("root_not_tested_in_scope");
					if (hasDecision && !scopedDecision.AcceptanceTestsPassed)
						entry.Reasons.Add("root_acceptance_tests_not_passed");
					if (!hasDecision || !scopedDecision.Tested || !scopedDecision.AcceptanceTestsPassed || !scopedDecision.Admitted)
						entry.Reasons.Add("root_not_admitted_in_scope");
				}

				if (hasCoverage && hasCatalog)
				{
					if (!cov.Registered || !cat.RuntimeRegistration.Registered)
						entry.Reasons.Add("not_registered_runtime");
					if (versionedEvidence != null && cov.CoverageStatus == "effect_defined_tested" && !cov.Tested)
						entry.Reasons.Add("coverage_root_not_tested");
					if (versionedEvidence != null && cov.CoverageStatus == "effect_defined_tested" && !cov.EffectImplemented)
						entry.Reasons.Add("coverage_root_effect_not_implemented");
					if (!string.Equals(cov.RulesetId, manifest.CoverageRulesetId, StringComparison.Ordinal))
						entry.Reasons.Add("ruleset_mismatch:" + cov.RulesetId);
					if (manifest.ExpectedCoverageStatus != null &&
						!manifest.ExpectedCoverageStatus.Contains(cov.CoverageStatus))
						entry.Reasons.Add("unexpected_coverage_status:" + cov.CoverageStatus);
					if (randomDiscoverSources.Contains(cardId))
						entry.Reasons.Add("random_or_discover_dependency");

					foreach (string mechanic in cat.Mechanics ?? new List<string>())
					{
						if (EngineNativeMechanics.Contains(mechanic))
							continue;
						string status;
						if (!mechanics.TryGetValue(mechanic, out status) || !AcceptedMechanicStatuses.Contains(status))
							entry.Reasons.Add("mechanic_not_accepted:" + mechanic + ":" + (status ?? "unknown"));
					}
				}

				if (hasClosure)
				{
					entry.Dependencies = clo.Dependencies ?? new List<string>();

					var requiredClosure = manifest.RequiredDependencyClosure;
					if (requiredClosure == null || requiredClosure.Count == 0)
						requiredClosure = new List<string> { "closed" };
					if (!requiredClosure.Contains(clo.ClosureStatus))
						entry.Reasons.Add("closure_not_closed:" + clo.ClosureStatus);
					if (!clo.GenerationAllowed)
						entry.Reasons.Add("generation_not_allowed");
					if ((clo.UnknownSnapshotDependencies?.Count ?? 0) > 0)
						entry.Reasons.Add("unknown_snapshot_dependencies");
					if ((clo.UnregisteredDependencies?.Count ?? 0) > 0)
						entry.Reasons.Add("unregistered_dependencies");

					foreach (string dependencyId in entry.Dependencies)
					{
						bool dependencyOk = coverage.TryGetValue(dependencyId, out var dcov)
							&& dcov.Registered && dcov.EffectImplemented
							&& !randomDiscoverSources.Contains(dependencyId);
						report.DependencyChecks.Add(new DependencyCheck
						{
							RootCardId = cardId,
							DependencyCardId = dependencyId,
							Closed = dependencyOk,
							Reason = dependencyOk ? "registered_and_effect_defined" : "dependency_not_trusted"
						});
						if (!dependencyOk)
							entry.Reasons.Add("dependency_not_trusted:" + dependencyId);
					}
				}

				if (hasCatalog && hasCoverage && hasClosure)
				{
					if (cat.RuntimeRegistration.EffectDefinitionSignal || cov.EffectImplemented)
					{
						entry.Status = "effect_defined";
					}
					else if (cov.CoverageStatus == "registered_metadata_only" &&
					         entry.Dependencies.Count == 0 &&
					         (cat.Mechanics == null || cat.Mechanics.Count == 0 || cat.Mechanics.All(m => EngineNativeMechanics.Contains(m))))
					{
						entry.Status = cat.Mechanics != null && cat.Mechanics.Count > 0
							? "keyword_only_registered"
							: "vanilla_registered";
					}
					else
					{
						entry.Reasons.Add("missing_effect_signal");
					}
				}

				entry.Admitted = entry.Reasons.Count == 0;
				if (!entry.Admitted)
					entry.Status = "quarantined";
				report.CardChecks.Add(entry);
			}

			foreach (string evidenceId in manifest.RequiredEvidenceIds ?? new List<string>())
			{
				if (EvidenceFixturePassed(evidenceText, evidenceId))
					report.VerifiedEvidenceIds.Add(evidenceId);
				else
					report.MissingEvidenceIds.Add(evidenceId);
			}

			int quarantined = report.CardChecks.Count(c => !c.Admitted);
			foreach (var entry in report.CardChecks.Where(c => !c.Admitted))
				report.FailureReasons.Add("card_quarantined:" + entry.CardId + ":" + string.Join(",", entry.Reasons));
			foreach (string missing in report.MissingEvidenceIds)
				report.FailureReasons.Add("missing_evidence:" + missing);

			report.Trusted = quarantined == 0 && report.MissingEvidenceIds.Count == 0;
			return report;
		}

		private static VersionedAdmissionEvidence LoadVersionedAdmissionEvidence(BenchmarkDeckManifest manifest, string repositoryRoot)
		{
			var checkpointReference = manifest.CoverageCheckpoint;
			var scopeReference = manifest.AdmissionScope;
			string checkpointPath = ResolveRepositoryFile(repositoryRoot, checkpointReference.Path);
			VerifySha256(checkpointPath, checkpointReference.Sha256, "versioned_coverage_checkpoint_hash_mismatch");
			JObject checkpoint = JObject.Parse(File.ReadAllText(checkpointPath));
			if ((string)checkpoint["schema_version"] != "sabberstone.coverage.exact_checkpoint.v1")
				throw new InvalidDataException("versioned_coverage_checkpoint_schema_mismatch");

			string engineCommit = (string)checkpoint["repository"]?["engine_commit"];
			string checkpointBuild = (string)checkpoint["snapshot"]?["build"];
			string checkpointRuleset = (string)checkpoint["snapshot"]?["ruleset_id"];
			if (string.IsNullOrEmpty(engineCommit) || checkpointBuild != manifest.CardBuild || checkpointRuleset != manifest.CoverageRulesetId)
				throw new InvalidDataException("versioned_coverage_checkpoint_identity_mismatch");

			string scopePath = ResolveRepositoryFile(repositoryRoot, scopeReference.ScopePath);
			VerifySha256(scopePath, scopeReference.ScopeSha256, "admission_scope_hash_mismatch");
			string checkpointScopePath = (string)checkpoint["scope_reference"]?["path"];
			string checkpointScopeSha256 = (string)checkpoint["scope_reference"]?["sha256"];
			if (!string.Equals(NormalizeRelativePath(checkpointScopePath), NormalizeRelativePath(scopeReference.ScopePath), PathComparison()) ||
				!Sha256Matches(checkpointScopeSha256, scopeReference.ScopeSha256))
				throw new InvalidDataException("versioned_coverage_scope_reference_mismatch");

			JObject scope = JObject.Parse(File.ReadAllText(scopePath));
			if ((string)scope["schema_version"] != "sabberstone.admission.scope.v1" ||
				(string)scope["scope_status"] != "frozen_pending_evaluation")
				throw new InvalidDataException("admission_scope_not_frozen");
			if ((string)scope["repository"]?["exact_head"] != engineCommit ||
				(string)scope["ruleset"]?["snapshot_build"] != manifest.CardBuild ||
				(string)scope["ruleset"]?["ruleset_id"] != manifest.CoverageRulesetId)
				throw new InvalidDataException("admission_scope_identity_mismatch");
			if ((string)scope["snapshot_hashes_at_freeze"]?["manifest_sha256"] != (string)checkpoint["snapshot"]?["manifest_sha256"] ||
				(string)scope["snapshot_hashes_at_freeze"]?["enUS_cards_sha256"] != (string)checkpoint["snapshot"]?["locales"]?["enUS.cards.json"] ||
				(string)scope["snapshot_hashes_at_freeze"]?["ruRU_cards_sha256"] != (string)checkpoint["snapshot"]?["locales"]?["ruRU.cards.json"])
				throw new InvalidDataException("admission_scope_snapshot_mismatch");

			string decisionsPath = ResolveRepositoryFile(repositoryRoot, scopeReference.DecisionsPath);
			VerifySha256(decisionsPath, scopeReference.DecisionsSha256, "admission_decisions_hash_mismatch");
			JObject decisions = JObject.Parse(File.ReadAllText(decisionsPath));
			if ((string)decisions["schema_version"] != "sabberstone.admission.decisions.v1" ||
				!Sha256Matches((string)decisions["scope_sha256"], scopeReference.ScopeSha256) ||
				(string)decisions["engine_commit"] != engineCommit ||
				(string)decisions["ruleset_id"] != manifest.CoverageRulesetId)
				throw new InvalidDataException("admission_decisions_identity_mismatch");
			JObject behavioralTestEvidence = decisions["behavioral_test_evidence"] as JObject;
			if (behavioralTestEvidence == null)
				throw new InvalidDataException("admission_test_evidence_missing");
			string testEvidencePath = ResolveRepositoryFile(repositoryRoot, (string)behavioralTestEvidence["path"]);
			VerifySha256(testEvidencePath, (string)behavioralTestEvidence["sha256"], "admission_test_evidence_hash_mismatch");
			HashSet<string> passedTestFqns = ReadPassedTestFqns(testEvidencePath);

			var rootAcceptanceTests = new Dictionary<string, List<string>>(StringComparer.Ordinal);
			foreach (JObject scopedRoot in (scope["root_order_and_scope"] as JArray ?? new JArray()).OfType<JObject>())
			{
				string cardId = (string)scopedRoot["card_id"];
				List<string> acceptanceFqns = (scopedRoot["acceptance_fqns"] as JArray ?? new JArray())
					.Select(test => (string)test)
					.Where(test => !string.IsNullOrWhiteSpace(test))
					.ToList();
				if (string.IsNullOrEmpty(cardId) || acceptanceFqns.Count == 0 || rootAcceptanceTests.ContainsKey(cardId))
					throw new InvalidDataException("admission_scope_root_tests_missing_or_duplicate");
				rootAcceptanceTests.Add(cardId, acceptanceFqns);
			}
			var scopeCardIds = new HashSet<string>(
				rootAcceptanceTests.Keys,
				StringComparer.Ordinal);
			if (scopeCardIds.Count == 0)
				throw new InvalidDataException("admission_scope_has_no_roots");

			var rootDecisions = new Dictionary<string, ScopeRootDecision>(StringComparer.Ordinal);
			foreach (JObject decision in (decisions["decisions"] as JArray ?? new JArray()).OfType<JObject>())
			{
				string cardId = (string)decision["card_id"];
				if (string.IsNullOrEmpty(cardId) || rootDecisions.ContainsKey(cardId))
					throw new InvalidDataException("admission_decisions_duplicate_or_invalid_root");
				rootDecisions.Add(cardId, new ScopeRootDecision
				{
					Tested = (bool?)decision["tested"] == true,
					Admitted = (bool?)decision["admitted"] == true,
					AcceptanceTestsPassed = rootAcceptanceTests.TryGetValue(cardId, out var acceptanceFqns) &&
						acceptanceFqns.All(passedTestFqns.Contains)
				});
			}

			JObject primary = checkpoint["primary"] as JObject;
			if (primary == null)
				throw new InvalidDataException("versioned_coverage_primary_missing");
			JObject artifactHashes = primary["artifacts"] as JObject;
			JObject catalogHashes = primary["catalog_artifacts"] as JObject;
			if (artifactHashes == null || catalogHashes == null)
				throw new InvalidDataException("versioned_coverage_artifact_manifest_missing");

			string coverageSummaryPath = VerifyCheckpointArtifact(repositoryRoot, artifactHashes, "coverage_summary");
			string coveragePath = VerifyCheckpointArtifact(repositoryRoot, artifactHashes, "coverage_registry");
			string closurePath = VerifyCheckpointArtifact(repositoryRoot, artifactHashes, "dependency_closure");
			string dependencyRegistryPath = VerifyCheckpointArtifact(repositoryRoot, artifactHashes, "dependency_registry");
			string mechanicsPath = VerifyCheckpointArtifact(repositoryRoot, artifactHashes, "mechanics_registry");
			string catalogPath = VerifyCheckpointArtifact(repositoryRoot, catalogHashes, "normalized_catalog");
			JObject coverageSummary = JObject.Parse(File.ReadAllText(coverageSummaryPath));
			if ((string)coverageSummary["engine_commit"] != engineCommit ||
				(string)coverageSummary["build"] != manifest.CardBuild)
				throw new InvalidDataException("versioned_coverage_coverage_summary_identity_mismatch");

			return new VersionedAdmissionEvidence
			{
				CatalogPath = catalogPath,
				CoveragePath = coveragePath,
				ClosurePath = closurePath,
				DependencyRegistryPath = dependencyRegistryPath,
				MechanicsPath = mechanicsPath,
				ScopeCardIds = scopeCardIds,
				RootDecisions = rootDecisions
			};
		}

		private static HashSet<string> ReadPassedTestFqns(string trxPath)
		{
			XNamespace ns = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
			XDocument trx = XDocument.Load(trxPath);
			var testNamesById = trx.Descendants(ns + "UnitTest")
				.Select(test => new
				{
					Id = (string)test.Attribute("id"),
					Method = test.Descendants(ns + "TestMethod").FirstOrDefault()
				})
				.Where(test => !string.IsNullOrEmpty(test.Id) && test.Method != null)
				.GroupBy(test => test.Id, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.First().Method, StringComparer.Ordinal);
			var passedIds = new HashSet<string>(trx.Descendants(ns + "UnitTestResult")
				.Where(result => (string)result.Attribute("outcome") == "Passed")
				.Select(result => (string)result.Attribute("testId"))
				.Where(id => !string.IsNullOrEmpty(id)), StringComparer.Ordinal);
			var passedFqns = new HashSet<string>(StringComparer.Ordinal);
			foreach (string testId in passedIds)
			{
				if (!testNamesById.TryGetValue(testId, out var method))
					continue;
				string className = (string)method.Attribute("className");
				string methodName = (string)method.Attribute("name");
				if (!string.IsNullOrEmpty(className) && !string.IsNullOrEmpty(methodName))
					passedFqns.Add(className + "." + methodName);
			}
			if (passedFqns.Count == 0)
				throw new InvalidDataException("admission_test_evidence_has_no_passed_tests");
			return passedFqns;
		}

		private static string VerifyCheckpointArtifact(string repositoryRoot, JObject artifactManifest, string artifactName)
		{
			JObject artifact = artifactManifest[artifactName] as JObject;
			if (artifact == null)
				throw new InvalidDataException("versioned_coverage_artifact_missing:" + artifactName);
			string path = ResolveRepositoryFile(repositoryRoot, (string)artifact["path"]);
			VerifySha256(path, (string)artifact["sha256"], "versioned_coverage_artifact_hash_mismatch:" + artifactName);
			return path;
		}

		private static string ResolveRepositoryFile(string repositoryRoot, string relativePath)
		{
			if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
				throw new InvalidDataException("repository_relative_path_required");
			string root = Path.GetFullPath(repositoryRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
			string candidate = Path.GetFullPath(Path.Combine(root, NormalizeRelativePath(relativePath)));
			string rootPrefix = root + Path.DirectorySeparatorChar;
			if (!candidate.StartsWith(rootPrefix, PathComparison()) || !File.Exists(candidate))
				throw new InvalidDataException("repository_file_missing_or_outside_root:" + relativePath);
			return candidate;
		}

		private static StringComparison PathComparison()
		{
			return Path.DirectorySeparatorChar == '\\'
				? StringComparison.OrdinalIgnoreCase
				: StringComparison.Ordinal;
		}

		private static string NormalizeRelativePath(string path)
		{
			return string.IsNullOrEmpty(path)
				? string.Empty
				: path.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
		}

		private static void VerifySha256(string path, string expected, string error)
		{
			if (string.IsNullOrWhiteSpace(expected) || !Sha256Matches(HashFile(path), expected))
				throw new InvalidDataException(error);
		}

		private static string HashFile(string path)
		{
			using (SHA256 sha256 = SHA256.Create())
				return BitConverter.ToString(sha256.ComputeHash(File.ReadAllBytes(path))).Replace("-", string.Empty);
		}

		private static bool Sha256Matches(string left, string right)
		{
			return !string.IsNullOrEmpty(left) && !string.IsNullOrEmpty(right) &&
				string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
		}

		private sealed class VersionedAdmissionEvidence
		{
			public string CatalogPath { get; set; }
			public string CoveragePath { get; set; }
			public string ClosurePath { get; set; }
			public string DependencyRegistryPath { get; set; }
			public string MechanicsPath { get; set; }
			public HashSet<string> ScopeCardIds { get; set; }
			public Dictionary<string, ScopeRootDecision> RootDecisions { get; set; }
		}

		private sealed class ScopeRootDecision
		{
			public bool Tested { get; set; }
			public bool Admitted { get; set; }
			public bool AcceptanceTestsPassed { get; set; }
		}

		private static bool EvidenceFixturePassed(string evidenceText, string evidenceId)
		{
			if (string.IsNullOrEmpty(evidenceId))
				return false;

			var pattern = new Regex(@"\b" + Regex.Escape(evidenceId) + @"\b");
			foreach (string line in evidenceText.Split('\n'))
			{
				if (!pattern.IsMatch(line))
					continue;
				// Strip the fixture id before looking for the status, so ids that
				// themselves contain "pass" (e.g. Taunt_Bypassed_...) cannot satisfy
				// the PASS check on their own.
				string withoutId = line.Replace(evidenceId, string.Empty);
				if (Regex.IsMatch(withoutId, @"\bPASS\b"))
					return true;
			}
			return false;
		}

		private static AdmissionReport Failed(string reason)
		{
			return new AdmissionReport { Trusted = false, FailureReasons = new List<string> { reason } };
		}

		private static List<T> ReadJsonl<T>(string path)
		{
			var result = new List<T>();
			foreach (string line in File.ReadLines(path))
			{
				if (string.IsNullOrWhiteSpace(line))
					continue;
				result.Add(JsonConvert.DeserializeObject<T>(line));
			}
			return result;
		}

		private sealed class CatalogEntry
		{
			[JsonProperty("card_id")] public string CardId { get; set; }
			[JsonProperty("mechanics")] public List<string> Mechanics { get; set; }
			[JsonProperty("runtime_registration")] public CatalogRuntimeRegistration RuntimeRegistration { get; set; } = new CatalogRuntimeRegistration();
		}

		private sealed class CatalogRuntimeRegistration
		{
			[JsonProperty("registered")] public bool Registered { get; set; }
			[JsonProperty("effect_definition_signal")] public bool EffectDefinitionSignal { get; set; }
		}

		private sealed class CoverageEntry
		{
			[JsonProperty("card_id")] public string CardId { get; set; }
			[JsonProperty("coverage_status")] public string CoverageStatus { get; set; }
			[JsonProperty("registered")] public bool Registered { get; set; }
			[JsonProperty("tested")] public bool Tested { get; set; }
			[JsonProperty("effect_implemented")] public bool EffectImplemented { get; set; }
			[JsonProperty("ruleset_id")] public string RulesetId { get; set; }
			[JsonProperty("dependencies")] public List<string> Dependencies { get; set; }
		}

		private sealed class ClosureEntry
		{
			[JsonProperty("root_card_id")] public string RootCardId { get; set; }
			[JsonProperty("closure_status")] public string ClosureStatus { get; set; }
			[JsonProperty("generation_allowed")] public bool GenerationAllowed { get; set; }
			[JsonProperty("dependencies")] public List<string> Dependencies { get; set; }
			[JsonProperty("unknown_snapshot_dependencies")] public List<string> UnknownSnapshotDependencies { get; set; }
			[JsonProperty("unregistered_dependencies")] public List<string> UnregisteredDependencies { get; set; }
		}

		private sealed class DependencyEntry
		{
			[JsonProperty("source_card_id")] public string SourceCardId { get; set; }
			[JsonProperty("dependency_kind")] public string DependencyKind { get; set; }
		}

		private sealed class MechanicsRegistry
		{
			[JsonProperty("items")] public List<MechanicsItem> Items { get; set; }
		}

		private sealed class MechanicsItem
		{
			[JsonProperty("mechanic")] public string Mechanic { get; set; }
			[JsonProperty("status")] public string Status { get; set; }
		}
	}
}
