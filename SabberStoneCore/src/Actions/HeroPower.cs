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
using SabberStoneCore.Model;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.Actions
{
	public static partial class Generic
#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
	{
		public static bool HeroPower(Controller c, ICharacter target = null, int chooseOne = 0, bool skipPrePhase = false,
			HeroPower power = null)
		{
			return HeroPowerBlock.Invoke(c, target, chooseOne, skipPrePhase, power);
		}

		public static Func<Controller, ICharacter, int, bool, HeroPower, bool> HeroPowerBlock
			=> delegate (Controller c, ICharacter target, int chooseOne, bool skipPrePhase, HeroPower used)
			{
				// null = the hero's own Hero Power; the second Hero Power (Blood Doctor Thal'ena) is passed explicitly.
				HeroPower heroPower = used ?? c.Hero.HeroPower;
				Game game = c.Game;

				if (!skipPrePhase)
					if (!heroPower.IsPlayable || !heroPower.IsValidPlayTarget(target))
						return false;

				if (!PayPhase.Invoke(c, heroPower))
					return false;
				bool combinesChoices = heroPower.ChooseOne && CardSets.Standard.TitansBatchACardsGen.ConsumeChooseBoth(c, includeLocation: false);
				bool temporaryChoiceMarker = combinesChoices && heroPower[GameTag.CHOOSE_BOTH] == 0;
				if (temporaryChoiceMarker)
					heroPower[GameTag.CHOOSE_BOTH] = 1;

				if (target != null)
				{
					game.CurrentEventData = new EventMetaData(heroPower, target);
					Trigger.ValidateTriggers(game, heroPower, SequenceType.Target);
					game.TaskQueue.StartEvent();
					game.TriggerManager.OnTargetTrigger(heroPower);
					game.ProcessTasks();
					game.TaskQueue.EndEvent();
				}

				// Sing-Along Buddy (TOY_528): the hero power activates twice for one payment; the second activation is skipped when its target died.
				int activations = CardSets.Standard.AstralAutomatonCardsGen.HeroPowerActivations(c);
				for (int activation = 0; activation < activations; activation++)
				{
					if (activation > 0 && target != null && (target.ToBeDestroyed || !(target is Hero) && target.Zone?.Type != Zone.PLAY))
						break;

					// play block
					if (game.History)
						game.PowerHistory.Add(PowerHistoryBuilder.BlockStart(BlockType.PLAY, heroPower.Id, "", 0, target?.Id ?? 0));

					game.Log(LogLevel.INFO, BlockType.ACTION, "HeroPowerBlock", !game.Logging? "":$"Play HeroPower {heroPower}[{heroPower.Card.Id}]{(target != null ? $" targeting {target}" : "")}.");

					game.TaskQueue.StartEvent();
					c.HeroPowerResolving = true;
					heroPower.ActivateTask(PowerActivation.POWER, target, chooseOne);
					game.ProcessTasks();
					c.HeroPowerResolving = false;
					game.TaskQueue.EndEvent();

					game.DeathProcessingAndAuraUpdate();

					if (game.History)
						game.PowerHistory.Add(PowerHistoryBuilder.BlockEnd());

					heroPower.IsExhausted = true;
					c.HeroPowerActivationsThisTurn++;
					c.NumTimesHeroPowerUsedThisGame++;

					game.TaskQueue.StartEvent();
					game.TriggerManager.OnInspireTrigger(heroPower);
					game.ProcessTasks();
					game.TaskQueue.EndEvent();

					// Groovy Cat Attack, Amplified Snowflurry freeze, temporary Hero Power uses.
					CardSets.Standard.HeroPowerRelicCardsGen.OnHeroPowerUsed(c, target, heroPower);

					game.DeathProcessingAndAuraUpdate();
				}

				if (temporaryChoiceMarker)
					heroPower.NativeTags.Remove(GameTag.CHOOSE_BOTH);
				game.CurrentEventData = null;
				return true;
			};
	}
#pragma warning restore CS1591 // Missing XML comment for publicly visible type or member
}
