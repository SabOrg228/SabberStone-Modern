// SPDX-License-Identifier: AGPL-3.0-or-later

// normalized Assemble half compiler.
// Source cards are private metadata; generated identity/registration belongs to the caller.

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Auras;
using SabberStoneCore.CardSets.Standard;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.Actions
{
	internal enum AssembleCompileStatus
	{
		Supported,
		InvalidInput,
		UnknownSourcePower,
		UnsupportedHalfGrammar,
		UnsupportedAura
	}

	internal sealed class AssembleCompileResult
	{
		internal AssembleCompileStatus Status { get; set; }
		internal Card Card { get; set; }
		internal Power Power { get; set; }
		internal string Reason { get; set; }
		internal bool Supported => Status == AssembleCompileStatus.Supported;

		internal static AssembleCompileResult Failure(AssembleCompileStatus status, string reason)
		{
			return new AssembleCompileResult { Status = status, Reason = reason };
		}
	}

	/// <summary>
	/// Composes Assemble text and existing source Power slots. Missing runtime
	/// semantics are rejected explicitly; no vanilla/stub effect is emitted.
	/// </summary>
	internal static class AssembleHalfCompiler
	{
		private sealed class Keyword
		{
			internal Keyword(GameTag tag, params string[] names) { Tag = tag; Names = names; }
			internal GameTag Tag { get; }
			internal string[] Names { get; }
		}

		private static readonly Keyword[] Keywords =
		{
			new Keyword(GameTag.TAUNT, "taunt"),
			new Keyword(GameTag.CHARGE, "charge"),
			new Keyword(GameTag.STEALTH, "stealth"),
			new Keyword(GameTag.POISONOUS, "poisonous"),
			new Keyword(GameTag.DIVINE_SHIELD, "divine shield"),
			new Keyword(GameTag.WINDFURY, "windfury"),
			new Keyword(GameTag.LIFESTEAL, "lifesteal"),
			new Keyword(GameTag.ECHO, "echo"),
			new Keyword(GameTag.RUSH, "rush"),
			new Keyword(GameTag.CANT_BE_TARGETED_BY_SPELLS, "can't be targeted by spells", "cannot be targeted by spells"),
			new Keyword(GameTag.CANT_ATTACK, "can't attack", "cannot attack"),
			new Keyword(GameTag.FREEZE, "freeze"),
			new Keyword(GameTag.REBORN, "reborn"),
			new Keyword(GameTag.ELUSIVE, "elusive"),
			new Keyword(GameTag.OUTCAST, "outcast"),
			new Keyword(GameTag.PREPARE, "prepare"),
			new Keyword(GameTag.KINDRED, "kindred"),
			new Keyword(GameTag.TRADEABLE, "tradeable"),
			new Keyword(GameTag.DREDGE, "dredge"),
			new Keyword(GameTag.SPELLPOWER, "spell damage"),
			new Keyword(GameTag.DORMANT, "dormant"),
			new Keyword(GameTag.TEMPORARY, "temporary"),
			new Keyword(GameTag.COLOSSAL, "colossal")
		};

		private static readonly GameTag[] RuntimeMarkerTags =
		{
			GameTag.BATTLECRY, GameTag.DEATHRATTLE, GameTag.OVERKILL
		};

		private static readonly string[] RuntimeWords =
		{
			"battlecry:", "deathrattle:", "after ", "whenever ", "at the start", "at the end",
			"when ", "frenzy", "combo:", "overkill", "deal ", "draw ", "discover", "summon", "destroy", "silence",
			"give ", "gain ", "restore ", "add ", "reduce ", "increase ", "copy ", "transform",
			"freeze ", "shuffle ", "replace ", "discard", "equip", "cast ", "steal ", "attack"
		};

		internal static string First(Card source) => AssembleTemplates.First(source);
		internal static string Second(Card source) => AssembleTemplates.Second(source);

		internal static Card Compose(Card primary, Card firstSource, Card secondSource)
		{
			AssembleCompileResult result = TryCompose(primary, firstSource, secondSource);
			if (!result.Supported)
				throw new InvalidOperationException($"Assemble composition rejected: {result.Reason}");
			return result.Card;
		}

		internal static Power ComposePower(Card primary, Card firstSource, Card secondSource)
		{
			AssembleCompileResult result = TryCompose(primary, firstSource, secondSource);
			if (!result.Supported)
				throw new InvalidOperationException($"Assemble Power rejected: {result.Reason}");
			return result.Power;
		}

		internal static AssembleCompileResult TryCompose(Card primary, Card firstSource, Card secondSource)
		{
			if (primary == null || firstSource == null || secondSource == null)
				return AssembleCompileResult.Failure(AssembleCompileStatus.InvalidInput, "primary and both source cards are required");

			string first = First(firstSource);
			string second = Second(secondSource);
			Power firstPower = AssembleHalfEffects.ResolvePower(firstSource);
			Power secondPower = AssembleHalfEffects.ResolvePower(secondSource);
			// "Whenever (this / a friendly minion) attacks, <attack a random enemy>" re-enters the same
			// attack trigger and overflows the stack.  Reject the recipe
			// instead of generating a card that cannot resolve; the engine stays strict.  Checking the
			// trigger type also catches shells that name another subject ("friendly Stealthed minion").
			TriggerType? shell = firstPower?.Trigger?.Type;
			// A source composed with itself reproduces the native card, which is always valid even
			// when its trigger names the same event; only a cross-donor recipe can create a new loop.
			bool selfTriggering = !ReferenceEquals(firstSource, secondSource) &&
				(RepeatsOwnEvent(shell, second) || (HasOwnAttackTrigger(first) && ForcesOwnAttack(second)));
			if (selfTriggering)
				return AssembleCompileResult.Failure(AssembleCompileStatus.UnsupportedHalfGrammar,
					$"{firstSource.Id}+{secondSource.Id} would re-trigger its own event");
			Power output = new Power { InfoCardId = primary.Id };
			AssembleCompileResult powerResult = ComposePowerSlots(firstSource, secondSource, first, second, firstPower, secondPower, output);
			if (!powerResult.Supported)
				return powerResult;
			if (output.Aura == null)
				output.Aura = AssembleHalfEffects.TopAura(first);

			if (HasAuraText(first))
			{
				if (output.Aura == null)
				{
					if (firstPower == null)
						return AssembleCompileResult.Failure(AssembleCompileStatus.UnknownSourcePower, $"{firstSource.Id} has aura grammar but no source Power");
					if (firstPower.Aura == null)
						return AssembleCompileResult.Failure(AssembleCompileStatus.UnsupportedAura, $"{firstSource.Id} has aura grammar but no native Aura");
					output.Aura = firstPower.Aura;
				}
			}
			if (HasAuraText(second))
			{
				if (secondPower == null)
					return AssembleCompileResult.Failure(AssembleCompileStatus.UnknownSourcePower, $"{secondSource.Id} has aura grammar but no source Power");
				if (secondPower.Aura == null)
					return AssembleCompileResult.Failure(AssembleCompileStatus.UnsupportedAura, $"{secondSource.Id} has aura grammar but no native Aura");
				if (output.Aura == null)
					output.Aura = secondPower.Aura;
			}

			Card composed = BuildCard(primary, firstSource, secondSource, first, second, output);
			return new AssembleCompileResult
			{
				Status = AssembleCompileStatus.Supported,
				Card = composed,
				Power = output,
				Reason = "normalized shell/effect composition"
			};
		}

		private static AssembleCompileResult ComposePowerSlots(Card firstSource, Card secondSource,
			string first, string second, Power firstPower, Power secondPower, Power output)
		{
			bool battlecry = IsHeader(first, "battlecry");
			bool deathrattle = IsHeader(first, "deathrattle");
			bool combo = IsHeader(first, "combo");
			bool kindred = IsHeader(first, "kindred");
			bool outcast = IsHeader(first, "outcast");
			bool triggered = IsTriggeredHalf(first) && !battlecry && !deathrattle && !combo;
			AssembleTopSpec spec = AssembleTopSpecs.Find(first);
			ISimpleTask effect = BottomEffect(secondSource, secondPower, second);
			bool ownsActionInTop = spec != null && (spec.Battlecry != null || spec.Deathrattle != null ||
				spec.Combo != null || spec.Trigger != null);
			if (effect == null && NeedsRuntimeEffect(second))
				return MissingEffect(secondSource, secondPower);

			if (triggered)
			{
				if (firstPower == null || firstPower.Trigger == null)
					return AssembleCompileResult.Failure(AssembleCompileStatus.UnknownSourcePower, $"{firstSource.Id} has trigger grammar but no native Trigger");
				// The shell (event, source, condition) comes from the top donor; its own SingleTask is
				// the donor's bottom half and is never run, only the replacement effect is.
				ISimpleTask task = spec?.Trigger != null ? spec.Trigger(effect) : effect;
				output.Trigger = CopyTrigger(firstPower.Trigger, PickOffTurn(AssembleHalfEffects.WrapKindred(first, task)));
				CopyAncillarySlots(output, firstPower, secondPower, first, second);
				return Success();
			}

			bool plain = !battlecry && !deathrattle && !combo;
			if (battlecry || plain || kindred || outcast || spec?.Battlecry != null)
			{
				ISimpleTask task = spec?.Battlecry != null ? spec.Battlecry(effect) : AssembleHalfEffects.WrapKindred(first, effect);
				if (outcast && spec?.Battlecry == null && task != null)
					task = AssembleHalfEffects.WrapOutcast(task);
				if (task == null && (NeedsRuntimeEffect(first) || NeedsRuntimeEffect(second)) && !ownsActionInTop)
					return MissingEffect(firstSource, firstPower);
				output.PowerTask = task;
			}
			if (deathrattle || spec?.Deathrattle != null)
				output.DeathrattleTask = PickOffTurn(spec?.Deathrattle != null ? spec.Deathrattle(effect) : effect);
			if (combo || spec?.Combo != null)
				output.ComboTask = spec?.Combo != null ? spec.Combo(effect) : effect;
			CopyAncillarySlots(output, firstPower, secondPower, first, second);
			return Success();
		}

		/// <summary>
		/// Only the current player answers a choice in the engine. A Deathrattle or trigger of a composed minion
		/// can open a Discover on the opponent's turn, so it is picked at random there (as AutoPick, 
		/// Battle Vicar; Regression: ).
		/// </summary>
		private static ISimpleTask PickOffTurn(ISimpleTask task)
		{
			if (task == null) return null;
			return new CustomTask((g, c, s, t, st) =>
			{
				task.Process(g, c, s, t, st);
				while (g.CurrentPlayer != c && c.Choice != null)
					Generic.ChoicePick(c, g, c.Choice.Choices.Choose(g.Random));
			});
		}

		/// <summary>
		/// The replacement effect of a source's bottom half. A source whose top is irregular keeps its
		/// condition or embedded action inside one registered task, so its bottom is rebuilt from text;
		/// every other source contributes the task of the slot its header names.
		/// </summary>
		private static ISimpleTask BottomEffect(Card source, Power power, string text)
		{
			ISimpleTask synthesized = null;
			// A header that only raises a flag (Assimilating Ooze) leaves its effect in the source's Trigger.
			bool effectInTrigger = power?.Trigger != null && (Has(First(source), "battlecry") || Has(First(source), "deathrattle"));
			if (effectInTrigger || AssembleTopSpecs.Find(First(source)) != null)
			{
				synthesized = AssembleHalfEffects.Bottom(source);
				if (synthesized != null) return synthesized;
			}
			ISimpleTask native = SelectEffect(power, text, HasEvent(text, "battlecry"), HasEvent(text, "deathrattle"));
			return native ?? synthesized ?? AssembleHalfEffects.Bottom(source);
		}

		private static AssembleCompileResult MissingEffect(Card source, Power power)
		{
			return AssembleCompileResult.Failure(
				power == null ? AssembleCompileStatus.UnknownSourcePower : AssembleCompileStatus.UnsupportedHalfGrammar,
				$"{source.Id} has executable half text without a usable native task");
		}

		private static void CopyAncillarySlots(Power output, Power first, Power second, string firstText, string secondText)
		{
			string text = firstText + " " + secondText;
			if (Has(text, "combo") && (first?.ComboTask != null || second?.ComboTask != null))
				output.ComboTask = first?.ComboTask ?? second.ComboTask;
			if (Has(text, "overkill") && (first?.OverkillTask != null || second?.OverkillTask != null))
				output.OverkillTask = first?.OverkillTask ?? second.OverkillTask;
			if (Has(text, "top of your deck") && (first?.TopdeckTask != null || second?.TopdeckTask != null))
				output.TopdeckTask = first?.TopdeckTask ?? second.TopdeckTask;
			if (output.Enchant == null)
				output.Enchant = second?.Enchant ?? first?.Enchant;
			if (output.TargetingCondition == null)
				output.TargetingCondition = first?.TargetingCondition ?? second?.TargetingCondition;
		}

		private static ISimpleTask SelectEffect(Power power, string text, bool battlecry, bool deathrattle)
		{
			if (power == null) return null;
			if (deathrattle) return power.DeathrattleTask ?? power.Trigger?.SingleTask ?? power.PowerTask;
			if (battlecry) return power.PowerTask ?? power.Trigger?.SingleTask ?? power.DeathrattleTask;
			if (IsTriggeredHalf(text)) return power.Trigger?.SingleTask ?? power.PowerTask ?? power.DeathrattleTask;
			return power.PowerTask ?? power.DeathrattleTask ?? power.Trigger?.SingleTask ?? power.ComboTask;
		}

		private static ISimpleTask Combine(ISimpleTask first, ISimpleTask second)
		{
			if (first == null) return second;
			if (second == null || ReferenceEquals(first, second)) return first;
			return ComplexTask.Create(first, second);
		}

		private static Trigger CopyTrigger(Trigger source, ISimpleTask task)
		{
			return new Trigger(source.Type)
			{
				TriggerActivation = source.TriggerActivation,
				TriggerSource = source.TriggerSource,
				SingleTask = task,
				Condition = source.Condition,
				OwnerCondition = source.OwnerCondition,
				EitherTurn = source.EitherTurn,
				FastExecution = source.FastExecution,
				RemoveAfterTriggered = source.RemoveAfterTriggered,
				Validated = source.Validated,
				IsAncillaryTrigger = source.IsAncillaryTrigger
			};
		}

		private static Card BuildCard(Card primary, Card firstSource, Card secondSource,
			string first, string second, Power power)
		{
			string text = first + "&" + second;
			var tags = new Dictionary<GameTag, int>(primary.Tags);
			foreach (GameTag marker in RuntimeMarkerTags) tags.Remove(marker);
			tags.Remove(GameTag.COMBO);
			foreach (Keyword keyword in Keywords) tags.Remove(keyword.Tag);
			foreach (Keyword keyword in Keywords)
			{
				// Keywords are a property of the top half.  Searching the bottom
				// prose would turn "summon a Taunt minion" into a Taunt host.
				if (!ContainsAny(first, keyword.Names)) continue;
				Card donor = firstSource;
				int value = donor[keyword.Tag];
				if (value <= 0) value = 1;
				tags[keyword.Tag] = value;
			}
			if (IsHeader(first, "battlecry")) tags[GameTag.BATTLECRY] = 1;
			if (IsHeader(first, "deathrattle")) tags[GameTag.DEATHRATTLE] = 1;
			if (IsHeader(first, "combo")) tags[GameTag.COMBO] = 1;
			if (IsHeader(first, "overkill")) tags[GameTag.OVERKILL] = 1;

			var cardTags = tags.Select(pair => new Tag(pair.Key, pair.Value)).ToList();
			cardTags.Add(new Tag(GameTag.CARDNAME, primary.Name ?? primary.Id));
			cardTags.Add(new Tag(GameTag.CARDTEXT, text));
			var refs = primary.RefTags.Select(pair => new Tag(pair.Key, pair.Value)).ToArray();
			Dictionary<PlayReq, int> requirements = AssembleHalfEffects.ComposePlayRequirements(
				first, second, secondSource);
			var result = new Card(primary.Id, primary.AssetId, cardTags.ToArray(),
				requirements,
				primary.Entourage == null ? new string[0] : (string[])primary.Entourage.Clone(), refs);
			// Card's constructor appends its spell-damage sentinel to text containing
			// '$'.  Assemble keeps the native two-half body verbatim; the gameplay
			// flag is already reconstructed from the primary tags/text.
			result.Text = text;
			result.Power = power;
			result.Implemented = true;
			// Colossal is a top-half shell mechanic: the assembled body keeps the
			// primary stats/name, while appendage identities come from the top source.
			if (firstSource.HasColossal || firstSource.ColossalAppendages.Count > 0)
			{
				// The private template lists no appendages: they live on the registered card.
				List<string> limbs = firstSource.ColossalAppendages;
				if (limbs.Count == 0)
				{
					try { limbs = Cards.FromId(firstSource.Id).ColossalAppendages; }
					catch (KeyNotFoundException) { }
				}
				result.ColossalAppendages = new List<string>(limbs);
			}
			return result;
		}

		private static readonly System.Text.RegularExpressions.Regex HeaderList = new System.Text.RegularExpressions.Regex(
			@"(?:(?:battlecry|deathrattle|combo|outcast|kindred|overkill|frenzy|spellburst|inspire)(?:\s*,\s*|\s+and\s+|,\s*and\s+)?)+:",
			System.Text.RegularExpressions.RegexOptions.IgnoreCase);

		/// <summary>
		/// True when the word is an activation header of the top half ("Battlecry and Deathrattle:"), not a
		/// word of prose such as "After you play a Combo card,".
		/// </summary>
		internal static bool IsHeader(string top, string word)
		{
			if (string.IsNullOrEmpty(top)) return false;
			string clean = System.Text.RegularExpressions.Regex.Replace(top, "<[^>]+>", string.Empty);
			foreach (System.Text.RegularExpressions.Match match in HeaderList.Matches(clean))
				if (match.Value.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) return true;
			return false;
		}

		private static bool HasAuraText(string text)
		{
			return Has(text, "while this") || Has(text, "your minions have") ||
				Has(text, "adjacent minions have") || Has(text, "your hero is immune") ||
				Has(text, "costs (1) less for each minion that died this turn");
		}

		private static bool IsTriggeredHalf(string text)
		{
			return Has(text, "after ") || Has(text, "whenever ") || Has(text, "at the start") ||
				Has(text, "at the end") || Has(text, "when ") || Has(text, "frenzy") || Has(text, "the first time");
		}

		private static bool NeedsRuntimeEffect(string text)
		{
			return RuntimeWords.Any(word => Has(text, word));
		}

		private static bool ContainsAny(string text, IEnumerable<string> needles)
		{
			return needles.Any(needle => Has(text, needle));
		}

		private static bool Has(string text, string needle)
		{
			return !string.IsNullOrEmpty(text) && text.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
		}

		private static bool HasOwnAttackTrigger(string text)
		{
			string value = Flatten(text);
			return value.IndexOf("this attacks", StringComparison.OrdinalIgnoreCase) >= 0 ||
				value.IndexOf("this minion attacks", StringComparison.OrdinalIgnoreCase) >= 0 ||
				value.IndexOf("it attacks", StringComparison.OrdinalIgnoreCase) >= 0;
		}

		/// <summary>
		/// True when the bottom half reproduces the top half's trigger event on its own source, so the
		/// composed card would re-enter its trigger forever (attack, area damage, hand entry by Discover).
		/// Such recipes are rejected instead of being offered.
		/// </summary>
		private static bool RepeatsOwnEvent(TriggerType? shell, string second)
		{
			if (shell == null)
				return false;
			switch (shell.Value)
			{
				case TriggerType.ATTACK:
				case TriggerType.AFTER_ATTACK:
					return ForcesOwnAttack(second);
				case TriggerType.TAKE_DAMAGE:
				case TriggerType.DEAL_DAMAGE:
				case TriggerType.PREDAMAGE:
					// Damage that reaches every minion hits the trigger's own source again.
					return Has(second, "damage") &&
						(Has(second, "all minions") || Has(second, "all characters") || Has(second, "all other"));
				case TriggerType.ZONE:
					// A Discover adds its pick to the hand without the shell's DISPLAYED_CREATOR mark,
					// so a hand-entry shell cannot exclude it and the trigger re-enters forever.
					return Has(second, "discover");
				default:
					return false;
			}
		}

		// Bottom halves this compiles into RandomAttack/RandomAttackMany.  A new wording must be added
		// here; otherwise the guard misses it and the composition loops at runtime.
		private static bool ForcesOwnAttack(string text)
		{
			string value = Flatten(text).ToLowerInvariant();
			return value.StartsWith("attack ", StringComparison.Ordinal) ||
				value.Contains("attack a random enemy") ||
				value.Contains("attack two random enemy") ||
				value.Contains("attack the lowest health enemy");
		}

		private static string Flatten(string text) =>
			string.IsNullOrEmpty(text)
				? string.Empty
				: System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim();

		private static bool HasEvent(string text, string eventName)
		{
			if (string.IsNullOrEmpty(text)) return false;
			string value = text.Replace(" ", string.Empty);
			return value.IndexOf(eventName + ":", StringComparison.OrdinalIgnoreCase) >= 0 ||
				value.IndexOf(eventName + "and", StringComparison.OrdinalIgnoreCase) >= 0 ||
				value.IndexOf("and" + eventName, StringComparison.OrdinalIgnoreCase) >= 0;
		}

		private static AssembleCompileResult Success()
		{
			return new AssembleCompileResult { Status = AssembleCompileStatus.Supported };
		}
	}
}
