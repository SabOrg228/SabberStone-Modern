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
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class RoshamboCardsGen
	{
		private static readonly string[] Gestures = { "MIS_916a", "MIS_916b", "MIS_916c" };

		private static void DrawForWinner(Controller challenger, int first, int second)
		{
			if (first == second)
				return;
			Controller winner = (first + Gestures.Length - second) % Gestures.Length == 1
				? challenger : challenger.Opponent;
			Generic.Draw(winner);
			Generic.Draw(winner);
		}

		private static void StartChallenge(Game game, Controller controller, IEntity source)
		{
			if (source.Card.Id != "MIS_916")
			{
				game.OnRandomHappened(true);
				DrawForWinner(controller, game.Random.Next(Gestures.Length), game.Random.Next(Gestures.Length));
				return;
			}

			Generic.CreateChoiceCards(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
				Gestures.Select(Cards.FromId).ToArray(),
				new CustomTask((g, challenger, original, selected, st) =>
				{
					if (original is Minion gamer && gamer.Zone == gamer.Controller.BoardZone && !gamer.ToBeDestroyed)
						Generic.AddEnchantmentBlock(g, Cards.FromId("MIS_916e"), gamer, gamer,
							Array.IndexOf(Gestures, selected.Card.Id) + 1, challenger.Id);
				}));
		}

		private static void OfferResponse(Game game, Enchantment challenge)
		{
			int challengerId = challenge.ScriptTag2;
			Controller challenger = game.ControllerById(challengerId);
			if (game.CurrentPlayer != challenger.Opponent || challenge.Target is not Minion gamer ||
			    gamer.Zone != gamer.Controller.BoardZone || gamer.ToBeDestroyed)
				return;

			int gesture = challenge.ScriptTag1 - 1;
			challenge.Remove();
			Generic.CreateChoiceCards(challenger.Opponent, gamer, null, ChoiceType.GENERAL, ChoiceAction.STACK,
				Gestures.Select(Cards.FromId).ToArray(),
				new CustomTask((g, c, s, selected, st) =>
					DrawForWinner(g.ControllerById(challengerId), gesture, Array.IndexOf(Gestures, selected.Card.Id))));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["MIS_916"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => StartChallenge(g, c, s))
			});
			cards["MIS_916e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, st) => OfferResponse(g, (Enchantment)s))
				}
			});
			foreach (string gesture in Gestures)
				cards[gesture] = new CardDef();
		}
	}
}
