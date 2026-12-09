// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class RiffCardsGen
	{
		private const GameTag LastRiffPlayed = (GameTag)116002;

		internal static void RecordResolvedPlay(Controller controller, Spell spell)
		{
			if (spell[LightOfTheNewMoonCardsGen.ManualSpellInProgress] == 0)
				return;
			switch (spell.Card.Id)
			{
				case "ETC_363":
				case "ETC_364":
				case "ETC_365":
					controller[LastRiffPlayed] = spell.Card.AssetId;
					break;
			}
		}

		private static ISimpleTask WithFinale(ISimpleTask riff) =>
			ComplexTask.Create(riff, new CustomTask((game, controller, source, target, stack) =>
			{
				int previous = controller[LastRiffPlayed];
				if (!(source is Spell spell) || !spell.WasFinale || previous == 0)
					return;

				var reprise = (Spell)Entity.FromCard(controller, Cards.FromAssetId(previous),
					new EntityData { { GameTag.DISPLAYED_CREATOR, source.Id } });
				// This is a free cast. It receives neither a payment Finale nor a manual-play history entry.
				Generic.CastSpell(controller, game, reprise, null, 0);
			}));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["ETC_363"] = new CardDef(new Power
			{
				PowerTask = WithFinale(ComplexTask.Create(
					new AddEnchantmentTask("ETC_363e", EntityType.HERO),
					new ArmorTask(2)))
			});
			cards["ETC_363e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true }
			});

			cards["ETC_364"] = new CardDef(new Power
			{
				PowerTask = WithFinale(new CustomTask((game, controller, source, target, stack) =>
				{
					IPlayable drawn = StrangeEnergyMinionsCardsGen.DrawWhere(game, controller, card => card is Minion);
					if (drawn is Minion minion && minion.Zone == controller.HandZone)
						Generic.AddEnchantmentBlock(game, Cards.FromId("ETC_364e"), (IPlayable)source, minion);
				}))
			});
			cards["ETC_364e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });

			cards["ETC_365"] = new CardDef(new Power
			{
				PowerTask = WithFinale(ComplexTask.Create(
					new SummonTask("ETC_365t", SummonSide.SPELL),
					new SummonTask("ETC_365t2", SummonSide.SPELL)))
			});
			cards["ETC_365t"] = new CardDef();
			cards["ETC_365t2"] = new CardDef();
		}
	}
}
