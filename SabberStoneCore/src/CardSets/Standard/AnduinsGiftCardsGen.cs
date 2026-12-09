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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Discover, transform/replace, spell and Kindred rules.</summary>
	internal static class AnduinsGiftCardsGen
	{
		/// <summary>Engine-only controller tag: how many more spells Tyrande makes cast twice.</summary>
		internal const GameTag TyrandeCharges = (GameTag)90882;

		/// <summary>Called by CastSpell for a played spell: true when Tyrande's charge makes it cast twice.</summary>
		internal static bool ConsumeTyrande(Controller c)
		{
			if (c[TyrandeCharges] <= 0)
				return false;
			c[TyrandeCharges]--;
			return true;
		}

		private static readonly Dictionary<PlayReq, int> AnyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static void SummonAt(Game g, Controller owner, IEntity source, Card card, int position)
		{
			if (card == null || owner.BoardZone.IsFull)
				return;
			var minion = (Minion)Entity.FromCard(owner, card, new EntityData
			{
				{ GameTag.ZONE, (int)Zone.PLAY },
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			Generic.SummonBlock.Invoke(g, minion, System.Math.Min(position, owner.BoardZone.Count), source);
		}

		private static void AddCheaperDeathrattleMinion(Game g, Controller c, IEntity source)
		{
			Card card = M63.RandomCard(g, p => p.Type == CardType.MINION && p.Deathrattle);
			if (card == null || c.HandZone.IsFull)
				return;
			IPlayable entity = Entity.FromCard(c, card);
			entity[GameTag.DISPLAYED_CREATOR] = source.Id;
			Generic.AddHandPhase.Invoke(c, entity);
			M85.ReduceCost(g, source, entity, 2);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [GIFT_12] Anduin's Gift - Discover a Temporary Power Word: Shield, Shadow Word: Pain, or Mind Control.
			cards["GIFT_12"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND,
						new[] { "CS2_004", "CS2_234", "CS1_113" }.Select(Cards.FromId).ToArray(),
						TemporaryCardsGen.PickIsTemporary))
			});

			// [DMF_700] Revolve - Transform all minions into random ones with the same Cost.
			cards["DMF_700"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> all = c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll()).ToList();
					foreach (Minion m in all)
					{
						Card replacement = M85.RandomMinionOfCost(g, m.Cost);
						if (replacement != null)
							new TransformTask(replacement.Id, EntityType.TARGET).Process(g, c, s, m);
					}
				})
			});

			// [TLC_235] Life Cycle - Destroy a minion. Summon a random minion of the same Cost to replace it.
			cards["TLC_235"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					Controller owner = target.Controller;
					int position = target.ZonePosition;
					int cost = target.Cost;
					target.Destroy();
					g.DeathProcessingAndAuraUpdate();
					SummonAt(g, owner, s, M85.RandomMinionOfCost(g, cost), position);
				})
			});

			// [CORE_CATA_006] Ulfar - Battlecry: Give your other minions "Deathrattle: Summon a minion with this minion's Cost."
			cards["CORE_CATA_006"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in c.BoardZone.GetAll().Where(m => m != s))
						Generic.AddEnchantmentBlock(g, Cards.FromId("CORE_CATA_006e"), (IPlayable)s, m);
				})
			});
			cards["CORE_CATA_006e"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					M85.Summon(g, c, s, M85.RandomMinionOfCost(g, ((IPlayable)s).Cost)))
			});

			// [EDR_464] Tyrande - Battlecry: The next 3 spells you play cast twice. CastSpell consumes the charges.
			cards["EDR_464"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c[TyrandeCharges] = 3)
			});
			cards["EDR_464e2"] = new CardDef(new Power());

			// [TLC_428] Hot Spring Glider - Battlecry: Your next Murloc costs (1) less. Kindred: And gains Divine Shield.
			cards["TLC_428"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_428e"), (IPlayable)s, c);
					int count = M64.KindredCount(c, ((IPlayable)s).Card);
					if (s is Minion glider && count > 0)
						glider.HasDivineShield = true;
				})
			});
			cards["TLC_428e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = new SelfCondition(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.MURLOC)),
					RemoveTrigger = (TriggerType.PLAY_MINION, new SelfCondition(p => p.Card.IsRace(Race.MURLOC)))
				}
			});

			// [WW_815] Theldurin the Lost - Battlecry: If your deck started with no duplicates, gain Immune this turn and attack all enemies.
			cards["WW_815"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion theldurin))
						return;
					var ids = c.StartingDeckIds
						.Where(id => g.IdEntityDic.ContainsKey(id)).Select(id => g.IdEntityDic[id].Card.Id).ToList();
					if (ids.Count == 0 || ids.Distinct().Count() != ids.Count)
						return;
					Generic.AddEnchantmentBlock(g, Cards.FromId("WW_815e"), theldurin, theldurin);
					EventMetaData outer = g.CurrentEventData;
					try
					{
						foreach (ICharacter enemy in M85.Enemies(c))
						{
							if (!M85.Alive(theldurin) || !M85.Alive(enemy))
								continue;
							Generic.AttackBlock.Invoke(c, theldurin, enemy, true, false);
						}
					}
					finally
					{
						g.CurrentEventData = outer;
					}
				})
			});
			cards["WW_815e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } });

			// [GDB_128] Archimonde - Battlecry: Summon every Demon you played this game that didn't start in your deck.
			cards["GDB_128"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Card> demons = c.PlayHistory
						.Where(e => e.SourceController == c.PlayerId && e.SourceId != s.Id &&
							e.SourceCard.Type == CardType.MINION && e.SourceCard.IsRace(Race.DEMON) &&
							!c.StartingDeckIds.Contains(e.SourceId))
						.Select(e => e.SourceCard).ToList();
					foreach (Card demon in demons)
						M85.Summon(g, c, s, demon);
				})
			});

			// [END_015] Triennium Rex - Kindred and Deathrattle: Get a random Deathrattle minion. It costs (2) less.
			cards["END_015"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Minion rex)
					{
						int count = M64.KindredCount(c, rex.Card);
						for (int i = 0; i < count; i++)
							AddCheaperDeathrattleMinion(g, c, s);
					}
				}),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => AddCheaperDeathrattleMinion(g, c, s))
			});
		}
	}
}
