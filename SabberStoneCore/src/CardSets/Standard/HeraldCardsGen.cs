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
using Pool = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using Herald = SabberStoneCore.CardSets.Standard.HeraldMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class HeraldCardsGen
	{
		private static bool IsDeathwing(IPlayable p)
		{
			string id = p.Card.Id;
			if (id.StartsWith("CORE_") || id.StartsWith("VAN_") || id.StartsWith("LEG_"))
				id = id.Substring(id.IndexOf('_') + 1);
			return id == "NEW1_030" || id == "OG_317" || id == "DRG_026" || id == "CS3_036" || id == "CATA_190h";
		}

		private static void Cataclysms(Game g, Controller c, IEntity source, int remaining, int picked = 0)
		{
			if (remaining == 0) return;
			Card[] offers = Enumerable.Range(0, 4).Where(i => (picked & (1 << i)) == 0)
				.Select(i => Cards.FromId("CATA_190t" + (10 + i))).ToArray();
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers,
				new CustomTask((g2, c2, s2, t2, st2) =>
				{
					int index = int.Parse(t2.Card.Id.Substring("CATA_190t".Length)) - 10;
					t2.Power.PowerTask.Process(g2, c2, s2, null, st2);
					Cataclysms(g2, c2, s2, remaining - 1, picked | (1 << index));
				}));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Replays show a reduction of 2 after one previous Herald, and 4 after three: linear, not 1/2/4.
			cards["CATA_497"] = new CardDef(new Power
			{
				PowerTask = Herald.Herald(new CustomTask((g, c, s, t, st) =>
				{
					int discount = Herald.Heralds(c) + 1;
					for (int i = 0; i < discount; i++)
						Generic.AddEnchantmentBlock(g, Cards.FromId("CATA_497e"), (IPlayable)s, c);
				}))
			});
			cards["CATA_497e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Condition = new SelfCondition(IsDeathwing) }
			});
			cards["CATA_190h"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Cataclysms(g, c, s, Herald.Level(Herald.Heralds(c))))
			});
			cards["CATA_190p"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("CATA_190pe", EntityType.HERO) });
			cards["CATA_190pe"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(5)) { IsOneTurnEffect = true } });
			cards["CATA_190t10"] = new CardDef(new Power { PowerTask = new SummonTask("CATA_190t14") });
			cards["CATA_190t14"] = new CardDef();
			cards["CATA_190t11"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion[] enemies = c.Opponent.BoardZone.GetAll().Where(m => !m.Untouchable && !m.ToBeDestroyed).ToArray();
					if (enemies.Length == 0) return;
					int highest = enemies.Max(m => m.Health);
					Minion[] tied = enemies.Where(m => m.Health == highest).ToArray();
					g.OnRandomHappened(tied.Length > 1);
					tied[g.Random.Next(tied.Length)].ToBeDestroyed = true;
				})
			});
			cards["CATA_190t12"] = new CardDef(new Power { PowerTask = new DamageTask(4, EntityType.OP_MINIONS) });
			cards["CATA_190t13"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 5 && !c.DeckZone.IsFull; i++)
					{
						Card card = Pool.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.DRAGON) && p.Rarity == Rarity.LEGENDARY);
						if (card == null) break;
						IPlayable dragon = Entity.FromCard(c, card);
						Effects.SetCost(1).ApplyTo(dragon);
						Generic.ShuffleIntoDeck.Invoke(c, s, dragon);
					}
				})
			});
		}
	}
}
