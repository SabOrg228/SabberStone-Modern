// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;
using CardEffects = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ReplayCardsGen
	{
		private const GameTag ReplayingTurn = (GameTag)92201;
		private const GameTag EndTurnRequested = (GameTag)92202;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["JAIL_500"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => ReplayTurn(g, c, s))
			});
		}

		private static void ReplayTurn(Game game, Controller controller, IEntity source)
		{
			if (game[ReplayingTurn] != 0)
				return;
			int turn = game.Turn;
			Card[] replay = controller.PlayHistory.Where(entry => entry.Turn == turn && entry.SourceCard.Id != "JAIL_500")
				.Select(entry => entry.SourceCard).ToArray();
			game.OnRandomHappened(replay.Length > 1);
			replay.Shuffle(game.Random);

			var previousChoice = controller.Choice;
			var previousEvent = game.CurrentEventData;
			controller.Choice = null;
			game[ReplayingTurn] = 1;
			try
			{
				foreach (Card card in replay)
				{
					if (game.State == State.COMPLETE || controller.Hero.ToBeDestroyed || controller.Opponent.Hero.ToBeDestroyed)
						break;
					ReplayCard(game, controller, source, card);
					ResolveReplayChoices(game, controller);
				}
				if (game.CurrentPlayer == controller && game.Turn == turn)
					game[EndTurnRequested] = turn;
			}
			finally
			{
				controller.Choice = previousChoice;
				game.CurrentEventData = previousEvent;
				game[ReplayingTurn] = 0;
			}
		}

		internal static void ReplayCard(Game game, Controller controller, IEntity source, Card card, bool preferEnemies = true)
		{
			switch (card.Type)
			{
				case CardType.MINION:
					Pools.Summon(game, controller, source, card);
					break;
				case CardType.LOCATION:
					if (!controller.BoardZone.IsFull)
						controller.BoardZone.Add((Location)Entity.FromCard(controller, card, creator: source));
					break;
				case CardType.WEAPON:
					var weapon = (Weapon)Entity.FromCard(controller, card, creator: source);
					game.CurrentEventData = new EventMetaData(weapon, null);
					game.TaskQueue.StartEvent();
					weapon.Power?.Aura?.Activate(weapon);
					weapon.Power?.Trigger?.Activate(weapon);
					controller.Hero.AddWeapon(weapon);
					game.ProcessTasks();
					game.TaskQueue.EndEvent();
					break;
				case CardType.SPELL:
				case CardType.HERO:
					ReplayTargetable(game, controller, source, card, preferEnemies);
					break;
			}
			game.DeathProcessingAndAuraUpdate();
		}

		private static void ReplayTargetable(Game game, Controller controller, IEntity source, Card card, bool preferEnemies)
		{
			var playable = (Playable)Entity.FromCard(controller, card, creator: source);
			IPlayable[] choices = playable.ChooseOnePlayables;
			int option = 0;
			IPlayable targeting = playable;
			if (!controller.ChooseBoth && choices?.Length > 0)
			{
				game.OnRandomHappened(choices.Length > 1);
				option = game.Random.Next(choices.Length) + 1;
				targeting = choices[option - 1];
			}
			ICharacter[] valid = targeting.ValidPlayTargets.ToArray();
			ICharacter[] enemies = preferEnemies ? valid.Where(target => target.Controller != controller).ToArray() : null;
			ICharacter target = CardEffects.RandomOf(game, enemies?.Length > 0 ? enemies : valid);
			if (target == null && targeting.Card.MustHaveTargetToPlay)
			{
				controller.GraveyardZone.Add(playable);
				return;
			}
			playable.CardTarget = target?.Id ?? 0;
			game.CurrentEventData = new EventMetaData(playable, target);
			if (playable is Spell spell)
				Generic.CastSpell(controller, game, spell, target, option);
			else if (playable is Hero hero)
				Generic.PlayHero(controller, game, hero, target, option);
		}

		internal static void ResolveReplayChoices(Game game, Controller controller)
		{
			while (controller.Choice?.Choices?.Count > 0)
			{
				var offers = controller.Choice.Choices;
				game.OnRandomHappened(offers.Count > 1);
				int chosen = offers[game.Random.Next(offers.Count)];
				game.TaskQueue.StartEvent();
				bool picked = Generic.ChoicePick(controller, game, chosen);
				game.ProcessTasks();
				game.TaskQueue.EndEvent();
				game.DeathProcessingAndAuraUpdate();
				if (!picked || game.State == State.COMPLETE)
					break;
			}
		}

		internal static void FinishRequestedTurn(Game game)
		{
			int turn = game[EndTurnRequested];
			if (turn == 0 || game.CurrentPlayer.Choice != null)
				return;
			game[EndTurnRequested] = 0;
			if (turn == game.Turn && game.State == State.RUNNING &&
				!game.CurrentPlayer.Hero.ToBeDestroyed && !game.CurrentOpponent.Hero.ToBeDestroyed)
			{
				game.Step = Step.MAIN_END;
				game.MainEnd();
			}
		}
	}
}
