// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using CardEffects = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class LegacyCardsGen
	{
		private static void RaiseGolems(Game game, Controller controller, IEntity source)
		{
			int corpses = controller.SpendUpToCorpses(controller.Corpses);
			var raised = new List<Minion>();
			for (int i = 0; i < corpses && !controller.BoardZone.IsFull; ++i)
			{
				var golem = (Minion)Entity.FromCard(controller, Cards.FromId("RLK_085t"), creator: source);
				Generic.SummonBlock(game, golem, -1, source);
				raised.Add(golem);
			}

			Minion[] survivors = raised.Where(golem => golem.Zone == controller.BoardZone && !golem.ToBeDestroyed).ToArray();
			if (survivors.Length == 0)
				return;
			for (int i = raised.Count; i < corpses; ++i)
				CardEffects.Enchant(game, source, CardEffects.RandomOf(game, survivors), "RLK_085e");
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			ISimpleTask passLegacy = new AddEnchantmentTask("CS3_001e2", EntityType.CONTROLLER);
			cards["LEG_CS3_001"] = new CardDef(new Power { DeathrattleTask = passLegacy });
			cards["CS3_001e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 2)),
				DeathrattleTask = passLegacy
			});
			cards["CS3_001e2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(card => card.Card.Type == CardType.MINION),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion drawn && s is Enchantment legacy)
						{
							CardEffects.Enchant(g, s, drawn, "CS3_001e");
							legacy.Remove();
						}
					})
				}
			});

			cards["LEG_CS3_036"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion[] others = CardEffects.Row(c).Concat(CardEffects.Row(c.Opponent))
						.Where(m => m != s && !m.ToBeDestroyed).ToArray();
					foreach (Minion minion in others)
						minion.Destroy();
					for (int i = 0; i < others.Length && c.HandZone.Count > 0; ++i)
						Generic.DiscardBlock(c, CardEffects.RandomOf(g, c.HandZone.ToArray()));
				})
			});

			cards["LEG_RLK_077"] = new CardDef(new Power { PowerTask = new SummonTask("RLK_077t", 2) });
			cards["RLK_077t"] = new CardDef();
			cards["LEG_RLK_079"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(2, EntityType.TARGET), new DamageTask(2, EntityType.HERO))
			});

			cards["LEG_RLK_085"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => RaiseGolems(g, c, s)) });
			cards["RLK_085t"] = new CardDef();
			cards["RLK_085e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			cards["LEG_RLK_101"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.Draw(c);
					if (!c.Hero.ToBeDestroyed && !c.Opponent.Hero.ToBeDestroyed && c.TrySpendCorpses(2))
						Generic.Draw(c);
				})
			});

			cards["LEG_RLK_224"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable first = CardEffects.DrawWhere(g, c, card => card is Spell);
					IPlayable second = CardEffects.DrawWhere(g, c, card => card is Spell);
					if (first?.Card[GameTag.SPELL_SCHOOL] == 3 && second?.Card[GameTag.SPELL_SCHOOL] == 3)
						new DamageTask(2, EntityType.ENEMIES).Process(g, c, s, t, st);
				})
			});

			cards["LEG_RLK_226"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!c.BoardZone.IsFull && c.TrySpendCorpses(3))
						Pools.Summon(g, c, s, Cards.FromId("RLK_226t"));
				})
			});
			cards["RLK_226t"] = new CardDef();

			cards["LEG_RLK_705"] = new CardDef(new Power { PowerTask = new SummonTask("RLK_705t", 2) });
			cards["RLK_705t"] = new CardDef();
			cards["LEG_RLK_752"] = new CardDef(new Power { PowerTask = new SummonTask("RLK_907t", 2) });
			cards["RLK_907t"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new RandomTask(1, EntityType.ENEMIES),
					new DamageTask(2, EntityType.STACK))
			});
		}
	}
}
