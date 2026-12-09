// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using M = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Kindred cards (Diabolus Rex, Crater Experiment, Volcanic Thrasher,
	/// Conjured Bookkeeper, Whirling Stormdrake, Dread Raptor, Windpeak Wyrm, Gravedawn Sunbloom).
	/// Kindred is checked when the card is played (or, for a cost, while it is in hand).
	/// </summary>
	internal static class TheLostCityKindredCardsGen
	{
		private static int Kindred(Controller c, IEntity source) => M.KindredCount(c, ((IPlayable)source).Card);

		private static ISimpleTask IfKindred(ISimpleTask task) => new CustomTask((g, c, s, t, st) =>
		{
			int count = Kindred(c, s);
			for (int i = 0; i < count; i++)
				task.Process(g, c, s, t, st);
		});

		private static IPlayable DrawRandom(Game g, Controller c, System.Func<IPlayable, bool> filter)
		{
			IPlayable[] pool = c.DeckZone.Where(filter).ToArray();
			if (pool.Length == 0)
				return null;
			g.OnRandomHappened(true);
			IPlayable drawn = Generic.Draw(c, pool[g.Random.Next(pool.Length)]);
			return drawn?.Zone == c.HandZone ? drawn : null;
		}

		private static AdaptiveCostEffect KindredDiscount(int amount) =>
			new AdaptiveCostEffect(p => M.KindredActive(p.Controller, p.Card) ? amount : 0);

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [DINO_138] Diabolus Rex - Kindred: Deal 6 damage to your opponent's left and right-most minions.
			cards["DINO_138"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int count = Kindred(c, s);
					for (int i = 0; i < count; i++)
					{
						List<Minion> enemies = c.Opponent.BoardZone.Where(m => !m.Untouchable).ToList();
						if (enemies.Count == 0)
							return;
						foreach (Minion m in new[] { enemies.First(), enemies.Last() }.Distinct())
							Generic.DamageCharFunc.Invoke((IPlayable)s, m, 6, false);
					}
				})
			});

			// [DINO_435] Crater Experiment (All types) - Kindred: Summon a copy of this.
			cards["DINO_435"] = new CardDef(new Power { PowerTask = IfKindred(new SummonCopyTask(EntityType.SOURCE)) });

			// [TLC_223] Volcanic Thrasher - Battlecry: Draw a Fire spell. Kindred: Give it Spell Damage +2.
			cards["TLC_223"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = DrawRandom(g, c, p => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == 2);
					if (drawn != null)
					{
						int count = Kindred(c, s);
						for (int i = 0; i < count; i++)
							Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_223e"), (IPlayable)s, drawn);
					}
				})
			});
			cards["TLC_223e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(M.OwnSpellDamage, EffectOperator.ADD, 2))
			});

			// [TLC_226] Conjured Bookkeeper - Deathrattle: Draw a spell. Kindred: Summon a copy of this.
			cards["TLC_226"] = new CardDef(new Power
			{
				PowerTask = IfKindred(new SummonCopyTask(EntityType.SOURCE)),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					DrawRandom(g, c, p => p.Card.Type == CardType.SPELL))
			});

			// [TLC_243] Whirling Stormdrake - Rush, Windfury. Kindred: Gain Immune this turn.
			cards["TLC_243"] = new CardDef(new Power { PowerTask = IfKindred(new AddEnchantmentTask("TLC_243e", EntityType.SOURCE)) });
			cards["TLC_243e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } });

			// [TLC_432] Dread Raptor - Battlecry: Draw a Deathrattle minion that costs (3) or less. Kindred: It costs (0).
			cards["TLC_432"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = DrawRandom(g, c, p =>
						p.Card.Type == CardType.MINION && p.Card.Deathrattle && p.Cost <= 3);
					if (drawn != null)
					{
						int count = Kindred(c, s);
						for (int i = 0; i < count; i++)
							Effects.SetCost(0).ApplyTo(drawn);
					}
				})
			});

			// [TLC_600] Windpeak Wyrm - Battlecry: Deal 5 damage and gain 5 Armor. Kindred: Costs (2) less.
			// Replays: the damage is targeted (the enemy hero). Snapshot 251952 had (3) less.
			cards["TLC_600"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				Aura = KindredDiscount(2),
				PowerTask = ComplexTask.Create(
					new DamageTask(5, EntityType.TARGET),
					new ArmorTask(5))
			});

			// [TLC_816] Gravedawn Sunbloom - Draw 2 cards. Kindred: This costs (2) less.
			cards["TLC_816"] = new CardDef(new Power
			{
				Aura = KindredDiscount(2),
				PowerTask = new DrawTask(2)
			});
		}
	}
}
