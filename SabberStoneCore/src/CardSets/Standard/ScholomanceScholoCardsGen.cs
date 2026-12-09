// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ScholomanceScholoCardsGen
	{
		private static readonly Dictionary<PlayReq, int> FriendlyBeastTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
			{ PlayReq.REQ_FRIENDLY_TARGET, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_TARGET_WITH_RACE, (int)Race.BEAST }
		};

		private static readonly System.Func<Card, bool> TrickTotemSpell =
			card => card.Cost <= 3 && !card.IsQuest;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["SCH_537"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CastRandomSpellTask(TrickTotemSpell)
				}
			});

			cards["SCH_539"] = new CardDef();

			cards["SCH_605"] = new CardDef();

			cards["SCH_607"] = new CardDef();
			cards["SCH_607a"] = new CardDef(FriendlyBeastTarget, new Power
			{
				PowerTask = new TransformCopyTask()
			});
			cards["SCH_607b"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion beast in c.DeckZone.OfType<Minion>().Where(m => m.Card.IsRace(Race.BEAST)))
					{
						Effects.Attack_N(1).ApplyTo(beast);
						Effects.Health_N(1).ApplyTo(beast);
					}
				})
			});

			cards["SCH_612"] = new CardDef();
			cards["SCH_612a"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => SummonRunicCarvings(g, c, s, false))
			});
			cards["SCH_612b"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => SummonRunicCarvings(g, c, s, true))
			});
			cards["SCH_612t"] = new CardDef();

			cards["SCH_613"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } },
				new Power { PowerTask = new HealTask(5, EntityType.TARGET) })
			{
				TargetingAvailability = (controller, card) =>
					controller.HandZone.Any(held => held is Spell && held.Cost >= 5)
			};

			cards["SCH_618"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new AddEnchantmentTask("SCH_618e", EntityType.SOURCE)
				}
			});
			cards["SCH_618e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1))
			});
		}

		private static void SummonRunicCarvings(Game game, Controller controller, IEntity source, bool rush)
		{
			for (int i = 0; i < 4 && !controller.BoardZone.IsFull; i++)
			{
				var tags = new EntityData { { GameTag.DISPLAYED_CREATOR, source.Id } };
				if (rush)
					tags[GameTag.RUSH] = 1;
				var token = (Minion)Entity.FromCard(controller, Cards.FromId("SCH_612t"), tags);
				Generic.SummonBlock(game, token, -1, source);
			}
		}
	}
}
