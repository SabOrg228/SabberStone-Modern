// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using Discover = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using CardEffects = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using Combat = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TransferStudentCardsGen
	{
		private static readonly string[] Portals = { "KAR_073", "KAR_075", "KAR_076", "KAR_077", "KAR_091" };
		private static readonly string[] SpareParts = { "PART_001", "PART_002", "PART_003", "PART_004", "PART_005", "PART_006", "PART_007" };
		private static readonly string[] Plagues = { "ULD_172", "ULD_707", "ULD_715", "ULD_717", "ULD_718" };
		private static readonly string[] RankedSpells =
			{ "BAR_034", "BAR_044", "BAR_305", "BAR_314", "BAR_319", "BAR_536", "BAR_842", "BAR_880", "BAR_891", "BAR_914" };
		private static readonly string[] BasicHeroPowers =
			{ "CS2_102", "CS2_049", "CS2_083b", "CS2_101", "DS1h_292", "CS2_017", "CS2_056", "CS2_034", "CS1h_001", "HERO_10bp", "HERO_11bp" };

		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMinion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		internal static Card OnBoard(Game game, Card card)
		{
			if (card.Id != "SCH_199")
				return card;

			return Cards.FromId(game.Board == GameBoard.Stormwind ? "SCH_199t" : $"SCH_199t{(int)game.Board}");
		}

		private static CardDef Battlecry(ISimpleTask task) => new CardDef(new Power { PowerTask = task });

		private static CardDef Enchantment(params IEffect[] effects) =>
			new CardDef(new Power { Enchant = new Enchant(effects) });

		private static ISimpleTask AddRandom(IEnumerable<string> ids) =>
			new CustomTask((game, player, source, target, stack) =>
			{
				Card[] pool = ids.Select(Cards.FromId).Where(card => card.Implemented).ToArray();
				Combat.AddToHand(player, source, CardEffects.RandomOf(game, pool));
			});

		private static CardDef DiscoverCards(Func<Card, bool> filter) =>
			Battlecry(new CustomTask((game, player, source, target, stack) =>
			{
				Card[] offers = Discover.DiscoverChoices(game, player, filter);
				if (offers.Length > 0)
					Generic.CreateChoiceCards.Invoke(player, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
			}));

		private static CardDef DiscoverSet(params CardSet[] sets) => DiscoverCards(card => sets.Contains(card.Set));

		internal static void Awaken(Minion student)
		{
			Controller player = student.Controller;
			var enemies = Combat.EnemyMinions(player);
			for (int i = 0; i < 2 && enemies.Count > 0; i++)
			{
				Minion enemy = CardEffects.RandomOf(student.Game, enemies);
				enemies.Remove(enemy);
				if (Combat.Alive(enemy) && enemy.Zone == player.Opponent.BoardZone)
					Combat.Hit(student, enemy, 3, false);
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["SCH_199"] = new CardDef();
			cards["SCH_199t"] = new CardDef();
			cards["SCH_199t2"] = new CardDef(AnyTarget, new Power { PowerTask = new DamageTask(2, EntityType.TARGET) });
			cards["SCH_199t3"] = new CardDef(FriendlyMinion, new Power
			{
				PowerTask = new AddEnchantmentTask("SCH_199t3e", EntityType.TARGET)
			});
			cards["SCH_199t3e"] = Enchantment(Effects.Attack_N(1), Effects.Health_N(2));
			cards["SCH_199t4"] = new CardDef();
			cards["SCH_199t5"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((game, player, source, target, stack) =>
					Combat.AddToHand(player, source, Pools.RandomCard(game,
						card => card.Type == CardType.MINION && card.Deathrattle)))
			});
			ISimpleTask sparePart = AddRandom(SpareParts);
			cards["SCH_199t6"] = new CardDef(new Power { PowerTask = sparePart, DeathrattleTask = sparePart });
			cards["SCH_199t7"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((game, player, source, target, stack) =>
					{
						IPlayable picked = CardEffects.RandomOf(game, player.HandZone.GetAll());
						if (picked != null)
							CardEffects.Enchant(game, source, picked, "SCH_199t7e");
					})
				}
			});
			cards["SCH_199t7e"] = Enchantment(Effects.ReduceCost(2));
			cards["SCH_199t8"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.INSPIRE) { SingleTask = new DrawTask() }
			});
			cards["SCH_199t9"] = Battlecry(new CustomTask((game, player, source, target, stack) =>
			{
				Card[] pool = BasicHeroPowers.Select(Cards.FromId).Where(card =>
					card.Implemented && card.Name != player.Hero.HeroPower.Card.Name).ToArray();
				Card[] offers = DiscoverTask.GetChoices(new[] { pool }, 3, game.Random);
				if (offers.Length > 0)
				{
					game.OnRandomHappened(true);
					Generic.CreateChoiceCards.Invoke(player, source, null, ChoiceType.GENERAL, ChoiceAction.HEROPOWER, offers, null);
				}
			}));
			cards["SCH_199t10"] = Battlecry(new CustomTask((game, player, source, target, stack) =>
			{
				int mana = OpeningCardsGen.SpendRemainingMana(player, (IPlayable)source);
				Combat.Summon(game, player, source, Combat.RandomMinionOfCost(game, mana));
			}));
			cards["SCH_199t11"] = Battlecry(AddRandom(Portals));
			cards["SCH_199t12"] = Battlecry(new CustomTask((game, player, source, target, stack) =>
			{
				IPlayable picked = CardEffects.RandomOf(game,
					player.HandZone.Where(card => card.Card.Type == CardType.MINION).ToArray());
				if (picked != null)
					CardEffects.Enchant(game, source, picked, "SCH_199t12e");
			}));
			cards["SCH_199t12e"] = Enchantment(Effects.AttackHealth_N(2));
			cards["SCH_199t13"] = Battlecry(new AdaptTask(EntityType.SOURCE));
			cards["SCH_199t14"] = cards["ICC_854"];
			cards["SCH_199t15"] = Battlecry(new CustomTask((game, player, source, target, stack) =>
			{
				if (player.BoardZone.IsFull)
					return;
				Minion pick = CardEffects.RandomOf(game, player.DeckZone
					.Where(card => card.Card.Type == CardType.MINION && card.Cost <= 2).OfType<Minion>().ToArray());
				if (pick != null)
					Generic.SummonBlock.Invoke(game, (Minion)player.DeckZone.Remove(pick), -1, source);
			}));
			cards["SCH_199t16"] = new CardDef();
			cards["SCH_199t17"] = Battlecry(new CustomTask((game, player, source, target, stack) =>
			{
				if (player.BaseMana >= 10)
					CardEffects.Enchant(game, source, source, "SCH_199t17e");
			}));
			cards["SCH_199t17e"] = Enchantment(Effects.AttackHealth_N(5));
			cards["SCH_199t18"] = new CardDef(new Power { OverkillTask = new DrawTask() });
			cards["SCH_199t19"] = Battlecry(new AddLackeyTask(1));
			cards["SCH_199t20"] = new CardDef();
			cards["SCH_199t21"] = DiscoverCards(card => card.Type == CardType.MINION && card.IsRace(Race.DRAGON));
			cards["SCH_199t22"] = new CardDef();
			cards["SCH_199t23"] = Battlecry(new CustomTask((game, player, source, target, stack) =>
				Combat.AddToHand(player, source, Pools.RandomCard(game,
					card => card.Set == CardSet.SCHOLOMANCE && card.MultiClassGroup > 0))));
			cards["SCH_199t24"] = Battlecry(new CustomTask((game, player, source, target, stack) =>
				Combat.AddToHand(player, source, Pools.RandomCard(game, card => card.Type == CardType.WEAPON))));
			cards["SCH_199t25"] = Battlecry(AddRandom(Plagues));
			cards["SCH_199t26"] = new CardDef(new Power { Trigger = MultiKeywordCardsGen.Corrupt("SCH_199t26t") });
			cards["SCH_199t26t"] = new CardDef();
			cards["SCH_199t27"] = Battlecry(AddRandom(RankedSpells));
			cards["SCH_199t28"] = new CardDef(FriendlyMinion, new Power
			{
				PowerTask = new CustomTask((game, player, source, target, stack) =>
				{
					if (target is Minion minion)
						minion.HasDivineShield = true;
				})
			});
			cards["SCH_199t29"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new DamageTask(1, EntityType.TARGET),
				Trigger = new Trigger(TriggerType.HONORABLE_KILL)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new AddEnchantmentTask("SCH_199t29e", EntityType.SOURCE)
				}
			});
			cards["SCH_199t29e"] = Enchantment(Effects.AttackHealth_N(1));
			cards["SCH_199t30"] = DiscoverSet(CardSet.THE_SUNKEN_CITY);
			cards["SCH_199t31"] = DiscoverSet(CardSet.REVENDRETH);
			cards["SCH_199t32"] = DiscoverSet(CardSet.RETURN_OF_THE_LICH_KING);
			cards["SCH_199t33"] = DiscoverSet(CardSet.BATTLE_OF_THE_BANDS);
			cards["SCH_199t34"] = DiscoverSet(CardSet.TITANS);
			cards["SCH_199t35"] = DiscoverSet(CardSet.WILD_WEST);
			cards["SCH_199t36"] = DiscoverSet(CardSet.WHIZBANGS_WORKSHOP);
			cards["SCH_199t37"] = DiscoverSet(CardSet.EMERALD_DREAM, CardSet.THE_LOST_CITY, CardSet.TIME_TRAVEL);
			cards["SCH_199t38"] = DiscoverSet(CardSet.CATACLYSM, CardSet.ESCAPEFROM_VIOLET_HOLD, CardSet.BE);
		}
	}
}
