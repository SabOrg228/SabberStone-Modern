// SPDX-License-Identifier: AGPL-3.0-or-later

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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class StormwindSpecialCardsGen
	{
		private const GameTag FlightReward = (GameTag)125503;
		private const int BoxPayloadStart = 125520;
		private const int FelSchool = 7;
		private static readonly string[] Flights = { "SW_079t", "SW_079t2", "SW_079t3" };

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["SW_044"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, player, source, target, stack) =>
				{
					Card[] spells = player.PlayHistory.Select(entry => entry.SourceCard)
						.Where(card => card.Type == CardType.SPELL && card[GameTag.SPELL_SCHOOL] == FelSchool)
						.ToArray();
					foreach (Card spell in spells)
					{
						CardEventCounters.Recast(game, player, source, spell, preferEnemyTargets: true);
						game.ProcessTasks();
						game.DeathProcessingAndAuraUpdate();
						if (game.State != State.RUNNING || player.Hero.IsDead || player.Opponent.Hero.IsDead)
							break;
					}
				})
			});
			cards["SW_079"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, player, source, target, stack) =>
					Generic.CreateChoiceCards(player, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
						Flights.Select(Cards.FromId).ToArray(), new CustomTask((g, c, s, t, st) =>
						{
							if (s is not Minion dungar || dungar.Zone != c.BoardZone)
								return;
							int turns = 2 * System.Array.IndexOf(Flights, t.Card.Id) + 1;
							dungar[FlightReward] = turns;
							DormantMechanics.PutToSleep(dungar, turns);
						})))
			});
			cards["TOY_529"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, player, source, target, stack) =>
				{
					foreach (IPlayable card in player.DeckZone.ToArray())
						DeckMechanics.Destroy(player, card);
					Generic.AddEnchantmentBlock(game, Cards.FromId("TOY_529e1"), (IPlayable)source, player, 5);
				})
			});
			cards["TOY_529e1"] = new CardDef(new Power
			{
				// Patch 29.2.2 moved the countdown from the owner's turn end to turn start.
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, player, source, target, stack) =>
					{
						var wheel = (Enchantment)source;
						if (--wheel[GameTag.TAG_SCRIPT_DATA_NUM_1] != 0)
							return;
						wheel.Remove();
						player.Opponent.Hero.Destroy();
					})
				}
			});
			cards["TOY_879"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, player, source, target, stack) =>
				{
					Minion[] minions = player.BoardZone.Concat(player.Opponent.BoardZone)
						.Where(minion => minion.Card.Type == CardType.MINION && !minion.Untouchable)
						.ToArray();
					if (minions.Length == 0)
						return;
					IPlayable box = Entity.FromCard(player.Opponent, Cards.FromId("TOY_879t"));
					box[GameTag.TAG_SCRIPT_DATA_NUM_1] = minions.Length;
					for (int i = 0; i < minions.Length; i++)
					{
						Minion minion = minions[i];
						Controller owner = minion.Controller;
						box[(GameTag)(BoxPayloadStart + i)] = minion.Id;
						owner.SetasideZone.Add(owner.BoardZone.Remove(minion));
					}
					Generic.ShuffleIntoDeck(player.Opponent, source, box);
				})
			});
			cards["TOY_879t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, player, source, target, stack) =>
				{
					for (int i = 0; i < source[GameTag.TAG_SCRIPT_DATA_NUM_1]; i++)
						if (game.IdEntityDic.TryGetValue(source[(GameTag)(BoxPayloadStart + i)], out IPlayable card))
							Generic.Copy(player, source, card, Zone.HAND);
				})
			});
		}

		internal static void DungarAwakened(Minion dungar)
		{
			int reward = dungar[FlightReward];
			dungar.NativeTags.Remove(FlightReward);
			Game game = dungar.Game;
			Controller player = dungar.Controller;
			switch (reward)
			{
				case 1:
					BreakingOutMechanics.Summon(game, player, dungar, CardWC034tCardsGen.RandomAdventurer(game));
					break;
				case 3:
					new HealTask(10, EntityType.HERO).Process(game, player, dungar, null);
					break;
				case 5:
					new EnqueueTask(12, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1))
						.Process(game, player, dungar, null);
					break;
			}
		}

		internal static void CopyBoxContents(IPlayable source, IPlayable copy)
		{
			if (source.Card.Id != "TOY_879t")
				return;
			int count = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
			copy[GameTag.TAG_SCRIPT_DATA_NUM_1] = count;
			for (int i = 0; i < count; i++)
				copy[(GameTag)(BoxPayloadStart + i)] = source[(GameTag)(BoxPayloadStart + i)];
		}
	}
}
