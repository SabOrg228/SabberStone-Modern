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
	internal static class AnomaliesCardsGen
	{
		internal const string Chogall = "YOG_530";
		private const GameTag Rolled = (GameTag)104010;
		private const GameTag Anomaly = (GameTag)104011;
		private const GameTag FirstPlayTurn = (GameTag)104012;
		private const int LightInTheDark = 9, DrivenToExcess = 15, DrivenToGreed = 20, TwistReality = 21,
			Fortifications = 30, GoldenCards = 35, ControlTheMakers = 41, ArmyOfTheCorrupted = 43,
			OpportunityKnocks = 44, SpreadOfCorruption = 45;
		private static readonly int[] Active = { 14, 43, 41, 15, 20, 32, 30, 5, 9, 44, 22, 24, 50, 36, 45, 1, 21, 11, 35 };

		private static string Token(int number) => $"TTN_002t{number}";

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards[Chogall] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.START_OF_GAME)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.Player1[Rolled] != 0) return;
						g.Player1[Rolled] = 1;
						bool both = c.Opponent.DeckZone.Concat(c.Opponent.HandZone).Any(p => p.Card.Id == Chogall);
						g.OnRandomHappened(true);
						if (!both && g.Random.Next(2) == 0) return;
						int number = Active[g.Random.Next(Active.Length)];
						IPlayable anomaly = Entity.FromCard(c, Cards.FromId(Token(number)));
						c.SetasideZone.Add(anomaly);
						Apply(g, anomaly, number);
					})
				}
			});
			foreach (int number in Active)
				cards[Token(number)] = new CardDef(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) => Apply(g, (IPlayable)s, number))
				});
		}

		private static void Apply(Game game, IPlayable source, int number)
		{
			if (number == 22)
			{
				IPlayable[] first = game.Player1.HandZone.ToArray();
				IPlayable[] second = game.Player2.HandZone.ToArray();
				CopyOpeningHand(game.Player1, source, second);
				CopyOpeningHand(game.Player2, source, first);
				return;
			}

			if (number == GoldenCards)
				foreach (IPlayable card in game.IdEntityDic.Values)
					card[GameTag.PREMIUM] = 1;

			foreach (Controller player in new[] { game.Player1, game.Player2 })
			{
				switch (number)
				{
					case 1:
						string upgrade = ShroomscavateCardsGen.UpgradedHeroPower(player.Hero.HeroPower.Card.Id);
						if (upgrade != null)
							new ReplaceHeroPower(Cards.FromId(upgrade)).Process(game, player, source, null);
						break;
					case 5:
						Generic.Draw(player);
						Generic.Draw(player);
						break;
					case 11:
					player.BaseMana = Math.Min(Controller.MaxResources, player.BaseMana + 1);
						break;
					case 14: Generic.DrawCard(player, Cards.FromId("OG_134")); break;
					case 24: Effects.Health_N(5).ApplyTo(player.Hero); break;
					case 32:
						foreach (IPlayable card in player.HandZone)
							Effects.ReduceCost(1).ApplyTo(card);
						break;
					case 36:
						Generic.DrawCard(player, Cards.FromId("OG_123"));
						Generic.DrawCard(player, Cards.FromId("OG_123"));
						break;
					case 50: Generic.DrawCard(player, Cards.FromId("TTN_922")); break;
					default: player[Anomaly] = number; break;
				}
			}
		}

		private static void CopyOpeningHand(Controller player, IPlayable source, IPlayable[] hand)
		{
			if (hand.Length == 0) return;
			player.Game.OnRandomHappened(hand.Length > 1);
			int first = player.Game.Random.Next(hand.Length);
			int second = hand.Length == 1 ? first : player.Game.Random.Next(hand.Length - 1);
			if (hand.Length > 1 && second >= first) second++;
			Generic.Copy(player, source, hand[first], Zone.HAND);
			Generic.Copy(player, source, hand[second], Zone.HAND);
		}

		internal static bool IsGolden(Controller player) => player[Anomaly] == GoldenCards;

		internal static int HeroAttack(Hero hero) =>
			hero.Controller[Anomaly] == ControlTheMakers && hero.Game.CurrentPlayer == hero.Controller ? 1 : 0;

		internal static int Cost(Playable card, int cost)
		{
			Controller player = card.Controller;
			int anomaly = player[Anomaly];
			if (anomaly == LightInTheDark && card is HeroPower ||
				card.Zone == player.HandZone && player.Game.CurrentPlayer == player &&
				(anomaly == ArmyOfTheCorrupted && card is Minion && player[FirstPlayTurn] != player.Game.Turn ||
				 anomaly == SpreadOfCorruption && card is Spell && !player.SpellCastThisOwnTurn))
				return Math.Max(0, cost - 1);
			return cost;
		}

		internal static IPlayable FirstDraw(Controller player)
		{
			if (player[Anomaly] != OpportunityKnocks || player.Game.CurrentPlayer != player || player.NumCardsDrawnThisTurn != 0)
				return null;
			if (player.DeckZone.TopCard.Cost <= player.RemainingMana)
				return player.DeckZone.TopCard;
			IPlayable[] affordable = player.DeckZone.Where(card => card.Cost <= player.RemainingMana).ToArray();
			if (affordable.Length == 0) return null;
			player.Game.OnRandomHappened(affordable.Length > 1);
			return affordable[player.Game.Random.Next(affordable.Length)];
		}

		internal static void OnPlay(Controller player, IPlayable source)
		{
			if (player[Anomaly] != TwistReality || player.Game.CurrentPlayer != player ||
				player[FirstPlayTurn] == player.Game.Turn || CounterAndCopyMechanics.IsCountered(source) ||
				source.Card.Id == Token(TwistReality)) return;
			player[FirstPlayTurn] = player.Game.Turn;
			Generic.Copy(player, source, source, Zone.DECK);
		}

		internal static void OnMinionPlayed(Controller player)
		{
			if (player[Anomaly] == ArmyOfTheCorrupted && player.Game.CurrentPlayer == player)
				player[FirstPlayTurn] = player.Game.Turn;
		}

		internal static void OnTurnEnd(Controller player)
		{
			switch (player[Anomaly])
			{
				case DrivenToExcess when player.RemainingMana > 0: Generic.Draw(player); break;
				case DrivenToGreed when player.RemainingMana > 0: Generic.DrawCard(player, Cards.FromId("GAME_005")); break;
				case Fortifications:
					Minion[] minions = player.BoardZone.GetAll();
					if (minions.Length == 0) break;
					player.Game.OnRandomHappened(minions.Length > 1);
					Effects.Health_N(1).ApplyTo(minions[player.Game.Random.Next(minions.Length)]);
					break;
			}
		}
	}
}
