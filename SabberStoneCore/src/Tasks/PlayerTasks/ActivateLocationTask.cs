// SPDX-License-Identifier: AGPL-3.0-or-later

#region copyright
// Hearthstone location activation support for SabberStone.
#endregion

using System;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.PlayerTasks
{
	/// <summary>
	/// Activates a location against one friendly, ordinary minion.
	/// </summary>
	public sealed class ActivateLocationTask : PlayerTask
	{
		public static ActivateLocationTask Any(Controller controller, Location source,
			ICharacter target, bool skipPrePhase = false)
		{
			return new ActivateLocationTask(controller, source, target, skipPrePhase);
		}

		private ActivateLocationTask(Controller controller, Location source, ICharacter target,
			bool skipPrePhase)
		{
			PlayerTaskType = PlayerTaskType.ACTIVATE_LOCATION;
			Game = controller.Game;
			Controller = controller;
			Source = source;
			Target = target;
			SkipPrePhase = skipPrePhase;
		}

		public override bool Process()
		{
			Location location = Source as Location;
			ICharacter target = Target;

			// All validation is repeated here because callers can construct a task
			// directly instead of taking one from Controller.Options().
			if (location == null || (target == null) == location.NeedsTarget ||
				Game == null || Controller == null ||
				Game.Step != Step.MAIN_ACTION ||
				Game.State != State.RUNNING || Controller.Choice != null ||
				Game.CurrentPlayer != Controller ||
				location.Game != Game || location.Controller != Controller ||
				!location.Card.Implemented ||
				location.Card.Type != CardType.LOCATION || !location.CanActivate ||
				(target != null && !location.CanTarget(target)))
				return false;

			if (location.Card.Power?.PowerTask != null)
			{
				location.ActivateTask(PowerActivation.POWER, target);
				Game.ProcessTasks();
				Game.DeathProcessingAndAuraUpdate();
				if (Game.IdEntityDic[location.Id] == location)
				{
					location.ReadyTurn = Game.Turn + CardSets.Standard.LocationMechanics.CooldownTurns;
					// Spending the final Durability queues the location's Deathrattle.
					location.Durability--;
				}
				CardSets.Standard.PerilsMechanicsCardsGen.OnLocationUsed(location);
				Game.ProcessTasks();
				Game.DeathProcessingAndAuraUpdate();
				Controller.NumOptionsPlayedThisTurn++;
				return true;
			}

			Card tokenCard = Cards.FromId("NX2_036t");
			if (tokenCard == null || tokenCard.Type != CardType.MINION || !tokenCard.Implemented)
				return false;

			var sacrifice = (Minion)target;
			int targetPosition = sacrifice.ZonePosition;
			sacrifice.Destroy();
			Game.DeathProcessingAndAuraUpdate();

			location.ReadyTurn = Game.Turn + CardSets.Standard.LocationMechanics.CooldownTurns;
			location.Durability--;

			// The target destruction resolves the activation even if its deathrattle
			// filled the board or removed the location.  Consume the activation
			// state in either case, and only omit the summon when no board slot is
			// available after those effects.
			if (Controller.BoardZone.IsFull)
			{
				CardSets.Standard.PerilsMechanicsCardsGen.OnLocationUsed(location);
				Game.ProcessTasks();
				Controller.NumOptionsPlayedThisTurn++;
				return true;
			}

			Minion token = (Minion)Entity.FromCard(Controller, tokenCard);
			// The pinned native token metadata is 5/5, while Construct Quarter's
			// location effect explicitly summons a 4/5 Rush minion.
			token.AttackDamage = 4;
			token.Health = 5;
			token.IsRush = true;
			int summonPosition = Math.Min(targetPosition, Controller.BoardZone.Count);
			Generic.SummonBlock.Invoke(Game, token, summonPosition, location);
			CardSets.Standard.PerilsMechanicsCardsGen.OnLocationUsed(location);
			Game.ProcessTasks();
			Controller.NumOptionsPlayedThisTurn++;
			return true;
		}

		public override string FullPrint()
		{
			return $"ActivateLocationTask => [{Controller.Name}] {Source} activate against {Target}";
		}
	}
}
