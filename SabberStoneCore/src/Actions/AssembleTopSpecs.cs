// SPDX-License-Identifier: AGPL-3.0-or-later

// explicit top halves of Assemble sources.
//
// A top half is the shell of a card: keywords, the activation (Battlecry, Deathrattle, Combo,
// Kindred or a trigger) and everything printed before the "&" separator, including conditions
// ("If you're holding a Dragon,") and embedded actions ("Draw a minion."). The bottom half is
// only the effect. Registered cards carry the two halves inside one monolithic task, so the
// irregular tops are written out here; a top that has no entry is a plain activation header and
// the compiler uses the source Power's slot as it is.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using SabberStoneCore.CardSets.Standard;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.Actions
{
	/// <summary>How a top half wraps the bottom effect, one wrapper per activation slot it owns.</summary>
	internal sealed class AssembleTopSpec
	{
		internal Func<ISimpleTask, ISimpleTask> Battlecry { get; set; }
		internal Func<ISimpleTask, ISimpleTask> Deathrattle { get; set; }
		internal Func<ISimpleTask, ISimpleTask> Combo { get; set; }
		internal Func<ISimpleTask, ISimpleTask> Trigger { get; set; }
	}

	internal static class AssembleTopSpecs
	{
		/// <summary>Engine-only tag on the assembled minion: turn of the last once-per-turn trigger.</summary>
		private const GameTag OncePerTurnMark = (GameTag)91401;

		private static readonly Regex KeywordTokens = new Regex(
			@"\b(taunt|rush|charge|stealth|reborn|elusive|lifesteal|poisonous|divine shield|windfury|tradeable|prepare|echo|" +
			@"spell damage \+\d+|colossal \+\d+)\b[,.]?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

		/// <summary>Top text without HTML, markers and keyword tokens, lower case.</summary>
		internal static string Key(string top)
		{
			string text = Regex.Replace(top ?? string.Empty, "<[^>]+>", string.Empty)
				.Replace("[x]", string.Empty);
			int marker = text.IndexOf("~GAMEPLAY", StringComparison.Ordinal);
			if (marker >= 0) text = text.Substring(0, marker);
			text = KeywordTokens.Replace(text, " ");
			return Regex.Replace(text, @"\s+", " ").Trim().ToLowerInvariant();
		}

		internal static AssembleTopSpec Find(string top) =>
			Specs.TryGetValue(Key(top), out AssembleTopSpec spec) ? spec : null;

		// ---- helpers -------------------------------------------------------------------------

		private static void Run(ISimpleTask task, Game g, Controller c, IEntity s, IPlayable t, TaskStack st)
		{
			if (task == null) return;
			task.State = TaskState.READY;
			task.Process(g, c, s, t, st);
		}

		private static ISimpleTask When(Func<Game, Controller, IEntity, bool> condition, ISimpleTask effect) =>
			new CustomTask((g, c, s, t, st) =>
			{
				if (condition(g, c, s)) Run(effect, g, c, s, t, st);
			});

		private static Func<ISimpleTask, ISimpleTask> If(Func<Game, Controller, IEntity, bool> condition) =>
			effect => When(condition, effect);

		/// <summary>A top that performs its own action first and then lets the bottom half follow.</summary>
		private static Func<ISimpleTask, ISimpleTask> Then(ISimpleTask action) =>
			effect => new CustomTask((g, c, s, t, st) =>
			{
				Run(action, g, c, s, t, st);
				Run(effect, g, c, s, t, st);
			});

		/// <summary>A top that fully replaces the slot with its own action: the bottom half belongs to another slot.</summary>
		private static Func<ISimpleTask, ISimpleTask> Only(ISimpleTask action) => effect => action;

		/// <summary>Damage to the chosen minion, then the bottom half when it did (or did not) die. No target, no effect.</summary>
		private static Func<ISimpleTask, ISimpleTask> HitThen(int amount, bool whenItDies) => effect =>
			new CustomTask((g, c, s, t, st) =>
			{
				if (!(t is Minion victim)) return;
				victim.TakeDamage((IPlayable)s, amount);
				bool dead = victim.IsDead || victim.ToBeDestroyed;
				if (dead == whenItDies) Run(effect, g, c, s, t, st);
			});

		private static bool HoldsSchool(Controller c, int school) =>
			c.HandZone.Any(p => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == school);

		private static bool IsMinionCard(IPlayable p) => p != null && p.Card.Type == CardType.MINION;

		private static ISimpleTask DrawCards(int count, Action<IReadOnlyList<IPlayable>, Game, Controller, IEntity, IPlayable, TaskStack> after) =>
			new CustomTask((g, c, s, t, st) =>
			{
				var drawn = new List<IPlayable>();
				for (int i = 0; i < count; i++)
				{
					IPlayable card = Generic.Draw(c);
					drawn.Add(card);
				}
				after(drawn, g, c, s, t, st);
			});

		private static ISimpleTask AddRandomMinionOfCost(int cost) => new CustomTask((g, c, s, t, st) =>
			GoldwingMinionsCardsGen.AddToHand(c, s,
				GoldwingMinionsCardsGen.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == cost)));

		private static ISimpleTask DiscoverFrom(Func<Card, bool> filter) =>
			GoldwingMinionsCardsGen.Discover(filter);

		private static readonly ISimpleTask DrawSpell = ComplexTask.DrawFromDeck(1, SelfCondition.IsSpell);
		private static readonly ISimpleTask DrawMinion = ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion);

		private static AssembleTopSpec Battlecry(Func<ISimpleTask, ISimpleTask> wrap) =>
			new AssembleTopSpec { Battlecry = wrap };

		private static AssembleTopSpec Deathrattle(Func<ISimpleTask, ISimpleTask> wrap) =>
			new AssembleTopSpec { Deathrattle = wrap };

		// ---- the table -----------------------------------------------------------------------

		private static readonly Dictionary<string, AssembleTopSpec> Specs = new Dictionary<string, AssembleTopSpec>
		{
			// Conditions that gate the bottom half.
			["battlecry: if you've restored health this turn,"] =
				Battlecry(If((g, c, s) => c.AmountHeroHealedThisTurn > 0)),
			["battlecry: if you control another mech,"] =
				Battlecry(If((g, c, s) => c.BoardZone.Any(m => !ReferenceEquals(m, s) && m.IsRace(Race.MECHANICAL)))),
			["battlecry: if you're holding a shadow spell,"] =
				Battlecry(If((g, c, s) => HoldsSchool(c, 6))),
			["battlecry: if you're holding a dragon,"] =
				Battlecry(If((g, c, s) => GoldwingMinionsCardsGen.Holding(c, Race.DRAGON))),
			["battlecry: if you're holding a minion with a dark gift,"] =
				Battlecry(If((g, c, s) => c.HandZone.Any(p => IsMinionCard(p) && p[GameTag.HAS_DARK_GIFT] == 1))),
			["battlecry: if you're holding a spell that costs (5) or more,"] =
				Battlecry(If((g, c, s) => c.HandZone.Any(p => p.Card.Type == CardType.SPELL && p.Cost >= 5))),
			["battlecry: if your hero took damage this turn,"] =
				Battlecry(If((g, c, s) => c.Hero.DamageTakenThisTurn > 0)),
			["battlecry: if this costs (3) or less,"] =
				Battlecry(If((g, c, s) => s is IPlayable p && p.Cost <= 3)),
			["battlecry: if you control an aura,"] =
				Battlecry(If((g, c, s) => c.BoardZone.Any(m => m.OngoingEffect != null))),
			["battlecry: if you dealt damage with a spell this turn,"] =
				Battlecry(If((g, c, s) => CataclysmMechanics.SpellDamageThisTurn(c) > 0)),
			["battlecry: if you've cast a nature spell while holding this,"] =
				Battlecry(If((g, c, s) => s is IPlayable p && CardEventCounters.PlayedWhileHeld(p,
					card => card.Type == CardType.SPELL && card[GameTag.SPELL_SCHOOL] == CardEventCounters.NatureSpellSchool))),
			["battlecry: spend a corpse to"] =
				Battlecry(If((g, c, s) => c.TrySpendCorpses(1))),
			["deathrattle: if your deck has no neutral cards,"] =
				Deathrattle(If((g, c, s) => !c.DeckZone.Any(p => p.Card.Class == CardClass.NEUTRAL))),

			// Triggers whose activation rule lives in the effect of the registered card.
			["the first time you deal damage with a spell each turn,"] = new AssembleTopSpec
			{
				Trigger = effect => new CustomTask((g, c, s, t, st) =>
				{
					if (s[OncePerTurnMark] == g.Turn) return;
					s[OncePerTurnMark] = g.Turn;
					Run(effect, g, c, s, t, st);
				})
			},
			["at the end of your turn, if this didn't attack,"] = new AssembleTopSpec
			{
				Trigger = If((g, c, s) => s is Minion m && m.NumAttacksThisTurn == 0)
			},

			// Embedded actions printed in the top half.
			["battlecry: draw a minion."] = Battlecry(Then(DrawMinion)),
			["battlecry: draw two cards. for each that isn't a minion,"] = Battlecry(effect =>
				DrawCards(2, (drawn, g, c, s, t, st) =>
				{
					foreach (IPlayable card in drawn)
						if (card != null && card.Card.Type != CardType.MINION) Run(effect, g, c, s, t, st);
				})),
			["battlecry: draw 2 cards. if they're both minions,"] = Battlecry(effect =>
				DrawCards(2, (drawn, g, c, s, t, st) =>
				{
					if (drawn.All(IsMinionCard)) Run(effect, g, c, s, t, st);
				})),
			["battlecry: reveal a spell in your deck. if it costs (5) or more,"] = Battlecry(effect =>
				new CustomTask((g, c, s, t, st) =>
				{
					IPlayable[] spells = c.DeckZone.Where(p => p.Card.Type == CardType.SPELL).ToArray();
					if (spells.Length == 0) return;
					g.OnRandomHappened(spells.Length > 1);
					if (spells[g.Random.Next(spells.Length)].Card.Cost >= 5) Run(effect, g, c, s, t, st);
				})),
			["battlecry: deal 6 damage to a minion. if it survives,"] = Battlecry(HitThen(6, whenItDies: false)),
			["battlecry: deal 2 damage to an enemy minion. if it dies,"] = Battlecry(HitThen(2, whenItDies: true)),
			["battlecry: summon two copies of this. deathrattle:"] = new AssembleTopSpec
			{
				Battlecry = Only(new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT).Process(g, c, s, t, st);
				})),
				Deathrattle = effect => effect
			},
			["battlecry: get a random 1-cost minion. deathrattle:"] = new AssembleTopSpec
			{
				Battlecry = Only(AddRandomMinionOfCost(1)),
				Deathrattle = effect => effect
			},
			["deathrattle: summon two random 1-cost minions."] = Deathrattle(Then(
				new CustomTask((g, c, s, t, st) =>
				{
					// Independent summons permit duplicates and resolve each summon before the next roll.
					for (int i = 0; i < 2; i++)
						GoldwingMinionsCardsGen.Summon(g, c, s,
							GoldwingMinionsCardsGen.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 1));
				}))),
			["deathrattle: restore #6 health to your hero."] = Deathrattle(Then(new HealTask(6, EntityType.HERO))),
			["deathrattle: draw a spell. kindred:"] = new AssembleTopSpec
			{
				Deathrattle = Only(DrawSpell),
				Battlecry = effect => new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable p)
					{
						int count = EmeraldDreamMechanics.KindredCount(c, p.Card);
						for (int i = 0; i < count; i++)
							Run(effect, g, c, s, t, st);
					}
				})
			},
			["battlecry: discover a 5-cost card."] = Battlecry(Then(DiscoverFrom(card => card.Cost == 5))),
			["battlecry: discover a fel spell."] = Battlecry(Then(DiscoverFrom(
				card => card.Type == CardType.SPELL && card[GameTag.SPELL_SCHOOL] == 7))),
		};
	}
}
