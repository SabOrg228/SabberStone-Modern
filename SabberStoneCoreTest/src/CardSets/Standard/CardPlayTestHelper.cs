// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// shared fixture: every acceptance test drives the game through
	/// Controller.Options() -> Game.Process() and asserts on observable state.
	/// Setup (hand, board, deck contents) is placed directly; the action under test never is.
	/// </summary>
	internal static class CardPlayTestHelper
	{
		internal static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST,
			List<Card> p1Deck = null, bool clearHand = true, int seed = 251952, FormatType format = FormatType.FT_STANDARD)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = seed,
				StartPlayer = 1,
				Player1HeroClass = p1,
				Player2HeroClass = p2,
				FormatType = format,
				Player1Deck = p1Deck,
				FillDecks = true,
				FillDecksPredictably = true,
				Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			if (clearHand)
				Clear(game.Player1.HandZone);
			return game;
		}

		internal static void Clear<T>(LimitedZone<T> zone) where T : IPlayable
		{
			while (zone.Count > 0)
				zone.Remove(0);
		}

		internal static void ClearDeck(Controller c)
		{
			while (c.DeckZone.Count > 0)
				c.DeckZone.Remove(c.DeckZone.TopCard);
		}

		internal static IPlayable Hand(Game game, string id, Controller c = null)
		{
			c = c ?? game.Player1;
			Card card = Cards.FromId(id);
			Assert.NotNull(card);
			IPlayable entity = Entity.FromCard(c, card);
			c.HandZone.Add(entity);
			return entity;
		}

		internal static Minion Board(Controller c, string id)
		{
			Card card = Cards.FromId(id);
			Assert.NotNull(card);
			var minion = (Minion)Entity.FromCard(c, card);
			c.BoardZone.Add(minion);
			minion.IsExhausted = false;
			return minion;
		}

		/// <summary>Replaces the deck; the last id ends up on top (drawn first).</summary>
		internal static List<IPlayable> Deck(Controller c, params string[] ids)
		{
			ClearDeck(c);
			var added = new List<IPlayable>();
			foreach (string id in ids)
			{
				IPlayable entity = Entity.FromCard(c, Cards.FromId(id));
				c.DeckZone.Add(entity);
				added.Add(entity);
			}
			return added;
		}

		internal static PlayerTask PlayOption(Game game, IPlayable source, ICharacter target = null, int chooseOne = 0)
		{
			return game.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				ReferenceEquals(o.Source, source) &&
				(target == null || ReferenceEquals(o.Target, target)) &&
				(chooseOne == 0 || o.ChooseOne == chooseOne));
		}

		internal static void Play(Game game, IPlayable source, ICharacter target = null, int chooseOne = 0)
		{
			PlayerTask task = PlayOption(game, source, target, chooseOne);
			Assert.True(task != null, $"no PLAY_CARD option for {source.Card.Id}");
			Assert.True(game.Process(task));
		}

		internal static IPlayable PlayFromHand(Game game, string id, ICharacter target = null, int chooseOne = 0)
		{
			IPlayable entity = Hand(game, id, game.CurrentPlayer);
			Play(game, entity, target, chooseOne);
			return entity;
		}

		internal static List<PlayerTask> HeroPowerOptions(Game game) =>
			game.CurrentPlayer.Options().Where(o => o.PlayerTaskType == PlayerTaskType.HERO_POWER).ToList();

		internal static void UseHeroPower(Game game, ICharacter target = null)
		{
			PlayerTask task = HeroPowerOptions(game).FirstOrDefault(o =>
				target == null || ReferenceEquals(o.Target, target));
			Assert.True(task != null, "no HERO_POWER option");
			Assert.True(game.Process(task));
		}

		internal static void Attack(Game game, ICharacter source, ICharacter target)
		{
			PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
				(o.PlayerTaskType == PlayerTaskType.MINION_ATTACK || o.PlayerTaskType == PlayerTaskType.HERO_ATTACK) &&
				(o.PlayerTaskType == PlayerTaskType.HERO_ATTACK ? source is Hero : ReferenceEquals(o.Source, source)) &&
				ReferenceEquals(o.Target, target));
			Assert.True(task != null, $"no attack option {source} -> {target}");
			Assert.True(game.Process(task));
		}

		internal static void EndTurn(Game game)
		{
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
		}

		/// <summary>Ends the current turn and the opponent's, returning to the same player.</summary>
		internal static void PassRound(Game game)
		{
			EndTurn(game);
			EndTurn(game);
		}

		internal static IPlayable Pick(Game game, int index = 0)
		{
			Controller c = game.CurrentPlayer;
			Assert.NotNull(c.Choice);
			int id = c.Choice.Choices[index];
			IPlayable picked = game.IdEntityDic[id];
			Assert.True(game.Process(ChooseTask.Pick(c, id)));
			return picked;
		}

		internal static Card[] ChoiceCards(Game game)
		{
			Controller c = game.CurrentPlayer;
			Assert.NotNull(c.Choice);
			return c.Choice.Choices.Select(id => game.IdEntityDic[id].Card).ToArray();
		}

		internal static int Count(IEnumerable<IPlayable> zone, string id) => zone.Count(p => p.Card.Id == id);

		internal static void Invoked(Controller c, int times) => c[GameTag.INVOKE_COUNTER] = times;

		internal static IPlayable PutGalakrondInDeck(Controller c, string galakrondId)
		{
			IPlayable g = Entity.FromCard(c, Cards.FromId(galakrondId));
			c.DeckZone.Add(g, 0);
			return g;
		}
	}
}
