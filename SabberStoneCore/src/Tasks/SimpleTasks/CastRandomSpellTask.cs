#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
// SabberStone is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
#endregion
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	public class CastRandomSpellTask : SimpleTask
	{
		private static readonly ConcurrentDictionary<(Func<Card, bool>, FormatType), Card[]> CachedCardLists =
			new ConcurrentDictionary<(Func<Card, bool>, FormatType), Card[]>();

		private readonly Func<Card, bool> _condition;
		private readonly bool _phaseShift;
		private readonly bool _preferEnemyTargets;

		/// <param name="preferEnemyTargets">(Solarian Prime): pick the random target among
		/// valid enemy characters when there is one, otherwise among all valid targets.</param>
		public CastRandomSpellTask(Func<Card, bool> condition = null, bool phaseShift = true, bool preferEnemyTargets = false)
		{
			_condition = condition;
			_phaseShift = phaseShift;
			_preferEnemyTargets = preferEnemyTargets;
		}

		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			// A cache hit on a conditional pool used to fall through to the unconditional one, so
			// every play after the first ignored the condition; the key also lacked the format.
			if (!CachedCardLists.TryGetValue((_condition, game.FormatType), out Card[] cards))
			{
				Func<Card, bool> condition = _condition;
				cards = Cards.FormatTypeCards(game.FormatType)
					.Where(card => card.Type == CardType.SPELL && Cards.CanGenerate(card) && (condition != null ? condition(card) : !card.IsQuest))
					.ToArray();
				CachedCardLists.TryAdd((_condition, game.FormatType), cards);
			}

			// An exact-cost pool can be empty, including above the normal mana cap.
			if (!cards.Any(card => card.Implemented && !card.HideStat))
				return TaskState.COMPLETE;

			Controller c = source.Controller;
			Util.DeepCloneableRandom rnd = game.Random;

			Card randCard;
			do
			{
				randCard = cards[rnd.Next(cards.Length)];
			} while (!randCard.Implemented || randCard.HideStat);

			game.OnRandomHappened(true);

			// A copied Deathrattle may carry an enchantment as its payload.
			// A pre-created spell owns the caster: a control change during a battlecry (Fyrakk + Mixtape)
			// leaves source.Controller different from the spell's, and Graveyard.Add rejects the mismatch.
			Spell spellToCast = target as Spell;
			// A CAST_SPELL trigger hands the spell being cast as the task target (PlaySpell marks it
			// with ManualSpellInProgress); it must not be re-cast instead of the random pick.
			if (spellToCast != null && spellToCast[CardSets.Standard.LightOfTheNewMoonCardsGen.ManualSpellInProgress] != 0)
				spellToCast = null;
			if (spellToCast != null)
				c = spellToCast.Controller;
			else
				spellToCast = (Spell) Entity.FromCard(c, randCard);

			game.Log(LogLevel.INFO, BlockType.POWER, "CastRandomSpellTask",
				!game.Logging ? "" : $"{source} casted {c.Name}'s {spellToCast}.");

			if (spellToCast.IsSecret && c.SecretZone.IsFull)
			{
				c.GraveyardZone.Add(spellToCast);
				return TaskState.COMPLETE;
			}

			ICharacter randTarget = _preferEnemyTargets
				? RandomEnemyTargetIfPossible(spellToCast, c, rnd)
				: spellToCast.GetRandomValidTarget();

			// a spell that needs a target and has none fizzles; the
			// earlier recasts of the Galactic Projection Orb can remove every minion (Meteor UNG_955).
			if (randTarget == null && spellToCast.Card.RequiresTarget)
			{
				game.Log(LogLevel.INFO, BlockType.POWER, "CastRandomSpellTask",
					!game.Logging ? "" : $"{spellToCast} has no valid target and fizzles.");
				c.GraveyardZone.Add(spellToCast);
				return TaskState.COMPLETE;
			}

			int randChooseOne = rnd.Next(1, 3);

			Choice choiceTemp = c.Choice;
			c.Choice = null;

			game.TaskQueue.StartEvent();
			Generic.CastSpell.Invoke(c, game, spellToCast, randTarget, randChooseOne);
			// forced death processing & AA (Yogg)
			if (_phaseShift)
				game.DeathProcessingAndAuraUpdate();
			game.TaskQueue.EndEvent();


			//game.TaskQueue.Execute(spellToCast.Power.PowerTask, source.Controller, spellToCast, randTarget, randChooseOne);
			//game.DeathProcessingAndAuraUpdate();

			while (c.Choice != null)
			{
				game.TaskQueue.StartEvent();
				Generic.ChoicePick.Invoke(c, game, c.Choice.Choices.Choose(game.Random));
				game.ProcessTasks();
				game.TaskQueue.EndEvent();
				game.DeathProcessingAndAuraUpdate();
			}

			c.Choice = choiceTemp;

			return TaskState.COMPLETE;
		}

		private static ICharacter RandomEnemyTargetIfPossible(Spell spell, Controller c, Util.DeepCloneableRandom rnd)
		{
			List<ICharacter> valid = spell.ValidPlayTargets.ToList();
			List<ICharacter> enemies = valid.Where(t => t.Controller != c).ToList();
			List<ICharacter> pool = enemies.Count > 0 ? enemies : valid;
			if (pool.Count == 0)
				return null;
			ICharacter target = pool.RandomElement(rnd);
			spell.CardTarget = target.Id;
			return target;
		}
	}
}
