// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using Replay = SabberStoneCore.CardSets.Standard.ReplayCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class PerilsReplayCardsGen
	{
		private const GameTag LastSpellTargetingEnemy = (GameTag)92607;
		internal const GameTag PreviousOwnTurn = (GameTag)92608;

		internal static void RecordSpell(Spell spell, ICharacter target)
		{
			if (target != null && target.Controller == spell.Controller.Opponent)
				spell.Controller[LastSpellTargetingEnemy] = spell.Card.AssetId;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["VAC_333"] = Battlecry((g, c, s, t, st) =>
			{
				Card last = c.PlayHistory.LastOrDefault(entry => entry.SourceId != s.Id &&
					entry.SourceCard.Class != CardClass.NEUTRAL && !Cards.IsClassCard(entry.SourceCard, c.HeroClass)).SourceCard;
				if (last != null)
					Repeat(g, c, s, new[] { last });
			});
			cards["VAC_407"] = Battlecry((g, c, s, t, st) =>
			{
				int assetId = c[LastSpellTargetingEnemy];
				if (assetId > 0)
					Repeat(g, c, s, new[] { Cards.FromAssetId(assetId) }, preferEnemies: true);
			});
			cards["VAC_415"] = Battlecry((g, c, s, t, st) =>
			{
				int previousOwnTurn = c[PreviousOwnTurn];
				if (previousOwnTurn > 0)
					Repeat(g, c, s, c.PlayHistory.Where(entry => entry.Turn == previousOwnTurn)
						.Select(entry => entry.SourceCard).ToArray());
			});
			cards["VAC_961"] = Battlecry((g, c, s, t, st) =>
			{
				Card last = c.PlayHistory.LastOrDefault(entry => entry.SourceId != s.Id && entry.SourceCard.Cost == 1).SourceCard;
				if (last != null)
					Repeat(g, c, s, new[] { last });
			});
		}

		private static CardDef Battlecry(Action<Game, Controller, IEntity, IPlayable, TaskStack> effect) =>
			new CardDef(new Power { PowerTask = new CustomTask(effect) });

		private static void Repeat(Game game, Controller controller, IEntity source, Card[] cards, bool preferEnemies = false)
		{
			EventMetaData previousEvent = game.CurrentEventData;
			var previousChoice = controller.Choice;
			controller.Choice = null;
			try
			{
				foreach (Card card in cards)
				{
					if (game.State == State.COMPLETE || controller.Hero.ToBeDestroyed || controller.Opponent.Hero.ToBeDestroyed)
						break;
					Replay.ReplayCard(game, controller, source, card, preferEnemies);
					Replay.ResolveReplayChoices(game, controller);
				}
			}
			finally
			{
				game.CurrentEventData = previousEvent;
				controller.Choice = previousChoice;
			}
		}
	}
}
