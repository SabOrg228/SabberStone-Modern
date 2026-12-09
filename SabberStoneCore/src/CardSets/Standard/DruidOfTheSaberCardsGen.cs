// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class DruidOfTheSaberCardsGen
	{
		internal const GameTag LuckyCometCombos = (GameTag)92220;

		private static readonly HashSet<string> UluuExcludedParents = new HashSet<string>(StringComparer.Ordinal)
		{
			"AT_042", "CORE_AT_042",       // Druid of the Saber
			"BRM_010", "CORE_BRM_010",     // Druid of the Flame
			"EX1_165", "CORE_EX1_165",     // Druid of the Claw
			"ICC_051", "CORE_ICC_051",     // Druid of the Swarm
			"DED_001",                     // Druid of the Reef
			"GIL_188",                     // Druid of the Scythe
			"SCH_607",                     // Shan'do Wildclaw
			"TRL_343",                     // Wardruid Loti
			"UNG_101",                     // Shellshifter
			"VAN_EX1_165",                 // Vanilla Druid of the Claw also transforms its source
			"ICC_047", "CORE_ICC_047"      // Fatespinner
		};
		private static readonly object UluuModeCacheLock = new object();
		private static readonly Dictionary<FormatType, List<(Card First, Card Second)>> UluuModeCache =
			new Dictionary<FormatType, List<(Card First, Card Second)>>();

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["GDB_844"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c,
						card => card.Type == CardType.MINION && card.IsRace(Race.BEAST) && card.Cost >= 5);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is IPlayable picked && picked.Zone is HandZone)
								M85.ReduceCost(g2, s2, picked, 2);
						}));
				})
			});

			cards["GDB_854"] = new CardDef(new Power { Trigger = UluuTurnStart() });

			cards["GDB_856"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (StarshipMechanics.Construction(c) == null)
						return;
					Card[] pool = M63.FormatPool(g)
						.Where(card => card.Type == CardType.SPELL && card[GameTag.SPELL_SCHOOL] == 1)
						.ToArray();
					foreach (Card spell in PickDistinct(g, pool, 3))
					{
						IPlayable added = AddToHand(c, s, spell);
						if (added != null)
							M85.ReduceCost(g, s, added, 2);
					}
				})
			});

			cards["GDB_857"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c,
						card => card.Type == CardType.MINION && card.Cost == 10,
						anyClass: true, pool: DarkGiftCardsGen.PastPool());
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is IPlayable picked && picked.Zone is HandZone)
								Effects.SetCost(1).ApplyTo(picked);
						}));
				})
			});

			cards["GDB_863"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable spell = M74.RandomOf(g, c.HandZone
						.Where(card => card.Card.Type == CardType.SPELL).ToList());
					if (spell != null)
						M74.Enchant(g, s, spell, "GDB_863e", ((Playable)s).PlayedCost);
				})
			});
			cards["GDB_863e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } });

			cards["GDB_873"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M74.Enchant(g, s, c, "GDB_873e");
					Card[] offers = M64.DiscoverChoices(g, c,
						card => card.Type == CardType.MINION && card[GameTag.COMBO] > 0);
					if (offers.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
				})
			});
			cards["GDB_873e"] = new CardDef(new Power
			{
				Enchant = new Enchant(LuckyCometCombos, EffectOperator.ADD, 1)
			});

			cards["GDB_876"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card piece = M63.RandomCard(g, card => card[GameTag.STARSHIP_PIECE] > 0 &&
						card.Class != CardClass.NEUTRAL && !Cards.IsClassCard(card, c.HeroClass));
					M63.AddToHand(c, s, piece);
				})
			});

			cards["GDB_882"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3 && !c.BoardZone.IsFull; ++i)
					{
						IPlayable token = Entity.FromCard(c, Cards.FromId("GDB_882t"), new EntityData
						{
							{ GameTag.DISPLAYED_CREATOR, ((IEntity)s).Id }
						});
						Generic.SummonBlock.Invoke(g, (Minion)token, -1, (IEntity)s);
					}
					if (c.BoardZone.IsFull)
						foreach (Minion minion in M74.Row(c))
							M74.Enchant(g, s, minion, "GDB_882e");
				})
			});
			cards["GDB_882e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
			cards["GDB_882t"] = new CardDef();

			cards["GIFT_05"] = Gift("EX1_619", "CS2_093", "CS2_092");
			cards["GIFT_08"] = Gift("SW_040", "BT_035", "BT_235");
			cards["GIFT_09"] = Gift("CS2_072", "CS2_074", "EX1_129");

			cards["JAIL_313"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => BootlegAlchemist(g, c, s))
			});
			cards["JAIL_313e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true }
			});

			cards["JAIL_706"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; ++i)
					{
						Card spell = M63.RandomCard(g,
							card => card.Type == CardType.SPELL && card.Cost == 4);
						IPlayable added = AddToHand(c, s, spell);
						if (added != null)
							M85.ReduceCost(g, s, added, 2);
					}
				})
			});
		}

		internal static void UluuOnEnterHand(IPlayable card)
		{
			if (card == null || card.Card.Id != "GDB_854" || !(card.Zone is HandZone))
				return;
			RefreshUluuChoices(card);
		}

		internal static int ConsumeLuckyCometCombo(Controller controller, Minion minion)
		{
			if (minion == null || !minion.Combo || !controller.IsComboActive)
				return 0;

			int extraActivations = controller[LuckyCometCombos];
			if (extraActivations <= 0)
				return 0;

			foreach (Enchantment enchantment in controller.AppliedEnchantments?.Where(e => e.Card.Id == "GDB_873e").ToArray()
				?? Array.Empty<Enchantment>())
				RemoveEnchantmentTask.Task.Process(controller.Game, controller, enchantment, null);

			controller[LuckyCometCombos] = 0;
			return extraActivations;
		}

		private static Trigger UluuTurnStart() => new Trigger(TriggerType.TURN_START)
		{
			TriggerActivation = TriggerActivation.HAND,
			TriggerSource = TriggerSource.FRIENDLY,
			SingleTask = new CustomTask((g, c, s, t, st) =>
			{
				if (s is IPlayable card && card.Zone is HandZone && card.Card.Id == "GDB_854")
					RefreshUluuChoices(card);
			})
		};

		private static void RefreshUluuChoices(IPlayable card)
		{
			Controller controller = card.Controller;
			List<(Card First, Card Second)> pairs = UluuModePairs(controller.Game);
			if (pairs.Count == 0)
				return;

			Game game = controller.Game;
			game.OnRandomHappened(pairs.Count > 1);
			(Card first, Card second) = pairs[game.Random.Next(pairs.Count)];

			if (card.ChooseOnePlayables != null)
				foreach (IPlayable old in card.ChooseOnePlayables)
					if (old?.Zone == controller.SetasideZone)
						controller.SetasideZone.Remove(old);

			card.ChooseOnePlayables = new IPlayable[]
			{
				UluuModeEntity(card, first),
				UluuModeEntity(card, second)
			};
		}

		private static IPlayable UluuModeEntity(IPlayable card, Card mode)
		{
			Controller controller = card.Controller;
			return Entity.FromCard(controller, mode, new EntityData
			{
				{ GameTag.CREATOR, card.Id },
				{ GameTag.PARENT_CARD, card.Id }
			}, controller.SetasideZone);
		}

		private static List<(Card First, Card Second)> UluuModePairs(Game game)
		{
			lock (UluuModeCacheLock)
			{
				if (!UluuModeCache.TryGetValue(game.FormatType, out List<(Card First, Card Second)> pairs))
				{
					pairs = BuildUluuModePairs(game);
					UluuModeCache.Add(game.FormatType, pairs);
				}
				return pairs;
			}
		}

		private static List<(Card First, Card Second)> BuildUluuModePairs(Game game)
		{
			Dictionary<string, Card> allCards = Cards.All.ToDictionary(card => card.Id, StringComparer.Ordinal);
			Card[] modes = M63.FormatPool(game)
				.Where(parent => parent.ChooseOne && !UluuExcludedParents.Contains(parent.Id))
				.OrderBy(parent => parent.Id, StringComparer.Ordinal)
				.SelectMany(parent => parent.ChooseOneOptions)
				.Where(id => allCards.ContainsKey(id))
				.Select(id => allCards[id])
				.Where(mode => mode.Type != CardType.ENCHANTMENT && mode.Power?.PowerTask != null)
				.GroupBy(mode => mode.Id, StringComparer.Ordinal)
				.Select(group => group.First())
				.OrderBy(mode => mode.Id, StringComparer.Ordinal)
				.ToArray();

			var pairs = new List<(Card First, Card Second)>();
			for (int i = 0; i < modes.Length; ++i)
				for (int j = 0; j < modes.Length; ++j)
					if (i != j && !(HasTarget(modes[i]) && HasTarget(modes[j])))
						pairs.Add((modes[i], modes[j]));
			return pairs;
		}

		private static bool HasTarget(Card card) => card.TargetingType != TargetingType.None;

		private static CardDef Gift(params string[] cardIds) => new CardDef(new Power
		{
			PowerTask = new CustomTask((g, c, s, t, st) =>
				Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND,
					cardIds.Select(Cards.FromId).ToArray(),
					new CustomTask((g2, c2, s2, t2, st2) =>
					{
						if (t2 is IPlayable picked && picked.Zone is HandZone)
							M64.MakeTemporary(g2, s2, picked);
					})))
		});

		private static void BootlegAlchemist(Game game, Controller controller, IEntity source)
		{
			IPlayable[] hand = controller.HandZone.ToArray();
			if (hand.Length == 0)
				return;

			Generic.QueueChoice(controller, new Choice(controller)
			{
				ChoiceType = ChoiceType.GENERAL,
				ChoiceAction = ChoiceAction.STACK,
				Choices = hand.Select(card => card.Id).ToList(),
				SourceId = source.Id,
			AfterChooseTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is IPlayable picked) || picked.Zone != c.HandZone)
						return;

					int originalCost = picked.Cost;
					Card[] pool = M63.FormatPool(g)
						.Where(card => card.Type == CardType.SPELL && card.Cost == picked.Card.Cost + 5)
						.ToArray();
					if (pool.Length == 0)
						return;

					g.OnRandomHappened(pool.Length > 1);
					Card replacement = pool[g.Random.Next(pool.Length)];
					IPlayable transformed = Generic.ChangeEntityBlock.Invoke(c, picked, replacement, true);
					if (transformed != null)
						M74.Enchant(g, s, transformed, "JAIL_313e", originalCost);
				})
			});
		}

		private static IPlayable AddToHand(Controller controller, IEntity source, Card card)
		{
			if (card == null)
				return null;
			IPlayable added = Entity.FromCard(controller, card, new EntityData
			{
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			Generic.AddHandPhase.Invoke(controller, added);
			return added.Zone is HandZone ? added : null;
		}

		private static Card[] PickDistinct(Game game, Card[] pool, int count)
		{
			var remaining = pool.ToList();
			var selected = new List<Card>(Math.Min(count, remaining.Count));
			while (selected.Count < count && remaining.Count > 0)
			{
				int index = game.Random.Next(remaining.Count);
				selected.Add(remaining[index]);
				remaining.RemoveAt(index);
			}
			game.OnRandomHappened(pool.Length > 1);
			return selected.ToArray();
		}
	}
}
