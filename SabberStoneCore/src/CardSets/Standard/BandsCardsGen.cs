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
using SabberStoneCore.Triggers;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using CardsInPlay = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class BandsCardsGen
	{
		internal const GameTag WeaponsEquipped = (GameTag)92200;

		private static readonly string[] Bots = { "JAM_000t", "JAM_000t2", "JAM_000t3", "JAM_000t4" };
		private static readonly string[] Musicians = { "JAM_033t", "JAM_033t2", "JAM_033t3", "JAM_033t4" };

		internal static void RemixOnAdd(IPlayable card)
		{
			switch (card.Card.Id)
			{
				case "JAM_000":
					SpecialCardsGen.Remix(card, Bots);
					break;
				case "JAM_033":
					SpecialCardsGen.Remix(card, Musicians);
					break;
			}
		}

		private static Trigger RemixInHand(string[] forms) => new Trigger(TriggerType.TURN_START)
		{
			TriggerActivation = TriggerActivation.HAND,
			TriggerSource = TriggerSource.FRIENDLY,
			SingleTask = new CustomTask((g, c, s, t, st) =>
			{
				if (s is IPlayable card && card.Zone == c.HandZone)
					SpecialCardsGen.Remix(card, forms);
			})
		};

		private static ISimpleTask GenerateTwo(System.Func<Card, bool> filter) =>
			new CustomTask((g, c, s, t, st) =>
			{
				for (int i = 0; i < 2; ++i)
					Pools.AddToHand(c, s, Pools.RandomCard(g, filter));
			});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			Trigger bot = RemixInHand(Bots);
			cards["JAM_000"] = new CardDef(new Power { Trigger = bot });
			cards[Bots[0]] = new CardDef(new Power
			{
				Trigger = bot,
				PowerTask = GenerateTwo(card => card.Type == CardType.SPELL && card[GameTag.SPELL_SCHOOL] == 3)
			});
			cards[Bots[1]] = new CardDef(new Power
			{
				Trigger = bot,
				PowerTask = GenerateTwo(card => card.Type == CardType.MINION && card.IsRace(Race.MECHANICAL))
			});
			cards[Bots[2]] = new CardDef(new Power { Trigger = bot, PowerTask = new AddCardTo("GAME_005", EntityType.HAND, 2) });
			cards[Bots[3]] = new CardDef(new Power
			{
				Trigger = bot,
				PowerTask = GenerateTwo(card => card.IsSecret && Cards.IsClassCard(card, CardClass.MAGE))
			});

			cards["JAM_008"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion[] undead = CardsInPlay.Row(c).Where(m => m.Card.IsRace(Race.UNDEAD) && !m.Untouchable).ToArray();
					foreach (Minion minion in undead)
						minion.Destroy();
					g.DeathProcessingAndAuraUpdate();
					foreach (Minion minion in undead)
						Pools.Summon(g, c, s, minion.Card);
				})
			});

			cards["JAM_009"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("JAM_009e", EntityType.MINIONS) });
			cards["JAM_009e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Rush) });
			cards["JAM_016"] = new CardDef(new Power { Aura = new AdaptiveCostEffect(p => 2 * p.Controller[WeaponsEquipped]) });

			cards["JAM_026"] = new CardDef(new[] { "JAM_026a", "JAM_026b" }, null);
			cards["JAM_026a"] = new CardDef(new Power { PowerTask = new SetGameTagTask(GameTag.EXHAUSTED, 0, EntityType.HERO_POWER) });
			cards["JAM_026b"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("JAM_026e", EntityType.CONTROLLER) });
			cards["JAM_026e"] = new CardDef(cards["SCH_312e"].Power);

			cards["JAM_029"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Controller opponent = c.Opponent;
					if (opponent.BaseMana > 0 && opponent.UsedMana > 0)
					{
						Generic.ChangeManaCrystal(opponent, -1, false);
						Generic.ChangeManaCrystal(c, 1, false);
					}
				})
			});

			Trigger musician = RemixInHand(Musicians);
			cards["JAM_033"] = new CardDef(new Power { Trigger = musician });
			foreach (string form in Musicians)
				cards[form] = new CardDef(new Power { Trigger = musician });

			cards["JAM_035"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Weapon picked = CardsInPlay.RandomOf(g, c.HandZone.OfType<Weapon>().ToArray());
					if (picked != null && Generic.DiscardBlock(c, picked))
						new DrawTask(3).Process(g, c, s, t, st);
				})
			});
		}
	}
}
