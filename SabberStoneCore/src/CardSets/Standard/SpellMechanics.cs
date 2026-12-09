// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SpellMechanics
	{
		private const GameTag HealingInversions = (GameTag)92804;
		private const GameTag HealthCostsScheduled = (GameTag)92805;
		private const GameTag HealthCostsTurn = (GameTag)92806;
		private const GameTag ConductivityTurn = (GameTag)92807;

		internal static void GrantHealingInversion(Controller c) => c[HealingInversions]++;

		internal static bool InvertsHealing(IPlayable source, bool canConsume)
		{
			Controller c = source.Controller;
			if (source.Game.TaskQueue.IsInvertedHealing(source))
				return true;
			if (!canConsume || c[HealingInversions] == 0)
				return false;
			c[HealingInversions]--;
			source.Game.TaskQueue.MarkInvertedHealing(source);
			return true;
		}

		internal static void ScheduleHealthCosts(Controller c) => c[HealthCostsScheduled] = 1;

		internal static void OnTurnStart(Controller c)
		{
			if (c[HealthCostsScheduled] == 0)
				return;
			c[HealthCostsTurn] = c.Game.Turn;
			c[HealthCostsScheduled] = 0;
		}

		internal static bool CostsHealth(IPlayable p) =>
			p.Card.Type == CardType.MINION && p.Controller[HealthCostsTurn] > 0 &&
			p.Controller[HealthCostsTurn] == p.Game.Turn;

		internal static void GrantConductivity(Controller c) => c[ConductivityTurn] = c.Game.Turn;

		internal static Minion[] ConsumeConductivity(Spell spell, ICharacter target)
		{
			Controller c = spell.Controller;
			if (c[ConductivityTurn] == 0 || c[ConductivityTurn] != c.Game.Turn)
				return Array.Empty<Minion>();
			c[ConductivityTurn] = 0;
			return target is Minion center && center.Zone == center.Controller.BoardZone
				? center.GetAdjacentMinions() : Array.Empty<Minion>();
		}

		internal static bool IsLegalAddedTarget(Spell spell, Minion neighbor, int chooseOne)
		{
			if (neighbor.CantBeTargetedBySpells || neighbor.IsDead || neighbor.Zone != neighbor.Controller.BoardZone)
				return false;
			IPlayable targeting = spell.CombinedChoiceTargeting ?? spell;
			if (chooseOne > 0 && spell.ChooseOnePlayables != null && chooseOne <= spell.ChooseOnePlayables.Length)
				targeting = spell.ChooseOnePlayables[chooseOne - 1];
			return targeting.IsValidPlayTarget(neighbor);
		}
	}
}
