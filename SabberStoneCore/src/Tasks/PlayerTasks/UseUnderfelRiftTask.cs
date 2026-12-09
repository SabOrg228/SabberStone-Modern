// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.CardSets.Standard;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.PlayerTasks
{
	public sealed class UseUnderfelRiftTask : PlayerTask
	{
		internal UseUnderfelRiftTask(Controller controller, Minion rift, int sacrificedCardId)
		{
			Controller = controller;
			Game = controller.Game;
			Source = rift;
			ChooseOne = sacrificedCardId;
			PlayerTaskType = PlayerTaskType.USE_UNDERFEL_RIFT;
		}

		public int SacrificedCardId => ChooseOne;

		public override bool Process() =>
			QuestSpecialCardsGen.UseRift(Controller, Source as Minion, SacrificedCardId);

		public override string FullPrint() =>
			$"UseUnderfelRiftTask => [{Controller.Name}] {Source} sacrifices card #{SacrificedCardId}";
	}
}
