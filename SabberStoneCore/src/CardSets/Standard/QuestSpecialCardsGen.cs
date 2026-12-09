// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class QuestSpecialCardsGen
	{
		private const GameTag LastFullTurn = (GameTag)125504;
		private const GameTag LastRiftUseTurn = (GameTag)125506;
		private const string UnderfelRift = "TLC_446t1";
		private static readonly string[] FelBeasts = { "TLC_446t2", "TLC_446t3", "TLC_446t4" };

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["TLC_239"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					CheckFullBoard(TriggerType.TURN_START),
					CheckFullBoard(TriggerType.AFTER_SUMMON),
					CheckFullBoard(TriggerType.AFTER_PLAY_CARD))
			});
			cards["TLC_239t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new AddEnchantmentTask("TLC_239e", EntityType.MINIONS)
				}
			});
			cards["TLC_239e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(2))
			});
			cards["TLC_446"] = new CardDef();
			cards["TLC_446t"] = new CardDef(new Power { PowerTask = new SummonTask(UnderfelRift) });
			cards[UnderfelRift] = new CardDef();
		}

		private static Trigger CheckFullBoard(TriggerType type) => new Trigger(type)
		{
			TriggerSource = TriggerSource.FRIENDLY,
			SingleTask = new CustomTask((game, player, source, target, stack) =>
			{
				if (player != game.CurrentPlayer || !player.BoardZone.IsFull || source[LastFullTurn] == game.Turn)
					return;
				source[LastFullTurn] = game.Turn;
				new QuestProgressTask("TLC_239t").Process(game, player, source, target, stack);
			})
		};

		internal static void OnTemporaryCardPlayed(Controller player)
		{
			Spell quest = player.SecretZone.FirstOrDefault(card => card.Card.Id == "TLC_446") as Spell;
			if (quest != null)
				new QuestProgressTask("TLC_446t").Process(player.Game, player, quest, null);
		}

		internal static void AddRiftOptions(Controller player, List<PlayerTask> options)
		{
			if (player.HandZone.Count == 0 || player.BoardZone.IsFull)
				return;
			foreach (Minion minion in player.BoardZone.GetAllIncludingDormant())
				if (RiftCanOpen(player, minion))
					foreach (IPlayable card in player.HandZone)
						options.Add(new UseUnderfelRiftTask(player, minion, card.Id));
		}

		private static bool RiftCanOpen(Controller player, Minion source) =>
			source != null && source.Card.Id == UnderfelRift && source.Zone == player.BoardZone &&
			!source.ToBeDestroyed && source[LastRiftUseTurn] != player.Game.Turn;

		internal static bool UseRift(Controller player, Minion rift, int sacrificedId)
		{
			Game game = player.Game;
			if (game.CurrentPlayer != player || player.Choice != null || player.BoardZone.IsFull ||
				!RiftCanOpen(player, rift) || !game.IdEntityDic.TryGetValue(sacrificedId, out IPlayable card) ||
				card.Zone != player.HandZone)
				return false;

			rift[LastRiftUseTurn] = game.Turn;
			player.SetasideZone.Add(player.HandZone.Remove(card));
			for (int i = 0; i < 2 && !player.BoardZone.IsFull; i++)
			{
				string beast = StrangeEnergyMinionsCardsGen.RandomOf(game, FelBeasts);
				BreakingOutMechanics.Summon(game, player, rift, Cards.FromId(beast));
			}
			player.NumOptionsPlayedThisTurn++;
			game.DeathProcessingAndAuraUpdate();
			return true;
		}
	}
}
