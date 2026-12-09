// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// subsystems B and C.
	/// Leyline: three Mage spells (MEND_500/502/504) whose cost, number of casts and power are improved for the rest of
	/// The game by other cards. Replays: the Leyline entity carries the power in TAG_SCRIPT_DATA_NUM_1 (base 4
	/// damage, 6-Cost minion, 1 less) and the additional casts in TAG_SCRIPT_DATA_NUM_2; the cost drops in hand.
	/// Animal Companion: "replace your future Animal Companions with random Beasts that cost (N) more" is a player value
	/// (replay: player tag 1780 = 4 after Tame Pet), "summon N more" another; every card that summons an Animal
	/// Companion goes through <see cref="SummonCompanion"/>.
	/// </summary>
	internal static class LeylineCompanionCardsGen
	{
		internal const GameTag LeylineDiscount = (GameTag)91101;
		internal const GameTag LeylineExtraCasts = (GameTag)91102;
		internal const GameTag LeylinePower = (GameTag)91103;
		/// <summary>Cost of the Beast that replaces an Animal Companion (0 = no replacement).</summary>
		internal const GameTag CompanionCost = (GameTag)91104;
		/// <summary>Talya Earthstrider: additional Animal Companions per summoning card.</summary>
		internal const GameTag CompanionExtra = (GameTag)91105;

		internal static readonly string[] Leylines = { "MEND_500", "MEND_502", "MEND_504" };
		internal static readonly string[] Companions = { "NEW1_034", "NEW1_033", "NEW1_032" };
		private const int CompanionBaseCost = 3;

		internal static bool IsLeyline(Card card) => Array.IndexOf(Leylines, card.Id) >= 0;

		/// <summary>The Leyline is cast 1 + extra times; <paramref name="once"/> gets its power.</summary>
		private static CardDef Leyline(int basePower, Action<Game, Controller, IEntity, int> once,
			Dictionary<PlayReq, int> playReqs = null) => new CardDef(playReqs ?? new Dictionary<PlayReq, int>(), new Power
		{
			Aura = new AdaptiveCostEffect(p => p.Controller[LeylineDiscount]),
			PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				int power = basePower + c[LeylinePower];
				int casts = 1 + c[LeylineExtraCasts];
				for (int i = 0; i < casts; i++)
					once(g, c, s, power);
			})
		});

		private static void BurstingLeyline(Game g, Controller c, IEntity s, int damage)
		{
			List<Minion> enemies = M85.EnemyMinions(c);
			if (enemies.Count == 0)
				return;   // a repeat after the board is cleared hits nothing: the excess comes only from a minion hit
			g.OnRandomHappened(enemies.Count > 1);
			Minion victim = enemies[g.Random.Next(enemies.Count)];
			int assigned = Math.Min(Math.Max(0, victim.Health), damage);
			M85.Hit(s, victim, assigned, false);
			if (damage > assigned)
				M85.Hit(s, c.Opponent.Hero, damage - assigned, false);
		}

		private static void LeylineNexus(Game g, Controller c, IEntity s, int discount)
		{
			IPlayable drawn = Generic.Draw(c);
			if (drawn != null && drawn.Zone == c.HandZone)
				Generic.AddEnchantmentBlock(g, Cards.FromId("MEND_504e"), (IPlayable)s, drawn, discount);
		}

		private static ISimpleTask AddTo(GameTag tag, int amount) =>
			new CustomTask((g, c, s, t, st) => c[tag] += amount);

		private static void RandomLeyline(Controller c, IEntity s)
		{
			Game g = c.Game;
			g.OnRandomHappened(true);
			M85.AddToHand(c, s, Cards.FromId(Leylines[g.Random.Next(Leylines.Length)]));
		}

		/// <summary>The Animal Companion a card summons now: a random one, or the replacing Beast.</summary>
		private static Card NextCompanion(Game g, Controller c)
		{
			if (c[CompanionCost] > 0)
				return M85.RandomMinionOfCost(g, c[CompanionCost], p => p.IsRace(Race.BEAST));
			g.OnRandomHappened(true);
			return Cards.FromId(Companions[g.Random.Next(Companions.Length)]);
		}

		/// <summary>Summons Animal Companions: <paramref name="fixedIds"/> (Call of the Wild) or one random, plus Talya's extra.</summary>
		internal static void SummonCompanion(Game g, Controller c, IEntity source, params string[] fixedIds)
		{
			var cards = new List<Card>();
			if (fixedIds.Length == 0)
				cards.Add(NextCompanion(g, c));
			else
				foreach (string id in fixedIds)
					cards.Add(c[CompanionCost] > 0 ? NextCompanion(g, c) : Cards.FromId(id));
			for (int i = 0; i < c[CompanionExtra]; i++)
				cards.Add(NextCompanion(g, c));
			foreach (Card card in cards)
				M85.Summon(g, c, source, card);
		}

		/// <summary>Three companions to choose from (Spiritspeaker, Roam Free): the originals, or three replacing Beasts.</summary>
		private static Card[] CompanionChoices(Game g, Controller c)
		{
			if (c[CompanionCost] == 0)
				return Companions.Select(Cards.FromId).ToArray();
			Card[] pool = M63.FormatPool(g).Where(p => p.Type == CardType.MINION && p.Cost == c[CompanionCost] &&
				p.IsRace(Race.BEAST)).ToArray();
			g.OnRandomHappened(pool.Length > 3);
			return pool.OrderBy(_ => g.Random.Next()).Take(3).ToArray();
		}

		private static ISimpleTask ReplaceCompanions(int more) => new CustomTask((g, c, s, t, st) =>
			c[CompanionCost] = (c[CompanionCost] == 0 ? CompanionBaseCost : c[CompanionCost]) + more);

		private static void ChooseCompanion(Game g, Controller c, IEntity s)
		{
			Card[] choices = CompanionChoices(g, c);
			if (choices.Length > 0 && !c.BoardZone.IsFull)
				Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, choices, null);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// ---------------- B. Leyline ----------------

			// [MEND_500] Bursting Leyline - Deal 4 damage to a random enemy minion. Excess damage hits the enemy hero.
			// ImmuneToSpellpower. Recorded legal options: REQ_MINIMUM_ENEMY_MINIONS, unplayable without an enemy minion.
			cards["MEND_500"] = Leyline(4, BurstingLeyline,
				new Dictionary<PlayReq, int> { { PlayReq.REQ_MINIMUM_ENEMY_MINIONS, 1 } });

			// [MEND_502] Crystallized Leyline - Summon a random 6-Cost minion.
			cards["MEND_502"] = Leyline(6, (g, c, s, cost) => M85.Summon(g, c, s, M85.RandomMinionOfCost(g, cost)));

			// [MEND_504] Leyline Nexus - Draw a card. It costs (1) less.
			cards["MEND_504"] = Leyline(1, LeylineNexus);
			cards["MEND_504e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true } });

			// [MEND_501] Ley Walker - Battlecry: Your Leylines cost (1) less this game. Deathrattle: Get a random Leyline.
			cards["MEND_501"] = new CardDef(new Power
			{
				PowerTask = AddTo(LeylineDiscount, 1),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => RandomLeyline(c, s))
			});

			// [MEND_503] Surge Needle - Battlecry: Your Leylines trigger an additional time this game.
			cards["MEND_503"] = new CardDef(new Power { PowerTask = AddTo(LeylineExtraCasts, 1) });

			// [MEND_506] Mystic Runesaber - Elusive. Battlecry: Increase the effects of your Leylines by 1 this game.
			cards["MEND_506"] = new CardDef(new Power { PowerTask = AddTo(LeylinePower, 1) });

			// [MEND_505] The Arcanomicon - Get all 3 Leylines. Choose an upgrade for your Leylines.
			cards["MEND_505"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (string id in Leylines)
						M85.AddToHand(c, s, Cards.FromId(id));
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.CAST,
						new[] { Cards.FromId("MEND_505t"), Cards.FromId("MEND_505t2"), Cards.FromId("MEND_505t3") }, null);
				})
			});
			// [MEND_505t] Energize - Your Leylines trigger an additional time this game.
			cards["MEND_505t"] = new CardDef(new Power { PowerTask = AddTo(LeylineExtraCasts, 1) });
			// [MEND_505t2] Unblock - Your Leylines cost (2) less this game.
			cards["MEND_505t2"] = new CardDef(new Power { PowerTask = AddTo(LeylineDiscount, 2) });
			// [MEND_505t3] Empower - Increase the effects of your Leylines by 2 this game.
			cards["MEND_505t3"] = new CardDef(new Power { PowerTask = AddTo(LeylinePower, 2) });

			// ---------------- C. Animal Companion ----------------

			// [NEW1_031] Animal Companion (and its Core reprint) - Summon a random Beast Companion.
			// The reprints keep the alias contract of UnregisteredCardsGen: the same Power instance as the source.
			cards["NEW1_031"] = new CardDef(new[] { "NEW1_032", "NEW1_033", "NEW1_034" },
				new Dictionary<PlayReq, int> { { PlayReq.REQ_NUM_MINION_SLOTS, 1 } }, new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) => SummonCompanion(g, c, s))
				});
			foreach (string alias in new[] { "CORE_NEW1_031", "VAN_NEW1_031" })
				cards[alias] = new CardDef(cards["NEW1_031"].Entourage, cards["NEW1_031"].PlayReqs, cards["NEW1_031"].Power);

			// [OG_211] Call of the Wild (and its Core reprint) - Summon all three Animal Companions.
			cards["OG_211"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => SummonCompanion(g, c, s, Companions))
			});
			cards["CORE_OG_211"] = new CardDef(cards["OG_211"].Entourage, cards["OG_211"].PlayReqs, cards["OG_211"].Power);

			// [MEND_301] Spiritspeaker - Battlecry: Choose an Animal Companion to summon.
			cards["MEND_301"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => ChooseCompanion(g, c, s)) });

			// [MEND_300] Tame Pet - Replace your future Animal Companions with random Beasts that cost (1) more. Draw a card.
			cards["MEND_300"] = new CardDef(new Power { PowerTask = ComplexTask.Create(ReplaceCompanions(1), new DrawTask()) });

			// [MEND_303] Migrating Elekk - Taunt. Battlecry: Replace your future Animal Companions with random Beasts that cost (1) more.
			cards["MEND_303"] = new CardDef(new Power { PowerTask = ReplaceCompanions(1) });

			// [MEND_307] Roam Free - Replace your future Animal Companions with random Beasts that cost (2) more. Choose one to summon.
			cards["MEND_307"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(ReplaceCompanions(2),
					new CustomTask((g, c, s, t, st) => ChooseCompanion(g, c, s)))
			});

			// [MEND_304] Talya Earthstrider - Battlecry: Your cards that summon Animal Companions summon 1 more this game.
			cards["MEND_304"] = new CardDef(new Power { PowerTask = AddTo(CompanionExtra, 1) });

			// [EDR_853] Broll Bearmantle - After you cast a spell, summon a random Animal Companion.
			cards["EDR_853"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => SummonCompanion(g, c, s))
				}
			});

			// [DMF_123] Open the Cages - Secret: When your turn starts, if you control two minions, summon an Animal Companion.
			cards["DMF_123"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p.Controller.BoardZone.GetAll().Count(m => !(m is Location)) >= 2),
					SingleTask = ComplexTask.Secret(new CustomTask((g, c, s, t, st) => SummonCompanion(g, c, s)))
				}
			});
		}
	}
}
