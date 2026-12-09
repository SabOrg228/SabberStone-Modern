// SPDX-License-Identifier: AGPL-3.0-or-later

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
using Board = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using DeckEffects = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class WorkshopCardsGen
	{
		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["WORK_001"] = WithPower(Pools.Discover(IsAffordableMinion,
				afterPick: new CustomTask((g, c, s, first, st) =>
				{
					int firstId = first.Id;
					Pools.Discover(IsAffordableMinion, afterPick: new CustomTask((game, player, source, second, stack) =>
					{
						IPlayable original = game.IdEntityDic[firstId];
						BuffFromCard(game, source, original, second.Card, "WORK_001e");
						BuffFromCard(game, source, second, original.Card, "WORK_001e2");
					})).Process(g, c, s, null, st);
				})));
			cards["WORK_001e"] = new CardDef(new Power { Enchant = Enchants.Enchants.AddAttackHealthScriptTag });
			cards["WORK_001e2"] = cards["WORK_001e"];

			cards["WORK_003"] = WithPower(ComplexTask.Create(new HealTask(4, EntityType.HERO),
				new SummonTask("CS2_101t", 3, SummonSide.SPELL), new DrawTask(2)));
			cards["WORK_008"] = WithPower(new CustomTask((g, c, s, t, st) =>
			{
				var spell = (Spell)s;
				int amount = Generic.SpellDamageAmount(spell, 4);
				int excess = 0;
				foreach (Minion minion in Board.Row(c).Concat(Board.Row(c.Opponent)).Where(m => !m.Untouchable))
					excess += RazorscaleCoreCardsGen.Excess(spell, minion, amount);
				if (excess > 0)
					c.Hero.TakeDamage(spell, excess);
			}));
			cards["WORK_012"] = WithPower(new CustomTask((g, c, s, t, st) =>
			{
				Card[] naga = Pools.FormatPool(g).Where(card => card.Type == CardType.MINION && card.IsRace(Race.NAGA)).ToArray();
				int count = c.BoardZone.MaxSize - c.BoardZone.Count;
				for (int i = 0; i < count && !c.BoardZone.IsFull; i++)
				{
					Card selected = Board.RandomOf(g, naga);
					if (selected == null)
						break;
					Pools.Summon(g, c, s, selected);
				}
			}));
			cards["WORK_020"] = WithPower(new CustomTask((g, c, s, t, st) =>
			{
				Card banana = Cards.FromId("EX1_014t");
				int toHand = System.Math.Min(8, c.HandZone.MaxSize - c.HandZone.Count);
				for (int i = 0; i < toHand; i++)
					DeckEffects.AddCopy(c, s, banana);
				for (int i = toHand; i < 8; i++)
					Board.Enchant(g, s, Board.RandomOf(g, Board.Row(c).Where(m => !m.Untouchable).ToArray()), "EX1_014te");
			}));
			cards["WORK_024"] = WithPower(new AddCardTo("WORK_024t", EntityType.HAND, 2));
			cards["WORK_024t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new AddEnchantmentTask("WORK_024te", EntityType.SOURCE)
				}
			});
			cards["WORK_024te"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
			cards["WORK_028"] = WithPower(new CustomTask((g, c, s, t, st) =>
			{
				Minion[] minions = Board.Row(c).Concat(Board.Row(c.Opponent)).Where(m => !m.Untouchable).ToArray();
				foreach (Minion m in minions)
				{
					m[GameTag.REBORN] = 1;
					m[GameTag.HAS_BEEN_REBORN] = 0;
				}
				foreach (Minion m in minions)
					m.Destroy();
			}));
			AddBrochure(cards, "WORK_030", "WORK_030t", freeze: true);
			AddBrochure(cards, "WORK_030t", "WORK_030", freeze: false);
			cards["WORK_032"] = WithPower(ComplexTask.Create(
				new ConditionTask(EntityType.SOURCE, new SelfCondition(p => p.Controller.Hero.LastDamagedOnTurn == p.Game.Turn)),
				new FlagTask(true, new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT))));
			cards["WW_025"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller[EffectsCardsGen.ElementalStreak] +
					(p.Game.CurrentPlayer == p.Controller && p.Controller.NumElementalsPlayedThisTurn > 0 ? 1 : 0))
			});
			cards["WW_053"] = WithPower(new CustomTask((g, c, s, t, st) =>
			{
				int lastTurn = c.Opponent[PerilsReplayCardsGen.PreviousOwnTurn];
				if (lastTurn == 0)
					return;
				foreach (PlayHistoryEntry entry in c.Opponent.PlayHistory.Where(entry => entry.Turn == lastTurn))
					DeckEffects.AddCopy(c, s, entry.SourceCard);
			}));
		}

		private static bool IsAffordableMinion(Card card) => card.Type == CardType.MINION && card.Cost <= 5;

		private static void BuffFromCard(Game game, IEntity source, IPlayable target, Card stats, string enchant)
		{
			if (target.Zone == target.Controller.HandZone)
				Generic.AddEnchantmentBlock(game, Cards.FromId(enchant), (IPlayable)source, target, stats.ATK, stats.Health);
		}

		private static CardDef WithPower(ISimpleTask task) => new CardDef(new Power { PowerTask = task });

		private static void AddBrochure(IDictionary<string, CardDef> cards, string id, string flipId, bool freeze)
		{
			cards[id] = new CardDef(MinionTarget, new Power
			{
				Trigger = CardWC034tCardsGen.FlipTrigger(flipId),
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion center) || center.Untouchable || center.ToBeDestroyed ||
						center.Zone?.Type != Zone.PLAY)
						return;
					Minion[] adjacent = center.GetAdjacentMinions();
					var spell = (Spell)s;
					center.TakeDamage(spell, Generic.SpellDamageAmount(spell, 3));
					foreach (Minion neighbor in adjacent)
					{
						if (freeze)
							neighbor.IsFrozen = true;
						else
							neighbor.TakeDamage(spell, Generic.SpellDamageAmount(spell, 1));
					}
				})
			});
		}
	}
}
