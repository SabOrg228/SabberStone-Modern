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
using SabberStoneCore.Actions;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.PlayerTasks
{
	public class HeroPowerTask : PlayerTask
	{
		/// <summary>The Hero Power this task uses: the hero's own one, or the second Hero Power when it is that one.</summary>
		public HeroPower Power => _power ?? Controller.Hero.HeroPower;

		private readonly HeroPower _power;

		/// <param name="power">The Hero Power to use; null means the hero's own Hero Power.</param>
		public static HeroPowerTask Any(Controller controller, ICharacter target = null, int chooseOne = 0,
			bool skipPrePhase = false, HeroPower power = null)
		{
			return new HeroPowerTask(controller, target, chooseOne, skipPrePhase, power);
		}

		private HeroPowerTask(Controller controller, ICharacter target, int chooseOne, bool skipPrePhase, HeroPower power)
		{
			PlayerTaskType = PlayerTaskType.HERO_POWER;
			Game = controller.Game;
			Controller = controller;
			Target = target;
			ChooseOne = chooseOne;
			SkipPrePhase = skipPrePhase;
			_power = power != null && power != controller.Hero.HeroPower ? power : null;
		}

		public override bool Process()
		{
			bool success = Generic.HeroPower(Controller, Target, ChooseOne, SkipPrePhase, Power);
			return success;
		}

		public override string FullPrint()
		{
			return $"HeroPowerTask => [{Controller.Name}] using {Power}" +
				   $"{(Target != null ? $" attack {Target}" : "")}";
		}
	}
}
